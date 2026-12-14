// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Xaml.Compiler.Html;

namespace Forma.Xaml.Compiler.Tests;

public sealed class StandardHtmlInlineStyleSourceTest
{
    [TestCase("\n")]
    [TestCase("\r\n")]
    [TestCase("\r")]
    public void InlineCssRangesReferToAuthoredSpellingAcrossEntitiesAndNewlines(string newline)
    {
        var html = string.Join(newline, "<main>", "  <span style =",
            "    '&#111;pacity&#58; 0.&#53;&#59;",
            "      bogus-property&colon; value&#59;",
            "      font-size: &#49;2ch'>Hi</span>", "</main>");
        using var document = new StandardHtmlDocument(html, "inline.html", []);
        var style = document.Roots.Single().Children.Single(node => node.Name == "span").Attributes.Single();
        var declarations = CssParser.ParseInlineStyle(style, "inline.html", []);
        Assert.That(declarations.Select(d => (d.Name, d.Value)), Is.EqualTo(new[]
        {
            ("opacity", "0.5"), ("bogus-property", "value"), ("font-size", "12ch"),
        }));
        Assert.That(declarations[0].NameSource, Is.EqualTo(At(3, 6, 18)));
        Assert.That(declarations[0].ValueSource, Is.EqualTo(At(3, 24, 31)));
        Assert.That(declarations[1].ValueSource, Is.EqualTo(At(4, 29, 34)));

        var diagnostics = FormaHtmlConverter.Convert(html, "inline.html").Diagnostics;
        Assert.That(diagnostics.Single(d => d.Code == FormaHtmlDiagnosticCodes.UnknownProperty).Location, Is.EqualTo(At(4, 7, 21)));
        Assert.That(diagnostics.Single(d => d.Code == FormaHtmlDiagnosticCodes.UnsupportedUnit).Location, Is.EqualTo(At(5, 18, 26)));
    }

    [Test]
    public void UnquotedStyleValueRangeSurvivesCompiledXamlRemapping()
    {
        const string html = "<span style=opacity&#58;0&#46;5>Hi</span>";
        var result = FormaHtmlConverter.Convert(html, "inline.html");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var line = Array.FindIndex(result.Xaml.Split('\n'), text => text.Contains("Opacity=\"0.5\"", StringComparison.Ordinal)) + 1;
        Assert.That(line, Is.Positive);
        Assert.That(result.Map.Map("inline.html", line), Is.EqualTo(At(1, 25, 32)));
    }

    [Test]
    public void InlineStyleOnTextOnlyTableCellReportsItsValue()
    {
        const string html = """
            <table><tr><td
              style = "font-size: 12ch">Text</td></tr></table>
            """;
        var diagnostics = FormaHtmlConverter.Convert(html, "inline.html").Diagnostics;
        Assert.That(diagnostics.Single(d => d.Code == FormaHtmlDiagnosticCodes.UnsupportedUnit).Location, Is.EqualTo(At(2, 23, 27)));
    }

    [Test]
    public void CssSyntaxErrorAfterEncodedSeparatorPointsAtTheAuthoredToken()
    {
        const string html = "<span style='opacity:.5&#59; broken'>Hi</span>";
        var diagnostic = FormaHtmlConverter.Convert(html, "inline.html").Diagnostics.Single();
        Assert.That(diagnostic.Code, Is.EqualTo(FormaHtmlDiagnosticCodes.Syntax));
        Assert.That(diagnostic.Location, Is.EqualTo(new FormaSourceLocation("inline.html", 1, 30)));
    }

    private static FormaSourceLocation At(int line, int start, int end) => new("inline.html", line, start, line, end);
}
