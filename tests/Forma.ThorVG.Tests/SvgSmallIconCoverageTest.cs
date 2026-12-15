// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Linq;
using System.Text;

namespace Forma.Tests;

public sealed class SvgSmallIconCoverageTest
{
    private const string Icon = "<path fill='#C58' fill-rule='evenodd' d='M15 6H49Q59 6 59 16V48Q59 58 49 58H15Q5 58 5 48V16Q5 6 15 6Z M18.4 25.1H45.6V38.6H18.4Z'/>";

    [Test]
    public void OptInKeepsSvgBytesAndCachesCoverageSeparately()
    {
        SvgThorvgBackendDefaults.Verify();
        var source = Create(Icon);
        var preferred = source.WithSmallIconCoverage();
        using var store = new SvgRasterAtlasStore(new SvgRasterCacheOptions(128, 128, 1, 1));
        store.BeginFrame();
        var stock = store.GetOrAdd(source, 23, 23);
        var sampled = store.GetOrAdd(preferred, 23, 23);
        var hit = store.GetOrAdd(preferred, 23, 23);
        var stockBytes = Read(store, stock);
        var sampledBytes = Read(store, sampled);
        Assert.Multiple(() =>
        {
            Assert.That(sampled, Is.Not.SameAs(stock));
            Assert.That(sampled, Is.SameAs(hit));
            Assert.That(sampledBytes, Is.Not.EqualTo(stockBytes));
            Assert.That(sampledBytes[(11 * 23 + 11) * 4 + 3], Is.Zero, "The path's even-odd gap remains transparent.");
            Assert.That(sampledBytes[(8 * 23 + 8) * 4 + 3], Is.EqualTo(255));
            Assert.That(sampledBytes[(8 * 23 + 8) * 4], Is.EqualTo(204));
            Assert.That(preferred.ContentIdentity, Is.EqualTo(source.ContentIdentity));
            Assert.That(preferred, Is.Not.EqualTo(source));
            Assert.That(preferred.WithSmallIconCoverage(), Is.SameAs(preferred));
        });
        store.MarkAllPagesDirty();
        Assert.That(Read(store, store.GetOrAdd(preferred, 23, 23)), Is.EqualTo(sampledBytes));
        store.EndFrame();
    }

    [TestCase(23, 24, Icon)]
    [TestCase(15, 15, Icon)]
    [TestCase(33, 33, Icon)]
    [TestCase(23, 23, "<g transform='translate(3 0)'>" + Icon + "</g>")]
    [TestCase(23, 23, "<path d='M5 5H50V50Z' fill='#fff' fill-opacity='.5'/>")]
    [TestCase(23, 23, "<rect width='58' height='58' stroke='#fff' />")]
    public void UncertifiedDimensionsAndComplexMarkupUseTheOrdinaryRaster(int width, int height, string contents)
    {
        SvgThorvgBackendDefaults.Verify();
        var source = Create(contents);
        var preferred = source.WithSmallIconCoverage();
        Assert.That(SvgSmallIconCoverage.TryPrepare(source, width, height, out _), Is.False);
        using var store = new SvgRasterAtlasStore(new SvgRasterCacheOptions(128, 128, 1, 1));
        store.BeginFrame();
        Assert.That(Read(store, store.GetOrAdd(preferred, width, height)), Is.EqualTo(Read(store, store.GetOrAdd(source, width, height))));
        store.EndFrame();
    }

    private static SvgImageSource Create(string contents) => SvgImageSource.FromMemory(Encoding.UTF8.GetBytes(
        $"<svg xmlns='http://www.w3.org/2000/svg' width='64' height='64' viewBox='0 0 64 64'>{contents}</svg>"));

    private static byte[] Read(SvgRasterAtlasStore store, SvgRasterAtlasEntry entry)
    {
        var bounds = entry.Bounds;
        var atlas = store.GetPagePixels(entry.PageIndex).Span;
        var result = new byte[bounds.Width * bounds.Height * 4];
        for (var row = 0; row < bounds.Height; row++)
            atlas.Slice(((bounds.Y + row) * 128 + bounds.X) * 4, bounds.Width * 4)
                .CopyTo(result.AsSpan(row * bounds.Width * 4));
        return result;
    }
}
