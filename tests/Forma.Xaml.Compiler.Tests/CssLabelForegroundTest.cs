// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Xaml.Compiler.Html;
using Microsoft.Xna.Framework;

namespace Forma.Xaml.Compiler.Tests;

public sealed class CssLabelForegroundTest
{
    [TestCase("#44668880", 34, 51, 68, 128)]
    [TestCase("#44668800", 0, 0, 0, 0)]
    [TestCase("#446688ff", 68, 102, 136, 255)]
    public void StandardLabelForegroundPremultipliesLiteralPaint(string css, int r, int g, int b, int a)
    {
        var root = Build($$"""
            <style>
                span.styled { color: {{css}}; }
            </style>
            <div>
                <span id="Inline" style="color: {{css}}">Ink</span>
                <span id="Styled" class="styled">Ink</span>
            </div>
            """, "paint.html");

        var expected = new Color(r, g, b, a);
        Assert.Multiple(() =>
        {
            Assert.That(root.FindName<Label>("Inline")!.FontColor, Is.EqualTo(expected));
            Assert.That(root.FindName<Label>("Styled")!.FontColor, Is.EqualTo(expected));
        });
    }

    [Test]
    public void StandardLabelForegroundTracksCssVarAndPreservesRawNativeColors()
    {
        var root = Build("""
            <style>
                :root { --ink: #44668880; }
                @media (prefers-color-scheme: dark) { :root { --ink: #091524ed; } }
                span.styled { color: var(--ink); }
                span.native { color: resource(ink.color); }
            </style>
            <div>
                <span id="Inline" style="color: var(--ink)">Ink</span>
                <span id="Styled" class="styled">Ink</span>
                <span id="Native" class="native">Ink</span>
                <span id="NativeInline" style="color: resource(ink.color)">Ink</span>
                <span id="NativeLiteral" f:FontColor="#80446688">Ink</span>
            </div>
            """, "paint.html");
        Check(new Color(68, 102, 136, 128), new Color(34, 51, 68, 128));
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
                Assert.That(root.FindName<Label>("Inline")!.FontColor, Is.EqualTo(paint));
                Assert.That(root.FindName<Label>("Styled")!.FontColor, Is.EqualTo(paint));
                Assert.That(root.FindName<Label>("Native")!.FontColor, Is.EqualTo(raw));
                Assert.That(root.FindName<Label>("NativeInline")!.FontColor, Is.EqualTo(raw));
                Assert.That(root.FindName<Label>("NativeLiteral")!.FontColor, Is.EqualTo(new Color(68, 102, 136, 128)));
                Assert.That(root.Resources["ink.color"], Is.EqualTo(raw));
            });
        }
    }

    [Test]
    public void LegacyLabelForegroundPreservesLiteralAndVarValues()
    {
        var root = Build("""
            <style>
                :root { --ink: #44668880; }
                span.styled { color: var(--ink); }
            </style>
            <div>
                <span id="Inline" style="color: #44668880">Ink</span>
                <span id="Styled" class="styled">Ink</span>
            </div>
            """, "paint.fhtml");
        var raw = new Color(68, 102, 136, 128);
        Assert.Multiple(() =>
        {
            Assert.That(root.FindName<Label>("Inline")!.FontColor, Is.EqualTo(raw));
            Assert.That(root.FindName<Label>("Styled")!.FontColor, Is.EqualTo(raw));
        });
    }

    private static Control Build(string source, string path)
    {
        var result = FormaHtmlConverter.Convert(source, path);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        return (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, path + ".xaml").Build(null);
    }
}
