// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using System.Buffers;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Forma
{
    internal sealed class TextShadowMaskCache : IDisposable
    {
        private const int MaximumMasks = 4;
        private const int MaximumMaskPixels = 512 * 1024;
        private const int MaximumCachedPixels = 1024 * 1024;
        private const int MaximumVisibleGlyphs = 256;
        private readonly GraphicsDevice _device;
        private readonly DynamicGlyphCache _glyphs;
        private readonly Action _flushBeforeEviction;
        private readonly List<(MaskKey Key, Texture2D Texture, Rectangle Bounds)> _masks = new List<(MaskKey, Texture2D, Rectangle)>();
        private readonly List<(DynamicGlyphAtlasEntry Entry, Point Position)> _rasters = new();
        private int _cachedPixels;

        public TextShadowMaskCache(GraphicsDevice device, DynamicGlyphCache glyphs, Action flushBeforeEviction)
        {
            _device = device;
            _glyphs = glyphs;
            _flushBeforeEviction = flushBeforeEviction;
        }

        internal bool TryGet(TextLayout layout, Vector2 position, float blur, float scale, DynamicGlyphRasterOptions options,
            bool normalizeOverlaps, out Texture2D texture, out Vector2 destination, out Rectangle source)
        {
            texture = null;
            destination = default;
            source = default;
            if (layout.VisibleGlyphs.Count > MaximumVisibleGlyphs ||
                (double)layout.Size.X * layout.Size.Y * scale * scale > MaximumMaskPixels ||
                (double)blur * scale > DrawingContextLimits.MaximumOffscreenExpansion * 2)
                return false;

            // Even integral anchors keep both vertical midpoint-to-even placement and horizontal phase.
            var physical = position * scale;
            var anchor = new Vector2(MathF.Floor(physical.X / 2) * 2, MathF.Floor(physical.Y / 2) * 2);
            var key = new MaskKey(layout, physical - anchor, scale, blur, options.SubpixelPositioning, options.UseFixedPointSubpixelOrigin,
                normalizeOverlaps ? 1 : options.CoverageGamma, normalizeOverlaps, options.VerticalRasterOffset64, options.UseFilteredSyntheticBold,
                options.UseFractionalPixelSize,
                GlyphRasterTuning.PixelSizeOffset, GlyphRasterTuning.WeightOffset, options.MaskSource?.SourceId ?? 0);
            if (GetOrCreate(key, options.MaskSource) is not { } mask) return false;
            texture = mask.Texture;
            source = new Rectangle(0, 0, mask.Bounds.Width, mask.Bounds.Height);
            destination = (anchor + new Vector2(mask.Bounds.X, mask.Bounds.Y)) / scale;
            return true;
        }

        private (Texture2D Texture, Rectangle Bounds)? GetOrCreate(MaskKey key, DynamicGlyphMaskSource maskSource)
        {
            for (var i = _masks.Count - 1; i >= 0; i--)
            {
                var entry = _masks[i];
                if (entry.Key != key) continue;
                if (i != _masks.Count - 1)
                {
                    _masks.RemoveAt(i);
                    _masks.Add(entry);
                }
                return (entry.Texture, entry.Bounds);
            }

            if (CreateMask(key, maskSource) is not { } mask) return null;
            _masks.Add((key, mask.Texture, mask.Bounds));
            _cachedPixels += mask.Texture.Width * mask.Texture.Height;
            return mask;
        }

        private Texture2D GetTexture(int width, int height)
        {
            var count = width * height;
            if (!NeedsEviction())
                return new Texture2D(_device, width, height, false, SurfaceFormat.Color);

            // Deferred sprites may still reference every tile in the LRU.
            _flushBeforeEviction();
            for (var index = 0; index < _masks.Count; index++)
            {
                var tex = _masks[index].Texture;
                if (tex.Width == width && tex.Height == height)
                    return RemoveEntry(index);
            }
            while (NeedsEviction()) RemoveEntry(0).Dispose();
            return new Texture2D(_device, width, height, false, SurfaceFormat.Color);

            bool NeedsEviction() => _masks.Count >= MaximumMasks || _cachedPixels + count > MaximumCachedPixels;
        }

        private Texture2D RemoveEntry(int index)
        {
            var texture = _masks[index].Texture;
            _cachedPixels -= texture.Width * texture.Height;
            _masks.RemoveAt(index);
            return texture;
        }

        private (Texture2D Texture, Rectangle Bounds)? CreateMask(MaskKey key, DynamicGlyphMaskSource maskSource)
        {
            _rasters.Clear();
            var glyphBounds = Rectangle.Empty;
            var runs = key.Layout.Runs;
            for (var runIndex = 0; runIndex < runs.Count; runIndex++)
            {
                var run = runs[runIndex];
                if (!run.Font.SupportsGlyphRasterization) return null;
                var font = GlyphRasterTuning.Apply(run.Font);
                var rasterScale = UIRenderContext.GetDynamicGlyphRasterScale(key.Scale, font.Size, key.FractionalPixelSize);
                for (var glyphIndex = 0; glyphIndex < run.Glyphs.Count; glyphIndex++)
                {
                    var glyph = run.Glyphs[glyphIndex];
                    if (!key.Layout.IsVisible(glyph)) continue;
                    var point = key.Phase + glyph.Position * key.Scale;
                    var placement = UIRenderContext.GetHorizontalGlyphPlacement(font, point.X, 1,
                        key.Subpixel, key.FixedPointSubpixelOrigin, maskSource != null);
                    var entry = _glyphs.GetOrAdd(font, glyph.GlyphId, rasterScale, placement.OutlinePhase, key.Gamma, key.NormalizeOverlaps,
                        key.VerticalRasterOffset64, key.FilteredSyntheticBold, maskSource, placement.SeedPhase);
                    if (entry.PageIndex < 0) continue;
                    var x = (int)MathF.Round(placement.GetAnchor(entry.UsesSeededCoverage));
                    var position = new Point(x + entry.BearingX, (int)MathF.Round(point.Y) - entry.BearingY);
                    var bounds = new Rectangle(position.X, position.Y, entry.Bounds.Width, entry.Bounds.Height);
                    glyphBounds = _rasters.Count == 0 ? bounds : Rectangle.Union(glyphBounds, bounds);
                    _rasters.Add((entry, position));
                }
            }
            if (_rasters.Count == 0) return null;

            var (shortRadius, shortCount, pad) = GetBlurKernel(key.Blur * key.Scale);
            var inkWidth = glyphBounds.Width;
            var inkHeight = glyphBounds.Height;
            glyphBounds.Inflate(pad, pad);
            var width = glyphBounds.Width;
            var height = glyphBounds.Height;
            if (width > DrawingContextLimits.MaximumRenderTargetDimension || height > DrawingContextLimits.MaximumRenderTargetDimension ||
                (long)width * height > MaximumMaskPixels)
                return null;

            var count = width * height;
            var source = ArrayPool<float>.Shared.Rent(count);
            var scratch = ArrayPool<float>.Shared.Rent(count);
            var textureWidth = (width + 31) & ~31;
            var textureHeight = (height + 31) & ~31;
            var texturePixels = textureWidth * textureHeight;
            var rgba = ArrayPool<Color>.Shared.Rent(texturePixels);
            try
            {
                for (var y = pad; y < pad + inkHeight; y++)
                    Array.Clear(source, y * width + pad, inkWidth);

                foreach (var (entry, position) in _rasters)
                {
                    var pixels = _glyphs.GetPageCoverage(entry.PageIndex);
                    var bounds = entry.Bounds;
                    for (var y = 0; y < bounds.Height; y++)
                    for (var x = 0; x < bounds.Width; x++)
                    {
                        var index = (position.Y - glyphBounds.Y + y) * width + position.X - glyphBounds.X + x;
                        var atlasIndex = (bounds.Y + y) * _glyphs.CoveragePageWidth + bounds.X + x;
                        // The foreground's dynamic atlas stores byte 255 as 254 on both peers.
                        var coverage = Math.Min(254, (int)pixels[atlasIndex]) / 255f;
                        source[index] += (1 - source[index]) * coverage;
                    }
                }

                FilterCoverage(source, scratch, width, inkWidth, inkHeight, shortRadius, shortCount, pad);
                Array.Clear(rgba, 0, texturePixels);
                for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                {
                    var gray = (int)MathF.Round(Math.Clamp(source[y * width + x], 0, 1) * 255);
                    rgba[y * textureWidth + x] = new Color(gray, gray, gray, gray);
                }

                var texture = GetTexture(textureWidth, textureHeight);
                try { texture.SetData(rgba, 0, texturePixels); }
                catch { texture.Dispose(); throw; }
                return (texture, glyphBounds);
            }
            finally
            {
                _rasters.Clear();
                ArrayPool<float>.Shared.Return(source);
                ArrayPool<float>.Shared.Return(scratch);
                ArrayPool<Color>.Shared.Return(rgba);
            }
        }

        internal static (int ShortRadius, int ShortCount, int Pad) GetBlurKernel(float blur)
        {
            // Three discrete boxes approximate the CSS Gaussian with sigma = blur / 2.
            var sigma = blur / 2;
            var shortWidth = (int)MathF.Floor(MathF.Sqrt(4 * sigma * sigma + 1));
            if (shortWidth % 2 == 0) shortWidth--;
            var longWidth = shortWidth + 2;
            var shortCount = (int)MathF.Round((3 * (longWidth * longWidth - 1) - 12 * sigma * sigma) /
                (longWidth * longWidth - shortWidth * shortWidth));
            var shortRadius = shortWidth / 2;
            var pad = shortRadius * shortCount + (shortRadius + 1) * (3 - shortCount);
            return (shortRadius, shortCount, pad);
        }

        internal static void FilterCoverage(float[] source, float[] scratch, int width, int inkWidth, int inkHeight,
            int shortRadius, int shortCount, int pad)
        {
            // Each pass expands the nonzero support by its radius, so do not sweep later padding yet.
            var firstColumn = pad;
            var firstRow = pad;
            for (var pass = 0; pass < 3; pass++)
            {
                var radius = pass < shortCount ? shortRadius : shortRadius + 1;
                if (radius == 0) continue;
                BoxLines(source, scratch, firstRow, inkHeight, firstColumn, inkWidth, width, 1, radius);
                firstColumn -= radius;
                inkWidth += 2 * radius;
                BoxLines(scratch, source, firstColumn, inkWidth, firstRow, inkHeight, 1, width, radius);
                firstRow -= radius;
                inkHeight += 2 * radius;
            }
        }

        private static void BoxLines(float[] source, float[] destination, int firstLine, int lines, int firstPixel,
            int length, int lineStride, int step, int radius)
        {
            var inverseWidth = 1f / (2 * radius + 1);
            for (var line = firstLine; line < firstLine + lines; line++)
            {
                var start = line * lineStride + firstPixel * step;
                var total = source[start];
                for (var x = -radius; x < length + radius; x++)
                {
                    destination[start + x * step] = total * inverseWidth;
                    var remove = x - radius;
                    var add = x + radius + 1;
                    if (remove >= 0) total -= source[start + remove * step];
                    if (add < length) total += source[start + add * step];
                }
            }
        }

        public void Dispose()
        {
            foreach (var mask in _masks) mask.Texture.Dispose();
            _masks.Clear();
            _cachedPixels = 0;
        }

        private readonly record struct MaskKey(TextLayout Layout, Vector2 Phase, float Scale, float Blur, bool Subpixel,
            bool FixedPointSubpixelOrigin, float Gamma, bool NormalizeOverlaps, sbyte VerticalRasterOffset64, bool FilteredSyntheticBold,
            bool FractionalPixelSize, int RasterPixels, float RasterWeight, long MaskSourceId);
    }
}
