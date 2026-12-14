// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma;
using Forma.Tests;
using Forma.Xaml.Compiler.Tests;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using NUnit.Framework;

namespace Forma.RenderTests;

[NonParallelizable]
[Platform(Exclude = "MacOsX", Reason = "SDL graphics-device creation must run on the macOS main thread; compilation remains validated here.")]
internal sealed class BoxShadowRenderTest : GraphicsDeviceTestFixtureBase
{
    [Test]
    public void SharpOuterShadowWptAdaptationPaintsOnlyOutsideTheBorderBox()
    {
        const int width = SharpOuterShadowFixture.Width;
        const int height = SharpOuterShadowFixture.Height;
        using var ui = new UIContext { DisplayScale = 1, ViewportSize = new Vector2(width, height) };
        ui.Add(SharpOuterShadowFixture.Load());

        var actual = Draw(ui, gd, width, height, 1, Color.White, Environment.GetEnvironmentVariable("FORMA_WPT_SHADOW_PNG"));

        var expected = new Color[width * height];
        Array.Fill(expected, Color.White);
        for (int index = 0; index < SharpOuterShadowFixture.Cases.Length; index++)
        {
            var (_, x, y, spread) = SharpOuterShadowFixture.Cases[index];
            var box = SharpOuterShadowFixture.Bounds(index);
            var shadow = box;
            shadow.Offset(x, y);
            shadow.Inflate(spread, spread);
            for (int row = shadow.Top; row < shadow.Bottom; row++)
            for (int column = shadow.Left; column < shadow.Right; column++)
            {
                if (!box.Contains(column, row))
                    expected[row * width + column] = Color.Black;
            }
        }

        Assert.That(actual, Is.EqualTo(expected), "Sharp outside-only shadow mask (zero pixel tolerance).");
    }

    [Test]
    public void RoundedOuterShadowWptAdaptationPaintsSmallCorners()
    {
        const int width = RoundedOuterShadowFixture.Width;
        const int height = RoundedOuterShadowFixture.Height;
        using var ui = new UIContext();
        ui.Add(RoundedOuterShadowFixture.Load());
        var pixels = Draw(ui, gd, width, height, 1, Color.White, Environment.GetEnvironmentVariable("FORMA_WPT_ROUNDED_SHADOW_PNG"));

        Assert.Multiple(() =>
        {
            Check(0, 26, 26);
            Check(100, 23, 23);
        });

        void Check(int offset, int cornerX, int cornerY)
        {
            Assert.That(pixels[cornerY * width + cornerX + offset], Is.EqualTo(Color.Black), "small radius, not radius plus spread");
            Assert.That(pixels[20 * width + 20 + offset], Is.EqualTo(Color.White), "outside rounded corner");
            Assert.That(pixels[20 * width + 50 + offset], Is.EqualTo(Color.Black), "at the straight edge");
            Assert.That(pixels[19 * width + 50 + offset], Is.EqualTo(Color.White), "outside the spread extent");
            Assert.That(pixels[50 * width + 50 + offset], Is.EqualTo(Color.White), "inside the border-box knockout");
        }
    }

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
        var clear = Draw(ui, gd, width, height, scale);
        var bounds = border.Bounds;
        var inside = new Point(42, 43);
        var outside = new Point(44, 50);
        var roundCorner = new Point(63, 45);

        var offset = new Vector2(4, 7);
        border.Shadows.Add(new BoxShadow(Color.Black, offset, blur));
        var native = Draw(ui, gd, width, height, scale);
        border.Shadows[0] = new BoxShadow(Color.Black, offset, blur, 0, inset: false, excludeBorderBox: true);
        var clipped = Draw(ui, gd, width, height, scale);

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
            Assert.That(Draw(ui, replacementGame.GraphicsDevice, width, height, scale), Is.EqualTo(clipped));
        }

        Color Pixel(Color[] pixels, Point point) => pixels[(point.Y * width * scale + point.X) * scale];
    }

    [Test]
    public void BlurredKnockoutReusesOnlyGeometryAcrossPaintAndViewportChanges()
    {
        const int height = 68;
        var border = new Border
        {
            Position = new Vector2(18, 11),
            Size = new Vector2(47, 36),
            Background = new SolidColorBrush(new Color(96, 12, 16, 128)),
            CornerRadius = new CornerRadius(8),
        };
        var shadow = new BoxShadow(Color.Black, new Vector2(4, 7), 6, 0, inset: false, excludeBorderBox: true);
        border.Shadows.Add(shadow);
        using var retained = new UIContext();
        retained.Add(border);
        var original = Draw(retained, gd, 86, height, 1);
        Assert.That(Draw(retained, gd, 86, height, 1), Is.EqualTo(original), "steady draw");

        border.Shadows[0] = new BoxShadow(Color.DarkRed, shadow.Offset, shadow.BlurRadius, 0, inset: false, excludeBorderBox: true);
        VerifyFresh(86, 1, "live shadow color");
        Assert.That(Draw(retained, gd, 86, height, 1), Is.Not.EqualTo(original));
        border.Opacity = .6f;
        VerifyFresh(86, 1, "group opacity capture");
        border.Opacity = 1;
        border.CornerRadius = new CornerRadius(2, 13, 6, 0);
        VerifyFresh(86, 1, "rounded contour");
        border.Position += new Vector2(4, 5);
        border.Size += new Vector2(2, 3);
        VerifyFresh(86, 1, "moved and resized border");
        VerifyFresh(64, 1, "viewport-clipped destination");
        VerifyFresh(86, 2, "higher display scale");
        VerifyFresh(86, 1, "revisited destination");

        void VerifyFresh(int width, int scale, string state)
        {
            using var fresh = new UIContext();
            var clone = new Border
            {
                Position = border.Position,
                Size = border.Size,
                Background = border.Background,
                CornerRadius = border.CornerRadius,
                Opacity = border.Opacity,
            };
            clone.Shadows.Add(border.Shadows[0]);
            fresh.Add(clone);

            var retainedPixels = Draw(retained, gd, width, height, scale);
            Assert.That(retainedPixels, Is.EqualTo(Draw(fresh, gd, width, height, scale)), state);
        }
    }

    [TestCase(0, false)]
    [TestCase(5, false)]
    [TestCase(5, true)]
    public void CurrentColorShadowsRespectInheritanceLocalTintAndFallbackDuringLiveRecolor(int blur, bool inset)
    {
        const int width = 65;
        const int height = 52;
        var fill = new Color(33, 37, 54);
        var inherited = new Color(110, 195, 237, 128);
        var local = new Color(240, 105, 52, 195);
        var parent = new Container { Size = new Vector2(width, height), Foreground = inherited };
        var box = new Border
        {
            Background = new SolidColorBrush(fill),
            Position = new Vector2(18, 17),
            Size = new Vector2(26, 18),
        };
        parent.AddChild(box);
        using var context = new UIContext();
        context.Add(parent);
        var plain = Draw(context, gd, width, height, 1);
        var mode = inset ? "inset" : "knockout";
        var offset = new Vector2(1, 2);
        var descriptor = $"1,2,{blur},2,currentColor,{mode}";

        Verify(inherited, "inherits straight RGBA tint");
        box.Foreground = local;
        Verify(local, "uses its changed local tint");
        box.Foreground = null;
        parent.Foreground = null;
        Verify(Color.Black, "falls back to black");

        void Verify(Color tint, string message)
        {
            box.ShadowsText = descriptor;
            var resolved = Draw(context, gd, width, height, 1);
            box.Shadows[0] = new BoxShadow(tint, offset, blur, 2, inset, !inset);
            var explicitColor = Draw(context, gd, width, height, 1);
            Assert.That(resolved, Is.EqualTo(explicitColor), message);
            Assert.That(resolved, Is.Not.EqualTo(plain), "The shadow is visible.");
        }
    }

    [TestCase(1)]
    [TestCase(2)]
    public void SmallCenteredShadowCachePreservesPixelOutputAcrossTintMoveResizeAndDeviceReset(int scale)
    {
        const int width = 90;
        const int height = 64;
        const string descriptor = "0,0,7,0,currentColor,knockout";
        // Offset the pixel-aligned Y axis only. The rounded offset is zero, and the extra
        // processing row on that axis has no coverage. A fractional X would expose another pixel.
        var invalidate = new Vector2(0, .01f);
        var border = new Border
        {
            Position = new Vector2(21, 17),
            Size = new Vector2(5, 12),
            CornerRadius = new CornerRadius(2),
            Background = new SolidColorBrush(new Color(130, 255, 170)),
            Foreground = new Color(91, 244, 170, 182),
        };
        using var ui = new UIContext();
        ui.Add(border);

        Compare("cold centered swatch");
        Compare("warm swatch");
        border.Position += new Vector2(16.5f, 4);
        border.Foreground = new Color(236, 111, 186, 123);
        Compare("moved and recolored swatch");
        border.Size += new Vector2(2, 3);
        var resized = Compare("resized swatch");

        gd.Reset(gd.PresentationParameters);
        Assert.That(Compare("after device reset"), Is.EqualTo(resized));

        Color[] Compare(string state)
        {
            border.ShadowsText = descriptor;
            var cached = Draw(ui, gd, width, height, scale);
            var tint = border.Foreground!.Value;
            border.Shadows[0] = new BoxShadow(tint, invalidate, 7, 0, inset: false, excludeBorderBox: true);
            var reference = Draw(ui, gd, width, height, scale);
            Assert.That(cached, Is.EqualTo(reference), state);
            return cached;
        }
    }

    [TestCase(1)]
    [TestCase(2)]
    public void CachedShadowAndFillSharePixelsWithSeparatePaintAfterBrushChanges(int scale)
    {
        var brush = new SolidColorBrush(new Color(92, 26, 44, 144)) { Opacity = .72f };
        var border = new Border
        {
            Position = new Vector2(18.375f, 17.625f),
            Size = new Vector2(7, 12),
            CornerRadius = new CornerRadius(2),
            Background = brush,
            ShadowsText = "0,0,7,0,#9555FF77,knockout",
        };
        using var ui = new UIContext();
        ui.Add(border);

        var first = Compare();
        brush.Color = new Color(24, 77, 97, 125);
        brush.Opacity = .9f;
        var recolored = Compare();
        Assert.That(recolored, Is.Not.EqualTo(first), "The fill change reaches the cached composite.");

        Color[] Compare()
        {
            var composite = Draw(ui, gd, 70, 54, scale);
            // A child selects the separate shadow and fill path without changing the raster.
            var child = new Control { Visible = false };
            border.AddChild(child);
            var separate = Draw(ui, gd, 70, 54, scale);
            border.RemoveChild(child);
            Assert.That(composite, Is.EqualTo(separate));
            return composite;
        }
    }

    [TestCase(1, false)]
    [TestCase(1, true)]
    [TestCase(2, true)]
    public void CenteredCssHaloKeepsItsShapeAcrossClipEligibilityAndDeviceReset(int scale, bool fractional)
    {
        const int width = 120, height = 80;
        const string descriptor = "0,0,7,0,currentColor,css-centered";
        var clip = new Rectangle(18, 11, 76, 55);
        // The clip removes the far shadow tail and excludes the full tile from caching, but it
        // contains the border and the horizontal profile measured inside the visible area.
        var root = new ShadowClipHost { Size = new Vector2(width, height) };
        var swatch = new Border
        {
            Position = fractional ? new Vector2(24.375f, 25.625f) : new Vector2(24, 26),
            Size = new Vector2(5, 12),
            CornerRadius = new CornerRadius(2),
            Background = new SolidColorBrush(new Color(160, 255, 220)),
            Foreground = new Color(160, 255, 220),
        };
        root.AddChild(swatch);
        using var ui = new UIContext();
        ui.Add(root);

        var background = Draw(ui, gd, width, height, scale);
        swatch.ShadowsText = descriptor;
        var cached = Draw(ui, gd, width, height, scale);
        var widthPx = width * scale;
        var y = (int)MathF.Round((swatch.Position.Y + 5) * scale);
        var left = (int)MathF.Floor(swatch.Position.X * scale);
        Assert.That(Pixel(cached, left - 3, y).G, Is.LessThan(Pixel(cached, left - 2, y).G));
        Assert.That(Pixel(cached, left - 2, y).G, Is.LessThan(Pixel(cached, left - 1, y).G));
        VerifyClipMatches(cached, background, "cache-ineligible clipped swatch");

        swatch.Size = new Vector2(36, 12);
        swatch.ShadowsText = string.Empty;
        var largePlain = Draw(ui, gd, width, height, scale);
        swatch.ShadowsText = descriptor;
        var largeShadow = Draw(ui, gd, width, height, scale);
        Assert.That(largeShadow, Is.Not.EqualTo(largePlain), "the larger uncached tile remains visible");
        VerifyClipMatches(largeShadow, largePlain, "cache-ineligible large tile");
        swatch.Size = new Vector2(5, 12);
        Assert.That(Draw(ui, gd, width, height, scale), Is.EqualTo(cached));
        gd.Reset(gd.PresentationParameters);
        Assert.That(Draw(ui, gd, width, height, scale), Is.EqualTo(cached));

        using var replacementGame = new Game();
        _ = new GraphicsDeviceManager(replacementGame) { GraphicsProfile = GraphicsProfile.HiDef };
        ((IGraphicsDeviceManager)replacementGame.Services.GetService(typeof(IGraphicsDeviceManager))).CreateDevice();
        Assert.That(Draw(ui, replacementGame.GraphicsDevice, width, height, scale), Is.EqualTo(cached));
        Assert.That(swatch.ShadowsText, Is.EqualTo(descriptor));

        Color Pixel(Color[] pixels, int x, int y) => pixels[y * widthPx + x];

        void VerifyClipMatches(Color[] expected, Color[] plain, string state)
        {
            root.WitnessClip = clip;
            var measured = Draw(ui, gd, width, height, scale);
            root.WitnessClip = null;
            var expectedClipped = new Color[measured.Length];
            for (var y = 0; y < height * scale; y++)
            for (var x = 0; x < widthPx; x++)
                expectedClipped[y * widthPx + x] = clip.Contains(x / scale, y / scale)
                    ? Pixel(expected, x, y)
                    : Pixel(plain, x, y);
            Assert.That(measured, Is.EqualTo(expectedClipped), state);
        }
    }

    [TestCase(1)]
    [TestCase(2)]
    public void CenteredCssSwatchKeepsSnappedFillWhenOuterShadowPaintIsDisabled(int scale)
    {
        const int width = 60, height = 56;
        const string shadow = "0,0,7,0,currentColor,css-centered";
        var fill = new Color(160, 255, 220);
        var clear = new Color(52, 72, 90);
        var swatch = new Border
        {
            Position = new Vector2(23.375f, 24.5f),
            Size = new Vector2(5, 12),
            CornerRadius = new CornerRadius(2),
            Background = new SolidColorBrush(fill),
            Foreground = fill,
            ShadowsText = shadow,
            PaintOuterShadows = false,
        };
        using var ui = new UIContext();
        ui.Add(swatch);

        var coldOff = Draw(ui, gd, width, height, scale);
        swatch.PaintOuterShadows = true;
        var enabled = Draw(ui, gd, width, height, scale);
        swatch.PaintOuterShadows = false;
        var cachedOff = Draw(ui, gd, width, height, scale);
        swatch.PaintOuterShadows = true;
        swatch.Foreground = Color.Transparent;
        var transparent = Draw(ui, gd, width, height, scale);
        swatch.Foreground = fill;
        var reenabled = Draw(ui, gd, width, height, scale);

        var left = (int)MathF.Floor(swatch.Position.X * scale + .5f);
        var top = (int)MathF.Floor(swatch.Position.Y * scale + .5f);
        var centerX = left + 2 * scale;
        var centerY = top + 5 * scale;
        var firstRow = Enumerable.Range(left, 2 * scale).Select(x => Pixel(coldOff, x, top)).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(swatch.ShadowsText, Is.EqualTo(shadow), "the style remains attached");
            Assert.That(cachedOff, Is.EqualTo(coldOff), "fill-only cache reuse");
            Assert.That(transparent, Is.EqualTo(coldOff), "zero-alpha shadow follows the same fill path");
            Assert.That(reenabled, Is.EqualTo(enabled), "restoring the tint restores the original halo");
            Assert.That(Pixel(coldOff, centerX, centerY), Is.EqualTo(fill));
            Assert.That(Pixel(enabled, centerX, centerY), Is.EqualTo(fill));
            Assert.That(Pixel(coldOff, centerX, top - 1), Is.EqualTo(clear), "half-up top edge");
            Assert.That(firstRow.Any(pixel => pixel != clear && pixel != fill), Is.True, "antialiased first row");
            Assert.That(Pixel(coldOff, left - 2 * scale, centerY), Is.EqualTo(clear));
            Assert.That(Pixel(enabled, left - 2 * scale, centerY), Is.Not.EqualTo(clear), "the halo disappears independently");
        });

        Color Pixel(Color[] pixels, int x, int y) => pixels[y * width * scale + x];
    }

    private sealed class ShadowClipHost : Container
    {
        public Rectangle? WitnessClip { get; set; }

        internal override void Draw(UIRenderContext context)
        {
            if (WitnessClip is not { } bounds)
            {
                base.Draw(context);
                return;
            }
            context.PushClip(bounds);
            try { base.Draw(context); }
            finally { context.PopClip(); }
        }
    }

    [TestCase(1)]
    [TestCase(2)]
    public void CenteredCssSwatchUsesTheSameFillInsideViewportAlignedOpacityCapture(int scale)
    {
        const int width = 60, height = 56;
        var background = new Color(52, 72, 90);
        var fill = new Color(160, 255, 220);
        var group = new Container { Size = new Vector2(width, height), Opacity = .75f };
        var swatch = new Border
        {
            Position = new Vector2(23.375f, 24.5f),
            Size = new Vector2(5, 12),
            CornerRadius = new CornerRadius(2),
            Background = new SolidColorBrush(fill),
            Foreground = fill,
            ShadowsText = "0,0,7,0,currentColor,css-centered",
        };
        group.AddChild(swatch);
        using var ui = new UIContext();
        ui.Add(group);

        var enabled = Draw(ui, gd, width, height, scale);
        swatch.PaintOuterShadows = false;
        var disabled = Draw(ui, gd, width, height, scale);

        var left = (int)MathF.Floor(swatch.Position.X * scale + .5f);
        var top = (int)MathF.Floor(swatch.Position.Y * scale + .5f);
        var centerX = left + 2 * scale;
        var centerY = top + 5 * scale;
        var center = Pixel(disabled, centerX, centerY);
        Assert.Multiple(() =>
        {
            Assert.That(center, Is.EqualTo(Pixel(enabled, centerX, centerY)));
            Assert.That(center, Is.Not.EqualTo(background));
            Assert.That(Pixel(disabled, centerX, top - 1), Is.EqualTo(background));
            Assert.That(Enumerable.Range(left, 2 * scale)
                .Select(x => Pixel(disabled, x, top))
                .Any(pixel => pixel != background && pixel != center), Is.True);
            Assert.That(Pixel(disabled, left - 2 * scale, centerY), Is.EqualTo(background));
            Assert.That(Pixel(enabled, left - 2 * scale, centerY), Is.Not.EqualTo(background));
        });

        Color Pixel(Color[] pixels, int x, int y) => pixels[y * width * scale + x];
    }

    private static Color[] Draw(UIContext ui, GraphicsDevice device, int width, int height, int scale,
        Color? backdrop = null, string capture = null)
    {
        ui.DisplayScale = scale;
        ui.ViewportSize = new Vector2(width, height);
        using var target = new RenderTarget2D(device, width * scale, height * scale, false, SurfaceFormat.Color,
            DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        device.SetRenderTarget(target);
        try
        {
            device.Clear(backdrop ?? new Color(52, 72, 90));
            ui.Draw(device);
        }
        finally { device.SetRenderTarget(null); }

        if (!string.IsNullOrEmpty(capture))
        {
            using var stream = File.Create(capture);
            target.SaveAsPng(stream, target.Width, target.Height);
        }

        var pixels = new Color[target.Width * target.Height];
        target.GetData(pixels);
        return pixels;
    }
}
