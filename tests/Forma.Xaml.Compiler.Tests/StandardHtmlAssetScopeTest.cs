// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Xaml.Compiler.Html;

namespace Forma.Xaml.Compiler.Tests;

public sealed class StandardHtmlAssetScopeTest
{
    [Test]
    public void ExistingBitmapAndCssImageUrlStayOutsideTheSupportedAssetSubset()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            File.WriteAllBytes(Path.Combine(directory.FullName, "pixel.png"), System.Convert.FromBase64String(
                "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVQIHWP4z8DwHwAFgAI/ScLbtAAAAABJRU5ErkJggg=="));
            File.WriteAllText(Path.Combine(directory.FullName, "icon.svg"), """<svg xmlns="http://www.w3.org/2000/svg" width="2" height="1"/>""");
            const string html = """
                <style>
                  .box { background-image: url("icon.svg"); }
                </style>
                <main class=box><img src="pixel.png"></main>
                """;
            var result = FormaHtmlConverter.Convert(html, "assets.html", new FormaHtmlProject(directory.FullName));

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Diagnostics.Select(d => d.Code),
                Is.EquivalentTo(new[] { FormaHtmlDiagnosticCodes.RejectedConstruct, FormaHtmlDiagnosticCodes.RejectedProperty }),
                string.Join("\n", result.Diagnostics));
            Assert.That(result.Diagnostics.Single(d => d.Code == FormaHtmlDiagnosticCodes.RejectedConstruct).Location,
                Is.EqualTo(new FormaSourceLocation("assets.html", 4, 27, 4, 36)));
            Assert.That(result.Diagnostics.Single(d => d.Code == FormaHtmlDiagnosticCodes.RejectedProperty).Location,
                Is.EqualTo(new FormaSourceLocation("assets.html", 2, 28, 2, 43)));
        }
        finally { directory.Delete(recursive: true); }
    }

    [Test]
    public void MissingRowViewAndLocalizationFileReportTheirReferenceValues()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            const string html = """
                <meta name=f-i18n-keys
                  content='missing.json'>
                <ul data-bind-items=Rows>
                  <template data-type=local:Row
                    src=missing-row.fhtml></template>
                </ul>
                """;
            var result = FormaHtmlConverter.Convert(html, "assets.html", new FormaHtmlProject(directory.FullName));
            Assert.That(result.Diagnostics.Where(d => d.Code == FormaHtmlDiagnosticCodes.LinkTarget).Select(d => d.Location), Is.EqualTo(new[]
            {
                new FormaSourceLocation("assets.html", 2, 12, 2, 24),
                new FormaSourceLocation("assets.html", 5, 9, 5, 26),
            }));
        }
        finally { directory.Delete(recursive: true); }
    }
}
