// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Microsoft.Xna.Framework;
using System.Runtime.CompilerServices;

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

    [TestCase(float.NaN)]
    [TestCase(float.PositiveInfinity)]
    public void ConstructionRejectsNonfiniteRelativeTransforms(float invalid)
    {
        var transform = Matrix.Identity;
        transform.M41 = invalid;
        Assert.Throws<ArgumentException>(() => new CanvasCommandList(new CanvasCommand.TransformBy(transform)));
    }

    [Test]
    public void ConstructionRejectsNonAffineRelativeTransforms()
    {
        var transform = Matrix.Identity;
        transform.M14 = 1;
        Assert.Throws<ArgumentException>(() => new CanvasCommandList(new CanvasCommand.TransformBy(transform)));
    }

    [Test]
    public void ConstructionChecksRelativeTransformRangeAgainstRestoredState()
    {
        var magnify = new CanvasCommand.TransformBy(Matrix.CreateScale(float.MaxValue, 1, 1));
        var beforeSave = new CanvasCommand.SetTransform(Matrix.CreateScale(2, 1, 1));
        var inSavedScope = new CanvasCommand.SetTransform(Matrix.Identity);
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() => new CanvasCommandList(beforeSave, magnify));
            Assert.Throws<ArgumentException>(() => new CanvasCommandList(
                beforeSave, new CanvasCommand.Save(), inSavedScope, new CanvasCommand.Restore(), magnify));
            Assert.DoesNotThrow(() => new CanvasCommandList(
                beforeSave, new CanvasCommand.Save(), inSavedScope, magnify, new CanvasCommand.Restore()));
        });
    }

    // https://html.spec.whatwg.org/multipage/canvas.html#dom-canvasgradient-addcolorstop
    [Test]
    public void HorizontalGradientRetainsOutOfOrderStopsAndKeepsBothSidesOfARepeatedOffset()
    {
        var stops = new[]
        {
            new GradientStop(.75f, Color.Blue),
            new GradientStop(.5f, Color.Red),
            new GradientStop(.25f, Color.Red),
            new GradientStop(.5f, Color.Lime),
            new GradientStop(.625f, Color.Lime),
        };
        var command = new CanvasCommand.FillHorizontalGradientRect(new Rectangle(4, 6, 64, 12), stops);
        stops[1] = new GradientStop(.5f, Color.Yellow);

        var bands = command.Bands.ToArray();
        Assert.That(bands.Select(band => (band.Start, band.End, band.Paint.StartColor, band.Paint.EndColor)),
            Is.EqualTo(new[]
            {
                (0f, .25f, Color.Red, Color.Red),
                (.25f, .5f, Color.Red, Color.Red),
                (.5f, .625f, Color.Lime, Color.Lime),
                (.625f, .75f, Color.Lime, Color.Blue),
                (.75f, 1f, Color.Blue, Color.Blue),
            }));
        var midpoint = bands[3].Paint.Sample(new Vector2(.5f, .5f));
        Assert.That(midpoint.R, Is.Zero);
        Assert.That(midpoint.G, Is.InRange(127, 128));
        Assert.That(midpoint.B, Is.InRange(127, 128));
        Assert.That(midpoint.A, Is.EqualTo(255));
    }

    [Test]
    public void EndpointTiesAndAnInteriorTripleKeepOnlyTheVisibleSides()
    {
        var command = new CanvasCommand.FillHorizontalGradientRect(new Rectangle(8, 8, 64, 10),
        [
            new GradientStop(1, Color.Blue), new GradientStop(.5f, Color.Red),
            new GradientStop(0, Color.Yellow), new GradientStop(.5f, Color.White),
            new GradientStop(.5f, Color.Lime), new GradientStop(.875f, Color.Lime),
            new GradientStop(0, Color.Red), new GradientStop(.25f, Color.Red),
            new GradientStop(1, Color.Magenta),
        ]);

        Assert.That(command.Bands.ToArray().Select(band => (band.Start, band.End, band.Paint.StartColor, band.Paint.EndColor)),
            Is.EqualTo(new[]
            {
                (0f, .25f, Color.Red, Color.Red),
                (.25f, .5f, Color.Red, Color.Red),
                (.5f, .875f, Color.Lime, Color.Lime),
                (.875f, 1f, Color.Lime, Color.Blue),
            }));
    }

    [Test]
    public void HorizontalGradientWithOneStopPadsToBothRectangleEdges()
    {
        var command = new CanvasCommand.FillHorizontalGradientRect(new Rectangle(0, 0, 16, 8),
            [new GradientStop(.5f, Color.Red)]);

        Assert.That(command.Bands.ToArray().Select(band => (band.Start, band.End, band.Paint.StartColor, band.Paint.EndColor)),
            Is.EqualTo(new[] { (0f, .5f, Color.Red, Color.Red), (.5f, 1f, Color.Red, Color.Red) }));
    }

    [TestCase(-.01f)]
    [TestCase(1.01f)]
    [TestCase(-float.Epsilon)]
    [TestCase(1.0000001f)]
    [TestCase(float.NaN)]
    [TestCase(float.PositiveInfinity)]
    [TestCase(float.NegativeInfinity)]
    public void GradientStopRejectsAnInvalidOffset(float offset)
        => Assert.Throws<ArgumentOutOfRangeException>(() => new GradientStop(offset, Color.Red));

    [Test]
    public void HorizontalGradientRejectsEmptyPaintTranslucentStopsAndEmptyBounds()
    {
        var bounds = new Rectangle(0, 0, 16, 8);
        Assert.Throws<ArgumentException>(() => new CanvasCommand.FillHorizontalGradientRect(bounds, []));
        Assert.Throws<ArgumentException>(() => new CanvasCommand.FillHorizontalGradientRect(bounds,
            [new GradientStop(.5f, Color.Red), new GradientStop(.5f, Color.Transparent)]));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CanvasCommand.FillHorizontalGradientRect(Rectangle.Empty,
            [new GradientStop(.5f, Color.Red)]));
    }

    // https://html.spec.whatwg.org/multipage/canvas.html#shadows
    [Test]
    public void HardShadowOffsetsTransformedGeometryInCanvasCoordinates()
    {
        var fill = new CanvasCommand.FillOpaqueRectWithHardShadow(new Rectangle(6, 8, 8, 8), Color.Red, Color.Lime,
            new Vector2(6, -4));
        var transform = Matrix.CreateScale(2, 3, 1) * Matrix.CreateTranslation(8, 11, 0);
        var (source, shadow) = fill.GetTransforms(transform);

        Assert.That(Measure(source), Is.EqualTo((20f, 35f, 36f, 59f)));
        Assert.That(Measure(shadow), Is.EqualTo((26f, 31f, 42f, 55f)));

        (float Left, float Top, float Right, float Bottom) Measure(Matrix placement)
        {
            var contour = DrawingPathFlattener.Flatten(fill.Path, placement, .25f)[0];
            return (contour.Min(point => point.X), contour.Min(point => point.Y),
                contour.Max(point => point.X), contour.Max(point => point.Y));
        }
    }

    [Test]
    public void HardShadowRequiresOpaquePaintAndOmitsTheShadowAtAZeroOffset()
    {
        var rect = new Rectangle(4, 6, 8, 8);
        Assert.That(new CanvasCommand.FillOpaqueRectWithHardShadow(rect, Color.Red, Color.Lime, Vector2.Zero).CastsShadow,
            Is.False);
        Assert.Throws<ArgumentException>(() => new CanvasCommand.FillOpaqueRectWithHardShadow(rect, Color.Transparent, Color.Lime,
            Vector2.One));
        Assert.Throws<ArgumentException>(() => new CanvasCommand.FillOpaqueRectWithHardShadow(rect, Color.Red, Color.Transparent,
            Vector2.One));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CanvasCommand.FillOpaqueRectWithHardShadow(rect, Color.Red, Color.Lime,
            new Vector2(float.NaN, 2)));
    }

    [Test]
    public void ReplayAcceptsClippingButRejectsModifiedPaintForHardShadows()
    {
        var fill = new CanvasCommand.FillOpaqueRectWithHardShadow(new Rectangle(4, 6, 8, 8), Color.Red, Color.Lime,
            Vector2.One);
        // The collapsed transform keeps the accepted replay off the renderer.
        var list = new CanvasCommandList(new CanvasCommand.SetTransform(Matrix.CreateScale(0, 1, 1)), fill);
        var drawing = new DrawingContext((UIRenderContext)RuntimeHelpers.GetUninitializedObject(typeof(UIRenderContext)));
        drawing.Clip(fill.Path, Matrix.Identity);
        Assert.DoesNotThrow(() => list.Replay(drawing, Vector2.Zero));

        drawing.MultiplyOpacity(.5f);
        Assert.Throws<InvalidOperationException>(() => list.Replay(drawing, Vector2.Zero));
    }
}
