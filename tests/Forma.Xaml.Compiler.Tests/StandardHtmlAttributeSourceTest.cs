// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Xaml.Compiler.Html;

namespace Forma.Xaml.Compiler.Tests;

public sealed class StandardHtmlAttributeSourceTest
{
    [TestCase("\n")]
    [TestCase("\r\n")]
    [TestCase("\r")]
    public void AuthoredNamesAndValuesSurviveHtmlDecodingAndAttributeLowering(string newline)
    {
        var html = string.Join(newline, "<button", "  id=Action", "  hidden", "  disabled=''",
            "  data-on-click =", "    \"OnGo\"", "  title='A&amp;B' title='discarded'>Go</button>");
        using var document = new StandardHtmlDocument(html, "attributes.html", []);
        var attributes = document.Roots.Single().Attributes.ToDictionary(attribute => attribute.Name);

        Assert.That(attributes["id"].NameSource, Is.EqualTo(At(2, 3, 5)));
        Assert.That(attributes["id"].ValueSource, Is.EqualTo(At(2, 6, 12)));
        Assert.That(attributes["hidden"].NameSource, Is.EqualTo(At(3, 3, 9)));
        Assert.That(attributes["hidden"].ValueSource, Is.Null);
        Assert.That(attributes["disabled"].ValueSource, Is.EqualTo(At(4, 13, 13)));
        Assert.That(attributes["onclick"].NameSource, Is.EqualTo(At(5, 3, 16)));
        Assert.That(attributes["onclick"].ValueSource, Is.EqualTo(At(6, 6, 10)));
        Assert.That(attributes["title"].Value, Is.EqualTo("A&B"));
        Assert.That(attributes["title"].ValueSource, Is.EqualTo(At(7, 10, 17)));

        var lowered = FormaHtmlConverter.Convert(html, "attributes.html");
        Assert.That(lowered.Succeeded, Is.True, string.Join("\n", lowered.Diagnostics));
        var xaml = lowered.Xaml.Split('\n');
        var handlerLine = Array.FindIndex(xaml, line => line.Contains("Pressed=\"OnGo\"", StringComparison.Ordinal)) + 1;
        var visibilityLine = Array.FindIndex(xaml, line => line.Contains("Visible=\"False\"", StringComparison.Ordinal)) + 1;
        Assert.That(handlerLine, Is.Positive);
        Assert.That(visibilityLine, Is.Positive);
        Assert.That(lowered.Map.Map("attributes.html", handlerLine), Is.EqualTo(At(6, 6, 10)));
        Assert.That(lowered.Map.Map("attributes.html", visibilityLine), Is.EqualTo(At(3, 3, 9)));
    }

    [Test]
    public void AttributeDiagnosticsUseTheNameForUnknownAttributesAndTheValueForInvalidValues()
    {
        const string html = """
            <button
              extra-field="ignored"
              data-on-click =
                "bad&apos;name">Go</button>
            """;
        var diagnostics = FormaHtmlConverter.Convert(html, "attributes.html").Diagnostics;

        Assert.That(diagnostics.Single(d => d.Code == FormaHtmlDiagnosticCodes.UnknownAttribute).Location, Is.EqualTo(At(2, 3, 14)));
        Assert.That(diagnostics.Single(d => d.Code == FormaHtmlDiagnosticCodes.InvalidValue).Location, Is.EqualTo(At(4, 6, 19)));
    }

    private static FormaSourceLocation At(int line, int start, int end) => new("attributes.html", line, start, line, end);
}
