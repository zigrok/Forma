// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Microsoft.Xna.Framework;

namespace Forma.Tests
{
    [TestFixture]
    public sealed class LabelTextFitTest
    {
        private static Label CreateLabel(UIFontFace face, string text, Vector2 size, Action<Label> configure = null)
        {
            var label = new Label { Text = text, UIFont = new DynamicUIFont(face, 16), Padding = new Thickness(0), Size = size };
            configure?.Invoke(label);
            return label;
        }

        private static UIFontFace Face() => UIFontFace.FromProjectFile(TestContext.CurrentContext.TestDirectory, "Fonts/Inter_Regular.ttf");

        [Test]
        public void LabelCanUseTheSameTrackingAndHeightInMeasurementAndRendering()
        {
            using var face = Face();
            var label = CreateLabel(face, "HERO", new Vector2(300, 80));
            var natural = label.TextFit.Measured;

            label.LetterSpacing = 2;
            label.LineHeightMultiplier = 1.5f;

            Assert.That(label.TextFit.Measured.X, Is.EqualTo(natural.X + 6).Within(.01f));
            Assert.That(label.TextFit.Measured.Y, Is.EqualTo(natural.Y * 1.5f).Within(.01f));
        }

        [TestCase("1.25", 20, 30)]
        [TestCase("1.25em", 20, 30)]
        [TestCase("125%", 20, 30)]
        [TestCase("20px", 20, 20)]
        public void ExplicitCssLineHeightUsesTheResolvedFontSizeOrAnExactLength(string css, float firstHeight, float secondHeight)
        {
            using var face = Face();
            var label = CreateLabel(face, "First\nSecond", new Vector2(300, 100));
            Assert.That(CssLineHeight.TryParse(css, out var height), Is.True);
            label.CssLineHeight = height;

            Assert.That(label.TextFit.Measured.Y, Is.EqualTo(firstHeight * 2).Within(.01f));
            Assert.That(label.GetCharacterBounds(6).Top, Is.EqualTo(firstHeight).Within(1));
            label.UIFont = new DynamicUIFont(face, 24);
            Assert.That(label.GetMinimumSize().Y, Is.EqualTo(secondHeight * 2).Within(.01f));
            Assert.That(label.GetCharacterBounds(6).Top, Is.EqualTo(secondHeight).Within(1));
        }

        [Test]
        public void TabularNumbersRequestEqualDigitAdvancesWithoutLosingOtherFeatures()
        {
            using var face = Face();
            var label = CreateLabel(face, "111", new Vector2(300, 80));
            label.SetOpenTypeFeatures(new[] { new UIFontOpenTypeFeature("kern"), new UIFontOpenTypeFeature("pnum") });
            label.TabularNumbers = true;

            var width = label.TextFit.Measured.X;
            label.Text = "888";

            Assert.That(label.TextFit.Measured.X, Is.EqualTo(width).Within(.01f));
            Assert.That(label.GetLayoutFeatures(label.EffectiveUIFont).Select(feature => feature.Tag),
                Is.EqualTo(new[] { "kern", "tnum" }));
        }

        [Test]
        public void TrackedLabelsWrapWithinTheAssignedWidth()
        {
            using var face = Face();
            var label = CreateLabel(face, "Wrap shaped glyphs inside the assigned width.", new Vector2(115, 300),
                item => { item.Autowrap = true; item.LetterSpacing = 2; });

            Assert.That(label.TextFit.Fit, Is.EqualTo(LabelTextFit.Wrapped));
            Assert.That(label.TextFit.Measured.X, Is.LessThanOrEqualTo(115f));
        }

        [Test]
        public void JoinedArabicKeepsNaturalTracking()
        {
            using var face = UIFontFace.FromProjectFile(TestContext.CurrentContext.TestDirectory, "Fonts/NotoSansArabic_Variable.ttf");
            var label = CreateLabel(face, "مرحبا 12", new Vector2(200, 80));
            var natural = label.TextFit.Measured;
            label.LetterSpacing = 3;
            Assert.That(label.TextFit.Measured, Is.EqualTo(natural));
        }

        [Test]
        public void ShortText_InARoomyBox_Fits()
        {
            using var face = Face();
            var info = CreateLabel(face, "Save", new Vector2(200, 40)).TextFit;

            Assert.Multiple(() =>
            {
                Assert.That(info.Fit, Is.EqualTo(LabelTextFit.Fits));
                Assert.That(info.Measured.X, Is.GreaterThan(0).And.LessThan(info.Available.X));
                Assert.That(info.Overflow, Is.EqualTo(Vector2.Zero));
            });
        }

        [Test]
        public void LongText_WithoutWrapOrTrimming_IsClipped_AndReportsTheOverflow()
        {
            using var face = Face();
            var info = CreateLabel(face, "Auto-place Spawn Points and everything else", new Vector2(80, 40)).TextFit;

            Assert.Multiple(() =>
            {
                Assert.That(info.Fit, Is.EqualTo(LabelTextFit.Clipped));
                Assert.That(info.Overflow.X, Is.GreaterThan(0));
            });
        }

        [Test]
        public void LongText_WithAnEllipsisBehavior_IsEllipsized()
        {
            using var face = Face();
            var info = CreateLabel(face, "Auto-place Spawn Points and everything else", new Vector2(80, 40), l => l.TextOverrunBehavior = LabelTextOverrunBehavior.Ellipsis).TextFit;

            Assert.That(info.Fit, Is.EqualTo(LabelTextFit.Ellipsized));
        }

        [Test]
        public void LongText_WithAutowrap_IsWrapped_WhenTheLinesFit_AndClipped_WhenTheyDoNot()
        {
            using var face = Face();
            const string text = "Select an object in the map or the list to edit it.";

            var roomy = CreateLabel(face, text, new Vector2(120, 200), l => l.Autowrap = true).TextFit;
            var short_ = CreateLabel(face, text, new Vector2(120, 20), l => l.Autowrap = true).TextFit;

            Assert.Multiple(() =>
            {
                Assert.That(roomy.Fit, Is.EqualTo(LabelTextFit.Wrapped));
                Assert.That(short_.Fit, Is.EqualTo(LabelTextFit.Clipped));
                Assert.That(short_.Overflow.Y, Is.GreaterThan(0));
            });
        }

        [Test]
        public void Padding_ReducesTheAvailableArea()
        {
            using var face = Face();
            var info = CreateLabel(face, "Save", new Vector2(100, 40), l => l.Padding = new Thickness(10, 4, 10, 4)).TextFit;

            Assert.That(info.Available, Is.EqualTo(new Vector2(80, 32)));
        }

        [Test]
        public void EmptyText_Fits()
        {
            using var face = Face();

            Assert.That(CreateLabel(face, string.Empty, new Vector2(10, 10)).TextFit.Fit, Is.EqualTo(LabelTextFit.Fits));
        }
    }
}
