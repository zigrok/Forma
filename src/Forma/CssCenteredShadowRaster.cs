// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using System.Buffers;
using Microsoft.Xna.Framework;

namespace Forma
{
    internal static class CssCenteredShadowRaster
    {
        public static ushort[] CreateMask(int width, int height, Vector2 origin, Vector2 size, CornerRadius corners,
            float displayScale, float blur, ushort inside, bool includeFillCoverage = false)
        {
            var count = width * height;
            var result = new ushort[count];
            var coverage = ArrayPool<float>.Shared.Rent(count);
            var pass = ArrayPool<float>.Shared.Rent(count);
            try
            {
                Array.Clear(coverage, 0, count);
                var shape = new RoundedCoverage(origin, size, corners, displayScale);
                var beginX = Math.Clamp((int)MathF.Floor(origin.X), 0, width);
                var beginY = Math.Clamp((int)MathF.Floor(origin.Y), 0, height);
                var endX = Math.Clamp((int)MathF.Ceiling(origin.X + size.X), 0, width);
                var endY = Math.Clamp((int)MathF.Ceiling(origin.Y + size.Y), 0, height);
                for (var y = beginY; y < endY; y++)
                for (var x = beginX; x < endX; x++)
                {
                    var index = y * width + x;
                    coverage[index] = shape.PixelCoverage(x, y);
                    if (includeFillCoverage)
                        result[index] = EncodeFill(shape, x, y);
                    else if (shape.Contains(x + .5f, y + .5f))
                        result[index] = inside;
                }

                // CSS defines Gaussian-equivalent blur with sigma = blur radius / 2. Three normalized
                // box passes approximate that variance with a fixed number of linear-time scans.
                var sigma = blur * displayScale / 2;
                var shortWidth = ((int)MathF.Floor(MathF.Sqrt(4 * sigma * sigma + 1)) - 1) / 2 * 2 + 1;
                var longWidth = shortWidth + 2;
                var shortCount = (int)MathF.Round((3 * (longWidth * longWidth - 1) - 12 * sigma * sigma) /
                    (longWidth * longWidth - shortWidth * shortWidth));
                for (var repeat = 0; repeat < 3; repeat++)
                {
                    var radius = (repeat < shortCount ? shortWidth : longWidth) / 2;
                    if (radius == 0) continue;
                    BoxLines(coverage, pass, height, width, width, 1, radius);
                    BoxLines(pass, coverage, width, height, 1, width, radius);
                }
                for (var index = 0; index < result.Length; index++)
                {
                    if (includeFillCoverage)
                        result[index] |= QuantizeCoverage(coverage[index]);
                    else if (result[index] != inside)
                        result[index] = QuantizeCoverage(coverage[index]);
                }
                return result;
            }
            finally
            {
                ArrayPool<float>.Shared.Return(coverage);
                ArrayPool<float>.Shared.Return(pass);
            }
        }

        internal static ushort[] CreateFillMask(int width, int height, Vector2 origin, Vector2 size,
            CornerRadius corners, float displayScale)
        {
            var result = new ushort[width * height];
            var shape = new RoundedCoverage(origin, size, corners, displayScale);
            var beginX = Math.Clamp((int)MathF.Floor(origin.X), 0, width);
            var beginY = Math.Clamp((int)MathF.Floor(origin.Y), 0, height);
            var endX = Math.Clamp((int)MathF.Ceiling(origin.X + size.X), 0, width);
            var endY = Math.Clamp((int)MathF.Ceiling(origin.Y + size.Y), 0, height);
            for (var y = beginY; y < endY; y++)
            for (var x = beginX; x < endX; x++)
                result[y * width + x] = EncodeFill(shape, x, y);
            return result;
        }

        private static ushort EncodeFill(RoundedCoverage shape, int x, int y) =>
            (ushort)(QuantizeCoverage(shape.PixelCoverage(x, y, 8)) << 8);

        private static ushort QuantizeCoverage(float coverage) =>
            (ushort)MathF.Round(Math.Clamp(coverage, 0, 1) * 255);

        private static void BoxLines(float[] source, float[] destination, int lines, int length,
            int lineStride, int step, int radius)
        {
            var divide = 1f / (2 * radius + 1);
            for (var line = 0; line < lines; line++)
            {
                var start = line * lineStride;
                var end = Math.Min(radius, length - 1);
                var sum = 0f;
                for (var x = 0; x <= end; x++) sum += source[start + x * step];
                for (var x = 0; x < length; x++)
                {
                    destination[start + x * step] = sum * divide;
                    var remove = x - radius;
                    var add = x + radius + 1;
                    if (remove >= 0) sum -= source[start + remove * step];
                    if (add < length) sum += source[start + add * step];
                }
            }
        }

        internal readonly struct RoundedCoverage
        {
            private readonly Vector2 _origin;
            private readonly Vector2 _size;
            private readonly CornerRadius _corners;

            public RoundedCoverage(Vector2 origin, Vector2 size, CornerRadius corners, float scale)
            {
                _origin = origin;
                _size = size;
                var max = MathF.Min(size.X, size.Y) * .5f;
                _corners = new CornerRadius(
                    Math.Clamp(corners.TopLeft * scale, 0, max), Math.Clamp(corners.TopRight * scale, 0, max),
                    Math.Clamp(corners.BottomRight * scale, 0, max), Math.Clamp(corners.BottomLeft * scale, 0, max));
            }

            public float PixelCoverage(int px, int py, int samples = 4)
            {
                // Corner tests are monotone in both axes. Use the extrema of the
                // sample grid to classify fully covered and fully rejected pixels.
                var first = .5f / samples;
                var last = (samples - .5f) / samples;
                var left = (px + first) - _origin.X;
                var top = (py + first) - _origin.Y;
                var right = (px + last) - _origin.X;
                var bottom = (py + last) - _origin.Y;
                if (right < 0 || bottom < 0 || left >= _size.X || top >= _size.Y ||
                    !InCorner(right, bottom, _corners.TopLeft) ||
                    !InCorner(_size.X - left, bottom, _corners.TopRight) ||
                    !InCorner(_size.X - left, _size.Y - top, _corners.BottomRight) ||
                    !InCorner(right, _size.Y - top, _corners.BottomLeft))
                    return 0;
                if (left >= 0 && top >= 0 && right < _size.X && bottom < _size.Y &&
                    InCorner(left, top, _corners.TopLeft) &&
                    InCorner(_size.X - right, top, _corners.TopRight) &&
                    InCorner(_size.X - right, _size.Y - bottom, _corners.BottomRight) &&
                    InCorner(left, _size.Y - bottom, _corners.BottomLeft))
                    return 1;
                var covered = 0;
                for (var y = 0; y < samples; y++)
                for (var x = 0; x < samples; x++)
                    if (Contains(px + (x + .5f) / samples, py + (y + .5f) / samples)) covered++;
                return covered / (float)(samples * samples);
            }

            public bool Contains(float positionX, float positionY)
            {
                var x = positionX - _origin.X;
                var y = positionY - _origin.Y;
                if (x < 0 || y < 0 || x >= _size.X || y >= _size.Y) return false;
                return InCorner(x, y, _corners.TopLeft) &&
                    InCorner(_size.X - x, y, _corners.TopRight) &&
                    InCorner(_size.X - x, _size.Y - y, _corners.BottomRight) &&
                    InCorner(x, _size.Y - y, _corners.BottomLeft);
            }

            private static bool InCorner(float x, float y, float radius)
            {
                if (x >= radius || y >= radius) return true;
                var dx = radius - x;
                var dy = radius - y;
                return dx * dx + dy * dy <= radius * radius;
            }
        }
    }
}
