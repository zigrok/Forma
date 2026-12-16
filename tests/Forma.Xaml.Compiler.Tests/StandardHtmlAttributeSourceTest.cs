// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Html.Compiler;
using Forma.Authoring;

namespace Forma.Xaml.Compiler.Tests;

public sealed class StandardHtmlAttributeSourceTest
{
    [TestCase("\n")]
    [TestCase("\r\n")]
    [TestCase("\r")]
    public void AttributeDiagnosticsPointToTheNamesInTheStartTag(string newLine)
    {
        const string source = """
            <!doctype html>
            <!-- <button data-on-click="wrong()"></button> -->
            <main>
              <button aria-label="contains > and data-on-click='wrong()'"
                  data-on-click="Run()"
                  invalid-option="value">Run</button>
            </main>
            """;
        const string path = "attribute-locations.html";

        var result = FormaHtmlConverter.Convert(source.ReplaceLineEndings(newLine), path);

        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Diagnostics, Has.Count.EqualTo(2));
        var handlerError = result.Diagnostics.Single(diagnostic => diagnostic.Code == FormaHtmlDiagnosticCodes.InvalidValue);
        var optionError = result.Diagnostics.Single(diagnostic =>
            diagnostic.Code == FormaHtmlDiagnosticCodes.UnknownAttribute && diagnostic.Message.Contains("'invalid-option'"));
        Assert.That(handlerError.Location, Is.EqualTo(new FormaSourceLocation(path, 5, 7)));
        Assert.That(optionError.Location, Is.EqualTo(new FormaSourceLocation(path, 6, 7)));
    }

    [Test]
    public void ImageSourceInTheGeneratedXamlMapsBackToTheSrcAttribute()
    {
        const string path = "views/asset-location.html";
        var result = FormaHtmlConverter.Convert("""
            <!doctype html>
            <main>
              <img id="Badge"
                   src="../assets/badge.svg"
                   alt="Race badge">
            </main>
            """, path);

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var generatedLine = result.Xaml.Split('\n').Select((line, index) => (line, number: index + 1))
            .Single(item => item.line.TrimStart().StartsWith("ScalableSource=", StringComparison.Ordinal)).number;
        var sidecar = ViewSourceMap.Parse(result.Map.Serialize(path))!.Value;

        Assert.That(sidecar.Map.Map(sidecar.HtmlPath, generatedLine), Is.EqualTo(new FormaSourceLocation(path, 4, 8)));
    }
}
