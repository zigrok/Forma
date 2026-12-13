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
