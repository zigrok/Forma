// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using Microsoft.Xna.Framework;

namespace Forma.Tests;

internal sealed class FractionalBorderPaintCacheTest
{
    private static readonly FractionalBorderPaint.PaintKey Countdown = new(
        new Vector2(.68f, .64f), new Vector2(102.63f, 129.12f), 1, new Thickness(1),
        new CornerRadius(6), new CornerRadius(5), Color.SkyBlue, new Color(9, 21, 36, 237));

    [Test]
    public void RepeatedChromeReusesTheMeshWithoutAllocatingMoreVertices()
    {
        var cache = new FractionalBorderPaint.MeshCache();
        var mesh = cache.GetOrCreate(Countdown);
        Assert.That(mesh, Is.Not.Empty);
        Assert.That(cache.GetOrCreate(Countdown), Is.SameAs(mesh));

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1024; i++)
            cache.GetOrCreate(Countdown);
        Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(1024));
    }

    [Test]
    public void ChangingPaintAllocatesOnlyTheFinishedVertexArrayAfterWarmup()
    {
        var cache = new FractionalBorderPaint.MeshCache();
        var first = cache.GetOrCreate(Countdown);
        var snapshot = first.Clone();
        var moved = Countdown with { Size = Countdown.Size + new Vector2(4, 0) };
        var before = GC.GetAllocatedBytesForCurrentThread();
        var mesh = cache.GetOrCreate(moved);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.That(allocated, Is.LessThan(mesh.Length * 16L + 1024));
        Assert.That(mesh, Is.Not.SameAs(first));
        Assert.That(first, Is.EqualTo(snapshot));
        Assert.That(mesh, Is.EqualTo(new FractionalBorderPaint.MeshCache().GetOrCreate(moved)));
    }

    [Test]
    public void SubpixelPhaseScaleAndPaintChangesUseDifferentMeshes()
    {
        var cache = new FractionalBorderPaint.MeshCache();
        var mesh = cache.GetOrCreate(Countdown);

        Assert.That(cache.GetOrCreate(Countdown with { Origin = new Vector2(.125f, .75f) }), Is.Not.SameAs(mesh));
        Assert.That(cache.GetOrCreate(Countdown with { Scale = 1.25f }), Is.Not.SameAs(mesh));
        Assert.That(cache.GetOrCreate(Countdown with { Fill = Color.Cyan }), Is.Not.SameAs(mesh));
        Assert.That(cache.GetOrCreate(Countdown), Is.SameAs(mesh));
    }

    [Test]
    public void CacheEvictsOldPaintsAndRebuildsTheirExactVertices()
    {
        var cache = new FractionalBorderPaint.MeshCache();
        var mesh = cache.GetOrCreate(Countdown);
        for (var i = 1; i <= FractionalBorderPaint.MeshCache.MaximumEntries; i++)
            cache.GetOrCreate(Countdown with { Fill = new Color(i, 0, 0) });

        var rebuilt = cache.GetOrCreate(Countdown);
        Assert.That(rebuilt, Is.Not.SameAs(mesh));
        Assert.That(rebuilt, Is.EqualTo(mesh));
    }
}
