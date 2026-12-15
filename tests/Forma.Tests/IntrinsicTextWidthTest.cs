// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

namespace Forma.Tests;

public sealed class IntrinsicTextWidthTest
{
    [TestCase("Turn", 22.484375f, 22.46875f)]
    [TestCase("Brake", 28.625f, 28.578125f)]
    [TestCase("Boost", 29.109375f, 29.09375f)]
    [TestCase("Pause", 30.25f, 30.234375f)]
    [TestCase("Scores", 33.484375f, 33.46875f)]
    public void IntrinsicWidthsRoundOnceAtTheLayoutGrid(string text, float intrinsic, float ordinary)
    {
        using var face = UIFontFace.FromProjectFile(TestContext.CurrentContext.TestDirectory, "Fonts/Exo2-Variable.ttf");
        var font = new DynamicUIFont(face, 11, UIFontHinting.Light, [new UIFontVariationCoordinate("wght", 400)]);
        var layout = TextMetrics.Layout(font, text);
        Assert.Multiple(() =>
        {
            Assert.That(TextMetrics.MeasureIntrinsicWidth(font, text), Is.EqualTo(intrinsic));
            Assert.That(TextMetrics.MeasureIntrinsicWidth(font, text), Is.EqualTo(intrinsic));
            Assert.That(TextMetrics.Measure(font, text).X, Is.EqualTo(ordinary));
            Assert.That(TextMetrics.Layout(font, text), Is.SameAs(layout));
        });
    }

    [Test]
    public void IntrinsicWidthUsesTheWidestUnwrappedLineAndExistingFontFeatures()
    {
        using var face = UIFontFace.FromProjectFile(TestContext.CurrentContext.TestDirectory, "Fonts/Exo2-Variable.ttf");
        var font = new DynamicUIFont(face, 11, UIFontHinting.Light, [new UIFontVariationCoordinate("wght", 400)]);
        var digits = font.ApplyThemeDefaults(11, UIFontHinting.Light, [new UIFontOpenTypeFeature("tnum", 1)]);
        Assert.Multiple(() =>
        {
            Assert.That(TextMetrics.MeasureIntrinsicWidth(font, ""), Is.Zero);
            Assert.That(TextMetrics.MeasureIntrinsicWidth(font, "Turn\nBrake"), Is.EqualTo(28.625f));
            Assert.That(TextMetrics.MeasureIntrinsicWidth(digits, "111"), Is.EqualTo(TextMetrics.MeasureIntrinsicWidth(digits, "888")));
        });
    }
}
