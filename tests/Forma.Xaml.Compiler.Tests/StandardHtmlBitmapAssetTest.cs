// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Xaml.Compiler.Html;

namespace Forma.Xaml.Compiler.Tests;

public sealed class StandardHtmlBitmapAssetTest
{
    private const string HtmlPath = "views/Badge.html";
    private const string ResourceKey = "forma.bitmap:Fixture:assets/badge.png";
    private DirectoryInfo _projectDirectory = null!;

    [SetUp]
    public void CreateProject() => _projectDirectory = Directory.CreateTempSubdirectory();

    [TearDown]
    public void DeleteProject() => _projectDirectory.Delete(recursive: true);

    [TestCase("../assets/badge.png")]
    [TestCase("/assets/badge.png")]
    [TestCase("../assets/./badge.png")]
    public void BitmapSourceLowersToTheDeclaredTextureKey(string source)
    {
        WriteManifest($$"""
            {"assets/badge.png": "{{ResourceKey}}"}
            """);

        var result = Convert(source);

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain($"Texture=\"{{DynamicResource {ResourceKey}}}\""));
        Assert.That(result.Xaml, Does.Contain("AccessibilityLabel=\"Race badge\""));
        Assert.That(result.Xaml, Does.Not.Contain("ScalableSource="));
        Assert.That(result.Map.Dependencies, Is.EqualTo(new[] { "forma-bitmap-assets.json" }));
    }

    [TestCase("../assets/Badge.png", "not in")]
    [TestCase("../../badge.png", "inside the project")]
    [TestCase("//remote.example/badge.png", "inside the project")]
    [TestCase("https://remote.example/badge.png", "inside the project")]
    [TestCase("../assets/badge.png?rev=2", "without a query or fragment")]
    [TestCase("../assets/badge.png#sprite", "without a query or fragment")]
    [TestCase("../assets/%62adge.png", "inside the project")]
    public void InvalidOrUnmappedSourceReportsAtSrc(string source, string message)
    {
        WriteManifest("""{"assets/badge.png": "badge"}""");

        var error = Convert(source).Diagnostics.Single();

        Assert.That(error.Code, Is.EqualTo(FormaHtmlDiagnosticCodes.LinkTarget));
        Assert.That(error.Message, Does.Contain(message));
        Assert.That(error.Location, Is.EqualTo(new FormaSourceLocation(HtmlPath, 4, 13, 4, 13 + source.Length)));
    }

    [TestCase("[]", "Expected a JSON object")]
    [TestCase("{", "forma-bitmap-assets.json")]
    [TestCase("""{"assets/../badge.png":"badge"}""", "canonical project-relative")]
    [TestCase("""{"assets/badge.png":"badge","assets/badge.png":"duplicate"}""", "more than once")]
    [TestCase("""{"assets/badge.png":"wrong key"}""", "nonempty resource key")]
    public void InvalidManifestReportsAtTheReferencingSource(string manifest, string message)
    {
        WriteManifest(manifest);

        const string source = "../assets/badge.png";
        var error = Convert(source).Diagnostics.Single();

        Assert.That(error.Code, Is.EqualTo(FormaHtmlDiagnosticCodes.LinkTarget));
        Assert.That(error.Message, Does.Contain(message));
        Assert.That(error.Location, Is.EqualTo(new FormaSourceLocation(HtmlPath, 4, 13, 4, 13 + source.Length)));
    }

    [Test]
    public void BitmapSupportIsOptInAndLeavesLegacyAndSvgBehaviorIntact()
    {
        var unmapped = Convert("../assets/badge.png");
        Assert.That(unmapped.Diagnostics.Single().Code, Is.EqualTo(FormaHtmlDiagnosticCodes.RejectedConstruct));

        WriteManifest("""{"assets/badge.png":"badge"}""");
        var legacy = Convert("../assets/badge.png", "views/Badge.fhtml");
        Assert.That(legacy.Diagnostics.Single().Code, Is.EqualTo(FormaHtmlDiagnosticCodes.RejectedConstruct));

        WriteManifest("{ invalid");
        var assets = _projectDirectory.CreateSubdirectory("assets");
        File.WriteAllText(Path.Combine(assets.FullName, "badge.svg"),
            """<svg xmlns="http://www.w3.org/2000/svg" width="2" height="1"/>""");
        var svg = Convert("../assets/badge.svg");
        Assert.That(svg.Succeeded, Is.True, string.Join("\n", svg.Diagnostics));
        Assert.That(svg.Xaml, Does.Contain("ScalableSource=\"../assets/badge.svg\""));
        Assert.That(svg.Xaml, Does.Not.Contain("Texture="));
        Assert.That(svg.Map.Dependencies, Is.Empty);
    }

    private void WriteManifest(string manifest) =>
        File.WriteAllText(Path.Combine(_projectDirectory.FullName, "forma-bitmap-assets.json"), manifest);

    private FormaHtmlResult Convert(string source, string path = HtmlPath) => FormaHtmlConverter.Convert($$"""
        <!doctype html>
        <main>
          <img id="Badge"
               src="{{source}}"
               alt="Race badge">
        </main>
        """, path, new FormaHtmlProject(_projectDirectory.FullName));
}
