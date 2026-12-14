// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;

namespace Forma.Tests;

public sealed class CanvasTextReplayTest
{
    private const float FontSize = 16;

    // https://html.spec.whatwg.org/multipage/canvas.html#drawing-text-to-the-bitmap
    [TestCase(HorizontalAlignment.Left, CanvasTextBaseline.Alphabetic, 8, 6)]
    [TestCase(HorizontalAlignment.Center, CanvasTextBaseline.Top, -1, 18)]
    [TestCase(HorizontalAlignment.Right, CanvasTextBaseline.Alphabetic, -10, 6)]
    public void AnchorUsesTheAdvanceAndTheChosenBaseline(HorizontalAlignment alignment, CanvasTextBaseline baseline,
        float left, float top)
    {
        using var face = LoadFace();
        var layout = Layout(face);
        var fill = new CanvasCommand.FillTextLine(layout, new Vector2(8, 18), Color.Red, alignment, baseline);

        Assert.That(layout.Size.X, Is.EqualTo(18));
        Assert.That(layout.Lines[0].Baseline, Is.EqualTo(12));
        Assert.That(layout.VisibleGlyphs.Select(g => (g.Bounds.X, g.Bounds.Y, g.Bounds.Width, g.Bounds.Height)),
            Is.EqualTo(new[] { (2f, 2f, 6f, 10f), (11f, 6f, 5f, 8f) }));
        Assert.That(fill.Origin, Is.EqualTo(new Vector2(left, top)));
    }

    [TestCase(1)]
    [TestCase(2)]
    public void PinnedGlyphCoverageFitsThePixelGrid(int displayScale)
    {
        using var face = LoadFace();
        var stem = face.RasterizeGlyph(face.GetGlyphId('A'), FontSize, displayScale, UIFontHinting.None);
        var descender = face.RasterizeGlyph(face.GetGlyphId('B'), FontSize, displayScale, UIFontHinting.None);
        Assert.That((stem.Width, stem.Height, stem.BearingX, stem.BearingY),
            Is.EqualTo((6 * displayScale, 10 * displayScale, 2 * displayScale, 10 * displayScale)));
        Assert.That((descender.Width, descender.Height, descender.BearingX, descender.BearingY),
            Is.EqualTo((5 * displayScale, 8 * displayScale, displayScale, 6 * displayScale)));
        Assert.That(descender.Pixels.ToArray(), Is.All.EqualTo(255));
        var expectedStem = new byte[stem.Width * stem.Height];
        for (var y = 0; y < stem.Height; y++)
            Array.Fill(expectedStem, (byte)255, y * stem.Width, y < 8 * displayScale ? 2 * displayScale : stem.Width);
        Assert.That(stem.Pixels.ToArray(), Is.EqualTo(expectedStem));
    }

    [Test]
    public void TextReplayRejectsActiveScalingAndPathClippingButAcceptsRestoredState()
    {
        using var face = LoadFace();
        var fill = new CanvasCommand.FillTextLine(Layout(face), Vector2.Zero, Color.White, HorizontalAlignment.Left,
            CanvasTextBaseline.Top);
        var scale = new CanvasCommand.SetTransform(Matrix.CreateScale(2, 1, 1));
        var clip = new CanvasCommand.Clip(DrawingPath.Parse("M0 0 H20 V20 H0 Z"));
        Assert.Throws<ArgumentException>(() => new CanvasCommandList(scale, fill));
        Assert.Throws<ArgumentException>(() => new CanvasCommandList(clip, fill));
        Assert.DoesNotThrow(() => new CanvasCommandList(new CanvasCommand.Save(), scale, clip,
            new CanvasCommand.Restore(), new CanvasCommand.TransformBy(Matrix.CreateTranslation(4, 8, 0)), fill));
    }

    [Test]
    public void TextReplayRejectsInheritedPathClippingBeforeItDraws()
    {
        using var face = LoadFace();
        var fill = new CanvasCommand.FillTextLine(Layout(face), Vector2.Zero, Color.White, HorizontalAlignment.Left,
            CanvasTextBaseline.Top);
        var drawing = new DrawingContext((UIRenderContext)RuntimeHelpers.GetUninitializedObject(typeof(UIRenderContext)));
        drawing.Clip(DrawingPath.Parse("M0 0 H20 V20 H0 Z"), Matrix.Identity);

        Assert.Throws<InvalidOperationException>(() => new CanvasCommandList(fill).Replay(drawing, Vector2.Zero));
    }

    private static TextLayout Layout(UIFontFace face) => new TextLayoutEngine().Layout(
        new DynamicUIFont(face, FontSize, UIFontHinting.None), "AB", new TextLayoutOptions(direction: TextDirection.LeftToRight));

    private static UIFontFace LoadFace() => UIFontFace.FromMemory(Convert.FromBase64String(File.ReadAllText(
        Path.Combine(TestContext.CurrentContext.TestDirectory, "Fonts", "canvas-text-face.b64"))));
}
