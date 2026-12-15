// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Forma.RenderTests;

[NonParallelizable]
[Platform(Exclude = "MacOsX", Reason = "SDL graphics-device creation must run on the macOS main thread; compilation remains validated here.")]
internal sealed class TextShadowRenderTest : GraphicsDeviceTestFixtureBase
{
    [TestCase(1, false)]
    [TestCase(2, false)]
    [TestCase(1, true)]
    [TestCase(2, true)]
    public void DynamicLabelSoftShadowKeepsItsForegroundAndRecreatesItsMaskAfterDeviceChanges(
        int scale, bool useIndividualGlyphShadows)
    {
        const int width = 150;
        const int height = 110;
        using var face = UIFontFace.FromProjectFile(TestContext.CurrentContext.TestDirectory, "Fonts/Inter_Regular.ttf");
        using var ui = new UIContext { DisplayScale = scale, ViewportSize = new Vector2(width, height) };
        var label = new Label
        {
            Position = new Vector2(32.5f, 27),
            Size = new Vector2(90, 50),
            Text = "08",
            LetterSpacing = 8,
            UseIndividualGlyphShadows = useIndividualGlyphShadows,
            UIFont = new DynamicUIFont(face, 40, UIFontHinting.None),
            FontColor = Color.White,
            TextShadowColor = Color.Cyan * .56f,
        };
        ui.Add(label);
        var marker = new ColorRect { Position = new Vector2(5, 5), Size = new Vector2(12, 8), Color = Color.Orange };
        ui.Add(marker);

        var original = Draw(gd);
        var bounds = label.Bounds;
        label.TextShadowBlurRadius = 23;
        var shadowed = Draw(gd);
        var solid = original.Select((pixel, index) => (pixel, index)).Where(sample => sample.pixel.A >= 254).ToArray();
        var background = original.Select((pixel, index) => (pixel, index)).Where(sample => sample.pixel.A == 0);

        Assert.Multiple(() =>
        {
            Assert.That(label.Bounds, Is.EqualTo(bounds));
            Assert.That(solid.Length, Is.GreaterThan(100));
            Assert.That(solid.Max(sample => Math.Abs(sample.pixel.R - shadowed[sample.index].R)), Is.LessThanOrEqualTo(1));
            Assert.That(background.Count(sample => shadowed[sample.index].A > 1), Is.GreaterThan(100));
            Assert.That(Draw(gd), Is.EqualTo(shadowed));
        });

        var initialTextSize = label.GetRenderedTextLayout().Size;
        ui.Theme.DynamicGlyphRasterization = new DynamicGlyphRasterOptions { VerticalRasterOffset = -.25f };
        var up = Draw(gd);
        ui.Theme.DynamicGlyphRasterization = new DynamicGlyphRasterOptions { VerticalRasterOffset = .25f };
        var down = Draw(gd);
        var markerPixel = (7 * scale) * (width * scale) + 7 * scale;
        Assert.Multiple(() =>
        {
            Assert.That(up, Is.Not.EqualTo(shadowed));
            Assert.That(down, Is.Not.EqualTo(shadowed));
            Assert.That(up, Is.Not.EqualTo(down));
            Assert.That(shadowed[markerPixel], Is.EqualTo(Color.Orange));
            Assert.That(up[markerPixel], Is.EqualTo(shadowed[markerPixel]));
            Assert.That(down[markerPixel], Is.EqualTo(shadowed[markerPixel]));
            Assert.That(label.Bounds, Is.EqualTo(bounds));
            Assert.That(label.GetRenderedTextLayout().Size, Is.EqualTo(initialTextSize));
        });

        ui.Theme.DynamicGlyphRasterization = default;
        Assert.That(Draw(gd), Is.EqualTo(shadowed), "The original foreground and halo remain reusable.");

        label.Position += new Vector2(4, 2);
        var moved = Draw(gd);
        Assert.That(moved, Is.Not.EqualTo(shadowed));
        if (scale == 2)
        {
            gd.Reset();
            Assert.That(Draw(gd), Is.EqualTo(moved), "same device reset");
            using var replacementGame = new Game();
            _ = new GraphicsDeviceManager(replacementGame) { GraphicsProfile = GraphicsProfile.HiDef };
            ((IGraphicsDeviceManager)replacementGame.Services.GetService(typeof(IGraphicsDeviceManager))).CreateDevice();
            Assert.That(Draw(replacementGame.GraphicsDevice), Is.EqualTo(moved));
        }

        Color[] Draw(GraphicsDevice device)
        {
            using var target = new RenderTarget2D(device, width * scale, height * scale, false,
                SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            device.SetRenderTarget(target);
            try
            {
                device.Clear(Color.Transparent);
                ui.Draw(device);
            }
            finally { device.SetRenderTarget(null); }

            var pixels = new Color[target.Width * target.Height];
            target.GetData(pixels);
            return pixels;
        }
    }
}
