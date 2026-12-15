// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Forma
{
    /// <summary>Caches horizontal runs of equal premultiplied paint in physical pixel coordinates.</summary>
    internal sealed class FractionalBorderPaint
    {
        private readonly record struct PaintKey(Vector2 Origin, Vector2 Size, float Scale, float Inset,
            CornerRadius OuterRadius, CornerRadius InnerRadius, Color Edge, Color Fill);

        private PaintKey _key;
        private VertexPositionColor[] _mesh;

        internal bool TryDraw(UIRenderContext context, Vector2 origin, Vector2 size, float inset,
            CornerRadius outerRadius, CornerRadius innerRadius, Color edge, Color fill)
        {
            var key = new PaintKey(origin, size, context.DisplayScale, inset, outerRadius, innerRadius, edge, fill);
            if (key != _key)
            {
                _key = key;
                _mesh = CreateMesh(key);
            }
            return _mesh != null && context.Drawing.TryDrawTriangles(_mesh, _mesh.Length);
        }

        private static VertexPositionColor[] CreateMesh(PaintKey key)
        {
            var origin = key.Origin * key.Scale;
            var size = key.Size * key.Scale;
            var inset = new Vector2(key.Inset * key.Scale);
            var left = (int)MathF.Floor(origin.X);
            var top = (int)MathF.Floor(origin.Y);
            var right = (int)MathF.Ceiling(origin.X + size.X);
            var bottom = (int)MathF.Ceiling(origin.Y + size.Y);
            if (right - left > DrawingContextLimits.MaximumRenderTargetDimension ||
                bottom - top > DrawingContextLimits.MaximumRenderTargetDimension ||
                (long)(right - left) * (bottom - top) > DrawingContextLimits.MaximumRenderTargetArea)
                return null;

            var outer = new CssCenteredShadowRaster.RoundedCoverage(origin, size, key.OuterRadius, key.Scale);
            var inner = new CssCenteredShadowRaster.RoundedCoverage(origin + inset, size - inset * 2, key.InnerRadius, key.Scale);
            var edge = key.Edge.ToVector4();
            var fill = key.Fill.ToVector4();
            var vertices = new List<VertexPositionColor>();
            for (var y = top; y < bottom; y++)
            {
                var runStart = left;
                var runColor = Sample(left, y);
                for (var x = left + 1; x <= right; x++)
                {
                    var color = x == right ? Color.Transparent : Sample(x, y);
                    if (color == runColor) continue;
                    if (runColor.A != 0)
                    {
                        if (vertices.Count + 6 > DrawingContextLimits.MaximumMeshVertices) return null;
                        AddRun(runStart, x, y, runColor);
                    }
                    runStart = x;
                    runColor = color;
                }
            }
            return vertices.ToArray();

            Color Sample(int x, int y)
            {
                const int samplesPerAxis = 8;
                var outerCoverage = outer.PixelCoverage(x, y, samplesPerAxis);
                if (outerCoverage == 0) return Color.Transparent;
                var fillCoverage = inner.PixelCoverage(x, y, samplesPerAxis);
                // Composite the disjoint ring and fill once, so partial pixels do not overlap.
                return new Color(edge * (outerCoverage - fillCoverage) + fill * fillCoverage);
            }

            void AddRun(int start, int end, int y, Color color)
            {
                var topLeft = new VertexPositionColor(new Vector3(start / key.Scale, y / key.Scale, 0), color);
                var topRight = new VertexPositionColor(new Vector3(end / key.Scale, y / key.Scale, 0), color);
                var bottomLeft = new VertexPositionColor(new Vector3(start / key.Scale, (y + 1) / key.Scale, 0), color);
                var bottomRight = new VertexPositionColor(new Vector3(end / key.Scale, (y + 1) / key.Scale, 0), color);
                vertices.Add(topLeft);
                vertices.Add(topRight);
                vertices.Add(bottomRight);
                vertices.Add(topLeft);
                vertices.Add(bottomRight);
                vertices.Add(bottomLeft);
            }
        }
    }
}
