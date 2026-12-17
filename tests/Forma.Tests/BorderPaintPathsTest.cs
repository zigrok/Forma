// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using Microsoft.Xna.Framework;

namespace Forma.Tests;

internal sealed class BorderPaintPathsTest
{
    [Test]
    public void RepeatedGradientPaintKeepsFrozenGeometryWithoutAllocating()
    {
        var paths = new Border.PaintPaths();
        var outer = GeometryPaths.Rectangle(new Vector2(420, 334), new CornerRadius(18));
        outer.Freeze();
        var stroke = new Thickness(1);
        var size = new Vector2(418, 332);
        var radius = new CornerRadius(17);
        var fill = paths.Get(outer, stroke, size, radius, false);
        Assert.That(fill.Ring, Is.Null);
        var first = paths.Get(outer, stroke, size, radius, true);
        Assert.That(first.Content, Is.SameAs(fill.Content));
        Assert.That(first.Content.IsFrozen && first.Ring.IsFrozen, Is.True);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1024; i++) paths.Get(outer, stroke, size, radius, true);
        Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(1024));
        Assert.That(paths.Get(outer, stroke, size, radius, true).Ring, Is.SameAs(first.Ring));
    }

    [Test]
    public void ChangingShapeOrEffectiveHairlineRebuildsBothContours()
    {
        var paths = new Border.PaintPaths();
        var size = new Vector2(80, 46);
        var radius = new CornerRadius(10);
        var outer = GeometryPaths.Rectangle(size, radius);
        outer.Freeze();
        var first = paths.Get(outer, new Thickness(1), size - new Vector2(2), new CornerRadius(9), true);
        var hairline = paths.Get(outer, new Thickness(.5f), size - Vector2.One, new CornerRadius(9.5f), true);
        var resized = GeometryPaths.Rectangle(size + Vector2.One, radius);
        resized.Freeze();
        var next = paths.Get(resized, new Thickness(.5f), size, new CornerRadius(9.5f), true);
        Assert.That(hairline.Content, Is.Not.SameAs(first.Content));
        Assert.That(hairline.Ring, Is.Not.SameAs(first.Ring));
        Assert.That(next.Content, Is.Not.SameAs(hairline.Content));
        Assert.That(next.Ring, Is.Not.SameAs(hairline.Ring));
    }
}
