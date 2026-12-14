// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using NUnit.Framework;

namespace Forma.Tests
{
    public sealed class DrawingContextTest
    {
        // https://html.spec.whatwg.org/multipage/canvas.html#dom-context-2d-ellipse
        [TestCase(0, false)]
        [TestCase(0, true)]
        public void ZeroSweepStillStartsOrConnectsTheSubpath(double endAngle, bool counterclockwise)
        {
            var center = new Vector2(8, 12);
            var start = new Vector2(14, 12);
            var empty = new DrawingPath().Arc(center, 6, 0, endAngle, counterclockwise);
            Assert.That(empty.Commands.Select(command => (command.Kind, command.First)),
                Is.EqualTo(new[] { (DrawingPathCommandKind.Move, start) }));

            var initial = new Vector2(4, 4);
            var afterClose = new DrawingPath().MoveTo(initial).LineTo(new Vector2(14, 4)).Close()
                .Arc(center, 6, 0, endAngle, counterclockwise).LineTo(new Vector2(4, 12));
            Assert.That(afterClose.Commands.Skip(3).Select(command => (command.Kind, command.First)),
                Is.EqualTo(new[] { (DrawingPathCommandKind.Move, initial), (DrawingPathCommandKind.Line, start),
                    (DrawingPathCommandKind.Line, new Vector2(4, 12)) }));
        }

        [TestCase(Math.Tau, false)]
        [TestCase(Math.Tau * 2, false)]
        [TestCase(-Math.Tau, true)]
        [TestCase(-Math.Tau * 2, true)]
        [TestCase(-Math.Tau, false)]
        [TestCase(Math.Tau, true)]
        public void FullSweepReturnsToItsExactStartWithoutClosing(double endAngle, bool counterclockwise)
        {
            var path = new DrawingPath().Arc(new Vector2(16, 16), 8, 0, endAngle, counterclockwise);
            var closedSubpaths = new List<bool>();
            var contour = DrawingPathFlattener.Flatten(path, Matrix.Identity, .125f, closedSubpaths)[0];
            Assert.That(path.Commands.Skip(1).Select(command => command.Kind),
                Is.EqualTo(Enumerable.Repeat(DrawingPathCommandKind.Cubic, 4)));
            Assert.That(path.Commands[1].Third.Y, Is.EqualTo(counterclockwise ? 8f : 24f).Within(.001f));
            Assert.That(contour[0], Is.EqualTo(new Vector2(24, 16)));
            Assert.That(contour[^1], Is.EqualTo(contour[0]));
            Assert.That(closedSubpaths, Is.EqualTo(new[] { false }));
        }

        [Test]
        public void WrappedCounterclockwiseSectorReflectsWithItsConnector()
        {
            var center = new Vector2(12, 12);
            var path = new DrawingPath().MoveTo(center).Arc(center, 8, 0, Math.PI * 1.5, counterclockwise: true);
            var reflection = Matrix.CreateScale(-1, 1, 1) * Matrix.CreateTranslation(30, 0, 0);
            Assert.That(path.Commands[1].Kind, Is.EqualTo(DrawingPathCommandKind.Line));
            Assert.That(path.ContainsPoint(new Vector2(16, 9), Matrix.Identity), Is.True);
            Assert.That(path.ContainsPoint(new Vector2(16, 15), Matrix.Identity), Is.False);
            Assert.That(path.ContainsPoint(new Vector2(14, 9), reflection), Is.True);
            Assert.That(path.ContainsPoint(new Vector2(22, 9), reflection), Is.False);
        }

        [Test]
        public void CollapsedEllipseKeepsTheTurningPointAndZeroRadiusArcOnlyConnects()
        {
            var center = new Vector2(12, 12);
            var path = new DrawingPath().Ellipse(center, new Vector2(8, 0), Math.PI * .5, -Math.PI * .25, Math.PI * .25);
            Assert.That(path.Commands.Select(command => command.Kind),
                Is.EqualTo(new[] { DrawingPathCommandKind.Move, DrawingPathCommandKind.Line, DrawingPathCommandKind.Line }));
            Assert.That(path.Commands[1].First.X, Is.EqualTo(12).Within(.001f));
            Assert.That(path.Commands[1].First.Y, Is.EqualTo(20).Within(.001f));

            var point = new DrawingPath().MoveTo(Vector2.Zero).Arc(center, 0, 0, Math.Tau);
            Assert.That(point.Commands.Select(command => (command.Kind, command.First)),
                Is.EqualTo(new[] { (DrawingPathCommandKind.Move, Vector2.Zero), (DrawingPathCommandKind.Line, center) }));
        }

        [Test]
        public void InvalidAngleArgumentsDoNotModifyThePath()
        {
            var path = new DrawingPath().MoveTo(Vector2.One);
            Assert.DoesNotThrow(() => path.Arc(Vector2.Zero, -1, double.NaN, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => path.Arc(Vector2.Zero, -1, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => path.Ellipse(Vector2.Zero, new Vector2(4, -1), 0, 0, 1));
            Assert.That(path.Commands.Select(command => (command.Kind, command.First)),
                Is.EqualTo(new[] { (DrawingPathCommandKind.Move, Vector2.One) }));
        }

        // https://www.w3.org/TR/compositing-1/#porterduffcompositingoperators_dstout
        [Test]
        public void DestinationOutAttenuatesPremultipliedColorAndAlphaByTheSameFactor()
        {
            using var blend = UIRenderContext.CreateCanvasDestinationOutBlend();
            var source = new Color(0, 85, 0, 85);
            var destination = new Color(90, 60, 30, 120);
            var erased = Composite(source, destination);

            Assert.Multiple(() =>
            {
                Assert.That(blend.ColorBlendFunction, Is.EqualTo(BlendFunction.Add));
                Assert.That(blend.AlphaBlendFunction, Is.EqualTo(BlendFunction.Add));
                Assert.That(blend.ColorWriteChannels, Is.EqualTo(ColorWriteChannels.All));
                Assert.That(erased, Is.EqualTo(new Color(60, 40, 20, 80)));
                Assert.That(Composite(source, erased), Is.EqualTo(new Color(40, 27, 13, 53)));
                Assert.That(Composite(Color.Transparent, destination), Is.EqualTo(destination));
                Assert.That(Composite(Color.Lime, destination), Is.EqualTo(Color.Transparent));
                Assert.That(Composite(source, Color.Transparent), Is.EqualTo(Color.Transparent));
            });

            Color Composite(Color src, Color dst)
            {
                var sourceColor = Factor(blend.ColorSourceBlend, src.A);
                var destinationColor = Factor(blend.ColorDestinationBlend, src.A);
                var sourceAlpha = Factor(blend.AlphaSourceBlend, src.A);
                var destinationAlpha = Factor(blend.AlphaDestinationBlend, src.A);
                return new Color(
                    (int)Math.Round(src.R * sourceColor + dst.R * destinationColor),
                    (int)Math.Round(src.G * sourceColor + dst.G * destinationColor),
                    (int)Math.Round(src.B * sourceColor + dst.B * destinationColor),
                    (int)Math.Round(src.A * sourceAlpha + dst.A * destinationAlpha));
            }

            static double Factor(Blend factor, byte sourceAlpha) => factor switch
            {
                Blend.Zero => 0,
                Blend.One => 1,
                Blend.SourceAlpha => sourceAlpha / 255d,
                Blend.InverseSourceAlpha => 1 - sourceAlpha / 255d,
                _ => throw new ArgumentOutOfRangeException(nameof(factor)),
            };
        }

        // https://html.spec.whatwg.org/multipage/canvas.html#dom-context-2d-clearrect
        [Test]
        public void ClearRectangleIntersectsTheTransformedAreaWithTheFixedClip()
        {
            var path = DrawingPath.Parse("M8 10 H60 V40 H8 Z M24 20 H32 V28 H24 Z");
            var clip = DrawingPathClipper.NormalizeContours(
                DrawingPathFlattener.Flatten(path, Matrix.Identity, .25f), FillRule.EvenOdd);
            var transform = Matrix.CreateScale(-1, 2, 1) * Matrix.CreateTranslation(48, 8, 0);
            var mesh = DrawingContext.BuildCanvasClearMesh(28, 0, -24, 18, transform, clip);

            Assert.Multiple(() =>
            {
                Assert.That(mesh.Vertices.Min(p => p.X), Is.EqualTo(20f));
                Assert.That(mesh.Vertices.Max(p => p.X), Is.EqualTo(44f));
                Assert.That(mesh.Vertices.Min(p => p.Y), Is.EqualTo(10f));
                Assert.That(mesh.Vertices.Max(p => p.Y), Is.EqualTo(40f));
                Assert.That(Area(mesh), Is.EqualTo(24f * 30f - 8f * 8f), "The clip's hole must preserve earlier paint.");
            });

            static float Area(DrawingMesh mesh)
            {
                var area = 0f;
                for (var index = 0; index < mesh.Indices.Length; index += 3)
                {
                    var a = mesh.Vertices[mesh.Indices[index]];
                    var b = mesh.Vertices[mesh.Indices[index + 1]] - a;
                    var c = mesh.Vertices[mesh.Indices[index + 2]] - a;
                    area += MathF.Abs(b.X * c.Y - b.Y * c.X) / 2;
                }
                return area;
            }
        }

        [TestCase(0f, 2f, 1f)]
        [TestCase(2f, 0f, 1f)]
        [TestCase(float.NaN, 2f, 1f)]
        [TestCase(2f, float.PositiveInfinity, 1f)]
        [TestCase(2f, 2f, 0f)]
        public void ClearRectangleWithNoFiniteAreaProducesNoMesh(float width, float height, float scaleX)
            => Assert.That(DrawingContext.BuildCanvasClearMesh(0, 0, width, height, Matrix.CreateScale(scaleX, 1, 1), null).Indices,
                Is.Null);

        [Test]
        public void CubicPathFlattensDeterministicallyAfterTransform()
        {
            var path = new DrawingPath()
                .MoveTo(new Vector2(0, 0))
                .CubicTo(new Vector2(0, 10), new Vector2(10, 10), new Vector2(10, 0))
                .LineTo(new Vector2(0, 0))
                .Close();
            var transform = Matrix.CreateScale(2, 3, 1) * Matrix.CreateTranslation(5, 7, 0);

            var first = DrawingPathFlattener.Flatten(path, transform, .25f);
            var second = DrawingPathFlattener.Flatten(path, transform, .25f);

            Assert.That(first, Has.Count.EqualTo(1));
            Assert.That(first[0].Count, Is.GreaterThan(4));
            Assert.That(first[0].Count, Is.LessThanOrEqualTo((1 << DrawingPathFlattener.MaximumSubdivisionDepth) + 3));
            Assert.That(first[0][0], Is.EqualTo(new Vector2(5, 7)));
            Assert.That(first[0][^1], Is.EqualTo(new Vector2(5, 7)));
            Assert.That(second[0], Is.EqualTo(first[0]));
            Assert.That(first[0], Has.Some.Matches<Vector2>(point => point.Y > 7));
            Assert.That(path.ContainsPoint(new Vector2(15, 20), transform), Is.True);
            Assert.That(path.ContainsPoint(new Vector2(15, 38), transform), Is.False);
            Assert.That(path.ContainsPoint(new Vector2(2, 2), transform), Is.False);
        }

        [Test]
        public void SegmentBeforeMoveIsRejected()
        {
            Assert.That(
                () => new DrawingPath().LineTo(Vector2.One),
                Throws.InvalidOperationException.With.Message.Contains("MoveTo"));
        }

        [Test]
        public void ExtendedPathCommandsNormalizeIntoDeterministicCubics()
        {
            var path = new DrawingPath()
                .MoveTo(new Vector2(5, 5))
                .HorizontalToRelative(10)
                .QuadraticToRelative(new Vector2(5, 10), new Vector2(10, 0))
                .SmoothQuadraticToRelative(new Vector2(10, 0))
                .ArcToRelative(new Vector2(8, 6), 20, false, true, new Vector2(16, 8));

            var contour = DrawingPathFlattener.Flatten(path, Matrix.Identity, .1f)[0];

            Assert.That(path.Commands, Has.Some.Matches<DrawingPathCommand>(command => command.Kind == DrawingPathCommandKind.Cubic));
            Assert.That(contour[0], Is.EqualTo(new Vector2(5, 5)));
            Assert.That(contour[^1].X, Is.EqualTo(51).Within(.001f));
            Assert.That(contour[^1].Y, Is.EqualTo(13).Within(.001f));
            Assert.That(contour.Count, Is.LessThanOrEqualTo((1 << DrawingPathFlattener.MaximumSubdivisionDepth) * 5));
        }

        [Test]
        public void SvgPathDataParsesAllCommandsWithInvariantNumbers()
        {
            var geometry = new PathGeometry
            {
                Data = "M1.5 2.5 h3 v4 l2,-1 C8 5 9 6 10 7 s2 2 3 0 Q14 5 15 7 t2 0 A3 2 15 0 1 21 9 z",
            };

            var contours = DrawingPathFlattener.Flatten(geometry.Path, Matrix.Identity, .1f);

            Assert.That(contours, Has.Count.EqualTo(1));
            Assert.That(contours[0][0], Is.EqualTo(new Vector2(1.5f, 2.5f)));
            Assert.That(contours[0][^1], Is.EqualTo(new Vector2(1.5f, 2.5f)));
            Assert.Throws<FormatException>(() => DrawingPath.Parse("M0 0 A2 2 0 2 0 4 4"));
            Assert.Throws<FormatException>(() => DrawingPath.Parse("M0,0 L"));
        }

        [Test]
        public void StrokeTessellationExpandsEveryFlattenedSegment()
        {
            var path = new DrawingPath()
                .MoveTo(Vector2.Zero)
                .CubicTo(new Vector2(0, 10), new Vector2(10, 10), new Vector2(10, 0));

            var mesh = DrawingPathTessellator.TessellateStroke(path, Matrix.Identity, 4, .25f);

            Assert.That(mesh.Vertices.Length, Is.GreaterThanOrEqualTo(4));
            Assert.That(mesh.Indices.Length % 3, Is.Zero);
            Assert.That(mesh.Indices.Length, Is.GreaterThanOrEqualTo(6));
            Assert.That(mesh.Vertices[0].Length(), Is.EqualTo(2).Within(.001f));
        }

        [Test]
        public void StrokeStyleBuildsDashesCapsAndOneSidedAlignment()
        {
            var line = new DrawingPath().MoveTo(Vector2.Zero).LineTo(new Vector2(20, 0));
            var dashed = DrawingPathTessellator.TessellateStroke(line, Matrix.Identity, 4, .25f, new StrokeStyle
            {
                DashArray = new[] { 5f, 5f },
                StartLineCap = StrokeLineCap.Square,
                EndLineCap = StrokeLineCap.Square,
            });
            Assert.That(dashed.Vertices.Length, Is.EqualTo(8));
            Assert.That(dashed.Vertices[0].X, Is.EqualTo(-2).Within(.001f));
            Assert.That(dashed.Vertices[4].X, Is.EqualTo(8).Within(.001f));

            var rectangle = DrawingPath.Parse("M0 0 H20 V10 H0 Z");
            var inside = DrawingPathTessellator.TessellateStroke(rectangle, Matrix.Identity, 2, .25f, new StrokeStyle { Alignment = StrokeAlignment.Inside });
            Assert.That(inside.Vertices, Has.All.Matches<Vector2>(point => point.X >= 0 && point.X <= 20 && point.Y >= 0 && point.Y <= 10));
        }

        // Canvas 2D line joins: https://html.spec.whatwg.org/multipage/canvas.html#line-styles
        [TestCase(StrokeLineJoin.Miter, 10f, 16f)]
        [TestCase(StrokeLineJoin.Miter, 1.25f, 8f)]
        [TestCase(StrokeLineJoin.Bevel, 10f, 8f)]
        [TestCase(StrokeLineJoin.Round, 10f, 12.2459f)]
        public void SolidStrokeAddsOnlyTheOuterJoin(StrokeLineJoin join, float miterLimit, float joinArea)
        {
            var style = new StrokeStyle { LineJoin = join, MiterLimit = miterLimit };
            foreach (var turn in new[] { -20, 20 })
            {
                var path = new DrawingPath().MoveTo(Vector2.Zero).LineTo(new Vector2(20, 0)).LineTo(new Vector2(20, turn));
                var mesh = DrawingPathTessellator.TessellateStroke(path, Matrix.Identity, 8, .25f, style);

                // Signed area checks the winding required by the Canvas scissor. It counts the
                // two segment quads separately, including their inner overlap.
                Assert.That(MeshArea(mesh, signed: true), Is.EqualTo(320 + joinArea).Within(.001f));
            }
        }

        [TestCase("M0 0 H10 V10 H0 Z", 168)]
        [TestCase("M0 0 H10 V10 H0 V0", 182)]
        public void SolidStrokeUsesCapsOnlyOnAnOpenContour(string data, float expectedArea)
        {
            var style = new StrokeStyle
            {
                StartLineCap = StrokeLineCap.Square,
                EndLineCap = StrokeLineCap.Square,
                LineJoin = StrokeLineJoin.Bevel,
            };
            var mesh = DrawingPathTessellator.TessellateStroke(DrawingPath.Parse(data), Matrix.Identity, 4, .25f, style);

            Assert.That(MeshArea(mesh), Is.EqualTo(expectedArea).Within(.001f));
        }

        [Test]
        public void GeometryGroupsAndBooleanGeometryShareFillAndHitTestRules()
        {
            var outer = new RectangleGeometry();
            var inner = new RectangleGeometry
            {
                Transform = new TranslateTransform { X = 5, Y = 5 },
            };
            var group = new GeometryGroup { FillRule = FillRule.EvenOdd };
            group.Children.Add(outer);
            group.Children.Add(inner);
            var groupedPath = group.CreatePath(new Vector2(20, 20));
            Assert.That(groupedPath.ContainsPoint(new Vector2(2, 2), Matrix.Identity, FillRule.EvenOdd), Is.True);
            Assert.That(groupedPath.ContainsPoint(new Vector2(10, 10), Matrix.Identity, FillRule.EvenOdd), Is.False);
            Assert.DoesNotThrow(() => DrawingPathTessellator.TessellateFill(groupedPath, Matrix.Identity, .25f, FillRule.EvenOdd));

            var overlap = new CombinedGeometry
            {
                Mode = GeometryCombineMode.Intersect,
                Geometry1 = new RectangleGeometry(),
                Geometry2 = new RectangleGeometry { Transform = new TranslateTransform { X = 10 } },
            }.CreatePath(new Vector2(20, 10));
            Assert.That(overlap.ContainsPoint(new Vector2(15, 5), Matrix.Identity), Is.True);
            Assert.That(overlap.ContainsPoint(new Vector2(5, 5), Matrix.Identity), Is.False);
            Assert.DoesNotThrow(() => DrawingPathTessellator.TessellateFill(overlap, Matrix.Identity, .25f));
        }

        [Test]
        public void GeometryClipsSupportConcaveContoursAndEvenOddHoles()
        {
            var sourcePath = DrawingPath.Parse("M0 0 H20 V20 H0 Z");
            var source = DrawingPathTessellator.TessellateFill(sourcePath, Matrix.Identity, .25f);
            var concavePath = DrawingPath.Parse("M0 0 H20 V10 H10 V20 H0 Z");
            var concaveContours = DrawingPathFlattener.Flatten(concavePath, Matrix.Identity, .25f);
            var concave = DrawingPathClipper.Clip(source, DrawingPathClipper.NormalizeContours(concaveContours, FillRule.NonZero));
            Assert.That(MeshArea(concave), Is.EqualTo(300).Within(.01f));

            var holePath = DrawingPath.Parse("M0 0 H20 V20 H0 Z M5 5 H15 V15 H5 Z");
            var holeContours = DrawingPathFlattener.Flatten(holePath, Matrix.Identity, .25f);
            var withHole = DrawingPathClipper.Clip(source, DrawingPathClipper.NormalizeContours(holeContours, FillRule.EvenOdd));
            Assert.That(MeshArea(withHole), Is.EqualTo(300).Within(.01f));
        }

        // https://html.spec.whatwg.org/multipage/canvas.html#drawing-paths-to-the-canvas
        [Test]
        public void FillAndClipImplicitlyCloseAnOpenArcWithoutClosingThePath()
        {
            var open = DrawingPath.Parse("M4 16 A8 6 0 0 1 20 16");
            var closed = DrawingPath.Parse("M4 16 A8 6 0 0 1 20 16 Z");
            var fill = DrawingPathTessellator.TessellateFill(open, Matrix.Identity, .1f);
            var closedFill = DrawingPathTessellator.TessellateFill(closed, Matrix.Identity, .1f);
            var contours = DrawingPathFlattener.Flatten(open, Matrix.Identity, .1f);
            var clip = DrawingPathClipper.NormalizeContours(contours, FillRule.NonZero);
            var cover = DrawingPathTessellator.TessellateFill(DrawingPath.Parse("M0 0 H24 V24 H0 Z"), Matrix.Identity, .1f);

            Assert.That(MeshArea(fill), Is.EqualTo(24 * MathF.PI).Within(2));
            Assert.That(MeshArea(fill), Is.EqualTo(MeshArea(closedFill)).Within(.01f));
            Assert.That(MeshArea(DrawingPathClipper.Clip(cover, clip)), Is.EqualTo(MeshArea(fill)).Within(.01f));
            Assert.That(DrawingPathFlattener.Flatten(open, Matrix.Identity, .1f)[0][^1], Is.EqualTo(new Vector2(20, 16)));
        }

        // Nonzero preserves overlapping contours of the same winding. Even-odd ignores winding.
        [TestCase("M10 8 H18 V16 H10 Z", FillRule.NonZero, 320)]
        [TestCase("M10 8 H18 V16 H10 Z", FillRule.EvenOdd, 256)]
        [TestCase("M10 8 V16 H18 V8 Z", FillRule.NonZero, 256)]
        public void FillAndClipApplyTheRequestedWindingRule(string inner, FillRule rule, int expectedArea)
        {
            const string outer = "M4 4 H24 V20 H4 Z";
            var compound = DrawingPath.Parse(outer + " " + inner);
            var fill = DrawingPathTessellator.TessellateFill(compound, Matrix.Identity, .25f, rule);
            var contours = DrawingPathFlattener.Flatten(compound, Matrix.Identity, .25f);
            var clip = DrawingPathClipper.NormalizeContours(contours, rule);
            var cover = DrawingPathTessellator.TessellateFill(DrawingPath.Parse(outer), Matrix.Identity, .25f);

            Assert.That(MeshArea(fill), Is.EqualTo(expectedArea).Within(.01f));
            Assert.That(MeshArea(DrawingPathClipper.Clip(cover, clip)), Is.EqualTo(expectedArea).Within(.01f));
        }

        [Test]
        public void FrozenGeometryRecursivelyRejectsEveryMutationRoute()
        {
            var path = DrawingPath.Parse("M0 0 H10 V10 H0 Z");
            var transform = new TransformGroup();
            var translation = new TranslateTransform { X = 2 };
            transform.Children.Add(translation);
            var child = new PathGeometry(path) { Transform = transform };
            var group = new GeometryGroup { FillRule = FillRule.EvenOdd };
            group.Children.Add(child);

            group.Freeze();

            Assert.That(group.IsFrozen, Is.True);
            Assert.That(child.IsFrozen, Is.True);
            Assert.That(path.IsFrozen, Is.True);
            Assert.That(transform.IsFrozen, Is.True);
            Assert.That(translation.IsFrozen, Is.True);
            Assert.Throws<InvalidOperationException>(() => group.FillRule = FillRule.NonZero);
            Assert.Throws<InvalidOperationException>(() => group.Children.Add(new EllipseGeometry()));
            Assert.Throws<InvalidOperationException>(() => child.Path = new DrawingPath());
            Assert.Throws<InvalidOperationException>(() => path.LineTo(Vector2.One));
            Assert.Throws<InvalidOperationException>(() => transform.Children.Clear());
            Assert.Throws<InvalidOperationException>(() => translation.X = 4);
            Assert.DoesNotThrow(() => DrawingPathTessellator.TessellateFill(group.CreatePath(new Vector2(10)), Matrix.Identity, .25f, group.FillRule));
        }

        // https://html.spec.whatwg.org/multipage/canvas.html#drawing-images
        // Both crop edges and texel centers retain their UVs on a reflected, nonuniform destination.
        [TestCase(72, 27, .125f, .25f)]
        [TestCase(66, 31, .1875f, .375f)]
        [TestCase(54, 39, .3125f, .625f)]
        [TestCase(48, 43, .375f, .75f)]
        public void DrawImageMapsTransformedDestinationToTheSourceCrop(float x, float y, float u, float v)
        {
            var transform = Matrix.CreateScale(-1, 1, 1) * Matrix.CreateTranslation(72, 27, 0);
            var coordinate = DrawingContext.GetImageTextureCoordinate(new Vector2(x, y), Matrix.Invert(transform),
                new Rectangle(1, 1, 2, 2), new Point(24, 16), new Point(8, 4));

            Assert.That(coordinate, Is.EqualTo(new Vector2(u, v)));
        }

        [Test]
        public void ImageBrushCalculatesStretchAlignmentAndTileCoordinates()
        {
            var brush = new ImageBrush
            {
                Stretch = ImageStretch.Contain,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                TileMode = ImageTileMode.TileX,
                Transform = new TranslateTransform { X = 2, Y = 3 },
            };
            var placement = new Rectangle(10, 20, 40, 20);
            Assert.That(brush.GetTextureCoordinate(new Vector2(30, 30), placement), Is.EqualTo(new Vector2(.5f, .5f)));
            Assert.That(brush.ToBrushSpace(new Vector2(12, 23)), Is.EqualTo(new Vector2(10, 20)));
            var paint = brush.GetPaintBounds(new Rectangle(0, 0, 80, 60), placement);
            Assert.That(paint[0], Is.EqualTo(new Vector2(2, 23)));
            Assert.That(paint[2], Is.EqualTo(new Vector2(82, 43)));
        }

        [Test]
        public void PathShapeStretchComposesBoundsScaleAndAlignment()
        {
            var shape = new PathShape
            {
                Size = new Vector2(40, 40),
                Data = new PathGeometry(DrawingPath.Parse("M10 20 H20 V40 H10 Z")),
                Stretch = ShapeStretch.Uniform,
                GeometryHorizontalAlignment = HorizontalAlignment.Right,
                GeometryVerticalAlignment = VerticalAlignment.Bottom,
            };
            var path = shape.Data.CreatePath(shape.Size);
            var uniform = DrawingPathFlattener.Flatten(path, shape.GetStretchTransform(path), .25f)[0];
            Assert.That(uniform[0], Is.EqualTo(new Vector2(20, 0)));
            Assert.That(uniform[2], Is.EqualTo(new Vector2(40, 40)));

            shape.Stretch = ShapeStretch.Fill;
            var filled = DrawingPathFlattener.Flatten(path, shape.GetStretchTransform(path), .25f)[0];
            Assert.That(filled[0], Is.EqualTo(Vector2.Zero));
            Assert.That(filled[2], Is.EqualTo(new Vector2(40, 40)));

            shape.Position = new Vector2(10, 20);
            shape.Fill = new SolidColorBrush(Color.White);
            Assert.That(shape.ContainsPoint(new Point(15, 25)), Is.True);
            Assert.That(shape.ContainsPoint(new Point(45, 25)), Is.True);
            Assert.That(shape.ContainsPoint(new Point(5, 25)), Is.False);

            var line = new LineShape
            {
                Position = new Vector2(5, 6),
                StartPoint = Vector2.Zero,
                EndPoint = new Vector2(20, 10),
                Stroke = new SolidColorBrush(Color.White),
                StrokeThickness = 4,
            };
            Assert.That(line.GetMinimumSize(), Is.EqualTo(new Vector2(24, 14)));
            Assert.That(line.ContainsPoint(new Point(15, 11)), Is.True);
            Assert.That(line.ContainsPoint(new Point(15, 18)), Is.False);
        }

        [Test]
        public void ImageUsesVectorIntrinsicSizeWithoutChangingBitmapCompatibility()
        {
            var image = new Image
            {
                Position = new Vector2(4, 6),
                Size = new Vector2(100, 100),
                ExpandMode = TextureRectExpandMode.KeepSize,
                VectorSource = new DrawingImage { IntrinsicSize = new Vector2(24, 12) },
            };
            Assert.That(image.GetMinimumSize(), Is.EqualTo(new Vector2(24, 12)));
            Assert.That(image.GetImageLayout(new Vector2(40, 20)).Destination, Is.EqualTo(new Rectangle(4, 31, 100, 50)));
            image.Stretch = ImageStretch.Cover;
            Assert.That(image.GetImageLayout(new Vector2(40, 20)).Destination, Is.EqualTo(new Rectangle(-46, 6, 200, 100)));
            image.Stretch = ImageStretch.Fill;
            Assert.That(image.GetImageLayout(new Vector2(40, 20)).Destination, Is.EqualTo(new Rectangle(4, 6, 100, 100)));
            image.Stretch = ImageStretch.None;
            image.ImageHorizontalAlignment = HorizontalAlignment.Right;
            image.ImageVerticalAlignment = VerticalAlignment.Bottom;
            Assert.That(image.GetImageLayout(new Vector2(40, 20)).Destination, Is.EqualTo(new Rectangle(64, 86, 40, 20)));
            image.Stretch = ImageStretch.ScaleDown;
            Assert.That(image.GetImageLayout(new Vector2(40, 20)).Destination, Is.EqualTo(new Rectangle(64, 86, 40, 20)));
            Assert.That(new Image { Size = new Vector2(20, 10), Stretch = ImageStretch.ScaleDown }.GetImageLayout(new Vector2(40, 20)).Destination, Is.EqualTo(new Rectangle(0, 0, 20, 10)));
            image.ExpandMode = TextureRectExpandMode.IgnoreSize;
            Assert.That(image.GetMinimumSize(), Is.EqualTo(Vector2.Zero));
        }

        [Test]
        public void ScalableImageSurfacesUseIntrinsicSizeAndPreserveExistingPrecedence()
        {
            var scalable = SvgImageSource.FromMemory(System.Text.Encoding.UTF8.GetBytes(
                "<svg xmlns='http://www.w3.org/2000/svg' width='30' height='18'><rect width='30' height='18'/></svg>"));
            var vector = new DrawingImage { IntrinsicSize = new Vector2(24, 12) };
            var image = new Image { ScalableSource = scalable };
            var inline = new InlineImage { ScalableSource = scalable };
            var icon = new ThemeIcon(scalable, new Point(15, 9));
            var drawing = new ImageDrawing { ScalableSource = scalable };

            Assert.Multiple(() =>
            {
                Assert.That(image.GetMinimumSize(), Is.EqualTo(new Vector2(30, 18)));
                Assert.That(inline.ScalableSource, Is.SameAs(scalable));
                Assert.That(icon.ScalableSource, Is.SameAs(scalable));
                Assert.That(icon.LogicalSize, Is.EqualTo(new Point(15, 9)));
                Assert.That(drawing.ScalableSource, Is.SameAs(scalable));
            });

            image.Size = new Vector2(100, 100);
            image.Position = new Vector2(4, 6);
            image.Stretch = ImageStretch.Contain;
            Assert.That(image.GetImageLayout(scalable.IntrinsicSize).Destination, Is.EqualTo(new Rectangle(4, 26, 100, 60)));
            image.Stretch = ImageStretch.Cover;
            Assert.That(image.GetImageLayout(scalable.IntrinsicSize).Destination, Is.EqualTo(new Rectangle(-29, 6, 167, 100)));
            image.Stretch = ImageStretch.Fill;
            Assert.That(image.GetImageLayout(scalable.IntrinsicSize).Destination, Is.EqualTo(new Rectangle(4, 6, 100, 100)));
            image.Stretch = ImageStretch.None;
            image.ImageHorizontalAlignment = HorizontalAlignment.Right;
            image.ImageVerticalAlignment = VerticalAlignment.Bottom;
            Assert.That(image.GetImageLayout(scalable.IntrinsicSize).Destination, Is.EqualTo(new Rectangle(74, 88, 30, 18)));

            image.VectorSource = vector;
            Assert.That(image.GetMinimumSize(), Is.EqualTo(new Vector2(24, 12)));
            image.AccessibilityLabel = "Application-provided image description";
            Assert.That(image.AccessibilityName, Is.EqualTo("Application-provided image description"));
        }

        [Test]
        public void FoundationalShapesBuildDeterministicGeometryAndRejectChildren()
        {
            var rectangle = new RectangleShape
            {
                Size = new Vector2(40, 20),
                RadiusX = 4,
                Fill = new LinearGradientBrush
                {
                    GradientStops = new[] { new GradientStop(0, Color.Red), new GradientStop(1, Color.Blue) },
                },
                Stroke = new SolidColorBrush(Color.White),
                StrokeThickness = 2,
            };
            var ellipse = new EllipseGeometry().CreatePath(new Vector2(30, 20));

            Assert.That(rectangle.Fill, Is.TypeOf<LinearGradientBrush>());
            Assert.That(ellipse.Commands.Count, Is.EqualTo(6));
            Assert.That(ellipse.ContainsPoint(new Vector2(15, 10), Matrix.Identity), Is.True);
            Assert.Throws<InvalidOperationException>(() => rectangle.AddChild(new Control()));
            Assert.Throws<ArgumentOutOfRangeException>(() => new GradientStop(-.1f, Color.White));

            var corners = new RectangleGeometry { CornerRadius = new CornerRadius(2, 4, 6, 8) }.CreatePath(new Vector2(40, 20));
            Assert.That(corners.Commands[0].First, Is.EqualTo(new Vector2(2, 0)));
            Assert.That(corners.Commands[1].First, Is.EqualTo(new Vector2(36, 0)));
            var linearGradient = new LinearGradientBrush
            {
                InterpolationSpace = GradientInterpolationSpace.LinearSrgb,
                GradientStops = new[] { new GradientStop(0, Color.Black), new GradientStop(1, Color.White) },
            };
            Assert.That(linearGradient.Sample(new Vector2(.5f, 0), new Rectangle(0, 0, 1, 1)).R, Is.GreaterThan(127));

            var border = new Border { BorderThickness = new Thickness(2), Padding = new Thickness(3) };
            border.AddChild(new Control { CustomMinimumSize = new Vector2(10, 8) });
            Assert.That(border.GetMinimumSize(), Is.EqualTo(new Vector2(20, 18)));
            Assert.Throws<InvalidOperationException>(() => border.AddChild(new Control()));

            var effects = new EffectGroup();
            effects.Add(new ColorMatrixEffect());
            effects.Add(new BlurEffect());
            effects.Add(new DropShadowEffect());
            effects.Add(new ColorMatrixEffect());
            Assert.That(effects.Children, Has.Count.EqualTo(DrawingContextLimits.MaximumEffectGroupLength));
            Assert.Throws<InvalidOperationException>(() => effects.Add(new BlurEffect()));
            Assert.Throws<InvalidOperationException>(() => new EffectGroup().Add(new EffectGroup()));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BlurEffect { Radius = DrawingContextLimits.MaximumBlurRadius + 1 });

            var effectBounds = UIRenderContext.GetEffectProcessingBounds(
                new DropShadowEffect { BlurRadius = 3, Offset = new Vector2(4, -3) },
                new Rectangle(100, 100, 40, 20),
                new Rectangle(0, 0, 200, 200));
            Assert.That(effectBounds, Is.EqualTo(new Rectangle(97, 94, 50, 29)));

            var run = new Run("world");
            var span = new Span();
            span.Inlines.Add(new Run("hello "));
            span.Inlines.Add(run);
            var text = new TextBlock { Text = "plain" };
            text.Inlines.Add(span);
            text.Inlines.Add(new LineBreak());
            text.Inlines.Add(new InlineImage { AlternativeText = "[icon]" });
            Assert.That(((Label)text).Text, Is.EqualTo("hello world\n[icon]"));
            run.Text = "Forma";
            Assert.That(((Label)text).Text, Is.EqualTo("hello Forma\n[icon]"));
            Assert.That(text.Inlines, Has.None.InstanceOf<Control>());
            text.Inlines.Clear();
            Assert.That(((Label)text).Text, Is.EqualTo("plain"));
        }

        private static float MeshArea(DrawingMesh mesh, bool signed = false)
        {
            var area = 0f;
            for (var index = 0; index < mesh.Indices.Length; index += 3)
            {
                var first = mesh.Vertices[mesh.Indices[index]];
                var second = mesh.Vertices[mesh.Indices[index + 1]];
                var third = mesh.Vertices[mesh.Indices[index + 2]];
                var doubleArea = (second.X - first.X) * (third.Y - first.Y) - (second.Y - first.Y) * (third.X - first.X);
                area += (signed ? doubleArea : MathF.Abs(doubleArea)) * .5f;
            }
            return area;
        }
    }
}
