// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Microsoft.Xna.Framework;

namespace Forma.Tests
{
    [TestFixture]
    public sealed class DynamicGlyphAtlasTests
    {
        [Test]
        public void AllocatorPlacesPaddedRectanglesDeterministicallyAtEdges()
        {
            var allocator = new GlyphRectangleAllocator(16, 16);

            Assert.That(allocator.TryAllocate(6, 6, 1, out var first), Is.True);
            Assert.That(allocator.TryAllocate(6, 6, 1, out var second), Is.True);
            Assert.That(allocator.TryAllocate(14, 6, 1, out var third), Is.True);

            Assert.Multiple(() =>
            {
                Assert.That(first, Is.EqualTo(new Rectangle(1, 1, 6, 6)));
                Assert.That(second, Is.EqualTo(new Rectangle(9, 1, 6, 6)));
                Assert.That(third, Is.EqualTo(new Rectangle(1, 9, 14, 6)));
                Assert.That(allocator.UsedArea, Is.EqualTo(256));
                Assert.That(allocator.TryAllocate(1, 1, 0, out _), Is.False);
            });
        }

        [Test]
        public void AllocatorRejectsOversizedAndFragmentedRequests()
        {
            var allocator = new GlyphRectangleAllocator(10, 10);
            Assert.That(allocator.TryAllocate(6, 6, 0, out _), Is.True);
            Assert.That(allocator.TryAllocate(4, 4, 0, out _), Is.True);
            Assert.That(allocator.TryAllocate(7, 5, 0, out _), Is.False);
            Assert.That(allocator.TryAllocate(11, 1, 0, out _), Is.False);
        }

        [Test]
        public void ResetRestoresInitialPlacementAndZeroArea()
        {
            var allocator = new GlyphRectangleAllocator(16, 16);
            Assert.That(allocator.TryAllocate(4, 5, 2, out var first), Is.True);
            allocator.Reset();
            Assert.That(allocator.TryAllocate(4, 5, 2, out var afterReset), Is.True);
            Assert.Multiple(() =>
            {
                Assert.That(afterReset, Is.EqualTo(first));
                Assert.That(allocator.UsedArea, Is.EqualTo(72));
            });
        }

        [Test]
        public void ZeroAreaGlyphDoesNotConsumeAtlasSpace()
        {
            var allocator = new GlyphRectangleAllocator(4, 4);
            Assert.That(allocator.TryAllocate(0, 0, 1, out var empty), Is.True);
            Assert.That(empty, Is.EqualTo(Rectangle.Empty));
            Assert.That(allocator.UsedArea, Is.Zero);
        }

        [TestCase(1f, 14f, 1f)]
        [TestCase(1.854f, 14f, 26f / 14f)]
        [TestCase(2f, 14f, 2f)]
        public void DynamicGlyphsRasterizeAtWholePhysicalPixelSizeAndDrawOneToOne(float displayScale, float fontSize, float expectedRasterScale)
        {
            var baseline = new Vector2(10.25f, 20.75f);
            var rasterScale = UIRenderContext.GetDynamicGlyphRasterScale(displayScale, fontSize);
            var position = UIRenderContext.GetDynamicGlyphPosition(baseline, 2, 9, displayScale);

            Assert.Multiple(() =>
            {
                Assert.That(rasterScale, Is.EqualTo(expectedRasterScale).Within(0.0001f));
                Assert.That(fontSize * rasterScale, Is.EqualTo(MathF.Round(fontSize * rasterScale)).Within(0.0001f));
                Assert.That((position.X - 2 / displayScale) * displayScale, Is.EqualTo(MathF.Round(baseline.X * displayScale)).Within(0.001f));
                Assert.That((position.Y + 9 / displayScale) * displayScale, Is.EqualTo(MathF.Round(baseline.Y * displayScale)).Within(0.001f));
            });
        }

        [TestCase(1f, 21.6f, 22f)]
        [TestCase(1.25f, 21.6f, 27f)]
        [TestCase(1.3f, 21.6f, 28f)]
        public void FractionalRasterSizeIsOptInAndUsesThePhysicalDisplayScale(float displayScale, float fontSize, float wholeSize)
        {
            var stock = UIRenderContext.GetDynamicGlyphRasterScale(displayScale, fontSize);
            var fractional = UIRenderContext.GetDynamicGlyphRasterScale(displayScale, fontSize, useFractionalPixelSize: true);

            Assert.Multiple(() =>
            {
                Assert.That(stock * fontSize, Is.EqualTo(wholeSize).Within(0.0001f));
                Assert.That(fractional * fontSize, Is.EqualTo(displayScale * fontSize).Within(0.0001f));
            });
        }

        [TestCase(1.0666667f, 342, 46, 366, 50)]
        [TestCase(1.8527778f, 342, 46, 634, 86)]
        [TestCase(1f, 342, 46, 342, 46)]
        public void CapturedLayersAreCompositedAtTheirOwnPixelSize(float displayScale, int logicalWidth, int logicalHeight, int physicalWidth, int physicalHeight)
        {
            var physical = new Rectangle(20, 18, physicalWidth, physicalHeight);
            var destination = UIRenderContext.GetCapturedDestination(physical, Point.Zero, new Vector2(450, 331), displayScale);

            Assert.Multiple(() =>
            {
                Assert.That(destination.Z * displayScale, Is.EqualTo(physicalWidth).Within(0.001f));
                Assert.That(destination.W * displayScale, Is.EqualTo(physicalHeight).Within(0.001f));
                Assert.That((destination.X - 450) * displayScale, Is.EqualTo(20).Within(0.001f));
                Assert.That((destination.Y - 331) * displayScale, Is.EqualTo(18).Within(0.001f));
                Assert.That(MathF.Abs(destination.Z - logicalWidth), Is.LessThan(2f));
                Assert.That(MathF.Abs(destination.W - logicalHeight), Is.LessThan(2f));
            });
        }

        [Test]
        public void ClearReleasesPagesBetweenFramesAndAllowsDeterministicReuse()
        {
            var store = new DynamicGlyphAtlasStore(new DynamicGlyphCacheOptions(8, 8, 2, 1));
            store.BeginFrame();
            store.GetOrAdd(Key(1), () => Bitmap(1, 2, 2, 42));
            Assert.That(() => store.Clear(), Throws.InvalidOperationException);
            store.EndFrame();
            var missesBeforeClear = store.GetDiagnostics().Misses;

            store.Clear();
            var cleared = store.GetDiagnostics();
            store.BeginFrame();
            store.GetOrAdd(Key(1), () => Bitmap(1, 2, 2, 42));
            store.EndFrame();

            Assert.Multiple(() =>
            {
                Assert.That(cleared.PageCount, Is.Zero);
                Assert.That(cleared.GlyphCount, Is.Zero);
                Assert.That(cleared.Bytes, Is.Zero);
                Assert.That(cleared.Misses, Is.EqualTo(missesBeforeClear));
                Assert.That(store.GetDiagnostics().PageCount, Is.EqualTo(1));
                Assert.That(store.GetDiagnostics().Misses, Is.EqualTo(missesBeforeClear + 1));
            });
        }

        [Test]
        public void StoreBatchesDirtyPagesAndReusesWarmGlyphs()
        {
            var store = new DynamicGlyphAtlasStore(new DynamicGlyphCacheOptions(8, 8, 2, 1));
            var firstKey = Key(1);
            var secondKey = Key(2);
            var rasterizations = 0;
            store.BeginFrame();
            var first = store.GetOrAdd(firstKey, () => { rasterizations++; return Bitmap(1, 2, 2, 10); });
            var second = store.GetOrAdd(secondKey, () => { rasterizations++; return Bitmap(2, 2, 2, 20); });
            var warm = store.GetOrAdd(firstKey, () => { rasterizations++; return Bitmap(1, 2, 2, 30); });
            store.EndFrame();

            var diagnostics = store.GetDiagnostics();
            Assert.Multiple(() =>
            {
                Assert.That(warm, Is.SameAs(first));
                Assert.That(second.PageIndex, Is.EqualTo(first.PageIndex));
                Assert.That(rasterizations, Is.EqualTo(2));
                Assert.That(diagnostics.Misses, Is.EqualTo(2));
                Assert.That(diagnostics.Hits, Is.EqualTo(1));
                Assert.That(diagnostics.PendingUploads, Is.EqualTo(1));
                Assert.That(diagnostics.QueuedGlyphs, Is.EqualTo(2));
                Assert.That(diagnostics.RasterTime, Is.GreaterThan(TimeSpan.Zero));
            });

            store.MarkPageUploaded(first.PageIndex);
            Assert.That(store.GetDiagnostics().Uploads, Is.EqualTo(1));
            Assert.That(store.GetDiagnostics().PendingUploads, Is.Zero);
            Assert.That(store.GetDiagnostics().QueuedGlyphs, Is.Zero);
            Assert.That(store.GetDiagnostics().UploadBytes, Is.EqualTo(64));
        }

        [Test]
        public void IncrementalPageUploadsMatchFullCoverageInBothFormats()
        {
            const int side = 8;
            var wholePage = new Rectangle(0, 0, side, side);
            var store = new DynamicGlyphAtlasStore(new DynamicGlyphCacheOptions(side, side, 1, 1));
            var alphaTexture = new byte[side * side];
            var colorTexture = new Color[side * side];
            Array.Fill(alphaTexture, (byte)93);
            Array.Fill(colorTexture, Color.Magenta);

            store.BeginFrame();
            store.GetOrAdd(Key(1), () => Bitmap(1, 2, 2, 255));
            store.EndFrame();
            Upload(wholePage);

            store.BeginFrame();
            var a = store.GetOrAdd(Key(2), () => Bitmap(2, 2, 2, 41));
            var b = store.GetOrAdd(Key(3), () => Bitmap(3, 2, 2, 254));
            store.EndFrame();
            var dirty = Rectangle.Union(a.Bounds, b.Bounds);
            Assert.That(dirty, Is.Not.EqualTo(wholePage));
            Upload(dirty);
            Assert.That(store.GetDiagnostics().UploadBytes, Is.EqualTo(side * side + dirty.Width * dirty.Height));

            store.MarkAllPagesDirty();
            Array.Fill(alphaTexture, (byte)93);
            Array.Fill(colorTexture, Color.Magenta);
            Upload(wholePage);

            // A page eviction must erase the old glyphs and transparent padding, not
            // just update the new glyph's smaller content rectangle.
            store.BeginFrame();
            store.GetOrAdd(Key(4), () => Bitmap(4, 6, 6, 13));
            store.EndFrame();
            Assert.That(store.GetDiagnostics().Evictions, Is.EqualTo(3));
            Upload(wholePage);

            void Upload(Rectangle expected)
            {
                var region = store.GetDirtyBounds(0);
                Assert.That(region, Is.EqualTo(expected));
                var source = store.GetPagePixels(0).Span;
                var packedAlpha = new byte[region.Width * region.Height];
                var packedColor = new Color[packedAlpha.Length];
                DynamicGlyphCache.PackAlpha(source, side, region, packedAlpha);
                DynamicGlyphCache.PackColor(source, side, region, packedColor);
                for (var y = 0; y < region.Height; y++)
                {
                    var offset = (region.Y + y) * side + region.X;
                    Array.Copy(packedAlpha, y * region.Width, alphaTexture, offset, region.Width);
                    Array.Copy(packedColor, y * region.Width, colorTexture, offset, region.Width);
                }
                for (var i = 0; i < source.Length; i++)
                {
                    var coverage = source[i] == 255 ? (byte)254 : source[i];
                    Assert.That(alphaTexture[i], Is.EqualTo(coverage));
                    Assert.That(colorTexture[i], Is.EqualTo(new Color(coverage, coverage, coverage, coverage)));
                }
                store.MarkPageUploaded(0);
                Assert.That(store.GetDirtyBounds(0), Is.EqualTo(Rectangle.Empty));
            }
        }

        [Test]
        public void CanvasColorPackingPreservesOpaqueCoverageWithoutChangingStockPacking()
        {
            byte[] source = [42, 255, 254, 128, 0, 42, 0, 1, 255, 64];
            var bounds = new Rectangle(1, 0, 4, 2);
            var canvas = new Color[8];
            var stockColor = new Color[8];
            var stockAlpha = new byte[8];

            DynamicGlyphCache.PackColor(source, 5, bounds, canvas, preserveFullCoverage: true);
            DynamicGlyphCache.PackColor(source, 5, bounds, stockColor);
            DynamicGlyphCache.PackAlpha(source, 5, bounds, stockAlpha);

            byte[] full = [255, 254, 128, 0, 0, 1, 255, 64];
            byte[] stock = [254, 254, 128, 0, 0, 1, 254, 64];
            Assert.That(canvas, Is.EqualTo(full.Select(PremultipliedWhite)));
            Assert.That(stockColor, Is.EqualTo(stock.Select(PremultipliedWhite)));
            Assert.That(stockAlpha, Is.EqualTo(stock));

            static Color PremultipliedWhite(byte coverage) => new Color(coverage, coverage, coverage, coverage);
        }

        [Test]
        public void StoreResetMarksUploadedPagesPendingWithoutRerasterizingGlyphs()
        {
            var store = new DynamicGlyphAtlasStore(new DynamicGlyphCacheOptions(8, 8, 1, 1));
            var key = Key(1);
            var rasterizations = 0;
            store.BeginFrame();
            var original = store.GetOrAdd(key, () => { rasterizations++; return Bitmap(1, 2, 2, 42); });
            store.EndFrame();
            store.MarkPageUploaded(original.PageIndex);

            store.MarkAllPagesDirty();
            store.BeginFrame();
            var recovered = store.GetOrAdd(key, () => { rasterizations++; return Bitmap(1, 2, 2, 99); });
            store.EndFrame();

            Assert.Multiple(() =>
            {
                Assert.That(recovered, Is.SameAs(original));
                Assert.That(recovered.Uploaded, Is.False);
                Assert.That(rasterizations, Is.EqualTo(1));
                Assert.That(store.GetDiagnostics().PendingUploads, Is.EqualTo(1));
                Assert.That(store.GetPagePixels(original.PageIndex).Span[original.Bounds.Y * 8 + original.Bounds.X], Is.EqualTo(42));
            });
        }

        [Test]
        public void StoreEvictsOldestInactivePageButNeverCurrentFramePage()
        {
            var store = new DynamicGlyphAtlasStore(new DynamicGlyphCacheOptions(8, 8, 2, 1));
            var firstKey = Key(1);
            var secondKey = Key(2);
            var thirdKey = Key(3);
            store.BeginFrame();
            store.GetOrAdd(firstKey, () => Bitmap(1, 6, 6, 10));
            store.GetOrAdd(secondKey, () => Bitmap(2, 6, 6, 20));
            var deferred = store.GetOrAdd(thirdKey, () => Bitmap(3, 6, 6, 30));
            Assert.That(deferred.PageIndex, Is.EqualTo(-1));
            store.EndFrame();

            store.BeginFrame();
            store.GetOrAdd(secondKey, () => throw new AssertionException("Warm glyph must not rasterize."));
            store.GetOrAdd(thirdKey, () => Bitmap(3, 6, 6, 30));
            store.EndFrame();

            Assert.Multiple(() =>
            {
                Assert.That(store.Contains(firstKey), Is.False);
                Assert.That(store.Contains(secondKey), Is.True);
                Assert.That(store.Contains(thirdKey), Is.True);
                Assert.That(store.GetDiagnostics().Evictions, Is.EqualTo(1));
                Assert.That(store.GetDiagnostics().Failures, Is.EqualTo(1));
                Assert.That(store.GetDiagnostics().LastFailure, Does.Contain("every page is active"));
                Assert.That(store.GetDiagnostics().LastEviction, Does.Contain("least-recently-used"));
                Assert.That(store.GetDiagnostics().Bytes, Is.EqualTo(128));
            });
        }

        [Test]
        public void RandomizedGlyphChurnNeverExceedsConfiguredMemoryBudget()
        {
            const int pageSize = 16;
            const int maximumPages = 3;
            var store = new DynamicGlyphAtlasStore(new DynamicGlyphCacheOptions(pageSize, pageSize, maximumPages, 1));
            var random = new Random(1729);

            for (var frame = 0; frame < 2000; frame++)
            {
                var glyphId = (uint)random.Next(1, 257);
                var width = random.Next(1, 11);
                var height = random.Next(1, 11);
                store.BeginFrame();
                store.GetOrAdd(Key(glyphId), () => Bitmap(glyphId, width, height, (byte)glyphId));
                store.EndFrame();

                var diagnostics = store.GetDiagnostics();
                Assert.Multiple(() =>
                {
                    Assert.That(diagnostics.PageCount, Is.LessThanOrEqualTo(maximumPages));
                    Assert.That(diagnostics.Bytes, Is.LessThanOrEqualTo(pageSize * pageSize * maximumPages));
                    Assert.That(diagnostics.UsedArea, Is.LessThanOrEqualTo(diagnostics.Capacity));
                });
            }

            Assert.That(store.GetDiagnostics().Evictions, Is.GreaterThan(0));
        }

        [Test]
        public void DebugPagesAreCopiesAndOptionsEnforceMemoryBudget()
        {
            var store = new DynamicGlyphAtlasStore(new DynamicGlyphCacheOptions(8, 8, 1, 1));
            store.BeginFrame();
            var entry = store.GetOrAdd(Key(1), () => Bitmap(1, 2, 2, 77));
            store.EndFrame();
            var snapshot = store.GetDebugPages()[0];
            var original = snapshot.Pixels.Span[entry.Bounds.Y * snapshot.Width + entry.Bounds.X];
            var secondSnapshot = store.GetDebugPages()[0];

            Assert.Multiple(() =>
            {
                Assert.That(original, Is.EqualTo(77));
                Assert.That(secondSnapshot.Pixels.Span[entry.Bounds.Y * snapshot.Width + entry.Bounds.X], Is.EqualTo(77));
                Assert.That(() => new DynamicGlyphCacheOptions(2048, 2048, 9), Throws.TypeOf<ArgumentOutOfRangeException>());
                Assert.That(() => new DynamicGlyphCacheOptions(2049, 64, 1), Throws.TypeOf<ArgumentOutOfRangeException>());
            });
        }

        [TestCase(0)]
        [TestCase(-0.5f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void RasterOptionsRejectNonPositiveAndNonfiniteGamma(float gamma)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DynamicGlyphRasterOptions(coverageGamma: gamma));
        }

        [TestCase(82.62812f, 82f, 3, 82f, 2)]
        [TestCase(114.131244f, 114f, 1, 114f, 0)]
        [TestCase(-82.62812f, -83f, 1, -83f, 2)]
        [TestCase(0.373f, 0f, 1, 0f, 2)]
        [TestCase(114.138f, 114f, 1, 114f, 1)]
        public void FixedPointOriginResolvesQuarterPixelTiesAtFontPrecision(
            float origin, float ordinaryAnchor, int ordinaryPhase, float fixedPointAnchor, int fixedPointPhase)
        {
            Assert.Multiple(() =>
            {
                Assert.That(UIRenderContext.GetQuarterPixelPhase(origin, false), Is.EqualTo((ordinaryAnchor, (byte)ordinaryPhase)));
                Assert.That(UIRenderContext.GetQuarterPixelPhase(origin, true), Is.EqualTo((fixedPointAnchor, (byte)fixedPointPhase)));
            });
        }

        [Test]
        public void ExplicitLegacyRasterOptionsOverrideTheInheritedProfile()
        {
            var legacy = default(DynamicGlyphRasterOptions);
            var alternate = new DynamicGlyphRasterOptions(subpixelPositioning: true, coverageGamma: 0.4f);
            var parent = new Theme { DynamicGlyphRasterization = alternate };
            var child = new Theme { Parent = parent };
            Assert.That(legacy.CoverageGamma, Is.EqualTo(1));
            Assert.That(legacy.SubpixelPositioning, Is.False);
            Assert.That(legacy.UseFixedPointSubpixelOrigin, Is.False);
            Assert.That(legacy.UseFilteredSyntheticBold, Is.False);
            Assert.That(alternate with { UseFilteredSyntheticBold = true }, Is.Not.EqualTo(alternate));
            Assert.That(alternate with { UseFixedPointSubpixelOrigin = true }, Is.Not.EqualTo(alternate));
            Assert.That(new DynamicGlyphRasterOptions(coverageGamma: 1), Is.EqualTo(legacy));
            Assert.That(child.DynamicGlyphRasterization, Is.EqualTo(alternate));

            child.DynamicGlyphRasterization = legacy;
            Assert.That(child.DynamicGlyphRasterization, Is.EqualTo(legacy));
            Assert.That(parent.DynamicGlyphRasterization, Is.EqualTo(alternate));
        }

        [Test]
        public void PreciseCoverageUnionsOverlappingRectanglesWithoutChangingOtherOutlines()
        {
            using var face = UIFontFace.FromProjectFile(TestContext.CurrentContext.TestDirectory, "Fonts/OverlapProbe.ttf");
            var font = new DynamicUIFont(face, 34, UIFontHinting.None);
            var t = face.GetGlyphId('T');
            var regular = font.RasterizeGlyphAtPhase(t, 1, 0);
            var precise = font.RasterizeGlyphAtPhase(t, 1, 0, normalizeRectangularOverlaps: true);
            var restored = font.RasterizeGlyphAtPhase(t, 1, 0);
            var middle = regular.Width / 2;
            const int shoulder = 3;
            Assert.Multiple(() =>
            {
                Assert.That(regular.Pixels.Span[middle], Is.GreaterThan(regular.Pixels.Span[shoulder] + 50));
                Assert.That(precise.Pixels.Span[middle], Is.EqualTo(regular.Pixels.Span[shoulder]));
                Assert.That(precise.Pixels.Span[shoulder], Is.EqualTo(regular.Pixels.Span[shoulder]));
                Assert.That(precise.Width, Is.EqualTo(regular.Width));
                Assert.That(precise.Height, Is.EqualTo(regular.Height));
                Assert.That(precise.BearingX, Is.EqualTo(regular.BearingX));
                Assert.That(precise.BearingY, Is.EqualTo(regular.BearingY));
                Assert.That(precise.AdvanceX, Is.EqualTo(regular.AdvanceX));
                Assert.That(restored.Pixels.ToArray(), Is.EqualTo(regular.Pixels.ToArray()));
            });

            foreach (var control in "IUO")
            {
                var glyph = face.GetGlyphId(control);
                var before = font.RasterizeGlyphAtPhase(glyph, 1, 0);
                var after = font.RasterizeGlyphAtPhase(glyph, 1, 0, normalizeRectangularOverlaps: true);
                Assert.That(after.Pixels.ToArray(), Is.EqualTo(before.Pixels.ToArray()), control.ToString());
            }
        }

        [Test]
        public void AtlasSeparatesRasterPhasesAndGammaWithoutChangingTheSourceBitmap()
        {
            const int size = 18 * 64;
            var face = new UIFontIdentity("test", "face");
            var store = new DynamicGlyphAtlasStore(new DynamicGlyphCacheOptions(16, 16, 1, 1));
            var bitmap = new UIFontGlyphBitmap(1, 3, 1, 0, 1, 3, new byte[] { 0, 64, 255 });
            store.BeginFrame();
            var identityKey = new DynamicGlyphKey(face, 1, size, UIFontHinting.Default);
            var gammaKey = new DynamicGlyphKey(face, 1, size, UIFontHinting.Default, coverageGamma: 0.5f);
            var phaseKey = new DynamicGlyphKey(face, 1, size, UIFontHinting.Default, phase: 2, coverageGamma: 0.5f);
            var plain = store.GetOrAdd(identityKey, () => bitmap);
            var adjusted = store.GetOrAdd(gammaKey, () => bitmap);
            var phased = store.GetOrAdd(phaseKey, () => bitmap);
            var upKey = new DynamicGlyphKey(face, 1, size, UIFontHinting.Default, verticalRasterOffset64: -8);
            var downKey = new DynamicGlyphKey(face, 1, size, UIFontHinting.Default, verticalRasterOffset64: 8);
            var up = store.GetOrAdd(upKey, () => bitmap);
            var down = store.GetOrAdd(downKey, () => bitmap);

            Assert.That(store.GetOrAdd(gammaKey, () => throw new InvalidOperationException("Cache miss")), Is.SameAs(adjusted));
            store.EndFrame();
            Assert.Multiple(() =>
            {
                Assert.That(plain.Bounds, Is.Not.EqualTo(adjusted.Bounds));
                Assert.That(adjusted.Bounds, Is.Not.EqualTo(phased.Bounds));
                Assert.That(up.Bounds, Is.Not.EqualTo(plain.Bounds));
                Assert.That(down.Bounds, Is.Not.EqualTo(plain.Bounds));
                Assert.That(up.Bounds, Is.Not.EqualTo(down.Bounds));
                Assert.That(Read(plain), Is.EqualTo(new byte[] { 0, 64, 255 }));
                Assert.That(Read(adjusted), Is.EqualTo(new byte[] { 0, 128, 255 }));
                Assert.That(Read(phased), Is.EqualTo(new byte[] { 0, 128, 255 }));
                Assert.That(bitmap.Pixels.ToArray(), Is.EqualTo(new byte[] { 0, 64, 255 }));
            });

            byte[] Read(DynamicGlyphAtlasEntry entry) =>
                store.GetPagePixels(entry.PageIndex).Span.Slice(entry.Bounds.Y * 16 + entry.Bounds.X, 3).ToArray();
        }

        [TestCase('0', (byte)1)]
        [TestCase('4', (byte)3)]
        [TestCase('3', (byte)2)]
        public void FilteredSyntheticBoldPreservesAdvanceAndDoesNotChangeRegularGlyphs(char digit, byte phase)
        {
            using var face = UIFontFace.FromProjectFile(TestContext.CurrentContext.TestDirectory, "Fonts/Orbitron-Regular.ttf");
            var regular = new DynamicUIFont(face, 14, UIFontHinting.None);
            var bold = regular.WithSynthesis(UIFontSynthesis.Bold);
            var glyph = face.GetGlyphId(digit);
            var baseline = bold.RasterizeGlyphAtPhase(glyph, 1, phase);
            var ordinary = regular.RasterizeGlyphAtPhase(glyph, 1, phase);
            var filtered = bold.RasterizeGlyphAtPhase(glyph, 1, phase, filteredSyntheticBold: true);
            var regularOptIn = regular.RasterizeGlyphAtPhase(glyph, 1, phase, filteredSyntheticBold: true);
            var repeated = bold.RasterizeGlyphAtPhase(glyph, 1, phase);
            var filteredZeroPhase = bold.RasterizeGlyphAtPhase(glyph, 1, 0, filteredSyntheticBold: true);
            var filteredVertical = bold.RasterizeGlyphAtPhase(glyph, 1, phase, verticalRasterOffset64: 16, filteredSyntheticBold: true);

            Assert.Multiple(() =>
            {
                Assert.That(bold.SupportsFilteredSyntheticBold, Is.True);
                Assert.That(regular.SupportsFilteredSyntheticBold, Is.False);
                Assert.That(filtered.AdvanceX, Is.EqualTo(baseline.AdvanceX));
                Assert.That(filteredVertical.AdvanceX, Is.EqualTo(baseline.AdvanceX));
                Assert.That(filteredVertical.Pixels.ToArray(), Is.Not.EqualTo(filtered.Pixels.ToArray()));
                Assert.That(filtered.Height, Is.GreaterThan(0));
                Assert.That(filtered.Pixels.ToArray(), Has.Some.GreaterThan(0));
                Assert.That(filtered.Pixels.ToArray(), Is.Not.EqualTo(baseline.Pixels.ToArray()));
                Assert.That(filtered.Pixels.ToArray(), Is.Not.EqualTo(filteredZeroPhase.Pixels.ToArray()));
                Assert.That(regularOptIn.Pixels.ToArray(), Is.EqualTo(ordinary.Pixels.ToArray()));
                Assert.That(repeated.Pixels.ToArray(), Is.EqualTo(baseline.Pixels.ToArray()));
            });
        }

        [Test]
        public void FilteredSyntheticBoldHasAnIndependentAtlasEntry()
        {
            var identity = new UIFontIdentity("test", "synthetic bold");
            var key = new DynamicGlyphKey(identity, 1, 14 * 64, UIFontHinting.None);
            var filtered = new DynamicGlyphKey(identity, 1, 14 * 64, UIFontHinting.None, filteredSyntheticBold: true);
            var store = new DynamicGlyphAtlasStore(new DynamicGlyphCacheOptions(16, 16, 1, 1));
            var defaultMask = new UIFontGlyphBitmap(1, 2, 1, 0, 1, 3, new byte[] { 31, 215 });
            var filteredMask = new UIFontGlyphBitmap(1, 2, 1, 0, 1, 3, new byte[] { 45, 202 });

            store.BeginFrame();
            var ordinary = store.GetOrAdd(key, () => defaultMask);
            var alternate = store.GetOrAdd(filtered, () => filteredMask);
            var repeated = store.GetOrAdd(filtered, () => throw new InvalidOperationException("Cache miss"));
            store.EndFrame();

            Assert.Multiple(() =>
            {
                Assert.That(ordinary.Bounds, Is.Not.EqualTo(alternate.Bounds));
                Assert.That(repeated, Is.SameAs(alternate));
            });
        }

        [Test]
        public void RasterizingAFractionalOutlineLeavesTheNextWholePixelRasterUnchanged()
        {
            using var face = UIFontFace.FromProjectFile(TestContext.CurrentContext.TestDirectory, "Fonts/Inter_Regular.ttf");
            var font = new DynamicUIFont(face, 18);
            var glyph = face.GetGlyphId('A');
            var direct = face.RasterizeGlyph(glyph, 18);
            var zero = font.RasterizeGlyphAtPhase(glyph, 1, 0);
            var half = font.RasterizeGlyphAtPhase(glyph, 1, 2);
            var repeated = face.RasterizeGlyph(glyph, 18);

            Assert.Multiple(() =>
            {
                Assert.That(zero.Pixels.ToArray(), Is.EqualTo(direct.Pixels.ToArray()));
                Assert.That(half.Pixels.ToArray(), Is.Not.EqualTo(direct.Pixels.ToArray()));
                Assert.That(half.AdvanceX, Is.EqualTo(direct.AdvanceX));
                Assert.That(repeated.Pixels.ToArray(), Is.EqualTo(direct.Pixels.ToArray()));
                Assert.That(repeated.BearingX, Is.EqualTo(direct.BearingX));
            });
        }

        [TestCase(0.1171875f, 8)]
        [TestCase(-0.1171875f, -8)]
        [TestCase(0.5f, 32)]
        [TestCase(-0.5f, -32)]
        public void VerticalRasterOffsetUsesSignedSixtyFourthPixels(float pixels, int expected)
        {
            var options = new DynamicGlyphRasterOptions { VerticalRasterOffset = pixels };
            Assert.That(options.VerticalRasterOffset64, Is.EqualTo(expected));
            Assert.That(options.VerticalRasterOffset, Is.EqualTo(expected / 64f));
            Assert.That(options.SubpixelPositioning, Is.False);
            Assert.That(options with { VerticalRasterOffset = 0 }, Is.EqualTo(default(DynamicGlyphRasterOptions)));
        }

        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NaN)]
        [TestCase(-0.51f)]
        [TestCase(0.51f)]
        public void VerticalRasterOffsetRejectsInvalidPhysicalDistances(float pixels) =>
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new DynamicGlyphRasterOptions { VerticalRasterOffset = pixels });

        [TestCase(1)]
        [TestCase(2)]
        public void VerticalOutlineRasterMovesCoverageInPhysicalPixelsWithoutChangingAdvance(int scale)
        {
            using var face = UIFontFace.FromProjectFile(TestContext.CurrentContext.TestDirectory, "Fonts/Inter_Regular.ttf");
            var font = new DynamicUIFont(face, 24, UIFontHinting.None);
            var glyph = face.GetGlyphId('A');
            var plain = font.RasterizeGlyphAtPhase(glyph, scale, 2);
            var up = font.RasterizeGlyphAtPhase(glyph, scale, 2, verticalRasterOffset64: -16);
            var down = font.RasterizeGlyphAtPhase(glyph, scale, 2, verticalRasterOffset64: 16);
            var restored = font.RasterizeGlyphAtPhase(glyph, scale, 2);

            Assert.Multiple(() =>
            {
                Assert.That(VerticalCentroid(plain) - VerticalCentroid(up), Is.EqualTo(.25).Within(.05));
                Assert.That(VerticalCentroid(down) - VerticalCentroid(plain), Is.EqualTo(.25).Within(.05));
                Assert.That(up.AdvanceX, Is.EqualTo(plain.AdvanceX));
                Assert.That(down.AdvanceX, Is.EqualTo(plain.AdvanceX));
                Assert.That(restored.BearingY, Is.EqualTo(plain.BearingY));
                Assert.That(restored.Pixels.ToArray(), Is.EqualTo(plain.Pixels.ToArray()));
            });

            static double VerticalCentroid(UIFontGlyphBitmap bitmap)
            {
                var mass = 0;
                double weightedRows = 0;
                for (var index = 0; index < bitmap.Pixels.Length; index++)
                {
                    var alpha = bitmap.Pixels.Span[index];
                    mass += alpha;
                    weightedRows += (index / bitmap.Width - bitmap.BearingY) * alpha;
                }
                return weightedRows / mass;
            }
        }

        private static DynamicGlyphKey Key(uint glyphId) => new DynamicGlyphKey(new UIFontIdentity("test", "face"), glyphId, 1024, UIFontHinting.Default);

        private static UIFontGlyphBitmap Bitmap(uint glyphId, int width, int height, byte value)
        {
            var pixels = new byte[width * height];
            Array.Fill(pixels, value);
            return new UIFontGlyphBitmap(glyphId, width, height, 0, height, width, pixels);
        }
    }
}
