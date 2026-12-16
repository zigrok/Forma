// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using System.Buffers.Binary;
using System.Threading;
using Microsoft.Xna.Framework;

namespace Forma
{
    /// <summary>Exact geometry for an opaque centered box shadow tile, before tint and fill color.</summary>
    /// <param name="TileSize">Extent, in physical pixels, of the complete tile including padding.</param>
    /// <param name="ShapeOrigin">Physical origin of the snapped border box relative to the tile.</param>
    /// <param name="ShapeSize">Physical size of the snapped border box.</param>
    /// <param name="Corners">Corner radii in logical pixels.</param>
    /// <param name="Scale">Physical pixels per logical pixel.</param>
    /// <param name="BlurRadius">The centered CSS blur radius in logical pixels.</param>
    public readonly record struct CenteredBoxShadowGeometry(Point TileSize, Vector2 ShapeOrigin,
        Vector2 ShapeSize, CornerRadius Corners, float Scale, float BlurRadius);

    /// <summary>Immutable precomputed fill and shadow coverage for one exact centered box shadow.</summary>
    public sealed class CenteredBoxShadowMask
    {
        private const int HeaderSize = 64;
        /// <summary>The maximum number of pixels in a precomputed shadow mask.</summary>
        public const int MaximumPixels = 8192;
        private static long _nextId;
        private readonly ushort[] _coverage;

        private CenteredBoxShadowMask(CenteredBoxShadowGeometry geometry, ushort[] coverage)
        {
            Geometry = geometry;
            _coverage = coverage;
            Id = Interlocked.Increment(ref _nextId);
        }

        internal long Id { get; }
        /// <summary>The rounded box and device scale for which this coverage was calculated.</summary>
        public CenteredBoxShadowGeometry Geometry { get; }

        /// <summary>Loads a versioned, little-endian coverage resource into owned memory.</summary>
        public static bool TryLoad(ReadOnlySpan<byte> bytes, out CenteredBoxShadowMask mask)
        {
            mask = null;
            if (bytes.Length < HeaderSize || !bytes[..8].SequenceEqual("FORMASC1"u8) ||
                ReadUInt16(bytes, 8) != 1 || ReadUInt16(bytes, 10) != HeaderSize ||
                bytes[56..HeaderSize].IndexOfAnyExcept((byte)0) >= 0) return false;

            var topLeft = ReadSingle(bytes, 32);
            var topRight = ReadSingle(bytes, 36);
            var bottomRight = ReadSingle(bytes, 40);
            var bottomLeft = ReadSingle(bytes, 44);
            if (!NonNegativeFinite(topLeft) || !NonNegativeFinite(topRight) ||
                !NonNegativeFinite(bottomRight) || !NonNegativeFinite(bottomLeft)) return false;

            var geometry = new CenteredBoxShadowGeometry(new Point(ReadUInt16(bytes, 12), ReadUInt16(bytes, 14)),
                new Vector2(ReadSingle(bytes, 16), ReadSingle(bytes, 20)), new Vector2(ReadSingle(bytes, 24), ReadSingle(bytes, 28)),
                new CornerRadius(topLeft, topRight, bottomRight, bottomLeft), ReadSingle(bytes, 48), ReadSingle(bytes, 52));
            if (!ValidGeometry(geometry)) return false;
            var count = geometry.TileSize.X * geometry.TileSize.Y;
            if (bytes.Length != HeaderSize + count * sizeof(ushort)) return false;

            var coverage = new ushort[count];
            for (var i = 0; i < count; i++)
                coverage[i] = ReadUInt16(bytes, HeaderSize + i * sizeof(ushort));
            mask = new CenteredBoxShadowMask(geometry, coverage);
            return true;
        }

        /// <summary>Bakes a resource with Forma's current CPU coverage algorithm for build-time use.</summary>
        public static byte[] Bake(CenteredBoxShadowGeometry geometry)
        {
            if (!ValidGeometry(geometry)) throw new ArgumentOutOfRangeException(nameof(geometry));
            var mask = CssCenteredShadowRaster.CreateMask(geometry.TileSize.X, geometry.TileSize.Y, geometry.ShapeOrigin,
                geometry.ShapeSize, geometry.Corners, geometry.Scale, geometry.BlurRadius, inside: 256, includeFillCoverage: true);
            var bytes = new byte[HeaderSize + mask.Length * sizeof(ushort)];
            "FORMASC1"u8.CopyTo(bytes);
            WriteUInt16(bytes, 8, 1);
            WriteUInt16(bytes, 10, HeaderSize);
            WriteUInt16(bytes, 12, (ushort)geometry.TileSize.X);
            WriteUInt16(bytes, 14, (ushort)geometry.TileSize.Y);
            WriteSingle(bytes, 16, geometry.ShapeOrigin.X);
            WriteSingle(bytes, 20, geometry.ShapeOrigin.Y);
            WriteSingle(bytes, 24, geometry.ShapeSize.X);
            WriteSingle(bytes, 28, geometry.ShapeSize.Y);
            WriteSingle(bytes, 32, geometry.Corners.TopLeft);
            WriteSingle(bytes, 36, geometry.Corners.TopRight);
            WriteSingle(bytes, 40, geometry.Corners.BottomRight);
            WriteSingle(bytes, 44, geometry.Corners.BottomLeft);
            WriteSingle(bytes, 48, geometry.Scale);
            WriteSingle(bytes, 52, geometry.BlurRadius);
            for (var i = 0; i < mask.Length; i++)
                WriteUInt16(bytes, HeaderSize + i * sizeof(ushort), mask[i]);
            return bytes;
        }

        // The renderer retains this buffer in its existing mask cache. It reads it only for tint and upload.
        internal ushort[] FindCoverage(CenteredBoxShadowGeometry geometry)
        {
            var key = Geometry;
            return geometry.TileSize == key.TileSize && geometry.ShapeOrigin == key.ShapeOrigin &&
                geometry.ShapeSize == key.ShapeSize && geometry.Corners == key.Corners &&
                geometry.Scale == key.Scale && geometry.BlurRadius == key.BlurRadius ? _coverage : null;
        }

        private static bool ValidGeometry(CenteredBoxShadowGeometry geometry) =>
            geometry.TileSize.X > 0 && geometry.TileSize.Y > 0 && (long)geometry.TileSize.X * geometry.TileSize.Y <= MaximumPixels &&
            NonNegativeFinite(geometry.ShapeOrigin.X) && NonNegativeFinite(geometry.ShapeOrigin.Y) &&
            geometry.ShapeSize.X > 0 && geometry.ShapeSize.Y > 0 &&
            geometry.ShapeOrigin.X + geometry.ShapeSize.X <= geometry.TileSize.X &&
            geometry.ShapeOrigin.Y + geometry.ShapeSize.Y <= geometry.TileSize.Y &&
            geometry.Scale is > 0 and <= 16 && geometry.BlurRadius is > 0 and <= DrawingContextLimits.MaximumBlurRadius;

        private static bool NonNegativeFinite(float value) => float.IsFinite(value) && value >= 0;
        private static ushort ReadUInt16(ReadOnlySpan<byte> bytes, int at) => BinaryPrimitives.ReadUInt16LittleEndian(bytes[at..]);
        private static float ReadSingle(ReadOnlySpan<byte> bytes, int at) => BinaryPrimitives.ReadSingleLittleEndian(bytes[at..]);
        private static void WriteUInt16(Span<byte> bytes, int at, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(bytes[at..], value);
        private static void WriteSingle(Span<byte> bytes, int at, float value) => BinaryPrimitives.WriteSingleLittleEndian(bytes[at..], value);
    }
}
