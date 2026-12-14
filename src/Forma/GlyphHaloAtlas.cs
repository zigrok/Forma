// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using System.Buffers;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Forma
{
    internal sealed class GlyphHaloAtlas : IDisposable
    {
        private const int PageSize = 512;
        private const int MaximumPages = 3;
        private const int MaximumTiles = 96;
        private const int MaximumRunGlyphs = 16;
        private readonly GraphicsDevice _device;
        private readonly DynamicGlyphCache _glyphs;
        private readonly List<Page> _pages = new(MaximumPages);
        private readonly Dictionary<Key, Tile> _tiles = new();
        private readonly List<Glyph> _run = new(MaximumRunGlyphs);

        internal GlyphHaloAtlas(GraphicsDevice device, DynamicGlyphCache glyphs)
        {
            _device = device;
            _glyphs = glyphs;
        }

        public bool TryDraw(SpriteBatch batch, TextLayout layout, Vector2 position, Vector2 offset, Color tint, float blur,
            float scale, DynamicGlyphRasterOptions options, bool normalize)
        {
            if (layout.VisibleGlyphs.Count > MaximumRunGlyphs ||
                blur * scale > DrawingContextLimits.MaximumOffscreenExpansion * 2)
                return false;

            _run.Clear();
            var kernel = TextShadowMaskCache.GetBlurKernel(blur * scale);
            var runs = layout.Runs;
            for (var runIndex = 0; runIndex < runs.Count; runIndex++)
            {
                var run = runs[runIndex];
                if (!run.Font.SupportsGlyphRasterization) return false;
                var font = GlyphRasterTuning.Apply(run.Font);
                var rasterScale = UIRenderContext.GetDynamicGlyphRasterScale(scale, font.Size, options.UseFractionalPixelSize);
                for (var i = 0; i < run.Glyphs.Count; i++)
                {
                    var glyph = run.Glyphs[i];
                    if (!layout.IsVisible(glyph)) continue;
                    var baseline = position + glyph.Position;
                    var placement = UIRenderContext.GetHorizontalGlyphPlacement(font, baseline.X, scale, options);
                    var entry = _glyphs.GetOrAdd(font, glyph.GlyphId, rasterScale, placement.OutlinePhase,
                        normalize ? 1 : options.CoverageGamma, normalize, options.VerticalRasterOffset64, options.UseFilteredSyntheticBold,
                        options.MaskSource, placement.SeedPhase);
                    if (entry.PageIndex < 0) continue;
                    baseline.X = placement.GetAnchor(entry.UsesSeededCoverage);
                    var topLeft = UIRenderContext.GetDynamicGlyphPosition(baseline, entry.BearingX, entry.BearingY, scale) * scale;
                    var ink = new Rectangle((int)MathF.Round(topLeft.X), (int)MathF.Round(topLeft.Y),
                        entry.Bounds.Width, entry.Bounds.Height);

                    // Independent preblurred masks are valid inputs only when original glyph rectangles do not overlap.
                    foreach (var previous in _run)
                        if (previous.Ink.Intersects(ink)) return false;

                    var key = new Key(entry.Key, kernel.ShortRadius, kernel.ShortCount);
                    _run.Add(new Glyph(key, entry, ink));
                }
            }

            // Prepare every tile before queuing any pixels, so a bounded-cache miss can fall back atomically.
            foreach (var glyph in _run)
                if (!TryPrepare(glyph.Key, glyph.Entry, kernel.Pad)) return false;
            for (var i = 0; i < _run.Count; i++)
            {
                var glyph = _run[i];
                var tile = _tiles[glyph.Key];
                var topLeft = new Vector2(glyph.Ink.X - kernel.Pad, glyph.Ink.Y - kernel.Pad) / scale + offset;
                batch.Draw(tile.Texture, topLeft, tile.Bounds, tint, 0, Vector2.Zero, 1 / scale, SpriteEffects.None, 0);
            }
            return true;
        }

        private bool TryPrepare(Key key, DynamicGlyphAtlasEntry entry, int pad)
        {
            if (_tiles.ContainsKey(key)) return true;
            if (_tiles.Count == MaximumTiles) return false;

            var ink = entry.Bounds;
            var width = ink.Width + pad * 2;
            var height = ink.Height + pad * 2;
            // One clear sample around each tile protects adjacent masks at a fractional clip edge.
            var slotWidth = width + 2;
            var slotHeight = height + 2;
            if (!TryAllocate(slotWidth, slotHeight, out var page, out var slot)) return false;

            var count = width * height;
            var source = ArrayPool<float>.Shared.Rent(count);
            var scratch = ArrayPool<float>.Shared.Rent(count);
            var rgba = ArrayPool<Color>.Shared.Rent(slotWidth * slotHeight);
            try
            {
                var pagePixels = _glyphs.GetPageCoverage(entry.PageIndex);
                for (var y = 0; y < ink.Height; y++)
                for (var x = 0; x < ink.Width; x++)
                {
                    var atlasIndex = (ink.Y + y) * _glyphs.CoveragePageWidth + ink.X + x;
                    source[(pad + y) * width + pad + x] = Math.Min(254, (int)pagePixels[atlasIndex]) / 255f;
                }
                TextShadowMaskCache.FilterCoverage(source, scratch, width, ink.Width, ink.Height, key.ShortRadius,
                    key.ShortCount, pad);
                Array.Clear(rgba, 0, slotWidth * slotHeight);
                for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                {
                    var alpha = (int)MathF.Round(Math.Clamp(source[y * width + x], 0, 1) * 255);
                    rgba[(y + 1) * slotWidth + x + 1] = new Color(alpha, alpha, alpha, alpha);
                }
                page.Texture.SetData(0, slot, rgba, 0, slotWidth * slotHeight);
                _tiles.Add(key, new Tile(page.Texture, new Rectangle(slot.X + 1, slot.Y + 1, width, height)));
                return true;
            }
            finally
            {
                ArrayPool<float>.Shared.Return(source);
                ArrayPool<float>.Shared.Return(scratch);
                ArrayPool<Color>.Shared.Return(rgba);
            }
        }

        private bool TryAllocate(int width, int height, out Page page, out Rectangle slot)
        {
            page = null;
            slot = default;
            if (width > PageSize || height > PageSize) return false;
            foreach (var candidate in _pages)
            {
                if (!candidate.TryPlace(width, height, out slot)) continue;
                page = candidate;
                return true;
            }
            if (_pages.Count == MaximumPages) return false;
            page = new Page(new Texture2D(_device, PageSize, PageSize, false, SurfaceFormat.Color));
            _pages.Add(page);
            return page.TryPlace(width, height, out slot);
        }

        public void Dispose()
        {
            foreach (var page in _pages) page.Texture.Dispose();
            _pages.Clear();
            _tiles.Clear();
            _run.Clear();
        }

        private readonly record struct Key(DynamicGlyphKey Glyph, int ShortRadius, int ShortCount);
        private readonly record struct Glyph(Key Key, DynamicGlyphAtlasEntry Entry, Rectangle Ink);
        private readonly record struct Tile(Texture2D Texture, Rectangle Bounds);

        private sealed class Page
        {
            private int _x, _y, _shelfHeight;
            public Texture2D Texture { get; }
            public Page(Texture2D texture) => Texture = texture;

            public bool TryPlace(int width, int height, out Rectangle slot)
            {
                var nextShelf = _x + width > PageSize;
                var left = nextShelf ? 0 : _x;
                var top = nextShelf ? _y + _shelfHeight : _y;
                if (top + height > PageSize)
                {
                    slot = default;
                    return false;
                }
                slot = new Rectangle(left, top, width, height);
                _x = left + width;
                _y = top;
                _shelfHeight = nextShelf ? height : Math.Max(_shelfHeight, height);
                return true;
            }
        }
    }
}
