// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Microsoft.Xna.Framework;

namespace Forma.Tests;

public sealed class CenteredShadowFillCoverageTest
{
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
