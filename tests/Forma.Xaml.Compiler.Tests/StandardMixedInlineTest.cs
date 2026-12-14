// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Text.Json;
using Forma.Xaml.Compiler.Html;
using Microsoft.Xna.Framework;

namespace Forma.Xaml.Compiler.Tests;

public sealed class StandardMixedInlineTest
{
    [Test]
    public void RoundReadoutMatchesChromiumBeforeDuringAndAfterResize()
    {
        var fixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures");
        var fixture = Path.Combine(fixtures, "RoundInline.html");
        var result = FormaHtmlConverter.Convert(File.ReadAllText(fixture), fixture);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "RoundInline.g.xaml").Build(null);
        var row = root.FindName<HBoxContainer>("RoundRow")!;
        var readout = root.FindName<TextBlock>("Round")!;
        var breakRow = root.FindName<HBoxContainer>("BreakRow")!;
        var broken = root.FindName<TextBlock>("RoundBreak")!;
        Assert.That(readout.Inlines, Has.Count.EqualTo(3));
        Assert.That(((Run)readout.Inlines[0]).Text, Is.EqualTo("ROUND "));
        var strong = (Span)readout.Inlines[1];
        Assert.That(((Run)strong.Inlines.Single()).Text, Is.EqualTo("04 "));
        Assert.That(strong.FontWeight, Is.EqualTo(UIFontWeight.Bold));
        Assert.That(strong.Foreground, Is.EqualTo(new Color(242, 247, 255)));
        Assert.That(((Run)readout.Inlines[2]).Text, Is.EqualTo("/ 07"));

        using var face = UIFontFace.FromMemory(File.ReadAllBytes(Path.Combine(fixtures, "Exo2-Variable.ttf")));
        using var context = new UIContext();
        context.Theme.FontFamily = new UIFontFamily([new DynamicUIFont(face, 16, UIFontHinting.None)]);
        context.Theme.FontHinting = UIFontHinting.None;
        context.Add(root);
        using var reference = JsonDocument.Parse(File.ReadAllText(Path.Combine(fixtures, "RoundInline.chromium.json")));
        foreach (var frame in reference.RootElement.GetProperty("frames").EnumerateArray())
        {
            var viewport = frame.GetProperty("viewport").GetInt32();
            context.ViewportSize = root.Size = new Vector2(viewport, 100);
            context.Layout();

            var text = frame.GetProperty("text").GetString()!;
            var prefix = readout.GetCharacterBounds(0);
            var bold = readout.GetCharacterBounds(text.IndexOf("04", StringComparison.Ordinal));
            var suffix = readout.GetCharacterBounds(text.IndexOf('/'));
            Assert.Multiple(() =>
            {
                Assert.That(readout.AccessibilityName, Is.EqualTo(text));
                Assert.That(row.Size.X, Is.EqualTo(Expected("rowWidth")).Within(.05), $"row width at {viewport}");
                Assert.That(readout.Position.X, Is.EqualTo(Expected("x")).Within(.125), $"readout x at {viewport}");
                Assert.That(readout.Position.Y, Is.EqualTo(Expected("y")).Within(.05), $"readout y at {viewport}");
                Assert.That(readout.Size.X, Is.EqualTo(Expected("width")).Within(.125), $"readout width at {viewport}");
                Assert.That(readout.Size.Y, Is.EqualTo(Expected("height")).Within(.05), $"readout height at {viewport}");
                // GetCharacterBounds floors the shaped positions to integer logical pixels.
                Assert.That(bold.X, Is.EqualTo(Expected("strongX")).Within(1.1), $"strong x at {viewport}");
                Assert.That(suffix.X, Is.EqualTo(Expected("suffixX")).Within(1.1), $"suffix x at {viewport}");
                Assert.That(new[] { bold.Y, suffix.Y }, Is.All.EqualTo(prefix.Y), $"one line at {viewport}");
            });

            var hardBreak = frame.GetProperty("hardBreak");
            var brokenText = hardBreak.GetProperty("text").GetString()!;
            var firstLineTop = broken.GetCharacterBounds(0).Y;
            Assert.Multiple(() =>
            {
                Assert.That(broken.Inlines.OfType<LineBreak>().Count(), Is.EqualTo(1));
                Assert.That(broken.AccessibilityName, Is.EqualTo(brokenText));
                Assert.That(breakRow.Size.X, Is.EqualTo(BreakBound("rowWidth")).Within(.05), $"break row width at {viewport}");
                Assert.That(broken.Position.X, Is.EqualTo(BreakBound("x")).Within(.125), $"break readout x at {viewport}");
                Assert.That(broken.Position.Y, Is.EqualTo(BreakBound("y")).Within(.05), $"break readout y at {viewport}");
                Assert.That(broken.Size.X, Is.EqualTo(BreakBound("width")).Within(.125), $"break readout width at {viewport}");
                Assert.That(broken.Size.Y, Is.EqualTo(BreakBound("height")).Within(.05), $"break readout height at {viewport}");
                Assert.That(broken.GetMinimumSize().X, Is.EqualTo(BreakBound("width")).Within(.125), $"widest intrinsic line at {viewport}");
                foreach (var start in hardBreak.GetProperty("starts").EnumerateObject())
                {
                    var bounds = broken.GetCharacterBounds(brokenText.IndexOf(start.Name, StringComparison.Ordinal));
                    Assert.That(bounds.X, Is.EqualTo(start.Value.GetProperty("x").GetDouble()).Within(1),
                        $"{start.Name} x at {viewport}");
                    Assert.That(bounds.Y - firstLineTop, Is.EqualTo(start.Value.GetProperty("y").GetInt32()),
                        $"{start.Name} line at {viewport}");
                }
            });

            double Expected(string key) => frame.GetProperty(key).GetDouble();
            double BreakBound(string key) => hardBreak.GetProperty(key).GetDouble();
        }
    }

    [Test]
    public void CollapsesOnlyCssWhitespaceAndKeepsAdjacentTextInOrder()
    {
        const string html = "<p style='white-space:nowrap'> \tA&nbsp;<strong>B\r\n</strong> <!-- comment -->&amp;  C<strong>D</strong>E </p>";
        var result = FormaHtmlConverter.Convert(html, "mixed.html");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (TextBlock)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "mixed.g.xaml").Build(null);
        Assert.That(root.AccessibilityName, Is.EqualTo("A\u00a0B & CDE"));
    }

    [TestCase("<p>A<strong>B</strong>C</p>", "white-space: nowrap")]
    [TestCase("<p style='white-space:nowrap'>A<strong><span>B</span></strong>C</p>", "text-only <strong>")]
    [TestCase("<p style='white-space:nowrap'>A<strong id='B'>B</strong>C</p>", "only an inline color style")]
    [TestCase("<p style='white-space:nowrap' bind:text='Content'>A<strong>B</strong>C</p>", "text binding")]
    [TestCase("<p style='white-space:nowrap'><strong> </strong></p>", "requires nonempty text")]
    [TestCase("<p style='white-space:nowrap'>A<br id='break'>B</p>", "supports no attributes")]
    [TestCase("<p style='white-space:nowrap'><br>A</p>", "requires text on both sides")]
    [TestCase("<p style='white-space:nowrap'>A<br><br>B</p>", "requires text on both sides")]
    [TestCase("<p style='white-space:nowrap'>A<br> </p>", "requires text on both sides")]
    public void UnsupportedInlineFeaturesReportDiagnostics(string html, string expected)
    {
        var result = FormaHtmlConverter.Convert(html, "mixed.html");
        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Diagnostics.Select(diagnostic => diagnostic.Message), Has.Some.Contains(expected));
    }

    [Test]
    public void LegacyMixedTextIsStillRejected()
    {
        var result = FormaHtmlConverter.Convert("<p style='white-space:nowrap'>A<strong>B</strong>C</p>", "mixed.fhtml");
        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Diagnostics.Select(diagnostic => diagnostic.Message), Has.Some.Contains("holds text only"));
    }
}
