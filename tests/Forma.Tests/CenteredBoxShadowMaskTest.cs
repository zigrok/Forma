// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Microsoft.Xna.Framework;

namespace Forma.Tests;

public sealed class CenteredBoxShadowMaskTest
{
    private static readonly CenteredBoxShadowGeometry Example = new(new Point(27, 34), new Vector2(11, 11),
        new Vector2(5, 12), new CornerRadius(2), 1, 7);

    [Test]
    public void BakedCoverageMatchesTheLiveKernelAndOwnsItsPixels()
    {
        var packed = CenteredBoxShadowMask.Bake(Example);
        Assert.That(CenteredBoxShadowMask.TryLoad(packed, out var mask), Is.True);
        packed.AsSpan().Clear();
        var expected = CssCenteredShadowRaster.CreateMask(27, 34, Example.ShapeOrigin, Example.ShapeSize, Example.Corners,
            Example.Scale, Example.BlurRadius, inside: 256, includeFillCoverage: true);
        var actual = mask.FindCoverage(Example);
        Assert.Multiple(() =>
        {
            Assert.That(actual, Is.EqualTo(expected));
            Assert.That(actual, Is.SameAs(mask.FindCoverage(Example)));
            Assert.That(actual.Any(value => (value & 255) > 0 && value >> 8 == 0), Is.True);
            Assert.That(actual.Any(value => value >> 8 is > 0 and < 255), Is.True);
            Assert.That(actual.Any(value => value >> 8 == 255), Is.True);
        });
    }

    [Test]
    public void AnyDifferentRasterInputFallsBackToLiveCoverage()
    {
        Assert.That(CenteredBoxShadowMask.TryLoad(CenteredBoxShadowMask.Bake(Example), out var mask), Is.True);
        CenteredBoxShadowGeometry[] mismatches =
        [
            Example with { TileSize = new Point(28, 34) },
            Example with { ShapeOrigin = new Vector2(11, 11.25f) },
            Example with { ShapeSize = new Vector2(6, 12) },
            Example with { Corners = new CornerRadius(3) },
            Example with { Scale = 1.25f },
            Example with { BlurRadius = 8 },
        ];
        foreach (var geometry in mismatches)
            Assert.That(mask.FindCoverage(geometry), Is.Null, geometry.ToString());
    }

    [TestCase(0, 0)]
    [TestCase(8, 2)]
    [TestCase(12, 0)]
    [TestCase(19, 127)]
    [TestCase(56, 1)]
    public void InvalidHeadersAreRejected(int index, byte replacement)
    {
        var bytes = CenteredBoxShadowMask.Bake(Example);
        bytes[index] = replacement;
        Assert.That(CenteredBoxShadowMask.TryLoad(bytes, out var mask), Is.False);
        Assert.That(mask, Is.Null);
    }

    [Test]
    public void IncompleteAndOversizeAssetsAreRejected()
    {
        var bytes = CenteredBoxShadowMask.Bake(Example);
        var withTrailingByte = new byte[bytes.Length + 1];
        bytes.CopyTo(withTrailingByte, 0);
        Assert.Multiple(() =>
        {
            Assert.That(CenteredBoxShadowMask.TryLoad(bytes.AsSpan(0, bytes.Length - 1), out _), Is.False);
            Assert.That(CenteredBoxShadowMask.TryLoad(withTrailingByte, out _), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => CenteredBoxShadowMask.Bake(Example with { TileSize = new Point(256, 256) }));
        });
    }
}
