// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Microsoft.Xna.Framework;

namespace Forma.Tests;

public sealed class CanvasCommandListTest
{
    [Test]
    public void ConstructionRejectsUnbalancedDrawingState()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() => new CanvasCommandList(new CanvasCommand.Restore()));
            Assert.Throws<ArgumentException>(() => new CanvasCommandList(new CanvasCommand.Save()));
            Assert.DoesNotThrow(() => new CanvasCommandList(new CanvasCommand.Save(), new CanvasCommand.Restore()));
        });
    }

    [TestCase(float.NaN)]
    [TestCase(float.PositiveInfinity)]
    public void ConstructionRejectsNonfiniteAffineCoefficients(float invalid)
    {
        var transform = Matrix.Identity;
        transform.M21 = invalid;
        Assert.Throws<ArgumentException>(() => new CanvasCommandList(new CanvasCommand.SetTransform(transform)));
    }

    [Test]
    public void ConstructionRequiresCanonicalTwoDimensionalMatrices()
    {
        var transform = Matrix.Identity;
        transform.M14 = 1;
        Assert.Throws<ArgumentException>(() => new CanvasCommandList(new CanvasCommand.SetTransform(transform)));
    }
}
