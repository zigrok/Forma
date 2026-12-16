// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Forma.RenderTests;

[NonParallelizable]
[Platform(Exclude = "MacOsX", Reason = "SDL graphics-device creation must run on the macOS main thread; compilation remains validated here.")]
internal sealed class FractionalBorderPaintRenderTest : GraphicsDeviceTestFixtureBase
{
    [TestCase(1f, 1)]
    [TestCase(.85f, 0)]
    public void RoundedStyleBoxSmoothsBothFillAndBorderAtPhysicalPixelScale(float scale, int thickness)
    {
        const int width = 320;
        const int height = 200;
        using var target = new RenderTarget2D(gd, width, height, false,
            SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        var style = new StyleBoxFlat
        {
            BackgroundColor = Color.White,
            BorderColor = Color.White,
            BorderWidth = thickness,
            CornerRadius = 8,
            AntialiasChrome = true,
        };
        var theme = new Theme();
        theme.SetStyleBox("normal", style, nameof(OptionButton));
        using var ui = new UIContext { Theme = theme, DisplayScale = scale, ViewportSize = new Vector2(width, height) / scale };
        foreach (var x in new[] { 40, 140 })
            ui.Add(new OptionButton { Position = new Vector2(x, 40), Size = new Vector2(80, 40) });

        gd.SetRenderTarget(target);
        try
        {
            gd.Clear(Color.Black);
            ui.Draw(gd);
        }
        finally
        {
            gd.SetRenderTarget(null);
        }

        var pixels = new Color[width * height];
        target.GetData(pixels);
        var left = (int)MathF.Round(40 * scale);
        var right = (int)MathF.Round(140 * scale);
        var top = (int)MathF.Round(40 * scale);
        var firstCorner = CornerPixels(left);
        Assert.That(firstCorner, Has.Some.Matches<Color>(pixel => pixel.R is > 0 and < 255));
        Assert.That(CornerPixels(right), Is.EqualTo(firstCorner));
        Assert.That(pixels[(top + 12) * width + left + 20], Is.EqualTo(Color.White));

        Color[] CornerPixels(int x) => Enumerable.Range(0, 8)
            .SelectMany(y => pixels.Skip((top + y) * width + x).Take(8)).ToArray();
    }

    [TestCase(1f)]
    [TestCase(.85f)]
    public void AccentSliderSmoothsTheUnfilledEndOfItsTrack(float scale)
    {
        const int width = 200;
        const int height = 100;
        var trackGray = new Color(64, 64, 64);
        var trackBorder = new Color(128, 128, 128);
        using var target = new RenderTarget2D(gd, width, height, false,
            SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        using var ui = new UIContext
        {
            DisplayScale = scale,
            ViewportSize = new Vector2(width, height) / scale,
            Theme = new Theme
            {
                AntialiasRoundedBorders = true,
                PanelColor = trackGray,
                PanelBorderColor = trackBorder,
            },
        };
        var slider = new HSlider
        {
            Position = new Vector2(20, 20),
            Size = new Vector2(120, 40),
            AccentColor = Color.Cyan,
        };
        ui.Add(slider);

        gd.SetRenderTarget(target);
        try
        {
            gd.Clear(Color.Black);
            ui.Draw(gd);
        }
        finally
        {
            gd.SetRenderTarget(null);
        }

        var pixels = new Color[width * height];
        target.GetData(pixels);
        var capX = (int)((slider.Bounds.Right - 6) * scale);
        var top = (int)((slider.Bounds.Center.Y - 4) * scale);
        var cap = Enumerable.Range(0, 8).SelectMany(y => pixels.Skip((top + y) * width + capX).Take(7));
        Assert.That(cap, Has.Some.Matches<Color>(pixel => pixel.R is > 0 and < 128 && pixel.R != 64));
        Assert.That(pixels[(int)(slider.Bounds.Center.Y * scale) * width + (int)(slider.Bounds.Center.X * scale)],
            Is.EqualTo(trackGray));
    }

    [TestCase(1f)]
    [TestCase(.85f)]
    public void ThemeSmoothsTranslucentRoundedFillAndUnevenBorder(float scale)
    {
        const int width = 200;
        const int height = 130;
        using var target = new RenderTarget2D(gd, width, height, false,
            SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        var theme = new Theme { AntialiasRoundedBorders = true };
        using var ui = new UIContext { Theme = new Theme { Parent = theme }, DisplayScale = scale, ViewportSize = new Vector2(width, height) / scale };
        var fill = Color.FromNonPremultiplied(255, 0, 0, 128);
        var edge = Color.FromNonPremultiplied(0, 255, 0, 192);
        ui.Add(new Border
        {
            Position = new Vector2(20, 20),
            Size = new Vector2(80, 40),
            CornerRadius = new CornerRadius(10),
            Background = new SolidColorBrush(fill),
        });
        ui.Add(new Border
        {
            Position = new Vector2(20, 70),
            Size = new Vector2(80, 40),
            CornerRadius = new CornerRadius(10),
            BorderThickness = new Thickness(0, 4, 2, 0),
            BorderBrush = new SolidColorBrush(edge),
            Background = new SolidColorBrush(fill),
        });

        gd.SetRenderTarget(target);
        try
        {
            gd.Clear(Color.Black);
            ui.Draw(gd);
        }
        finally
        {
            gd.SetRenderTarget(null);
        }

        var pixels = new Color[width * height];
        target.GetData(pixels);
        var left = (int)(20 * scale);
        var fillTop = (int)(20 * scale);
        var borderTop = (int)(70 * scale);
        var centerX = (int)(60 * scale);
        Assert.Multiple(() =>
        {
            Assert.That(CornerPixels(fillTop), Has.Some.Matches<Color>(pixel => pixel.R > 0 && pixel.R < fill.R));
            Assert.That(CornerPixels(borderTop), Has.Some.Matches<Color>(pixel => pixel.G > 0 && pixel.G < edge.G));
            Assert.That(pixels[(borderTop + 2) * width + centerX].G, Is.EqualTo(edge.G).Within(1));
            Assert.That(pixels[(borderTop + 12) * width + centerX].R, Is.EqualTo(fill.R).Within(1));
        });

        IEnumerable<Color> CornerPixels(int top) => Enumerable.Range(0, 10)
            .SelectMany(y => pixels.Skip((top + y) * width + left).Take(10));
    }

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
