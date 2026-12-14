// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Linq;
using Microsoft.Xna.Framework;

namespace Forma.Tests;

public sealed class CssOuterShadowGeometryTest
{
    [Test]
    public void RoundedWptAdaptationPreservesBorderBoxesAndShadowGeometry()
    {
        var root = RoundedOuterShadowFixture.Load();
        using var ui = new UIContext { ViewportSize = new Vector2(RoundedOuterShadowFixture.Width, RoundedOuterShadowFixture.Height) };
        ui.Add(root);
        ui.Layout();

        Verify("Fourth", new Vector2(40, 40), 20, 5, 20, 16.5625f);
        Verify("Eighth", new Vector2(136, 36), 28, 2, 16, 7.28125f);

        void Verify(string name, Vector2 position, int size, int radius, int spread, float shadowRadius)
        {
            var border = root.FindName<Border>(name);
            var shadow = border.Shadows.Single();
            Assert.Multiple(() =>
            {
                Assert.That(border.GlobalPosition, Is.EqualTo(position), name);
                Assert.That(border.Size, Is.EqualTo(new Vector2(size)), name);
                Assert.That(border.CornerRadius, Is.EqualTo(new CornerRadius(radius)), name);
                Assert.That(shadow.Offset, Is.EqualTo(Vector2.Zero), name);
                Assert.That(shadow.BlurRadius, Is.Zero, name);
                Assert.That(shadow.SpreadRadius, Is.EqualTo(spread), name);
                Assert.That(shadow.Color, Is.EqualTo(Color.Black), name);
                Assert.That(shadow.ExcludeBorderBox, Is.True, name);
                Assert.That(Border.GetOuterShadowCornerRadius(border.CornerRadius, shadow.SpreadRadius,
                    shadow.ExcludeBorderBox && shadow.BlurRadius == 0), Is.EqualTo(new CornerRadius(shadowRadius)), name);
            });
        }
    }

    // Pinned WPT box-shadow-radius-000: once, twice, half, fourth and eighth.
    [TestCase(10, 10, 20)]
    [TestCase(10, 5, 15)]
    [TestCase(8, 16, 22)]
    [TestCase(5, 20, 16.5625f)]
    [TestCase(2, 16, 7.28125f)]
    [TestCase(0, 15, 0)]
    public void SharpCssOuterSpreadPreservesCornerSharpness(float radius, float spread, float expected)
    {
        var result = Border.GetOuterShadowCornerRadius(new CornerRadius(radius), spread, sharpKnockout: true);
        Assert.That(result, Is.EqualTo(new CornerRadius(expected)));
    }

    [Test]
    public void PositiveSpreadStillAddsToTheRadiusForTheExistingNonSharpPath()
    {
        var result = Border.GetOuterShadowCornerRadius(new CornerRadius(5), 20, sharpKnockout: false);
        Assert.That(result, Is.EqualTo(new CornerRadius(25)));
    }
}
