// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Forma.Tests;

public sealed class DynamicGlyphMaskSourceTest
{
    private const int HeaderBytes = 64;
    private const int RowStart = HeaderBytes + 8;
    private const int PayloadStart = RowStart + 24;
    private static readonly byte[] MaskPixels = [19, 0, 40, 255, 131, 128];
    private static string FontPath => Path.Combine(TestContext.CurrentContext.TestDirectory, "Fonts", "Exo2-Variable.ttf");

    [Test]
    public void ColdAtlasUsesAnExactMaskAndSnapshotsCallerOwnedBytes()
    {
        using var face = UIFontFace.FromMemory(File.ReadAllBytes(FontPath));
        var font = Font(face, 400);
        var glyph = face.GetGlyphId('A');
        var pack = Pack(glyph);
        Assert.That(DynamicGlyphMaskSource.TryLoad(pack, out var source, out var diagnostic), Is.True, diagnostic);
        pack.AsSpan(PayloadStart).Clear();

        var options = new DynamicGlyphCacheOptions(32, 32, 1, 1);
        var atlas = new DynamicGlyphAtlasStore(options);
        var key = Key(font, glyph, source);
        var fallbackKey = Key(font, glyph, null);
        Assert.That(key, Is.Not.EqualTo(fallbackKey));
        var originalLayout = font.CreateLayout("Aé", new TextLayoutOptions());

        atlas.BeginFrame();
        var entry = atlas.GetOrAddResolved(key, () => DynamicGlyphCache.ResolveColdGlyph(font, 1, key, source, options));
        Assert.That(atlas.GetOrAdd(key, () => throw new InvalidOperationException("Atlas lookup missed.")), Is.SameAs(entry));
        atlas.EndFrame();
        Assert.That(entry.PageIndex, Is.Zero);
        var atlasPixels = atlas.GetPagePixels(entry.PageIndex).Span;
        var seeded = new byte[MaskPixels.Length];
        for (var row = 0; row < entry.Bounds.Height; row++)
            atlasPixels.Slice((entry.Bounds.Y + row) * options.PageWidth + entry.Bounds.X, entry.Bounds.Width)
                .CopyTo(seeded.AsSpan(row * entry.Bounds.Width));
        var nextLayout = font.CreateLayout("Aé", new TextLayoutOptions());

        Assert.Multiple(() =>
        {
            Assert.That(seeded, Is.EqualTo(MaskPixels));
            Assert.That(entry.BearingX, Is.EqualTo(-2));
            Assert.That(entry.BearingY, Is.EqualTo(3));
            Assert.That(entry.AdvanceX, Is.EqualTo(face.GetGlyphMetrics(glyph, 11, font.VariationCoordinates).AdvanceX));
            Assert.That(nextLayout.Size, Is.EqualTo(originalLayout.Size));
            Assert.That(nextLayout.VisibleGlyphs.Select(glyph => glyph.Position), Is.EqualTo(originalLayout.VisibleGlyphs.Select(glyph => glyph.Position)));
            Assert.That(source.Diagnostics, Is.EqualTo(new DynamicGlyphMaskDiagnostics(1, 0)));
        });
    }

    [TestCase("invalid-size")]
    [TestCase("invalid-bearing")]
    [TestCase("overlap")]
    [TestCase("length")]
    [TestCase("reserved")]
    [TestCase("nonfinite-axis")]
    [TestCase("truncated")]
    [TestCase("trailing")]
    public void MalformedPackFallsBackToTheUnseededOutline(string corruption)
    {
        using var face = UIFontFace.FromMemory(File.ReadAllBytes(FontPath));
        var font = Font(face, 400);
        var glyph = face.GetGlyphId('A');
        var pack = Pack(glyph);
        switch (corruption)
        {
            case "invalid-size": U16(pack, RowStart + 12, 513); break;
            case "invalid-bearing": I16(pack, RowStart + 8, -513); break;
            case "overlap": U32(pack, RowStart + 16, RowStart); break;
            case "length": U32(pack, RowStart + 20, 7); break;
            case "reserved": pack[RowStart + 6] = 1; break;
            case "nonfinite-axis": U32(pack, HeaderBytes + 4, 0x7f800000); break;
            case "truncated": Array.Resize(ref pack, pack.Length - 1); break;
            case "trailing": Array.Resize(ref pack, pack.Length + 1); break;
        }

        Assert.That(DynamicGlyphMaskSource.TryLoad(pack, out var source, out var diagnostic), Is.False);
        Assert.That(source, Is.Null);
        Assert.That(diagnostic, Is.Not.Empty);
        var key = Key(font, glyph, source);
        AssertBitmapEqual(font.RasterizeGlyphAtPhase(glyph, 1, 1),
            DynamicGlyphCache.ResolveColdGlyph(font, 1, key, source, new DynamicGlyphCacheOptions()).Bitmap);
    }

    [TestCase("glyph")]
    [TestCase("size")]
    [TestCase("phase")]
    [TestCase("vertical")]
    [TestCase("weight")]
    [TestCase("hinting")]
    [TestCase("font-hash")]
    [TestCase("face-index")]
    [TestCase("page-bounds")]
    public void MissingOrIncompatibleCoverageUsesTheOrdinaryRaster(string miss)
    {
        using var face = UIFontFace.FromMemory(File.ReadAllBytes(FontPath));
        var font = Font(face, miss == "weight" ? 700 : 400,
            miss == "hinting" ? UIFontHinting.Auto : UIFontHinting.None);
        var defaultGlyph = face.GetGlyphId('A');
        var glyph = miss == "glyph" ? face.GetGlyphId('é') : defaultGlyph;
        var pack = Pack(defaultGlyph);
        var size64 = miss == "size" ? 12 * 64 : 11 * 64;
        var scale = size64 / (64f * font.Size);
        var phase = (byte)(miss == "phase" ? 2 : 1);
        var vertical = (sbyte)(miss == "vertical" ? 16 : 0);
        if (miss == "font-hash") pack[24] ^= 0x80;
        if (miss == "face-index") U16(pack, 12, 1);
        Assert.That(DynamicGlyphMaskSource.TryLoad(pack, out var source, out var diagnostic), Is.True, diagnostic);

        var key = Key(font, glyph, source, size64, phase, vertical);
        var page = miss == "page-bounds" ? new DynamicGlyphCacheOptions(4, 4, 1, 1) : new DynamicGlyphCacheOptions();
        var actual = DynamicGlyphCache.ResolveColdGlyph(font, scale, key, source, page);

        AssertBitmapEqual(font.RasterizeGlyphAtPhase(glyph, scale, phase, verticalRasterOffset64: vertical), actual.Bitmap);
        Assert.That(source.Diagnostics, Is.EqualTo(new DynamicGlyphMaskDiagnostics(0, 1)));
    }

    [TestCase(3.125f, 3, 0, 3, 1)]
    [TestCase(3.625f, 3, 2, 3, 3)]
    [TestCase(-.375f, -1, 2, -1, 3)]
    public void AttachingMasksSelectsHalfUpQuarterTies(float x, int legacyAnchor, int legacyPhase, int seedAnchor, int seedPhase)
    {
        using var face = UIFontFace.FromMemory(File.ReadAllBytes(FontPath));
        var font = Font(face, 400);
        Assert.That(DynamicGlyphMaskSource.TryLoad(Pack(face.GetGlyphId('A')), out var source, out var diagnostic), Is.True, diagnostic);
        var normal = new DynamicGlyphRasterOptions(subpixelPositioning: true) { UseFixedPointSubpixelOrigin = true };
        var seed = normal with { MaskSource = source };
        Assert.Multiple(() =>
        {
            var outline = UIRenderContext.GetHorizontalGlyphPlacement(font, x, 1, normal);
            var attached = UIRenderContext.GetHorizontalGlyphPlacement(font, x, 1, seed);
            var optedIn = UIRenderContext.GetHorizontalGlyphPlacement(font, x, 1, normal with { UseHalfUpSubpixelTies = true });
            Assert.That((outline.OutlineAnchor, outline.OutlinePhase), Is.EqualTo(((float)legacyAnchor, (byte)legacyPhase)));
            Assert.That((attached.OutlineAnchor, attached.OutlinePhase), Is.EqualTo((outline.OutlineAnchor, outline.OutlinePhase)));
            Assert.That((attached.SeedAnchor, attached.SeedPhase), Is.EqualTo(((float)seedAnchor, (byte)seedPhase)));
            Assert.That((optedIn.OutlineAnchor, optedIn.OutlinePhase), Is.EqualTo((attached.SeedAnchor, attached.SeedPhase)));
        });
    }

    [Test]
    public void CombinedPacksShareCountersAcrossFontBuckets()
    {
        using var face = UIFontFace.FromMemory(File.ReadAllBytes(FontPath));
        var glyph = face.GetGlyphId('A');
        var regular = Font(face, 400);
        var bold = Font(face, 700);
        var regularPack = Load(Pack(glyph));
        var boldPack = Load(Pack(glyph, weight: 700));
        var input = new[] { regularPack, boldPack };
        var group = DynamicGlyphMaskSource.Combine(DynamicGlyphMaskSource.Combine(input));
        input[0] = null;
        var cacheOptions = new DynamicGlyphCacheOptions(32, 32, 1, 1);
        var regularCoverage = DynamicGlyphCache.ResolveColdGlyph(regular, 1, Key(regular, glyph, group), group, cacheOptions);
        var boldCoverage = DynamicGlyphCache.ResolveColdGlyph(bold, 1, Key(bold, glyph, group), group, cacheOptions);
        var absent = DynamicGlyphCache.ResolveColdGlyph(bold, 1, Key(bold, face.GetGlyphId('é'), group), group, cacheOptions);
        Assert.Multiple(() =>
        {
            Assert.That(group.SourceId, Is.Not.EqualTo(regularPack.SourceId));
            Assert.That(group.SourceId, Is.Not.EqualTo(boldPack.SourceId));
            Assert.That(regularCoverage.IsSeeded, Is.True);
            Assert.That(boldCoverage.IsSeeded, Is.True);
            Assert.That(absent.IsSeeded, Is.False);
            Assert.That(group.Diagnostics, Is.EqualTo(new DynamicGlyphMaskDiagnostics(2, 1)));
            Assert.That(regularPack.Diagnostics, Is.EqualTo(new DynamicGlyphMaskDiagnostics(0, 0)));
            Assert.That(boldPack.Diagnostics, Is.EqualTo(new DynamicGlyphMaskDiagnostics(0, 0)));
        });
    }

    [Test]
    public void CombinedSourcesRejectExcessFlattenedPacksAndNullInputs()
    {
        var pack = Load(Pack(1));
        var maximum = DynamicGlyphMaskSource.Combine(Enumerable.Repeat(pack, DynamicGlyphMaskSource.MaximumCombinedPacks).ToArray());
        Assert.Throws<ArgumentException>(() => DynamicGlyphMaskSource.Combine(maximum, pack));
        Assert.Throws<ArgumentException>(() => DynamicGlyphMaskSource.Combine(pack, null));
        Assert.Throws<ArgumentOutOfRangeException>(() => DynamicGlyphMaskSource.Combine());
    }

    [TestCase(false, 0)]
    [TestCase(true, 3)]
    public void SeedAndFallbackKeepIndependentPhasePlacementAndGamma(bool subpixel, int outlinePhase)
    {
        using var face = UIFontFace.FromMemory(File.ReadAllBytes(FontPath));
        var font = Font(face, 400);
        var glyph = face.GetGlyphId('A');
        var source = Load(Pack(glyph, phase: 3));
        var options = new DynamicGlyphRasterOptions(subpixelPositioning: subpixel, coverageGamma: 2)
            { MaskSource = source, UseFixedPointSubpixelOrigin = true };
        var placement = UIRenderContext.GetHorizontalGlyphPlacement(font, 4.6875f, 1, options);
        var cache = new DynamicGlyphCacheOptions(32, 32, 1, 1);
        var atlas = new DynamicGlyphAtlasStore(cache);
        var key = new DynamicGlyphKey(font.Identity, glyph, 11 * 64, font.Hinting, placement.OutlinePhase, 2,
            maskSourceId: source.SourceId, seedPhase: placement.SeedPhase);
        var missKey = new DynamicGlyphKey(font.Identity, glyph, 11 * 64, font.Hinting, placement.OutlinePhase, 2,
            maskSourceId: source.SourceId, seedPhase: 2);
        var outline = font.RasterizeGlyphAtPhase(glyph, 1, (byte)outlinePhase);
        var expected = outline.Pixels.ToArray().Select(a => (byte)MathF.Round(MathF.Pow(a / 255f, 2) * 255)).ToArray();

        atlas.BeginFrame();
        var seeded = atlas.GetOrAddResolved(key, () => DynamicGlyphCache.ResolveColdGlyph(font, 1, key, source, cache));
        var missing = atlas.GetOrAddResolved(missKey, () => DynamicGlyphCache.ResolveColdGlyph(font, 1, missKey, source, cache));
        atlas.EndFrame();
        Assert.Multiple(() =>
        {
            Assert.That(placement.OutlinePhase, Is.EqualTo(outlinePhase));
            Assert.That(placement.SeedPhase, Is.EqualTo(3));
            Assert.That(seeded.UsesSeededCoverage, Is.True);
            Assert.That(missing.UsesSeededCoverage, Is.False);
            Assert.That(placement.GetAnchor(seeded.UsesSeededCoverage), Is.EqualTo(4f));
            Assert.That(placement.GetAnchor(missing.UsesSeededCoverage), Is.EqualTo(subpixel ? 4f : 4.6875f));
            Assert.That(ReadAtlas(atlas, seeded, cache.PageWidth), Is.EqualTo(MaskPixels));
            Assert.That(ReadAtlas(atlas, missing, cache.PageWidth), Is.EqualTo(expected));
            Assert.That(source.Diagnostics, Is.EqualTo(new DynamicGlyphMaskDiagnostics(1, 1)));
        });
    }

    private static byte[] ReadAtlas(DynamicGlyphAtlasStore atlas, DynamicGlyphAtlasEntry entry, int pageWidth)
    {
        var atlasPixels = atlas.GetPagePixels(entry.PageIndex).Span;
        var bytes = new byte[entry.Bounds.Width * entry.Bounds.Height];
        for (var row = 0; row < entry.Bounds.Height; row++)
            atlasPixels.Slice((entry.Bounds.Y + row) * pageWidth + entry.Bounds.X, entry.Bounds.Width)
                .CopyTo(bytes.AsSpan(row * entry.Bounds.Width));
        return bytes;
    }

    private static DynamicGlyphMaskSource Load(byte[] bytes)
    {
        Assert.That(DynamicGlyphMaskSource.TryLoad(bytes, out var result, out var diagnostic), Is.True, diagnostic);
        return result;
    }

    private static DynamicUIFont Font(UIFontFace face, float weight, UIFontHinting hint = UIFontHinting.None) =>
        new DynamicUIFont(face, 11, hint, [new UIFontVariationCoordinate("wght", weight)]);

    private static DynamicGlyphKey Key(DynamicUIFont font, uint glyph, DynamicGlyphMaskSource source,
        int size64 = 11 * 64, byte phase = 1, sbyte vertical = 0) =>
        new DynamicGlyphKey(font.Identity, glyph, size64, font.Hinting, phase,
            verticalRasterOffset64: vertical, maskSourceId: source?.SourceId ?? 0);

    private static void AssertBitmapEqual(UIFontGlyphBitmap expected, UIFontGlyphBitmap actual)
    {
        Assert.Multiple(() =>
        {
            Assert.That(actual.GlyphId, Is.EqualTo(expected.GlyphId));
            Assert.That(actual.Width, Is.EqualTo(expected.Width));
            Assert.That(actual.Height, Is.EqualTo(expected.Height));
            Assert.That(actual.BearingX, Is.EqualTo(expected.BearingX));
            Assert.That(actual.BearingY, Is.EqualTo(expected.BearingY));
            Assert.That(actual.AdvanceX, Is.EqualTo(expected.AdvanceX));
            Assert.That(actual.Pixels.ToArray(), Is.EqualTo(expected.Pixels.ToArray()));
        });
    }

    private static byte[] Pack(uint glyph, float weight = 400, byte phase = 1)
    {
        var bytes = new byte[PayloadStart + MaskPixels.Length];
        "FORMAGM1"u8.CopyTo(bytes.AsSpan());
        U16(bytes, 8, 1);
        U16(bytes, 10, HeaderBytes);
        U16(bytes, 14, 1);
        U32(bytes, 16, 11 * 64);
        U32(bytes, 20, 1);
        SHA256.HashData(File.ReadAllBytes(FontPath)).CopyTo(bytes, 24);
        bytes[56] = (byte)UIFontHinting.None;
        "wght"u8.CopyTo(bytes.AsSpan(HeaderBytes));
        U32(bytes, HeaderBytes + 4, (uint)BitConverter.SingleToInt32Bits(weight));
        U32(bytes, RowStart, glyph);
        bytes[RowStart + 4] = phase;
        I16(bytes, RowStart + 8, -2);
        I16(bytes, RowStart + 10, 3);
        U16(bytes, RowStart + 12, 2);
        U16(bytes, RowStart + 14, 3);
        U32(bytes, RowStart + 16, PayloadStart);
        U32(bytes, RowStart + 20, (uint)MaskPixels.Length);
        MaskPixels.CopyTo(bytes, PayloadStart);
        return bytes;
    }

    private static void I16(byte[] bytes, int offset, short value) =>
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), value);
    private static void U16(byte[] bytes, int offset, ushort value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset), value);
    private static void U32(byte[] bytes, int offset, uint value) =>
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(offset), value);
}
