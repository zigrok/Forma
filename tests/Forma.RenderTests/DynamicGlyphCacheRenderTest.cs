// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.IO;
using System.Linq;
using Forma;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using NUnit.Framework;

namespace Forma.RenderTests
{
    [NonParallelizable]
    [Platform(Exclude = "MacOsX", Reason = "SDL graphics-device creation must run on the macOS main thread; compilation remains validated here.")]
    internal sealed class DynamicGlyphCacheRenderTest : GraphicsDeviceTestFixtureBase
    {
        [Test]
        public void CacheBatchesAlpha8UploadsAndPreservesCoverage()
        {
            using var face = UIFontFace.FromProjectFile(TestContext.CurrentContext.TestDirectory, "Fonts/Inter_Regular.ttf");
            var font = new DynamicUIFont(face, 18);
            using var cache = new DynamicGlyphCache(gd, new DynamicGlyphCacheOptions(64, 64, 2, 1));
            cache.BeginFrame();
            var first = cache.GetOrAdd(font, face.GetGlyphId('A'), 1);
            var second = cache.GetOrAdd(font, face.GetGlyphId('B'), 1);
            cache.EndFrame();

            Assert.That(cache.Diagnostics.PendingUploads, Is.EqualTo(1));
            cache.FlushUploads();
            var texture = cache.GetTexture(first);
            var pixels = new byte[texture.Width * texture.Height];
            texture.GetData(pixels);

            Assert.Multiple(() =>
            {
                Assert.That(texture.Format, Is.EqualTo(SurfaceFormat.Alpha8));
                Assert.That(cache.GetTexture(second), Is.SameAs(texture));
                Assert.That(cache.Diagnostics.Uploads, Is.EqualTo(1));
                Assert.That(cache.Diagnostics.PendingUploads, Is.Zero);
                Assert.That(pixels, Has.Some.GreaterThan((byte)0));
            });
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DirtyRegionAndRecoveredTextureMatchFullPageCoverage(bool useColorTextures)
        {
            const int pageSize = 64;
            const int pageArea = pageSize * pageSize;
            using var face = UIFontFace.FromProjectFile(TestContext.CurrentContext.TestDirectory, "Fonts/Inter_Regular.ttf");
            var font = new DynamicUIFont(face, 18);
            using var cache = new DynamicGlyphCache(gd, new DynamicGlyphCacheOptions(pageSize, pageSize, 1, 1),
                useColorTextures);
            var first = Add('A');
            cache.FlushUploads();
            var before = cache.GetTexture(first);
            AssertPixels(first);
            Assert.That(cache.Diagnostics.UploadBytes, Is.EqualTo(pageArea));

            var second = Add('g');
            Assert.That(second.PageIndex, Is.EqualTo(first.PageIndex));
            cache.FlushUploads();
            Assert.That(cache.GetTexture(second), Is.SameAs(before));
            AssertPixels(second);
            var dirtyBytes = cache.Diagnostics.UploadBytes - pageArea;
            Assert.That(dirtyBytes, Is.EqualTo(second.Bounds.Width * second.Bounds.Height));
            Assert.That(dirtyBytes, Is.LessThan(pageArea));

            gd.Reset(gd.PresentationParameters);
            Assert.That(before.IsDisposed, Is.True);
            Assert.That(cache.Diagnostics.PendingUploads, Is.EqualTo(1));
            cache.FlushUploads();
            Assert.That(cache.GetTexture(first), Is.Not.SameAs(before));
            Assert.That(cache.GetTexture(first), Is.SameAs(cache.GetTexture(second)));
            Assert.That(cache.Diagnostics.UploadBytes, Is.EqualTo(2 * pageArea + dirtyBytes));
            Assert.That(cache.Diagnostics.Misses, Is.EqualTo(2));
            Assert.That(cache.Diagnostics.PendingUploads, Is.Zero);
            AssertPixels(first);

            DynamicGlyphAtlasEntry Add(char letter)
            {
                cache.BeginFrame();
                try { return cache.GetOrAdd(font, face.GetGlyphId(letter), 1); }
                finally { cache.EndFrame(); }
            }

            void AssertPixels(DynamicGlyphAtlasEntry entry)
            {
                var texture = cache.GetTexture(entry);
                var raw = cache.GetDebugPages()[0].Pixels.ToArray();
                var expected = raw.Select(alpha => alpha == 255 ? (byte)254 : alpha);
                if (useColorTextures)
                {
                    Assert.That(texture.Format, Is.EqualTo(SurfaceFormat.Color));
                    var actual = new Color[pageArea];
                    texture.GetData(actual);
                    Assert.That(actual, Is.EqualTo(expected.Select(alpha => new Color(alpha, alpha, alpha, alpha))));
                }
                else
                {
                    Assert.That(texture.Format, Is.EqualTo(SurfaceFormat.Alpha8));
                    var actual = new byte[pageArea];
                    texture.GetData(actual);
                    Assert.That(actual, Is.EqualTo(expected));
                }
            }
        }

        [Test]
        public void IndependentGraphicsDevicesOwnIndependentTextures()
        {
            using var otherGame = new Microsoft.Xna.Framework.Game();
            _ = new Microsoft.Xna.Framework.GraphicsDeviceManager(otherGame) { GraphicsProfile = GraphicsProfile.HiDef };
            ((Microsoft.Xna.Framework.IGraphicsDeviceManager)otherGame.Services.GetService(typeof(Microsoft.Xna.Framework.IGraphicsDeviceManager))).CreateDevice();
            using var face = UIFontFace.FromProjectFile(TestContext.CurrentContext.TestDirectory, "Fonts/Inter_Regular.ttf");
            using var firstCache = new DynamicGlyphCache(gd, new DynamicGlyphCacheOptions(64, 64, 1, 1));
            using var secondCache = new DynamicGlyphCache(otherGame.GraphicsDevice, new DynamicGlyphCacheOptions(64, 64, 1, 1));
            var first = Prepare(firstCache, face);
            var second = Prepare(secondCache, face);

            Assert.That(firstCache.GetTexture(first), Is.Not.SameAs(secondCache.GetTexture(second)));
        }

        [Test]
        public void DynamicLayoutRendersOnTheFirstFrameAfterABatchedUpload()
        {
            using var face = UIFontFace.FromProjectFile(TestContext.CurrentContext.TestDirectory, "Fonts/Inter_Regular.ttf");
            var layout = new TextLayoutEngine().Layout(new DynamicUIFont(face, 20), "Atlas");
            using var target = new RenderTarget2D(gd, 96, 40, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            using var context = new UIRenderContext(gd, new Theme());

            DrawFrame(context, target, layout);
            var firstFrame = ReadPixels(target);
            DrawFrame(context, target, layout);
            var secondFrame = ReadPixels(target);
            var populated = context.DynamicGlyphDiagnostics;
            DrawFrame(context, target, layout);
            var warmFrame = ReadPixels(target);
            var warm = context.DynamicGlyphDiagnostics;

            Assert.Multiple(() =>
            {
                // Uploads are flushed before the text batch begins, so the very first frame already shows the glyphs.
                Assert.That(firstFrame.Any(pixel => pixel != Color.Transparent), Is.True);
                Assert.That(secondFrame.Any(pixel => pixel != Color.Transparent), Is.True);
                Assert.That(warmFrame, Is.EqualTo(secondFrame));
                Assert.That(warm.Misses, Is.EqualTo(populated.Misses));
                Assert.That(warm.Uploads, Is.EqualTo(populated.Uploads));
                Assert.That(warm.PendingUploads, Is.Zero);
            });
        }

        [Test]
        public void WarmColorAtlasTextPreservesPaintOrderWithoutBreakingTheBatch()
        {
            using var face = UIFontFace.FromProjectFile(TestContext.CurrentContext.TestDirectory, "Fonts/Inter_Regular.ttf");
            var font = new DynamicUIFont(face, 20);
            var layout = new TextLayoutEngine();
            var first = layout.Layout(font, "Atlas");
            var second = layout.Layout(font, "0123");
            var recorder = new UIWorkRecorder();
            using var target = new RenderTarget2D(gd, 140, 40, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            using var context = new UIRenderContext(gd, new Theme()) { FrameRecorder = recorder };

            DrawFrame(context, target, first);
            recorder.TakeSnapshot();
            var mixed = DrawPair();
            var mixedDiagnostics = recorder.TakeSnapshot();
            var uploads = context.DynamicGlyphDiagnostics.Uploads;
            var warm = DrawPair();
            var warmDiagnostics = recorder.TakeSnapshot();

            Assert.That(warm, Is.EqualTo(mixed), "A cold atlas upload must not reorder the surrounding paint.");
            Assert.That(context.DynamicGlyphDiagnostics.Uploads, Is.EqualTo(uploads));
            Assert.That(warm.Where((_, i) => i % target.Width >= 65).Any(pixel => pixel.R > 128), Is.True);
            if (Alpha8CoverageEffect.RequiresColorGlyphAtlas)
            {
                Assert.That(mixedDiagnostics.DynamicTextBatchBreaks, Is.EqualTo(1));
                Assert.That(warmDiagnostics.DynamicTextBatchBreaks, Is.Zero);
            }
            else
            {
                Assert.That(warmDiagnostics.DynamicTextBatchBreaks, Is.EqualTo(4));
            }

            Color[] DrawPair()
            {
                gd.SetRenderTarget(target);
                try
                {
                    gd.Clear(Color.Transparent);
                    context.Begin();
                    context.Text(first, new Vector2(4, 6), Color.White);
                    context.Fill(new Rectangle(2, 2, 8, 36), Color.Cyan);
                    context.Text(second, new Vector2(65, 6), Color.White);
                    context.End();
                }
                finally { gd.SetRenderTarget(null); }
                return ReadPixels(target);
            }
        }

        [TestCase(1f)]
        [TestCase(1.5f)]
        public void DynamicTextKeepsItsPositionThroughAParentCapture(float displayScale)
        {
            const int width = 180;
            const int height = 96;
            using var face = UIFontFace.FromProjectFile(TestContext.CurrentContext.TestDirectory, "Fonts/Inter_Regular.ttf");
            var layout = new TextLayoutEngine().Layout(new DynamicUIFont(face, 20), "Atlas");
            using var target = new RenderTarget2D(gd, width, height, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            using var context = new UIRenderContext(gd, new Theme()) { DisplayScale = displayScale };
            var origin = new Vector2(26, 20);
            var bounds = new Rectangle(18, 12, 100, 42);

            var direct = DrawFrame(captured: false);
            var captured = DrawFrame(captured: true);
            var restored = DrawFrame(captured: false);
            var directInk = direct.Select(pixel => pixel.A >= 128).ToArray();
            var capturedInk = captured.Select(pixel => pixel.A >= 128).ToArray();
            var directFirst = Array.IndexOf(directInk, true);
            var capturedFirst = Array.IndexOf(capturedInk, true);
            TestContext.Out.WriteLine($"Scale {displayScale}: first opaque glyph pixel " +
                $"direct ({directFirst % width},{directFirst / width}), captured ({capturedFirst % width},{capturedFirst / width}).");
            Assert.Multiple(() =>
            {
                Assert.That(directFirst, Is.GreaterThanOrEqualTo(0));
                Assert.That(capturedFirst, Is.EqualTo(directFirst));
                Assert.That(capturedInk, Is.EqualTo(directInk));
                Assert.That(restored, Is.EqualTo(direct));
            });

            Color[] DrawFrame(bool captured)
            {
                gd.SetRenderTarget(target);
                try
                {
                    gd.Clear(Color.Transparent);
                    context.Begin();
                    try
                    {
                        if (captured)
                            context.DrawScaled(bounds, bounds, ImageSamplingMode.Nearest, () => context.Text(layout, origin, Color.White));
                        else
                            context.Text(layout, origin, Color.White);
                    }
                    finally { context.End(); }
                }
                finally { gd.SetRenderTarget(null); }
                return ReadPixels(target);
            }
        }

        [Test]
        public void DynamicLabelUsesFallbackLayoutAndAtlasRenderer()
        {
            using var latinFace = UIFontFace.FromProjectFile(TestContext.CurrentContext.TestDirectory, "Fonts/Inter_Regular.ttf");
            using var arabicFace = UIFontFace.FromProjectFile(TestContext.CurrentContext.TestDirectory, "Fonts/NotoSansArabic_Variable.ttf");
            using var target = new RenderTarget2D(gd, 160, 64, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            using var ui = new UIContext { ViewportSize = new Vector2(target.Width, target.Height) };
            ui.Add(new Label
            {
                UIFont = new DynamicUIFont(latinFace, 20, UIFontHinting.Default, arabicFace),
                Text = "Forma مرحبا",
                Language = "ar",
                Padding = new Thickness(4),
                Size = new Vector2(target.Width, target.Height),
                FontColor = Color.White
            });

            DrawUiFrame(ui, target);
            DrawUiFrame(ui, target);
            var pixels = ReadPixels(target);
            Assert.That(pixels.Any(pixel => pixel != Color.Transparent), Is.True);
        }

        private void DrawFrame(UIRenderContext context, RenderTarget2D target, TextLayout layout)
        {
            gd.SetRenderTarget(target);
            try
            {
                gd.Clear(Color.Transparent);
                context.Begin();
                context.PushClip(new Rectangle(0, 0, target.Width, target.Height));
                context.Text(layout, new Vector2(4, 4), Color.White);
                context.PopClip();
                context.End();
            }
            finally
            {
                gd.SetRenderTarget(null);
            }
        }

        private static Color[] ReadPixels(RenderTarget2D target)
        {
            var pixels = new Color[target.Width * target.Height];
            target.GetData(pixels);
            return pixels;
        }

        private void DrawUiFrame(UIContext ui, RenderTarget2D target)
        {
            gd.SetRenderTarget(target);
            try
            {
                gd.Clear(Color.Transparent);
                ui.Draw(gd);
            }
            finally
            {
                gd.SetRenderTarget(null);
            }
        }

        private static DynamicGlyphAtlasEntry Prepare(DynamicGlyphCache cache, UIFontFace face)
        {
            var font = new DynamicUIFont(face, 18);
            cache.BeginFrame();
            var entry = cache.GetOrAdd(font, face.GetGlyphId('A'), 1);
            cache.EndFrame();
            cache.FlushUploads();
            return entry;
        }
    }
}
