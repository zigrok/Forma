// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using NUnit.Framework;

namespace Forma.RenderTests;

[NonParallelizable]
[Platform(Exclude = "MacOsX", Reason = "SDL graphics-device creation must run on the macOS main thread.")]
internal sealed class DynamicGlyphRasterOptionsRenderTest : GraphicsDeviceTestFixtureBase
{
    [Test]
    public void OptedInCssBaselineShiftsPaintWithoutChangingLayoutOrGlyphCache()
    {
        const int width = 160;
        const int height = 48;
        using var face = UIFontFace.FromProjectFile(TestContext.CurrentContext.TestDirectory, "Fonts/Inter_Regular.ttf");
        using var context = new UIContext { ViewportSize = new Vector2(width, height) };
        context.Theme.FontFamily = new UIFontFamily(new[] { new DynamicUIFont(face, 23, UIFontHinting.None) });
        context.Theme.DynamicGlyphRasterization = new DynamicGlyphRasterOptions(true, .55f);
        Assert.That(CssLineHeight.TryParse("1.04", out var lineHeight), Is.True);
        var label = new Label
        {
            Text = "Settings",
            FontSize = 23,
            CssLineHeight = lineHeight,
            Size = new Vector2(144, 24),
            Position = new Vector2(8, 8),
        };
        context.Add(label);
        context.Layout();

        using var target = new RenderTarget2D(gd, width, height, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        var original = Draw();
        var originalLayout = label.GetRenderedTextLayout();
        var originalBounds = label.Bounds;
        var before = context.DynamicGlyphDiagnostics;
        label.UsePixelAlignedCssBaseline = true;
        var aligned = Draw();
        var after = context.DynamicGlyphDiagnostics;
        label.UsePixelAlignedCssBaseline = false;
        var restored = Draw();

        Assert.Multiple(() =>
        {
            Assert.That(original.Any(pixel => pixel.A > 0), Is.True);
            Assert.That(label.GetRenderedTextLayout(), Is.SameAs(originalLayout));
            Assert.That(label.Bounds, Is.EqualTo(originalBounds));
            Assert.That(aligned.Take(width * (height - 1)), Is.EqualTo(original.Skip(width)),
                "The CSS baseline moves only the raster placement by one physical row.");
            Assert.That(aligned.Skip(width * (height - 1)).All(pixel => pixel.A == 0), Is.True);
            Assert.That(after.Misses, Is.EqualTo(before.Misses));
            Assert.That(after.Uploads, Is.EqualTo(before.Uploads));
            Assert.That(restored, Is.EqualTo(original));
        });

        Color[] Draw()
        {
            gd.SetRenderTarget(target);
            try
            {
                gd.Clear(Color.Transparent);
                context.Draw(gd);
            }
            finally { gd.SetRenderTarget(null); }
            var pixels = new Color[width * height];
            target.GetData(pixels);
            return pixels;
        }
    }

    [Test]
    public void LabelCanDrawOriginalGlyphCoverageAndRestoreTheInheritedTheme()
    {
        const int width = 128;
        const int height = 52;
        using var face = UIFontFace.FromProjectFile(TestContext.CurrentContext.TestDirectory, "Fonts/Inter_Regular.ttf");
        using var context = new UIContext { ViewportSize = new Vector2(width, height) };
        context.Theme.FontFamily = new UIFontFamily(new[] { new DynamicUIFont(face, 23, UIFontHinting.None) });
        context.Theme.DynamicGlyphRasterization = new DynamicGlyphRasterOptions(true, .55f);
        Assert.That(CssLineHeight.TryParse("1.04", out var lineHeight), Is.True);
        var inheritedTheme = new Theme();
        var label = new Label
        {
            Text = "Caption",
            FontSize = 23,
            CssLineHeight = lineHeight,
            UsePixelAlignedCssBaseline = true,
            Size = new Vector2(102, 28),
            Position = new Vector2(6.25f, 8),
            ThemeOverride = inheritedTheme,
        };
        context.Add(label);
        context.Layout();

        using var target = new RenderTarget2D(gd, width, height, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        var adjusted = Draw();
        var layout = label.GetRenderedTextLayout();
        var bounds = label.Bounds;

        label.UseUnadjustedGlyphCoverage = true;
        var raw = Draw();
        var rawDiagnostics = context.DynamicGlyphDiagnostics;
        var warm = Draw();
        var warmDiagnostics = context.DynamicGlyphDiagnostics;

        label.UseUnadjustedGlyphCoverage = false;
        var restored = Draw();
        var restoredLayout = label.GetRenderedTextLayout();
        var restoredBounds = label.Bounds;
        inheritedTheme.DynamicGlyphRasterization = new DynamicGlyphRasterOptions(subpixelPositioning: true);
        var themeRaw = Draw();
        var themeDiagnostics = context.DynamicGlyphDiagnostics;
        Assert.Multiple(() =>
        {
            Assert.That(raw.Any(pixel => pixel.A > 0), Is.True);
            Assert.That(raw.Sum(pixel => pixel.A), Is.LessThan(adjusted.Sum(pixel => pixel.A)));
            Assert.That(raw, Is.EqualTo(themeRaw), "The original raster retains the theme's quarter-pixel phase.");
            Assert.That(restored, Is.EqualTo(adjusted), "Turning off the label option restores the parent's theme.");
            Assert.That(warm, Is.EqualTo(raw));
            Assert.That(warmDiagnostics.Misses, Is.EqualTo(rawDiagnostics.Misses));
            Assert.That(warmDiagnostics.Uploads, Is.EqualTo(rawDiagnostics.Uploads));
            Assert.That(themeDiagnostics.Misses, Is.GreaterThan(rawDiagnostics.Misses),
                "Theme gamma 1 keeps the default outline policy, with its own cache entries.");
            Assert.That(restoredLayout, Is.SameAs(layout));
            Assert.That(restoredBounds, Is.EqualTo(bounds));
            Assert.That(label.UsePixelAlignedCssBaseline, Is.True);
        });

        Color[] Draw()
        {
            gd.SetRenderTarget(target);
            try
            {
                gd.Clear(Color.Transparent);
                context.Draw(gd);
            }
            finally { gd.SetRenderTarget(null); }
            var pixels = new Color[width * height];
            target.GetData(pixels);
            return pixels;
        }
    }

    [Test]
    public void PreciseCoverageFlattensTheCrossbarAndRestoresBothVariantsAfterReset()
    {
        const int width = 112;
        const int height = 52;
        using var face = UIFontFace.FromProjectFile(TestContext.CurrentContext.TestDirectory, "Fonts/OverlapProbe.ttf");
        using var context = new UIContext { ViewportSize = new Vector2(width, height) };
        context.Theme.FontFamily = new UIFontFamily(new[] { new DynamicUIFont(face, 34, UIFontHinting.None) });
        context.Theme.FontHinting = UIFontHinting.None;
        context.Theme.DynamicGlyphRasterization = new DynamicGlyphRasterOptions(subpixelPositioning: true);
        var label = new Label
        {
            Text = "TI",
            Padding = Thickness.Zero,
            Position = new Vector2(8, 4),
            Size = new Vector2(72, 42),
        };
        context.Add(label);
        context.Layout();
        var layout = label.GetRenderedTextLayout();
        var original = Draw();
        label.UseUnadjustedGlyphCoverage = true;
        var corrected = Draw();
        var preciseDiagnostics = context.DynamicGlyphDiagnostics;
        Assert.That(Draw(), Is.EqualTo(corrected));
        Assert.That(context.DynamicGlyphDiagnostics.Misses, Is.EqualTo(preciseDiagnostics.Misses));
        Assert.That(context.DynamicGlyphDiagnostics.Uploads, Is.EqualTo(preciseDiagnostics.Uploads));

        label.UseUnadjustedGlyphCoverage = false;
        Assert.That(Draw(), Is.EqualTo(original));
        gd.Reset(gd.PresentationParameters);
        Assert.That(Draw(), Is.EqualTo(original));
        label.UseUnadjustedGlyphCoverage = true;
        Assert.That(Draw(), Is.EqualTo(corrected));

        var changed = Enumerable.Range(0, original.Length).Where(i => original[i] != corrected[i]).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(label.GetRenderedTextLayout(), Is.SameAs(layout));
            Assert.That(changed, Is.Not.Empty);
            Assert.That(changed.All(i => i % width < 8 + 22), Is.True, "The nonoverlapping I is pixel-identical.");
        });
        var top = changed.Min() / width * width;
        Assert.That(corrected[top + 18].A, Is.EqualTo(corrected[top + 12].A), "The T cap has uniform coverage across its middle and shoulder.");
        Assert.That(original[top + 18].A, Is.GreaterThan(original[top + 12].A + 50));

        Color[] Draw()
        {
            using var target = new RenderTarget2D(gd, width, height, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            gd.SetRenderTarget(target);
            try
            {
                gd.Clear(Color.Transparent);
                context.Draw(gd);
            }
            finally { gd.SetRenderTarget(null); }
            var pixels = new Color[width * height];
            target.GetData(pixels);
            return pixels;
        }
    }

    [Test]
    public void ScopedRasterProfilesIsolateCoverageAndRecoverPixelsAfterDeviceReset()
    {
        const int width = 120;
        const int rowHeight = 30;
        const int height = rowHeight * 5;
        using var face = UIFontFace.FromProjectFile(TestContext.CurrentContext.TestDirectory, "Fonts/Inter_Regular.ttf");
        var layout = new TextLayoutEngine().Layout(new DynamicUIFont(face, 18), "A");
        var phaseOnly = new Theme { DynamicGlyphRasterization = new DynamicGlyphRasterOptions(subpixelPositioning: true) };
        var adjusted = new Theme { DynamicGlyphRasterization = new DynamicGlyphRasterOptions(true, 0.4f) };
        var inherit = new Theme();
        var legacy = new Theme { DynamicGlyphRasterization = default };
        using var context = new UIRenderContext(gd, new Theme());
        using var target = CreateTarget();

        var first = Draw(target);
        var beforeWarm = context.DynamicGlyphDiagnostics;
        var warm = Draw(target);
        var afterWarm = context.DynamicGlyphDiagnostics;
        var resetEvents = 0;
        gd.DeviceReset += CountReset;
        try { gd.Reset(gd.PresentationParameters); }
        finally { gd.DeviceReset -= CountReset; }
        using var recoveredTarget = CreateTarget();
        var recovered = Draw(recoveredTarget);

        Assert.Multiple(() =>
        {
            Assert.That(Row(first, 0).Any(pixel => pixel.A != 0), Is.True);
            Assert.That(Row(first, 1), Is.EqualTo(Row(first, 0)), "Default mode rounds the horizontal origin.");
            Assert.That(Row(first, 2), Is.Not.EqualTo(Row(first, 0)), "The opted-in subtree uses a distinct phase.");
            Assert.That(Row(first, 3).Sum(pixel => pixel.A), Is.GreaterThan(Row(first, 2).Sum(pixel => pixel.A)));
            Assert.That(Row(first, 4), Is.EqualTo(Row(first, 0)), "The explicit default overrides an inherited profile.");
            Assert.That(warm, Is.EqualTo(first));
            Assert.That(afterWarm.Misses, Is.EqualTo(beforeWarm.Misses));
            Assert.That(afterWarm.Uploads, Is.EqualTo(beforeWarm.Uploads));
            Assert.That(resetEvents, Is.EqualTo(1));
            Assert.That(recovered, Is.EqualTo(first));
            Assert.That(context.DynamicGlyphDiagnostics.PendingUploads, Is.Zero);
        });

        RenderTarget2D CreateTarget() => new(gd, width, height, false, SurfaceFormat.Color,
            DepthFormat.None, 0, RenderTargetUsage.PreserveContents);

        Color[] Draw(RenderTarget2D destination)
        {
            gd.SetRenderTarget(destination);
            try
            {
                gd.Clear(Color.Transparent);
                context.Begin();
                try
                {
                    DrawRow(0, 8);
                    DrawRow(1, 8.25f);
                    context.PushTheme(phaseOnly);
                    try { DrawRow(2, 8.25f); }
                    finally { context.PopTheme(); }
                    context.PushTheme(adjusted);
                    try
                    {
                        context.PushTheme(inherit);
                        try { DrawRow(3, 8.25f); }
                        finally { context.PopTheme(); }
                        context.PushTheme(legacy);
                        try { DrawRow(4, 8.25f); }
                        finally { context.PopTheme(); }
                    }
                    finally { context.PopTheme(); }
                }
                finally { context.End(); }
            }
            finally { gd.SetRenderTarget(null); }
            var pixels = new Color[width * height];
            destination.GetData(pixels);
            return pixels;
        }

        void DrawRow(int row, float x) => context.Text(layout, new Vector2(x, row * rowHeight + 4), Color.White);
        static Color[] Row(Color[] pixels, int row) => pixels.Skip(row * rowHeight * width).Take(rowHeight * width).ToArray();
        void CountReset(object sender, System.EventArgs args) => resetEvents++;
    }
}
