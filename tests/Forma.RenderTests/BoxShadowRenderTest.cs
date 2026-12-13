// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using NUnit.Framework;

namespace Forma.RenderTests;

[NonParallelizable]
[Platform(Exclude = "MacOsX", Reason = "SDL graphics-device creation must run on the macOS main thread; compilation remains validated here.")]
internal sealed class BoxShadowRenderTest : GraphicsDeviceTestFixtureBase
{
    [TestCase(1, 0)]
    [TestCase(2, 0)]
    [TestCase(1, 6)]
    [TestCase(2, 6)]
    public void OuterKnockoutPreservesTranslucentBorderBoxInteriorAndPaintsTheRoundedExterior(int scale, int blur)
    {
        const int width = 86;
        const int height = 68;
        var border = new Border
        {
            Position = new Vector2(18, 11),
            Size = new Vector2(47, 36),
            Background = new SolidColorBrush(new Color(96, 12, 16, 128)),
            CornerRadius = new CornerRadius(8),
            MouseFilter = MouseFilter.Stop,
        };
        using var ui = new UIContext { DisplayScale = scale, ViewportSize = new Vector2(width, height) };
        ui.Add(border);
        var clear = Draw(gd);
        var bounds = border.Bounds;
        var inside = new Point(42, 43);
        var outside = new Point(44, 50);
        var roundCorner = new Point(63, 45);

        var offset = new Vector2(4, 7);
        border.Shadows.Add(new BoxShadow(Color.Black, offset, blur));
        var native = Draw(gd);
        border.Shadows[0] = new BoxShadow(Color.Black, offset, blur, 0, inset: false, excludeBorderBox: true);
        var clipped = Draw(gd);

        Assert.Multiple(() =>
        {
            Assert.That(border.Bounds, Is.EqualTo(bounds));
            Assert.That(ui.HitTest(inside), Is.SameAs(border));
            Assert.That(ui.HitTest(outside), Is.Null);
            Assert.That(Pixel(native, inside), Is.Not.EqualTo(Pixel(clear, inside)));
            Assert.That(Pixel(clipped, inside), Is.EqualTo(Pixel(clear, inside)));
            Assert.That(Pixel(clipped, outside), Is.Not.EqualTo(Pixel(clear, outside)));
            Assert.That(Pixel(clipped, outside), Is.EqualTo(Pixel(native, outside)));
            Assert.That(Pixel(clipped, roundCorner), Is.Not.EqualTo(Pixel(clear, roundCorner)));
        });

        if (scale == 2 && blur > 0)
        {
            using var replacementGame = new Game();
            _ = new GraphicsDeviceManager(replacementGame) { GraphicsProfile = GraphicsProfile.HiDef };
            ((IGraphicsDeviceManager)replacementGame.Services.GetService(typeof(IGraphicsDeviceManager))).CreateDevice();
            Assert.That(Draw(replacementGame.GraphicsDevice), Is.EqualTo(clipped));
        }

        Color Pixel(Color[] pixels, Point point) => pixels[(point.Y * width * scale + point.X) * scale];

        Color[] Draw(GraphicsDevice device)
        {
            using var target = new RenderTarget2D(device, width * scale, height * scale, false, SurfaceFormat.Color,
                DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            device.SetRenderTarget(target);
            try
            {
                device.Clear(new Color(52, 72, 90));
                ui.Draw(device);
            }
            finally { device.SetRenderTarget(null); }

            var pixels = new Color[target.Width * target.Height];
            target.GetData(pixels);
            return pixels;
        }
    }
}
