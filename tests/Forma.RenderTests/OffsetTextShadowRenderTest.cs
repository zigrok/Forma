// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Forma.RenderTests;

[NonParallelizable]
[Platform(Exclude = "MacOsX", Reason = "SDL graphics-device creation must run on the macOS main thread; compilation remains validated here.")]
internal sealed class OffsetTextShadowRenderTest : GraphicsDeviceTestFixtureBase
{
    [TestCase(false)]
    [TestCase(true)]
    public void ASoftShadowAtAnOffsetMovesTheMaskAndPreservesFractionalLabelBounds(bool useIndividualGlyphShadows)
    {
        const int scale = 2;
        const int width = 96;
        const int height = 76;
        const int physicalWidth = width * scale;
        const int physicalHeight = height * scale;
        using var face = UIFontFace.FromProjectFile(TestContext.CurrentContext.TestDirectory, "Fonts/Inter_Regular.ttf");
        using var ui = new UIContext { DisplayScale = scale, ViewportSize = new Vector2(width, height) };
        var label = new Label
        {
            PixelSnapping = PixelSnapping.Disabled,
            Position = new Vector2(27.25f, 29.75f),
            Size = new Vector2(44.5f, 31.25f),
            Text = "8",
            UIFont = new DynamicUIFont(face, 21, UIFontHinting.None),
            FontColor = Color.Transparent,
            TextShadowColor = Color.Black,
            TextShadowBlurRadius = 5,
            UseIndividualGlyphShadows = useIndividualGlyphShadows,
        };
        ui.Add(label);

        var centered = Draw();
        var originalBounds = label.Bounds;
        var position = label.GlobalPosition;
        var originalLayout = label.GetRenderedTextLayout();

        // Fractional CSS offsets become a whole pixel translation at 2x coverage.
        label.TextShadowOffset = new Vector2(-1.5f, 2.5f);
        var shifted = Draw();
        int adjustedPixels = 0;
        for (var y = 0; y < physicalHeight; y++)
        for (var x = 0; x < physicalWidth; x++)
        {
            var sourceX = x + 3;
            var sourceY = y - 5;
            var expected = sourceX < physicalWidth && sourceY >= 0
                ? centered[sourceY * physicalWidth + sourceX].A
                : 0;
            if (Math.Abs(shifted[y * physicalWidth + x].A - expected) > 1) adjustedPixels++;
        }

        label.TextShadowBlurRadius = 0;
        var sharp = Draw();
        label.TextShadowOffset = Vector2.Zero;
        var cleared = Draw();

        Assert.Multiple(() =>
        {
            Assert.That(centered.Count(pixel => pixel.A > 1), Is.GreaterThan(100));
            Assert.That(shifted, Is.Not.EqualTo(centered));
            Assert.That(adjustedPixels, Is.Zero);
            Assert.That(sharp.Count(pixel => pixel.A > 1), Is.LessThan(shifted.Count(pixel => pixel.A > 1)));
            Assert.That(cleared.All(pixel => pixel.A == 0), Is.True);
            Assert.That(label.GlobalPosition, Is.EqualTo(position));
            Assert.That(label.Bounds, Is.EqualTo(originalBounds));
            Assert.That(label.GetRenderedTextLayout(), Is.SameAs(originalLayout));
        });

        Color[] Draw()
        {
            using var target = new RenderTarget2D(gd, physicalWidth, physicalHeight, false,
                SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            gd.SetRenderTarget(target);
            try
            {
                gd.Clear(Color.Transparent);
                ui.Draw(gd);
            }
            finally { gd.SetRenderTarget(null); }

            var pixels = new Color[physicalWidth * physicalHeight];
            target.GetData(pixels);
            return pixels;
        }
    }
}
