// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Forma.RenderTests;

[NonParallelizable]
[Platform(Exclude = "MacOsX", Reason = "SDL graphics-device creation must run on the macOS main thread; compilation remains validated here.")]
internal sealed class FractionalBorderPaintRenderTest : GraphicsDeviceTestFixtureBase
{
    [Test]
    public void CompactCountdownEdgeSpansTwoPhysicalScanlinesWithoutChangingLayout()
    {
        const int dimensions = 720;
        var origin = new Vector2(308.68375f, 266.64f);
        var size = new Vector2(102.63251f, 129.12f);
        var backdrop = new Color(18, 24, 39);
        using var ui = new UIContext { DisplayScale = 1, ViewportSize = new Vector2(dimensions) };
        using var target = new RenderTarget2D(gd, dimensions, dimensions, false,
            SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        var border = new Border
        {
            Position = origin,
            Size = size,
            PixelSnapping = PixelSnapping.Disabled,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            BorderBrush = new SolidColorBrush(new Color(140, 182, 223)),
            Background = new SolidColorBrush(Color.FromNonPremultiplied(9, 21, 36, 237)),
            AntialiasChrome = true,
        };
        ui.Add(border);

        gd.SetRenderTarget(target);
        try
        {
            gd.Clear(backdrop);
            ui.Draw(gd);
        }
        finally
        {
            gd.SetRenderTarget(null);
        }

        var pixels = new Color[dimensions * dimensions];
        target.GetData(pixels);
        const int centerX = 360;
        Assert.Multiple(() =>
        {
            Assert.That(border.GlobalPosition, Is.EqualTo(origin));
            Assert.That(border.Size, Is.EqualTo(size));
            Assert.That(pixels[265 * dimensions + centerX], Is.EqualTo(backdrop));
            Assert.That(pixels[266 * dimensions + centerX].B, Is.EqualTo(107).Within(2));
            Assert.That(pixels[267 * dimensions + centerX].B, Is.EqualTo(152).Within(2));
            Assert.That(pixels[268 * dimensions + centerX].B, Is.EqualTo(36).Within(2));
        });
    }
}
