// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using NUnit.Framework;

namespace Forma.Tests
{
    public sealed class RadialMeterTest
    {
        [TestCase(0, 0)]
        [TestCase(20, 0)]
        [TestCase(70, .5f)]
        [TestCase(120, 1)]
        [TestCase(140, 1)]
        public void NeedleUsesTheClampedRange(float speed, float ratio)
        {
            var meter = new RadialMeter { Minimum = 20, Maximum = 120, Value = speed };

            Assert.That(meter.Ratio, Is.EqualTo(ratio));
            Assert.That(meter.NeedleAngleRadians, Is.EqualTo(MathF.PI * (1 + ratio)).Within(.0001f));
            Assert.That(meter.AccessibilityRole, Is.EqualTo(AccessibilityRole.ProgressBar));
            Assert.That(meter.IsHitTestVisible, Is.False);
        }

        [Test]
        public void TelemetryNotifiesWithoutChangingItsMeasuredSize()
        {
            var meter = new RadialMeter { Maximum = 120 };
            var changes = new List<string>();
            meter.PropertyChanged += (_, args) => changes.Add(args.PropertyName);
            var originalSize = meter.GetMinimumSize();

            meter.Value = 60;
            meter.Value = 60;
            meter.Value = 100;

            Assert.That(changes, Is.EqualTo(new[] { "Value", "Value" }));
            Assert.That(meter.GetMinimumSize(), Is.EqualTo(originalSize));
            Assert.That(() => meter.Value = float.NaN, Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(meter.Value, Is.EqualTo(100));
        }
    }
}
