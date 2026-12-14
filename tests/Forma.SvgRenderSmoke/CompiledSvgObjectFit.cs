// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

#if THORVG
using Forma.Xaml;
using Forma.Xaml.Build.Integration.Views;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Forma.SvgRenderSmoke;

internal static class CompiledSvgObjectFit
{
    private static readonly Color SourceColor = new(0x23, 0x80, 0xc0);
    private static readonly Color Tint = new(255, 0, 255);
    private static readonly Color TintedColor = new(0x23, 0, 0xc0);

    internal static void Verify(GraphicsDevice device = null)
    {
        SvgThorvgBackendDefaults.Verify();
        var options = new SvgRasterCacheOptions();
        using var cpuAtlas = device == null ? new SvgRasterAtlasStore(options) : null;
        using var ui = new UIContext();
        var view = new SvgObjectFitView();
        ui.Add(view);
        var scope = NameScope.GetNameScope(view);
        var roomyImage = scope.Find<Image>("Roomy");
        var narrowImage = scope.Find<Image>("Narrow");
        var roomySource = (SvgImageSource)roomyImage.ScalableSource;
        var narrowSource = (SvgImageSource)narrowImage.ScalableSource;
        Require(roomySource.ContentIdentity == narrowSource.ContentIdentity, "The two images must share one SVG identity.");

        var uniqueSizes = new HashSet<Point>();
        var usedArea = 0;
        foreach (var scale in new[] { 1f, 1.25f, 1.5f, 1.75f, 2f, 2.5f })
        {
            foreach (var width in new[] { 320, 200, 320 })
                VerifyFrameSet(width, scale, afterReset: false);
        }
        Require(uniqueSizes.Count == 14, $"Expected 14 exact physical variants, got {uniqueSizes.Count}.");

        var beforeReset = Diagnostics();
        if (device == null)
            cpuAtlas.MarkAllPagesDirty();
        else
        {
            var resetObserved = false;
            device.DeviceReset += OnReset;
            try { device.Reset(); }
            finally { device.DeviceReset -= OnReset; }
            Require(resetObserved, "The graphics device did not raise DeviceReset.");

            void OnReset(object sender, EventArgs args) => resetObserved = true;
        }
        var invalidated = Diagnostics();
        Require(invalidated.PendingUploads == 1 && invalidated.Uploads == beforeReset.Uploads &&
            invalidated.EntryCount == beforeReset.EntryCount && invalidated.Parses == beforeReset.Parses &&
            invalidated.Rasterizations == beforeReset.Rasterizations, "Reset must invalidate the upload while retaining CPU rasters.");
        VerifyFrameSet(320, 2.5f, afterReset: true);
        VerifyFrameSet(320, 1f, afterReset: false);
        var final = Diagnostics();
        Console.WriteLine($"Compiled SVG object-fit {(device == null ? "CPU atlas model" : "native pixels")}: PASS; " +
            $"{final.BackendId} {final.BackendVersion}, {final.EntryCount} exact sizes, {final.Parses} parse, " +
            $"{final.Rasterizations} rasters, {final.Uploads} uploads, {final.Hits} hits.");

        SvgRasterCacheDiagnostics Diagnostics() => cpuAtlas?.GetDiagnostics() ?? ui.SvgRasterDiagnostics;

        void VerifyFrameSet(int width, float scale, bool afterReset)
        {
            var (roomy, narrow) = view.VerifyFit(ui, width, scale);
            var before = Diagnostics();
            var roomySize = new Point(roomy.Width, roomy.Height);
            var narrowSize = new Point(narrow.Width, narrow.Height);
            AddExpectedSize(roomySize);
            AddExpectedSize(narrowSize);
            var misses = uniqueSizes.Count - before.EntryCount;
            var phase = $"{width}px / {scale}×{(afterReset ? " after reset" : "")}";
            using var target = device == null ? null : new RenderTarget2D(device, (int)(width * scale), (int)(80 * scale),
                false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);

            roomyImage.Tint = narrowImage.Tint = Color.White;
            Draw(false, SourceColor);
            var cold = Diagnostics();
            var resetUpload = afterReset ? 1 : 0;
            CheckWork(cold, before, misses, resetUpload, phase + " first draw");
            Require(cold.PendingUploads == (misses == 0 ? 0 : 1), $"{phase}: unexpected dirty page count.");

            Draw(true, SourceColor);
            var uploaded = Diagnostics();
            CheckWork(uploaded, cold, 0, misses == 0 ? 0 : 1, phase + " redraw");

            roomyImage.Tint = narrowImage.Tint = Tint;
            Draw(true, TintedColor);
            CheckWork(Diagnostics(), uploaded, 0, 0, phase + " tint redraw");

            void Draw(bool verifyPixels, Color expected)
            {
                if (device == null)
                {
                    // UIRenderContext flushes previously dirty pages before requesting rasters.
                    if (cpuAtlas.PageCount != 0) cpuAtlas.MarkPageUploaded(0);
                    cpuAtlas.BeginFrame();
                    var first = cpuAtlas.GetOrAdd(roomySource, roomy.Width, roomy.Height);
                    var second = cpuAtlas.GetOrAdd(narrowSource, narrow.Width, narrow.Height);
                    cpuAtlas.EndFrame();
                    if (verifyPixels)
                    {
                        VerifyAtlasPixels(first, roomySize);
                        VerifyAtlasPixels(second, narrowSize);
                    }
                    return;
                }

                device.SetRenderTarget(target);
                try
                {
                    device.Clear(Color.Transparent);
                    ui.Draw(device);
                }
                finally { device.SetRenderTarget(null); }

                if (!verifyPixels) return;
                var pixels = new Color[target.Width * target.Height];
                target.GetData(pixels);
                for (var y = 0; y < target.Height; y++)
                for (var x = 0; x < target.Width; x++)
                {
                    var expectedPixel = roomy.Contains(x, y) || narrow.Contains(x, y) ? expected : Color.Transparent;
                    var actual = pixels[y * target.Width + x];
                    if (actual != expectedPixel)
                        throw new InvalidOperationException($"{phase}: pixel ({x}, {y}) must be {expectedPixel}, got {actual}.");
                }
            }
        }

        void AddExpectedSize(Point size)
        {
            if (uniqueSizes.Add(size))
                usedArea += (size.X + 2 * options.Padding) * (size.Y + 2 * options.Padding);
        }

        void CheckWork(SvgRasterCacheDiagnostics current, SvgRasterCacheDiagnostics previous, int misses, int uploads, string stage)
        {
            Require(current.BackendId == "thorvg" && current.PageCount == 1 &&
                current.DocumentCount == 1 && current.Parses == 1 &&
                current.EntryCount == uniqueSizes.Count && current.UsedArea == usedArea &&
                current.Misses - previous.Misses == misses &&
                current.Hits - previous.Hits == 2 - misses &&
                current.Rasterizations - previous.Rasterizations == misses &&
                current.Uploads - previous.Uploads == uploads &&
                current.UploadBytes - previous.UploadBytes == uploads * current.Bytes &&
                current.Evictions == 0 && current.DocumentEvictions == 0 && current.Failures == 0,
                () => $"{stage}: expected {uniqueSizes.Count} variants, {usedArea} padded pixels, {misses} misses and {uploads} uploads; " +
                    $"got {current.EntryCount} variants, {current.UsedArea} padded pixels, {current.Misses - previous.Misses} misses, " +
                    $"{current.Uploads - previous.Uploads} uploads, {current.Parses} parses, {current.PendingUploads} pending, {current.LastDiagnostic}.");
        }

        void VerifyAtlasPixels(SvgRasterAtlasEntry entry, Point size)
        {
            Require(entry.IsAvailable && entry.Uploaded && entry.Bounds.Width == size.X && entry.Bounds.Height == size.Y,
                "CPU atlas entry has the wrong physical size or upload state.");
            var pixels = cpuAtlas.GetPagePixels(entry.PageIndex).Span;
            for (var y = entry.Bounds.Top; y < entry.Bounds.Bottom; y++)
            for (var x = entry.Bounds.Left; x < entry.Bounds.Right; x++)
            {
                var offset = (y * options.PageWidth + x) * 4;
                var actual = new Color(pixels[offset], pixels[offset + 1], pixels[offset + 2], pixels[offset + 3]);
                if (actual != SourceColor)
                    throw new InvalidOperationException($"CPU raster pixel ({x}, {y}) must be {SourceColor}, got {actual}.");
            }
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void Require(bool condition, Func<string> getMessage)
    {
        if (!condition) throw new InvalidOperationException(getMessage());
    }
}
#endif
