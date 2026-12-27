// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using System.Globalization;
using Microsoft.Xna.Framework;

namespace Forma
{
    // A shared style can clip controls of different sizes. Keep the authored
    // lengths and resolve them against the same local box for paint and input.
    internal sealed class PolygonClip : Geometry
    {
        private readonly (Vector2 Offset, Vector2 Fraction)[] _points;
        private sealed record Resolved(Vector2 Size, DrawingPath Path);
        private volatile Resolved _last;

        internal PolygonClip(string text)
        {
            if (!text.StartsWith("polygon(", StringComparison.OrdinalIgnoreCase) || !text.EndsWith(')'))
                throw new FormatException("Expected polygon(x y, x y, x y, ...) or none.");
            var pairs = text[8..^1].Split(',', DrawingContextLimits.MaximumClipVertices + 1);
            if (pairs.Length is < 3 or > DrawingContextLimits.MaximumClipVertices)
                throw new FormatException($"Expected 3 to {DrawingContextLimits.MaximumClipVertices} vertices.");
            _points = new (Vector2, Vector2)[pairs.Length];
            for (int i = 0; i < pairs.Length; i++)
            {
                var axes = pairs[i].Split((char[])null, 3, StringSplitOptions.RemoveEmptyEntries);
                if (axes.Length != 2) throw new FormatException("Each vertex needs an x and y coordinate.");
                var x = Coordinate(axes[0]);
                var y = Coordinate(axes[1]);
                _points[i] = (new Vector2(x.Offset, y.Offset), new Vector2(x.Fraction, y.Fraction));
            }
        }

        private static (float Offset, float Fraction) Coordinate(string token)
        {
            bool percent = token.EndsWith('%');
            bool pixels = token.EndsWith("px", StringComparison.OrdinalIgnoreCase);
            var number = token.AsSpan(0, token.Length - (percent ? 1 : pixels ? 2 : 0));
            if (!float.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out float value)
                || !float.IsFinite(value) || (!pixels && !percent && value != 0))
                throw new FormatException("Use finite percentages, px lengths or zero.");
            // Keep scaled coordinates representable by the fixed-point clipper
            // even at the maximum supported capture size.
            double extent = percent ? (double)value / 100 * DrawingContextLimits.MaximumRenderTargetDimension : value;
            if (Math.Abs(extent) > int.MaxValue)
                throw new FormatException("Polygon coordinate exceeds the supported drawing range.");
            return percent ? (0, value / 100) : (value, 0);
        }

        internal override DrawingPath CreatePathCore(Vector2 size)
        {
            var last = _last;
            if (last != null && last.Size == size) return last.Path;
            Vector2 Resolve(int i) => _points[i].Offset + _points[i].Fraction * size;
            var path = new DrawingPath().MoveTo(Resolve(0));
            for (int i = 1; i < _points.Length; i++) path.LineTo(Resolve(i));
            path.Close();
            path.Freeze();
            _last = new Resolved(size, path);
            return path;
        }
    }
}
