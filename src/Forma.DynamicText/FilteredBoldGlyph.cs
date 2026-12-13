// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

#if !FORMA_EXTERNAL_DYNAMIC_TEXT_BACKEND
using System;
using System.Buffers;
using FreeTypeSharp;
using static FreeTypeSharp.FT;

namespace Forma
{
    internal sealed unsafe partial class FreeTypeHarfBuzzFaceBackend
    {
        private const int BoldSamples = 4;
        private const int SampledPixel = 64 * BoldSamples;
        private const int MaximumFilteredBoldSize = 256;

        private UIFontGlyphBitmap TryRasterizeFilteredBold(
            uint glyphId, nint charHeight, float advance, UIFontSynthesis synthesis, byte phase, bool normalizeRectangularOverlaps, sbyte verticalRasterOffset64)
        {
            // Use an unhinted outline for consistent area coverage at fractional positions.
            ThrowNative(FT_Set_Char_Size(Pointer, 0, charHeight * BoldSamples, 72, 72), "set synthetic outline size");
            glyphId = LoadGlyphOrNotdef(glyphId, FT_LOAD.FT_LOAD_NO_HINTING | FT_LOAD.FT_LOAD_NO_BITMAP);
            var slot = Pointer->glyph;
            if (slot->format != FT_Glyph_Format_.FT_GLYPH_FORMAT_OUTLINE || slot->outline.n_points == 0)
                return null;

            if ((synthesis & UIFontSynthesis.Oblique) != 0) FreeTypeVariations.Oblique(slot);
            var outline = &slot->outline;
            if (normalizeRectangularOverlaps) NormalizeRectangularOverlap(outline);

            // Stroke by about 4% of the physical em, tapering the ratio at larger sizes.
            var taper = Math.Clamp((charHeight / 64f - 9f) / 27f, 0f, 1f);
            var radius = (nint)MathF.Round(charHeight * (1f / 48f - taper / 192f)) * BoldSamples;
            if (radius == 0) return null;

            var library = (FT_LibraryRec_*)_library.DangerousGetHandle();
            FT_StrokerRec_* stroker;
            ThrowNative(FT_Stroker_New(library, &stroker), "create synthetic outline stroker");
            try
            {
                FT_Stroker_Set(stroker, radius, FT_Stroker_LineCap_.FT_STROKER_LINECAP_BUTT,
                    FT_Stroker_LineJoin_.FT_STROKER_LINEJOIN_MITER_FIXED, 4 << 16);
                var outside = FT_Outline_GetOutsideBorder(outline);
                ThrowNative(FT_Stroker_ParseOutline(stroker, outline, 0), "stroke synthetic outline");
                uint points, contours;
                ThrowNative(FT_Stroker_GetBorderCounts(stroker, outside, &points, &contours), "measure synthetic outline");
                if (points == 0 || points > short.MaxValue || contours > short.MaxValue) return null;

                FT_Outline_ stroked;
                ThrowNative(FT_Outline_New(library, points, (int)contours, &stroked), "allocate synthetic outline");
                try
                {
                    // Export appends points to an allocated outline.
                    stroked.n_points = 0;
                    stroked.n_contours = 0;
                    FT_Stroker_ExportBorder(stroker, outside, &stroked);
                    if (phase != 0 || verticalRasterOffset64 != 0)
                        FT_Outline_Translate(&stroked, phase * 16 * BoldSamples, -verticalRasterOffset64 * BoldSamples);
                    return RenderFilteredBold(library, &stroked, glyphId, advance);
                }
                finally { FT_Outline_Done(library, &stroked); }
            }
            finally { FT_Stroker_Done(stroker); }
        }

        private static UIFontGlyphBitmap RenderFilteredBold(FT_LibraryRec_* library, FT_Outline_* outline, uint glyphId, float advance)
        {
            FT_BBox_ bounds;
            FT_Outline_Get_CBox(outline, &bounds);
            // One extra pixel on each side preserves the entire horizontal filter footprint.
            var xMin = (double)bounds.xMin / SampledPixel;
            var xMax = (double)bounds.xMax / SampledPixel;
            var yMin = (double)bounds.yMin / SampledPixel;
            var yMax = (double)bounds.yMax / SampledPixel;
            if (xMin < -MaximumGlyphDimension || xMax > MaximumGlyphDimension ||
                yMin < -MaximumGlyphDimension || yMax > MaximumGlyphDimension)
                return null;

            var left = (int)Math.Floor(xMin) - 1;
            var right = (int)Math.Ceiling(xMax) + 1;
            var bottom = (int)Math.Floor(yMin);
            var top = (int)Math.Ceiling(yMax);
            var width = right - left;
            var height = top - bottom;
            var sampledWidth = (long)width * BoldSamples;
            var sampledHeight = (long)height * BoldSamples;
            if (sampledWidth <= 0 || sampledHeight <= 0 ||
                sampledWidth > MaximumGlyphDimension || sampledHeight > MaximumGlyphDimension ||
                sampledWidth * sampledHeight > MaximumGlyphArea)
                return null;

            FT_Outline_Translate(outline, -(nint)left * SampledPixel, -(nint)bottom * SampledPixel);
            var count = (int)(sampledWidth * sampledHeight);
            var samples = ArrayPool<byte>.Shared.Rent(count);
            try
            {
                Array.Clear(samples, 0, count);
                fixed (byte* buffer = samples)
                {
                    var sample = new FT_Bitmap_
                    {
                        buffer = buffer,
                        width = (uint)sampledWidth,
                        rows = (uint)sampledHeight,
                        pitch = (int)sampledWidth,
                        pixel_mode = FT_Pixel_Mode_.FT_PIXEL_MODE_GRAY,
                        num_grays = 256,
                    };
                    ThrowNative(FT_Outline_Get_Bitmap(library, outline, &sample), "rasterize synthetic outline");
                }
                var pixels = FilterBoldCoverage(samples, width, height);
                return new UIFontGlyphBitmap(glyphId, width, height, left, top, advance, pixels);
            }
            finally { ArrayPool<byte>.Shared.Return(samples); }
        }

        private static byte[] FilterBoldCoverage(byte[] samples, int width, int height)
        {
            var result = new byte[width * height];
            var stride = width * BoldSamples;
            // Sample a Gaussian with a half-pixel standard deviation at 4x horizontally.
            // The weights have 17/16 gain to retain dark and light stem contrast after the filter.
            ReadOnlySpan<byte> weights = [5, 17, 47, 100, 164, 211, 211, 164, 100, 47, 17, 5];
            for (var y = 0; y < height; y++)
            {
                var start = y * stride * BoldSamples;
                for (var i = 0; i < stride; i++)
                {
                    var offset = start + i;
                    var sum = samples[offset] + samples[offset + stride] + samples[offset + 2 * stride] + samples[offset + 3 * stride];
                    samples[offset] = (byte)((sum + 1 + ((sum / BoldSamples) & 1)) / BoldSamples);
                }

                for (var x = 0; x < width; x++)
                {
                    var first = (x - 1) * BoldSamples;
                    var low = Math.Max(0, -first);
                    var high = Math.Min(weights.Length, stride - first);
                    var sum = 0;
                    for (var tap = low; tap < high; tap++)
                        sum += weights[tap] * samples[start + first + tap];
                    result[y * width + x] = (byte)Math.Min(byte.MaxValue, sum / 1024);
                }
            }
            return result;
        }
    }
}
#endif
