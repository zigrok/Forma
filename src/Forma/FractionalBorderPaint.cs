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
        internal readonly record struct PaintKey(Vector2 Origin, Vector2 Size, float Scale, Thickness Inset,
            CornerRadius OuterRadius, CornerRadius InnerRadius, Color Edge, Color Fill);

        internal sealed class MeshCache
        {
            internal const int MaximumEntries = 64;
            internal const int MaximumVertices = 32_768;
            private readonly Dictionary<PaintKey, VertexPositionColor[]> _meshes = new();
            private readonly Queue<PaintKey> _insertionOrder = new();
            // Only the result array belongs to a paint. Reuse staging capacity across
            // different controls as they scroll, without retaining unusually large buffers.
            private List<VertexPositionColor> _scratch = new();
            private int _vertices;

            internal VertexPositionColor[] GetOrCreate(PaintKey key)
            {
                if (_meshes.TryGetValue(key, out var cached)) return cached;

                _scratch.Clear();
                var mesh = CreateMesh(key, _scratch);
                if (_scratch.Capacity > MaximumVertices) _scratch = new();
                var vertexCount = mesh?.Length ?? 0;
                if (vertexCount > MaximumVertices) return mesh;

                while (_meshes.Count >= MaximumEntries || _vertices + vertexCount > MaximumVertices)
                {
                    var oldest = _insertionOrder.Dequeue();
                    _vertices -= _meshes[oldest]?.Length ?? 0;
                    _meshes.Remove(oldest);
                }
                _meshes.Add(key, mesh);
                _insertionOrder.Enqueue(key);
                _vertices += vertexCount;
                return mesh;
            }
        }

        private PaintKey _key;
        private VertexPositionColor[] _mesh;

        internal bool TryDraw(UIRenderContext context, Vector2 origin, Vector2 size, Thickness inset,
            CornerRadius outerRadius, CornerRadius innerRadius, Color edge, Color fill, Vector2 offset = default)
        {
            if (!context.Drawing.HasDefaultPaintState) return false;
            var scale = context.DisplayScale;
            var physicalOrigin = origin * scale;
            var anchor = new Vector2(MathF.Floor(physicalOrigin.X), MathF.Floor(physicalOrigin.Y));
            var key = new PaintKey(physicalOrigin - anchor, size, scale, inset, outerRadius, innerRadius, edge, fill);
            if (key != _key)
            {
                _key = key;
                _mesh = context.FractionalBorderMeshes.GetOrCreate(key);
            }
            if (_mesh == null) return false;
            if (_mesh.Length > 0) context.DrawTriangles(_mesh, _mesh.Length, offset + anchor / scale);
            return true;
        }

        private static VertexPositionColor[] CreateMesh(PaintKey key, List<VertexPositionColor> vertices)
        {
            var origin = key.Origin;
            var size = key.Size * key.Scale;
            var innerOrigin = origin + new Vector2(key.Inset.Left, key.Inset.Top) * key.Scale;
            var innerSize = Vector2.Max(Vector2.Zero, size - new Vector2(key.Inset.Horizontal, key.Inset.Vertical) * key.Scale);
            var left = (int)MathF.Floor(origin.X);
            var top = (int)MathF.Floor(origin.Y);
            var right = (int)MathF.Ceiling(origin.X + size.X);
            var bottom = (int)MathF.Ceiling(origin.Y + size.Y);
            if (right - left > DrawingContextLimits.MaximumRenderTargetDimension ||
                bottom - top > DrawingContextLimits.MaximumRenderTargetDimension ||
                (long)(right - left) * (bottom - top) > DrawingContextLimits.MaximumRenderTargetArea)
                return null;

            var outer = new CssCenteredShadowRaster.RoundedCoverage(origin, size, key.OuterRadius, key.Scale);
            var inner = new CssCenteredShadowRaster.RoundedCoverage(innerOrigin, innerSize, key.InnerRadius, key.Scale);
            // Between the corners all pixels in each row have the same coverage, including fractional top/bottom edges.
            var middleStart = (int)MathF.Ceiling(MathF.Max(
                origin.X + MathF.Max(key.OuterRadius.TopLeft, key.OuterRadius.BottomLeft) * key.Scale,
                innerOrigin.X + MathF.Max(key.InnerRadius.TopLeft, key.InnerRadius.BottomLeft) * key.Scale));
            var middleEnd = (int)MathF.Floor(MathF.Min(
                origin.X + size.X - MathF.Max(key.OuterRadius.TopRight, key.OuterRadius.BottomRight) * key.Scale,
                innerOrigin.X + innerSize.X - MathF.Max(key.InnerRadius.TopRight, key.InnerRadius.BottomRight) * key.Scale));
            var middleTop = (int)MathF.Ceiling(MathF.Max(
                origin.Y + MathF.Max(key.OuterRadius.TopLeft, key.OuterRadius.TopRight) * key.Scale,
                innerOrigin.Y + MathF.Max(key.InnerRadius.TopLeft, key.InnerRadius.TopRight) * key.Scale));
            var middleBottom = (int)MathF.Floor(MathF.Min(
                origin.Y + size.Y - MathF.Max(key.OuterRadius.BottomLeft, key.OuterRadius.BottomRight) * key.Scale,
                innerOrigin.Y + innerSize.Y - MathF.Max(key.InnerRadius.BottomLeft, key.InnerRadius.BottomRight) * key.Scale));
            var edge = key.Edge.ToVector4();
            var fill = key.Fill.ToVector4();
            for (var y = top; y < bottom;)
            {
                // Rows between the top and bottom corners share the same horizontal runs.
                var rowEnd = y == middleTop ? Math.Max(y + 1, middleBottom) : y + 1;
                var runStart = left;
                var runColor = Sample(left, y);
                for (var x = left + 1; x <= right; x++)
                {
                    var color = x == right ? Color.Transparent : Sample(x, y);
                    if (color != runColor)
                    {
                        if (runColor.A != 0)
                        {
                            if (vertices.Count + 6 > DrawingContextLimits.MaximumMeshVertices) return null;
                            AddRun(runStart, x, y, rowEnd, runColor);
                        }
                        runStart = x;
                        runColor = color;
                    }
                    if (x == middleStart && middleEnd > middleStart) x = middleEnd - 1;
                }
                y = rowEnd;
            }
            return vertices.ToArray();

            Color Sample(int x, int y)
            {
                const int samplesPerAxis = 8;
                var outerCoverage = outer.PixelCoverage(x, y, samplesPerAxis);
                if (outerCoverage == 0) return Color.Transparent;
                var fillCoverage = MathF.Min(outerCoverage, inner.PixelCoverage(x, y, samplesPerAxis));
                // Composite the disjoint ring and fill once, so partial pixels do not overlap.
                return new Color(edge * (outerCoverage - fillCoverage) + fill * fillCoverage);
            }

            void AddRun(int start, int end, int y, int rowEnd, Color color)
            {
                var topLeft = new VertexPositionColor(new Vector3(start / key.Scale, y / key.Scale, 0), color);
                var topRight = new VertexPositionColor(new Vector3(end / key.Scale, y / key.Scale, 0), color);
                var bottomLeft = new VertexPositionColor(new Vector3(start / key.Scale, rowEnd / key.Scale, 0), color);
                var bottomRight = new VertexPositionColor(new Vector3(end / key.Scale, rowEnd / key.Scale, 0), color);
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
