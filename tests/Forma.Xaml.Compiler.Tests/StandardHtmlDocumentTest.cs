// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Xaml.Compiler.Html;

namespace Forma.Xaml.Compiler.Tests;

public sealed class StandardHtmlDocumentTest
{
    [TestCase("normal")]
    [TestCase("1.2")]
    [TestCase("20px")]
    [TestCase("1.2em")]
    [TestCase("120%")]
    public void LineHeightLowersToOneTypedCssValue(string value)
    {
        var result = FormaHtmlConverter.Convert($"<span style=\"line-height: {value}\">Speed</span>", "LineHeight.html");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain($"CssLineHeight=\"{value}\""));
    }

    [TestCase("background-color: #102032", "Value=\"#FF102032\"")]
    [TestCase("background: transparent", "Value=\"#00000000\"")]
    [TestCase("background: linear-gradient(90deg, #102032, #091322)", "LinearGradientBrush")]
    public void ScrollViewportBackgroundLowersToAStyleableBrush(string declaration, string expected)
    {
        var result = FormaHtmlConverter.Convert($$"""
            <!doctype html>
            <style>f-scroll.results { {{declaration}}; }</style>
            <f-scroll class=results><span>Results</span></f-scroll>
            """, "Results.html");

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain("ScrollContainer.results"));
        Assert.That(result.Xaml, Does.Contain("Property=\"Background\""));
        Assert.That(result.Xaml, Does.Contain(expected));
    }

    [Test]
    public void HostedGridBackgroundUsesTheSameBrushAsOtherBoxes()
    {
        var result = FormaHtmlConverter.Convert("""
            <!doctype html>
            <style>table.standings { background: linear-gradient(90deg, #102032, #091322); }</style>
            <table class=standings><thead><tr><th>Name</th></tr></thead><tbody></tbody></table>
            """, "Standings.html");

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain("DataGrid.standings"));
        Assert.That(result.Xaml, Does.Contain("Property=\"Background\""));
        Assert.That(result.Xaml, Does.Contain("LinearGradientBrush"));
    }

    [Test]
    public void BrowserMarkupKeepsBindingsAndDecodesNamedReferences()
    {
        var result = FormaHtmlConverter.Convert("""
            <!doctype html>
            <html lang=en>
              <head><meta charset=utf-8><title>Ignored browser title</title></head>
              <body>
                <main data-class=Example.MapView data-type=Example.MapModel>
                  <div style="display: flex; flex-direction: column">
                    <p data-bind-text=Title>Map &times; 2
                    <div><button data-on-click=Open>Open</button></div>
                  </div>
                </main>
              </body>
            </html>
            """, "MapView.html");

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain("x:Class=\"Example.MapView\""));
        Assert.That(result.Xaml, Does.Contain("Text=\"{Binding Title}\""));
        Assert.That(result.Xaml, Does.Contain("Pressed=\"Open\""));
        Assert.That(result.Xaml, Does.Not.Contain("Ignored browser title"));
        var text = FormaHtmlConverter.Convert("<!doctype html><p>Map &times; 2", "MapView.html");
        Assert.That(text.Xaml, Does.Contain("Map × 2"));
    }

    [Test]
    public void StandardViewsLoadProjectStylesAndIsolateBrowserScripts()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            File.WriteAllText(Path.Combine(directory.FullName, "menu.css"), "button.action { color: #489ACA; }");
            var project = new FormaHtmlProject(directory.FullName);
            var result = FormaHtmlConverter.Convert("""
                <!doctype html>
                <link rel=stylesheet href=menu.css>
                <script data-forma-browser-only src=preview.js></script>
                <main><button class=action>Play</button></main>
                """, "menu.html", project);

            Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
            Assert.That(result.Map.Dependencies, Is.EqualTo(new[] { "menu.css" }));
            Assert.That(result.Xaml, Does.Contain(".action"));
            Assert.That(result.Xaml, Does.Not.Contain("preview.js"));

            var script = FormaHtmlConverter.Convert("<!doctype html>\n<script src=run.js></script>\n<main></main>", "menu.html", project);
            Assert.That(script.Diagnostics.Single(d => d.Code == FormaHtmlDiagnosticCodes.RejectedConstruct).Location.Line, Is.EqualTo(2));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Test]
    public void LinkedImportsKeepSourceOrderAndReportCycles()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            File.WriteAllText(Path.Combine(directory.FullName, "base.css"), "button { color: #112233; }");
            File.WriteAllText(Path.Combine(directory.FullName, "menu.css"), "@import url('base.css'); button { color: #445566; }");
            const string document = """
                <!doctype html>
                <style>button { color: #010203; }</style>
                <link rel=stylesheet href=menu.css>
                <style>button { color: #778899; }</style>
                <button>Start</button>
                """;
            var compiled = FormaHtmlConverter.Convert(document, "menu.html", new FormaHtmlProject(directory.FullName));
            Assert.That(compiled.Succeeded, Is.True, string.Join("\n", compiled.Diagnostics));
            Assert.That(compiled.Map.Dependencies, Is.EqualTo(new[] { "menu.css", "base.css" }));
            var colors = new[] { "#FF010203", "#FF112233", "#FF445566", "#FF778899" };
            var offsets = colors.Select(color => compiled.Xaml.IndexOf(color, StringComparison.Ordinal)).ToArray();
            Assert.That(offsets, Is.All.Positive);
            Assert.That(offsets, Is.Ordered.Ascending);

            File.WriteAllText(Path.Combine(directory.FullName, "base.css"), "@import 'menu.css';");
            var cycle = FormaHtmlConverter.Convert(document, "menu.html", new FormaHtmlProject(directory.FullName));
            Assert.That(cycle.Diagnostics.Single(diagnostic => diagnostic.Code == FormaHtmlDiagnosticCodes.LinkTarget).Location.FilePath,
                Is.EqualTo("base.css"));
        }
        finally { directory.Delete(recursive: true); }
    }

    [Test]
    public void CanvasUsesTheTypedRenderingEventAndStyleableDimensions()
    {
        var result = FormaHtmlConverter.Convert("""
            <!doctype html>
            <canvas id=Dial style="min-width: 100px; min-height: 50px" data-on-render=DrawDial></canvas>
            """, "dial.html");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain("<CanvasView"));
        Assert.That(result.Xaml, Does.Contain("Rendering=\"DrawDial\""));
        Assert.That(result.Xaml, Does.Contain("CustomMinimumSize=\"100,50\""));
    }
}
