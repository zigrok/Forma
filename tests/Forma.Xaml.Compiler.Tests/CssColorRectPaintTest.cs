// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Xaml.Compiler.Html;
using Microsoft.Xna.Framework;

namespace Forma.Xaml.Compiler.Tests;

public sealed class CssColorRectPaintTest
{
    [TestCase("#28608980", 20, 48, 69, 128)]
    [TestCase("#28608900", 0, 0, 0, 0)]
    [TestCase("#286089ff", 40, 96, 137, 255)]
    public void StandardLiteralPaintPremultipliesBothImplicitAndExplicitColorRects(string css, int r, int g, int b, int a)
    {
        var root = Build($"""
            <div>
              <div id="ImplicitRect" style="min-width: 80px; min-height: 58px; background-color: {css}"></div>
              <f-color-rect id="ExplicitRect" style="background: {css}"></f-color-rect>
            </div>
            """, "paint.html");
        var expected = new Color(r, g, b, a);
        Assert.Multiple(() =>
        {
            Assert.That(root.FindName<ColorRect>("ImplicitRect")!.Color, Is.EqualTo(expected));
            Assert.That(root.FindName<ColorRect>("ExplicitRect")!.Color, Is.EqualTo(expected));
        });
    }

    [Test]
    public void StandardColorRectVarTracksTheSameRawScalarWithoutChangingNativeResourceBindings()
    {
        var root = Build("""
            <style>
              :root { --ink: #28608980; }
              @media (prefers-color-scheme: dark) { :root { --ink: #091524ed; } }
              f-color-rect.styled { background-color: var(--ink); }
              f-color-rect.native { background-color: resource(ink.color); }
            </style>
            <div>
              <div id="ImplicitRect" style="min-width: 80px; min-height: 58px; background-color: var(--ink)"></div>
              <f-color-rect id="Styled" class="styled"></f-color-rect>
              <f-color-rect id="Native" class="native"></f-color-rect>
              <f-color-rect id="NativeInline" style="background-color: resource(ink.color)"></f-color-rect>
              <f-color-rect id="NativeLiteral" f:Color="#80286089"></f-color-rect>
            </div>
            """, "paint.html");
        Check(new Color(40, 96, 137, 128), new Color(20, 48, 69, 128));

        ThemeResources.Apply(root, "dark");
        Check(new Color(9, 21, 36, 237), new Color(8, 20, 33, 237));
        root.Resources["ink.color"] = new Color(200, 100, 50, 128);
        Check(new Color(200, 100, 50, 128), new Color(100, 50, 25, 128));
        root.Resources["ink.color"] = new Color(255, 255, 255, 0);
        Check(new Color(255, 255, 255, 0), Color.Transparent);

        void Check(Color raw, Color paint)
        {
            Assert.Multiple(() =>
            {
                Assert.That(root.FindName<ColorRect>("ImplicitRect")!.Color, Is.EqualTo(paint));
                Assert.That(root.FindName<ColorRect>("Styled")!.Color, Is.EqualTo(paint));
                Assert.That(root.FindName<ColorRect>("Native")!.Color, Is.EqualTo(raw));
                Assert.That(root.FindName<ColorRect>("NativeInline")!.Color, Is.EqualTo(raw));
                Assert.That(root.FindName<ColorRect>("NativeLiteral")!.Color, Is.EqualTo(new Color(40, 96, 137, 128)));
                Assert.That(root.Resources["ink.color"], Is.EqualTo(raw));
            });
        }
    }

    [Test]
    public void LegacyColorRectLiteralsAndVarRetainTheirExistingColorValues()
    {
        var root = Build("""
            <style>
              :root { --ink: #28608980; }
            </style>
            <div>
              <f-color-rect id="Literal" style="background-color: #28608980"></f-color-rect>
              <div id="ImplicitRect" style="min-width: 80px; min-height: 58px; background-color: var(--ink)"></div>
            </div>
            """, "paint.fhtml");
        Assert.Multiple(() =>
        {
            Assert.That(root.FindName<ColorRect>("Literal")!.Color, Is.EqualTo(new Color(40, 96, 137, 128)));
            Assert.That(root.FindName<ColorRect>("ImplicitRect")!.Color, Is.EqualTo(new Color(40, 96, 137, 128)));
        });
    }

    private static Control Build(string source, string path)
    {
        var result = FormaHtmlConverter.Convert(source, path);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        return (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, path + ".xaml").Build(null);
    }
}
