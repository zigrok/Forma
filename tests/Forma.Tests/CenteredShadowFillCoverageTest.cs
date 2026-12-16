// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Microsoft.Xna.Framework;

namespace Forma.Tests;

public sealed class CenteredShadowFillCoverageTest
{
    [TestCase(4)]
    [TestCase(8)]
    public void CoverageMatchesEverySubpixelSample(int samples)
    {
        var shapes = new[]
        {
            (new Vector2(2, 3), new Vector2(8, 6), new CornerRadius(3), 1f),
            (new Vector2(-2.31f, 1.63f), new Vector2(13.5f, 6.25f), new CornerRadius(3, 2, 0, 6), 1.25f),
            (new Vector2(3.5f, 7.9f), new Vector2(0.25f, 0.65f), new CornerRadius(2), 2f),
            (new Vector2(2, 3), new Vector2(0, 6), new CornerRadius(2), 1f),
        };
        foreach (var (origin, size, corners, scale) in shapes)
        {
            var shape = new CssCenteredShadowRaster.RoundedCoverage(origin, size, corners, scale);
            for (var y = -1; y <= 11; y++)
            for (var x = -4; x <= 13; x++)
            {
                var covered = 0;
                for (var row = 0; row < samples; row++)
                for (var column = 0; column < samples; column++)
                {
                    if (shape.Contains(x + (column + .5f) / samples, y + (row + .5f) / samples))
                        covered++;
                }
                Assert.That(shape.PixelCoverage(x, y, samples), Is.EqualTo(covered / (float)(samples * samples)),
                    $"pixel ({x}, {y}), shape origin {origin}, size {size}");
            }
        }
    }

    [TestCase(1f, 0f)]
    [TestCase(1f, 0.5f)]
    [TestCase(2f, 0.25f)]
    public void FillOnlyMaskSharesCoverageWithTheCenteredShadowMask(float scale, float fractionalOffset)
    {
        const int width = 66;
        const int height = 72;
        var origin = new Vector2(23f + fractionalOffset, 23f + fractionalOffset);
        var size = new Vector2(5f, 12f) * scale;
        var corners = new CornerRadius(2f);
        var enabled = CssCenteredShadowRaster.CreateMask(width, height, origin, size, corners, scale,
            blur: 7f, inside: 256, includeFillCoverage: true);
        var disabled = CssCenteredShadowRaster.CreateFillMask(width, height, origin, size, corners, scale);

        Assert.Multiple(() =>
        {
            Assert.That(disabled, Is.EqualTo(enabled.Select(pixel => (ushort)(pixel & 0xff00)).ToArray()));
            Assert.That(disabled.Any(pixel => pixel is > 0 and < 0xff00), Is.True, "partial foreground corners");
            Assert.That(disabled.Any(pixel => pixel == 0xff00), Is.True, "opaque foreground core");
            Assert.That(enabled.Any(pixel => pixel is > 0 and < 0x100), Is.True, "exterior shadow signal");
        });
    }
}
