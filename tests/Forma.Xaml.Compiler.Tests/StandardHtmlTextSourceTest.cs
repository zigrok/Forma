// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Xaml.Compiler.Html;

namespace Forma.Xaml.Compiler.Tests;

public sealed class StandardHtmlTextSourceTest
{
    [TestCase("\n")]
    [TestCase("\r\n")]
    [TestCase("\r")]
    public void MixedTextKeepsDecodedWhitespaceAndExactSourceSpansAroundElements(string newline)
    {
        var html = string.Join(newline,
            "<!doctype html>",
            "<main>",
            "  A &amp; B<!-- separator -->Again <span>A &amp; B</span>",
            "  <button>Go</button>",
            "  A &amp; B",
            "</main>");
        using var document = new StandardHtmlDocument(html, "mixed.html", []);
        var root = document.Roots.Single();

        Assert.That(root.Name, Is.EqualTo("main"));
        Assert.That(root.Children.Select(node => node.DomText ?? node.Name), Is.EqualTo(new[]
        {
            "\n  A & B", "Again ", "span", "\n  ", "button", "\n  A & B\n",
        }));
        Assert.That(root.Children.Where(node => node.IsText).Select(node => node.TextSource), Is.EqualTo(new[]
        {
            new FormaSourceLocation("mixed.html", 2, 7, 3, 12),
            new FormaSourceLocation("mixed.html", 3, 30, 3, 36),
            new FormaSourceLocation("mixed.html", 3, 58, 4, 3),
            new FormaSourceLocation("mixed.html", 4, 22, 6, 1),
        }));
        Assert.That(root.Children[2].Children.Single().TextSource,
            Is.EqualTo(new FormaSourceLocation("mixed.html", 3, 42, 3, 51)));

        var result = FormaHtmlConverter.Convert(html, "mixed.html");
        Assert.That(result.Diagnostics.Where(d => d.Code == FormaHtmlDiagnosticCodes.Structure).Select(d => d.Location),
            Is.EqualTo(new[] { root.Children[0].TextSource, root.Children[1].TextSource, root.Children[5].TextSource }));
    }

    [Test]
    public void TemplateContentKeepsTextAndSemanticsInOrder()
    {
        const string html = "<main><template id=row>Start <button>Go</button> End</template><p>Outside</p></main>";
        using var document = new StandardHtmlDocument(html, "template.html", []);
        var root = document.Roots.Single();
        var template = root.Children[0];
        var button = template.Children[1];

        Assert.That(root.Children.Select(node => node.Name), Is.EqualTo(new[] { "template", "p" }));
        Assert.That(template.Attr("id"), Is.EqualTo("row"));
        Assert.That(template.Children.Select(node => node.DomText ?? node.Name),
            Is.EqualTo(new[] { "Start ", "button", " End" }));
        Assert.That(button.Children.Single().TextSource,
            Is.EqualTo(new FormaSourceLocation("template.html", 1, 38, 1, 40)));
        Assert.That(root.Children[1].Children.Single().TextSource,
            Is.EqualTo(new FormaSourceLocation("template.html", 1, 67, 1, 74)));
    }

    [Test]
    public void TextAfterARecoveredTableResynchronizesWithoutGuessingTheFosteredTextSpan()
    {
        const string html = "<main><table>Same<tr><td>Same</td></tr></table>Same</main>";
        using var document = new StandardHtmlDocument(html, "recovery.html", []);
        var root = document.Roots.Single();

        Assert.That(root.Children.Select(node => node.DomText ?? node.Name), Is.EqualTo(new[] { "Same", "table", "Same" }));
        Assert.That(root.Children[0].TextSource, Is.Null);
        Assert.That(root.Children[2].TextSource,
            Is.EqualTo(new FormaSourceLocation("recovery.html", 1, 48, 1, 52)));
    }

    [Test]
    public void MergedRecoveryTextReportsItsContainerAsAPointAndLaterTextKeepsItsRange()
    {
        const string line = "  <main>Same<table>Same<tr><td>Same</td></tr></table>Same</main>";
        var html = "<!doctype html>\n" + line;
        using var document = new StandardHtmlDocument(html, "recovery.html", []);
        Assert.That(document.Roots.Single().Children[0].DomText, Is.EqualTo("SameSame"));
        Assert.That(document.Roots.Single().Children[0].TextSource, Is.Null);

        var result = FormaHtmlConverter.Convert(html, "recovery.html");
        var tail = line.LastIndexOf("Same", StringComparison.Ordinal) + 1;
        Assert.That(result.Diagnostics.Where(d => d.Code == FormaHtmlDiagnosticCodes.Structure).Select(d => d.Location), Is.EqualTo(new[]
        {
            new FormaSourceLocation("recovery.html", 2, 3),
            new FormaSourceLocation("recovery.html", 2, tail, 2, tail + 4),
        }));
    }

    [TestCase("<!doctype html>\n<table>Moved<tr><td>Cell</td></tr></table>", 1, 1)]
    [TestCase("<!doctype html>\n  <html><table>Moved<tr><td>Cell</td></tr></table></html>", 2, 3)]
    public void FosteredTextInAnImpliedBodyUsesTheNearestAuthoredContainerOrFileStart(string html, int line, int column)
    {
        var diagnostic = FormaHtmlConverter.Convert(html, "recovery.html").Diagnostics
            .Single(d => d.Code == FormaHtmlDiagnosticCodes.Structure);

        Assert.That(diagnostic.Location, Is.EqualTo(new FormaSourceLocation("recovery.html", line, column)));
    }
}
