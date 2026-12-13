// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Xaml.Compiler.Html;
using Microsoft.Xna.Framework;

namespace Forma.Xaml.Compiler.Tests;

public sealed class CssSolidBrushPaintTest
{
    [TestCase("#28608980", 20, 48, 69, 128)]
    [TestCase("#28608900", 0, 0, 0, 0)]
    [TestCase("#286089ff", 40, 96, 137, 255)]
    public void StandardSolidBrushLiteralsArePremultipliedExactlyOnce(string css, int r, int g, int b, int a)
    {
        var source = $$"""
            <style>
                f-border.panel { background-color: {{css}}; border-top-color: {{css}}; outline: 1px solid {{css}}; }
            </style>
            <div>
                <f-border id="Panel" class="panel"></f-border>
                <f-border id="Inline" style="background: {{css}}; border-color: {{css}}"></f-border>
            </div>
            """;
        var root = Build(source, "paint.html");
        var panel = root.FindName<Border>("Panel")!;
        var inline = root.FindName<Border>("Inline")!;
        var expected = new Color(r, g, b, a);
        Assert.Multiple(() =>
        {
            Assert.That(((SolidColorBrush)panel.Background!).Color, Is.EqualTo(expected));
            Assert.That(((SolidColorBrush)panel.BorderTopBrush!).Color, Is.EqualTo(expected));
            Assert.That(((SolidColorBrush)panel.OutlineBrush!).Color, Is.EqualTo(expected));
            Assert.That(((SolidColorBrush)inline.Background!).Color, Is.EqualTo(expected));
            Assert.That(((SolidColorBrush)inline.BorderBrush!).Color, Is.EqualTo(expected));
        });
    }

    [Test]
    public void StandardBrushTokensKeepRawColorValuesAndFollowResourceReplacement()
    {
        var root = Build("""
            <style>
                :root { --ink: #28608980; }
                @media (prefers-color-scheme: dark) { :root { --ink: #091524ed; } }
                f-border.panel { background-color: var(--ink); }
            </style>
            <div><f-border id="Panel" class="panel"></f-border></div>
            """, "paint.html");
        var panel = root.FindName<Border>("Panel")!;
        Assert.Multiple(() =>
        {
            Assert.That(((SolidColorBrush)panel.Background!).Color, Is.EqualTo(new Color(20, 48, 69, 128)));
            Assert.That(root.Resources["ink.color"], Is.EqualTo(new Color(40, 96, 137, 128)));
        });

        ThemeResources.Apply(root, "dark");
        Assert.Multiple(() =>
        {
            Assert.That(((SolidColorBrush)panel.Background!).Color, Is.EqualTo(new Color(8, 20, 33, 237)));
            Assert.That(root.Resources["ink.color"], Is.EqualTo(new Color(9, 21, 36, 237)));
        });

        foreach (var native in new[] { new Color(16, 24, 32, 80), new Color(5, 12, 15, 50) })
        {
            var replacement = new SolidColorBrush(native);
            root.Resources["ink"] = replacement;
            Assert.That(panel.Background, Is.SameAs(replacement));
            Assert.That(((SolidColorBrush)panel.Background!).Color, Is.EqualTo(native));
        }
    }

    [Test]
    public void LegacyBrushAndStandardShadowColorKeepTheirExistingRepresentation()
    {
        var legacy = Build("""<f-border style="background-color: #28608980"></f-border>""", "paint.fhtml");
        var standard = Build("""
            <f-border style="background-color: #28608980; box-shadow: 0 8px 22px #28608980"></f-border>
            """, "paint.html");

        Assert.Multiple(() =>
        {
            Assert.That(((SolidColorBrush)((Border)legacy).Background!).Color, Is.EqualTo(new Color(40, 96, 137, 128)));
            Assert.That(((Border)standard).Shadows[0].Color, Is.EqualTo(new Color(40, 96, 137, 128)));
        });
    }

    [Test]
    public void RgbaFunctionStillReportsTheCurrentCssColorSubset()
    {
        var result = FormaHtmlConverter.Convert("""
            <f-border style="background-color: rgba(40, 96, 137, 0.5)"></f-border>
            """, "paint.html");

        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Diagnostics, Has.Some.Matches<FormaDiagnostic>(diagnostic =>
            diagnostic.Code == FormaHtmlDiagnosticCodes.InvalidValue && diagnostic.Message.Contains("#RRGGBBAA")));
    }

    private static Control Build(string source, string path)
    {
        var result = FormaHtmlConverter.Convert(source, path);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        return (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, path + ".xaml").Build(null);
    }
}
