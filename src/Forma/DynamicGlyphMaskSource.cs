// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Text;
using System.Threading;

namespace Forma
{
    /// <summary>Cold atlas requests that used the supplied mask or used the outline fallback.</summary>
    /// <param name="Hits">Requests served by a matching precomputed mask.</param>
    /// <param name="Fallbacks">Requests that required the ordinary outline rasterizer.</param>
    public readonly record struct DynamicGlyphMaskDiagnostics(long Hits, long Fallbacks);

    /// <summary>An optional, immutable, versioned source of precomputed single-channel glyph coverage.</summary>
    /// <remarks>Version 1 stores one font face, variation tuple, physical size, and hinting bucket. It supplies
    /// paint only. Forma continues to shape text and draw and recover atlas textures through the normal path.</remarks>
    public sealed class DynamicGlyphMaskSource
    {
        /// <summary>The largest accepted encoded glyph mask pack, in bytes.</summary>
        public const int MaximumPackBytes = 8 * 1024 * 1024;
        private const int HeaderBytes = 64;
        private const int AxisBytes = 8;
        private const int RowBytes = 24;
        private const int MaximumAxes = 16;
        private const int MaximumRows = 16_384;
        private const int MaximumMaskDimension = 512;
        private const int MaximumMaskPixels = 65_536;
        /// <summary>The maximum number of packs in one combined mask source.</summary>
        public const int MaximumCombinedPacks = 16;
        /// <summary>The maximum total encoded size of the packs in one combined mask source, in bytes.</summary>
        public const int MaximumCombinedBytes = 32 * 1024 * 1024;
        private static long _lastSourceId;

        private readonly DynamicGlyphMaskSource[] _packs;
        private readonly byte[] _bytes;
        private readonly string _fontSha256;
        private readonly int _faceIndex;
        private readonly UIFontVariationCoordinate[] _axes;
        private readonly int _physicalSize64;
        private readonly UIFontHinting _hinting;
        private readonly Row[] _rows;
        private long _hits;
        private long _fallbacks;

        private DynamicGlyphMaskSource(byte[] bytes, string fontSha256, int faceIndex, UIFontVariationCoordinate[] axes,
            int physicalSize64, UIFontHinting hinting, Row[] rows)
        {
            _bytes = bytes;
            _fontSha256 = fontSha256;
            _faceIndex = faceIndex;
            _axes = axes;
            _physicalSize64 = physicalSize64;
            _hinting = hinting;
            _rows = rows;
            SourceId = Interlocked.Increment(ref _lastSourceId);
        }

        private DynamicGlyphMaskSource(DynamicGlyphMaskSource[] packs)
        {
            _packs = packs;
            SourceId = Interlocked.Increment(ref _lastSourceId);
        }

        /// <summary>Combines loaded coverage packs under a new cache identity and shared cold lookup counters.
        /// When packs overlap, the first compatible row wins.</summary>
        public static DynamicGlyphMaskSource Combine(params DynamicGlyphMaskSource[] sources)
        {
            ArgumentNullException.ThrowIfNull(sources);
            if (sources.Length is 0 or > MaximumCombinedPacks)
                throw new ArgumentOutOfRangeException(nameof(sources));
            var packs = new List<DynamicGlyphMaskSource>();
            var bytes = 0;
            foreach (var source in sources)
            {
                if (source == null) throw new ArgumentException("A combined mask source cannot contain null.", nameof(sources));
                if (source._packs == null) Add(source);
                else foreach (var pack in source._packs) Add(pack);
            }
            return new DynamicGlyphMaskSource(packs.ToArray());

            void Add(DynamicGlyphMaskSource pack)
            {
                bytes += pack._bytes.Length;
                if (packs.Count == MaximumCombinedPacks || bytes > MaximumCombinedBytes)
                    throw new ArgumentException("The combined mask source exceeds the pack or byte limit.", nameof(sources));
                packs.Add(pack);
            }
        }

        internal long SourceId { get; }

        /// <summary>Returns cumulative cold atlas hit and fallback counts for this source.</summary>
        public DynamicGlyphMaskDiagnostics Diagnostics => new(Interlocked.Read(ref _hits), Interlocked.Read(ref _fallbacks));

        /// <summary>Validates and snapshots an in-memory FORMAGM1 pack. Failure leaves the caller free to use normal glyph rasterization.</summary>
        public static bool TryLoad(ReadOnlySpan<byte> data, out DynamicGlyphMaskSource source, out string diagnostic)
        {
            source = null;
            diagnostic = null;
            if (data.Length < HeaderBytes || data.Length > MaximumPackBytes)
                return Fail("The glyph mask pack size is outside the supported range.", out diagnostic);

            var snapshot = data.ToArray();
            ReadOnlySpan<byte> bytes = snapshot;
            if (!bytes[..8].SequenceEqual("FORMAGM1"u8) || ReadU16(bytes, 8) != 1 || ReadU16(bytes, 10) != HeaderBytes)
                return Fail("The glyph mask pack header or version is invalid.", out diagnostic);

            var faceIndex = ReadU16(bytes, 12);
            var axisCount = ReadU16(bytes, 14);
            var physicalSize64 = ReadU32(bytes, 16);
            var rowCount = ReadU32(bytes, 20);
            var hinting = (UIFontHinting)bytes[56];
            if (faceIndex >= 256 || axisCount > MaximumAxes || physicalSize64 is < 64 or > 256 * 64 ||
                rowCount is 0 or > MaximumRows || bytes[57..HeaderBytes].IndexOfAnyExcept((byte)0) >= 0 ||
                bytes[56] > (byte)UIFontHinting.Light)
                return Fail("The glyph mask pack bucket is invalid.", out diagnostic);

            var tableStart = HeaderBytes + axisCount * AxisBytes;
            var payload = tableStart + (int)rowCount * RowBytes;
            if (payload > bytes.Length)
                return Fail("The glyph mask pack table is truncated.", out diagnostic);

            var axes = new UIFontVariationCoordinate[axisCount];
            for (var index = 0; index < axes.Length; index++)
            {
                var offset = HeaderBytes + index * AxisBytes;
                var tagBytes = bytes.Slice(offset, 4);
                foreach (var character in tagBytes)
                    if (character is < 0x20 or > 0x7e)
                        return Fail("The glyph mask pack axis tag is invalid.", out diagnostic);
                var tag = Encoding.ASCII.GetString(tagBytes);
                var value = BitConverter.Int32BitsToSingle((int)ReadU32(bytes, offset + 4));
                if (!float.IsFinite(value) || (index != 0 && string.CompareOrdinal(axes[index - 1].Tag, tag) >= 0))
                    return Fail("The glyph mask pack axes must have finite values and unique ascending tags.", out diagnostic);
                axes[index] = new UIFontVariationCoordinate(tag, value);
            }

            var rows = new Row[(int)rowCount];
            long previousKey = -1;
            for (var index = 0; index < rows.Length; index++)
            {
                var offset = tableStart + index * RowBytes;
                var glyphId = ReadU32(bytes, offset);
                var phase = bytes[offset + 4];
                var verticalOffset64 = unchecked((sbyte)bytes[offset + 5]);
                var bearingX = ReadI16(bytes, offset + 8);
                var bearingY = ReadI16(bytes, offset + 10);
                var width = ReadU16(bytes, offset + 12);
                var height = ReadU16(bytes, offset + 14);
                var key = MakeKey(glyphId, phase, verticalOffset64);
                if (glyphId > ushort.MaxValue || phase > 3 || verticalOffset64 is < -32 or > 32 ||
                    ReadU16(bytes, offset + 6) != 0 || key <= previousKey ||
                    Math.Abs((int)bearingX) > MaximumMaskDimension || Math.Abs((int)bearingY) > MaximumMaskDimension ||
                    width is 0 or > MaximumMaskDimension || height is 0 or > MaximumMaskDimension ||
                    (int)width * height > MaximumMaskPixels)
                    return Fail("The glyph mask pack row, bounds, or ordering is invalid.", out diagnostic);

                var count = width * height;
                if (ReadU32(bytes, offset + 16) != (uint)payload || ReadU32(bytes, offset + 20) != (uint)count ||
                    count > bytes.Length - payload)
                    return Fail("The glyph mask pack payload is truncated or noncontiguous.", out diagnostic);
                rows[index] = new Row(key, bearingX, bearingY, width, height, payload);
                previousKey = key;
                payload += count;
            }

            if (payload != bytes.Length)
                return Fail("The glyph mask pack contains trailing data.", out diagnostic);

            source = new DynamicGlyphMaskSource(
                snapshot, Convert.ToHexString(bytes.Slice(24, 32)), faceIndex, axes, (int)physicalSize64, hinting, rows);
            return true;
        }

        internal bool MatchesFace(string fontSha256, int faceIndex, IReadOnlyList<UIFontVariationCoordinate> axes)
        {
            if (!string.Equals(_fontSha256, fontSha256, StringComparison.Ordinal) ||
                _faceIndex != faceIndex || axes.Count != _axes.Length)
                return false;
            for (var i = 0; i < axes.Count; i++)
                if (axes[i].Tag != _axes[i].Tag ||
                    BitConverter.SingleToInt32Bits(axes[i].Value) != BitConverter.SingleToInt32Bits(_axes[i].Value))
                    return false;
            return true;
        }

        internal UIFontGlyphBitmap TryGetBitmap(UIFont font, DynamicGlyphKey request, int availableWidth, int availableHeight)
        {
            UIFontGlyphBitmap bitmap = null;
            if (!request.FilteredSyntheticBold)
            {
                if (_packs == null) bitmap = FindBitmap(font, request, availableWidth, availableHeight);
                else foreach (var pack in _packs)
                {
                    bitmap = pack.FindBitmap(font, request, availableWidth, availableHeight);
                    if (bitmap != null) break;
                }
            }
            if (bitmap == null) Interlocked.Increment(ref _fallbacks);
            else Interlocked.Increment(ref _hits);
            return bitmap;
        }

        private UIFontGlyphBitmap FindBitmap(UIFont font, DynamicGlyphKey request, int availableWidth, int availableHeight)
        {
            if (request.PhysicalSize != _physicalSize64 || request.Hinting != _hinting ||
                Find(MakeKey(request.GlyphId, request.SeedPhase, request.VerticalRasterOffset64)) is not { } row ||
                row.Width > availableWidth || row.Height > availableHeight ||
                !font.TryGetSeededGlyphAdvance(this, request.GlyphId, out var advance)) return null;

            var pixels = _bytes.AsSpan(row.Payload, row.Width * row.Height).ToArray();
            return new UIFontGlyphBitmap(request.GlyphId, row.Width, row.Height, row.BearingX, row.BearingY, advance, pixels);
        }

        private Row? Find(long key)
        {
            var lower = 0;
            var upper = _rows.Length - 1;
            while (lower <= upper)
            {
                var middle = (lower + upper) / 2;
                var row = _rows[middle];
                if (row.Key == key) return row;
                if (row.Key < key) lower = middle + 1;
                else upper = middle - 1;
            }
            return null;
        }

        private static bool Fail(string message, out string diagnostic)
        {
            diagnostic = message;
            return false;
        }

        private static long MakeKey(uint glyph, byte phase, sbyte verticalOffset64) =>
            ((long)glyph << 16) | ((long)phase << 8) | (uint)(verticalOffset64 + 128);

        private static short ReadI16(ReadOnlySpan<byte> bytes, int offset) =>
            BinaryPrimitives.ReadInt16LittleEndian(bytes[offset..]);
        private static ushort ReadU16(ReadOnlySpan<byte> bytes, int offset) =>
            BinaryPrimitives.ReadUInt16LittleEndian(bytes[offset..]);
        private static uint ReadU32(ReadOnlySpan<byte> bytes, int offset) =>
            BinaryPrimitives.ReadUInt32LittleEndian(bytes[offset..]);

        private readonly record struct Row(long Key, short BearingX, short BearingY, ushort Width, ushort Height, int Payload);
    }
}
