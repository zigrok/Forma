// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Forma
{
    public enum CanvasTextBaseline { Top, Alphabetic }

    /// <summary>A typed operation in an opt-in Canvas replay.</summary>
    public abstract record CanvasCommand
    {
        private CanvasCommand() { }

        public sealed record Save : CanvasCommand;
        public sealed record Restore : CanvasCommand;
        /// <summary>Sets an absolute 2D affine transform in canvas-local coordinates.</summary>
        public sealed record SetTransform(Matrix Transform) : CanvasCommand;
        /// <summary>Applies a 2D affine transform to points before applying the current canvas-local transform.</summary>
        /// <remarks>Both the operand and the composed transform must be finite 2D affine matrices.</remarks>
        public sealed record TransformBy(Matrix Transform) : CanvasCommand;
        public sealed record Clip(DrawingPath Path, FillRule FillRule = FillRule.NonZero) : CanvasCommand;
        public sealed record FillPath(DrawingPath Path, SolidColorBrush Brush, FillRule FillRule = FillRule.NonZero) : CanvasCommand;

        /// <summary>Paints one prepared left-to-right text line at a left, center or right anchor.</summary>
        /// <remarks>Uses the line's advance and alphabetic baseline. Replay supports translation and canvas bounds clipping.</remarks>
        public sealed record FillTextLine : CanvasCommand
        {
            public FillTextLine(TextLayout layout, Vector2 anchor, Color color, HorizontalAlignment alignment, CanvasTextBaseline baseline)
            {
                ArgumentNullException.ThrowIfNull(layout);
                if (layout.Lines.Count != 1 || layout.Lines[0].Origin != Vector2.Zero || layout.Lines[0].IsTrimmed ||
                    layout.VisibleRange.Length != layout.Text.Length || layout.Options.Wrapping != TextWrapping.NoWrap ||
                    layout.Options.Alignment != HorizontalAlignment.Left || layout.Options.Direction != TextDirection.LeftToRight)
                    throw new ArgumentException("Expected one untrimmed left-to-right text line laid out at the origin.", nameof(layout));
                if (!float.IsFinite(anchor.X) || !float.IsFinite(anchor.Y)) throw new ArgumentOutOfRangeException(nameof(anchor));
                if (color.A != 255) throw new ArgumentException("The text color must be opaque.", nameof(color));

                var line = layout.Lines[0];
                var x = alignment switch
                {
                    HorizontalAlignment.Left => 0,
                    HorizontalAlignment.Center => line.Size.X / 2,
                    HorizontalAlignment.Right => line.Size.X,
                    _ => throw new ArgumentOutOfRangeException(nameof(alignment)),
                };
                var y = baseline switch
                {
                    CanvasTextBaseline.Top => 0,
                    CanvasTextBaseline.Alphabetic => line.Baseline,
                    _ => throw new ArgumentOutOfRangeException(nameof(baseline)),
                };
                Layout = layout;
                Color = color;
                Origin = anchor - new Vector2(x, y);
            }

            public TextLayout Layout { get; }
            public Color Color { get; }
            internal Vector2 Origin { get; }
        }

        /// <summary>Fills a positive-size opaque rectangle with an opaque, zero-blur shadow.</summary>
        /// <remarks>The shadow offset is in canvas coordinates and affects only this fill. A zero offset suppresses the shadow.</remarks>
        public sealed record FillOpaqueRectWithHardShadow : CanvasCommand
        {
            public FillOpaqueRectWithHardShadow(Rectangle bounds, Color color, Color shadowColor, Vector2 shadowOffset)
            {
                if (bounds.Width <= 0 || bounds.Height <= 0) throw new ArgumentOutOfRangeException(nameof(bounds));
                if (color.A != 255) throw new ArgumentException("The rectangle must be opaque.", nameof(color));
                if (shadowColor.A != 255) throw new ArgumentException("The shadow must be opaque.", nameof(shadowColor));
                if (!float.IsFinite(shadowOffset.X) || !float.IsFinite(shadowOffset.Y))
                    throw new ArgumentOutOfRangeException(nameof(shadowOffset));
                Bounds = bounds;
                Color = color;
                ShadowColor = shadowColor;
                ShadowOffset = shadowOffset;
                Path = GeometryPaths.Rectangle(new Vector2(bounds.Width, bounds.Height), 0, 0);
                Path.Freeze();
            }

            public Rectangle Bounds { get; }
            public Color Color { get; }
            public Color ShadowColor { get; }
            public Vector2 ShadowOffset { get; }
            internal DrawingPath Path { get; }
            internal bool CastsShadow => ShadowOffset != Vector2.Zero;

            internal (Matrix Source, Matrix Shadow) GetTransforms(Matrix transform)
            {
                var source = Matrix.CreateTranslation(Bounds.X, Bounds.Y, 0) * transform;
                return (source, source * Matrix.CreateTranslation(ShadowOffset.X, ShadowOffset.Y, 0));
            }
        }

        /// <summary>Clears the transformed rectangle to transparent black within the current clip.</summary>
        /// <remarks>Requires an active isolated Canvas backing. Negative sizes extend in the opposite direction.</remarks>
        public sealed record ClearRect(float X, float Y, float Width, float Height) : CanvasCommand;

        /// <summary>Fills a transformed path with destination-out compositing on the isolated Canvas backing.</summary>
        /// <remarks>Each covered sample retains (255 - <paramref name="Alpha"/>) / 255 of its color and alpha.
        /// Nonzero alpha requires full drawing opacity and no opacity mask or color effect.</remarks>
        public sealed record FillPathDestinationOut(DrawingPath Path, byte Alpha, FillRule FillRule = FillRule.NonZero) : CanvasCommand;

        /// <summary>Draws an in-bounds texture region into a positive-size rectangle with nearest sampling.</summary>
        /// <remarks>The caller owns the texture and must keep it valid for every replay.</remarks>
        public sealed record DrawBitmapNearest : CanvasCommand
        {
            public DrawBitmapNearest(Texture2D texture, Rectangle source, Rectangle destination)
            {
                ArgumentNullException.ThrowIfNull(texture);
                if (source.X < 0 || source.Y < 0 || source.Width <= 0 || source.Height <= 0 ||
                    source.X > texture.Width - source.Width || source.Y > texture.Height - source.Height)
                    throw new ArgumentOutOfRangeException(nameof(source));
                if (destination.Width <= 0 || destination.Height <= 0)
                    throw new ArgumentOutOfRangeException(nameof(destination));
                Texture = texture;
                Source = source;
                Destination = destination;
            }

            public Texture2D Texture { get; }
            public Rectangle Source { get; }
            public Rectangle Destination { get; }
        }

        /// <summary>Fills a positive-size rectangle with an opaque horizontal sRGB gradient from its left to right edge.</summary>
        /// <remarks>
        /// Supply at least one stop. Stops are copied, ordered by offset, and kept in input order at equal offsets.
        /// The current transform applies to both the rectangle and its gradient.
        /// </remarks>
        public sealed record FillHorizontalGradientRect : CanvasCommand
        {
            private readonly GradientBand[] _bands;

            public FillHorizontalGradientRect(Rectangle bounds, IEnumerable<GradientStop> stops)
            {
                ArgumentNullException.ThrowIfNull(stops);
                if (bounds.Width <= 0 || bounds.Height <= 0) throw new ArgumentOutOfRangeException(nameof(bounds));
                // Canvas addColorStop inserts equal offsets after the previous stops at that offset.
                // OrderBy is stable; the sort used by retained GradientBrush does not preserve ties.
                var ordered = stops.OrderBy(stop => stop.Offset).ToArray();
                if (ordered.Length == 0 || ordered.Any(stop => stop.Color.A != 255))
                    throw new ArgumentException("A horizontal Canvas gradient requires at least one stop and all stops must be opaque.", nameof(stops));

                Bounds = bounds;
                var bands = new List<GradientBand>();
                var previous = new GradientStop(0, ordered[0].Color);
                foreach (var next in ordered.Append(new GradientStop(1, ordered[^1].Color)))
                {
                    // Skip zero-width intervals without dropping either side of a hard color transition.
                    if (next.Offset > previous.Offset)
                        bands.Add(new GradientBand(previous.Offset, next.Offset,
                            new DrawingLinearGradient(Vector2.Zero, Vector2.UnitX, previous.Color, next.Color)));
                    previous = next;
                }
                _bands = bands.ToArray();
            }

            public Rectangle Bounds { get; }
            internal ReadOnlySpan<GradientBand> Bands => _bands;

            internal readonly record struct GradientBand(float Start, float End, DrawingLinearGradient Paint);
        }

        /// <summary>Strokes a retained path in user space. An omitted style uses butt caps, miter joins and a miter limit of 10.</summary>
        public sealed record StrokePath(DrawingPath Path, SolidColorBrush Brush, float Width, StrokeStyle Style = null) : CanvasCommand;
    }

    /// <summary>Replays retained Canvas commands without parsing markup or drawing data at render time.</summary>
    /// <remarks>Command order is captured at construction. Path, brush and stroke style objects are reused by reference.</remarks>
    public sealed class CanvasCommandList
    {
        private static readonly StrokeStyle DefaultStrokeStyle = new StrokeStyle { MiterLimit = 10 };
        private readonly CanvasCommand[] _commands;
        private readonly int _maximumStateDepth;
        private readonly bool _requiresUnmodifiedPaint;
        private readonly bool _requiresCanvasBacking;
        private readonly bool _requiresDefaultPaint;

        public CanvasCommandList(params CanvasCommand[] commands)
        {
            ArgumentNullException.ThrowIfNull(commands);
            _commands = (CanvasCommand[])commands.Clone();
            Span<Matrix> savedTransforms = stackalloc Matrix[DrawingContextLimits.MaximumStateDepth];
            Span<bool> savedClips = stackalloc bool[DrawingContextLimits.MaximumStateDepth];
            var transform = Matrix.Identity;
            var hasClip = false;
            var depth = 0;
            for (var index = 0; index < _commands.Length; index++)
            {
                switch (_commands[index])
                {
                    case null:
                        throw new ArgumentException("Canvas commands cannot be null.", nameof(commands));
                    case CanvasCommand.ClearRect:
                        _requiresCanvasBacking = true;
                        break;
                    case CanvasCommand.FillPathDestinationOut { Alpha: > 0 }:
                        _requiresCanvasBacking = true;
                        _requiresUnmodifiedPaint = true;
                        break;
                    case CanvasCommand.Save:
                        if (depth == DrawingContextLimits.MaximumStateDepth)
                            throw new ArgumentException("Canvas commands exceed the drawing state depth limit.", nameof(commands));
                        savedClips[depth] = hasClip;
                        savedTransforms[depth++] = transform;
                        _maximumStateDepth = Math.Max(_maximumStateDepth, depth);
                        break;
                    case CanvasCommand.Restore:
                        if (depth == 0) throw new ArgumentException("Canvas restore requires a matching save.", nameof(commands));
                        transform = savedTransforms[--depth];
                        hasClip = savedClips[depth];
                        break;
                    case CanvasCommand.SetTransform set:
                        if (!IsFiniteAffine2D(set.Transform))
                            throw new ArgumentException("A Canvas transform must be a finite 2D affine matrix.", nameof(commands));
                        transform = set.Transform;
                        break;
                    case CanvasCommand.TransformBy relative:
                        if (!IsFiniteAffine2D(relative.Transform))
                            throw new ArgumentException("A Canvas transform must be a finite 2D affine matrix.", nameof(commands));
                        // Canvas applies the new matrix first. XNA uses row vectors, so it goes on the left.
                        transform = relative.Transform * transform;
                        if (!IsFiniteAffine2D(transform))
                            throw new ArgumentException("The composed Canvas transform exceeds the finite 2D affine matrix range.", nameof(commands));
                        _commands[index] = new CanvasCommand.SetTransform(transform);
                        break;
                    case CanvasCommand.FillOpaqueRectWithHardShadow { CastsShadow: true }:
                        _requiresUnmodifiedPaint = true;
                        break;
                    case CanvasCommand.Clip when HasArea(transform):
                        hasClip = true;
                        break;
                    case CanvasCommand.FillTextLine:
                        if (hasClip || transform.M11 != 1 || transform.M12 != 0 || transform.M21 != 0 || transform.M22 != 1)
                            throw new ArgumentException("Canvas text lines require translation only and no path clip.", nameof(commands));
                        _requiresDefaultPaint = true;
                        break;
                }
            }
            if (depth != 0) throw new ArgumentException("Canvas save requires a matching restore.", nameof(commands));
        }

        /// <summary>Draws relative to the canvas origin and restores the caller's drawing state.</summary>
        /// <exception cref="InvalidOperationException">There are too few remaining drawing state slots,
        /// a command requires an unavailable isolated backing, or the caller's paint state is incompatible with a command.</exception>
        public void Replay(DrawingContext drawing, Vector2 origin)
        {
            ArgumentNullException.ThrowIfNull(drawing);
            if (!float.IsFinite(origin.X) || !float.IsFinite(origin.Y)) throw new ArgumentOutOfRangeException(nameof(origin));
            if (_maximumStateDepth > drawing.RemainingStateDepth)
                throw new InvalidOperationException("Canvas replay exceeds the remaining drawing state depth.");
            if (_requiresUnmodifiedPaint && !drawing.HasUnmodifiedPaint)
                throw new InvalidOperationException("This Canvas replay requires full opacity and no opacity mask or color effect.");
            if (_requiresCanvasBacking && !drawing.HasCanvasBacking)
                throw new InvalidOperationException("This Canvas replay requires a CanvasView rendering to its isolated antialiased backing.");
            if (_requiresDefaultPaint && !drawing.HasDefaultPaintState)
                throw new InvalidOperationException("Canvas text lines require full opacity and no path clip, opacity mask, or color effect.");
            drawing.Isolate(() => ReplayCommands(drawing, Matrix.CreateTranslation(origin.X, origin.Y, 0)));
        }

        private void ReplayCommands(DrawingContext drawing, Matrix canvasOrigin)
        {
            Span<Matrix> transforms = stackalloc Matrix[DrawingContextLimits.MaximumStateDepth];
            var depth = 0;
            var transform = canvasOrigin;
            foreach (var command in _commands)
            {
                switch (command)
                {
                    case CanvasCommand.Save:
                        drawing.Save();
                        transforms[depth++] = transform;
                        break;
                    case CanvasCommand.Restore:
                        drawing.Restore();
                        transform = transforms[--depth];
                        break;
                    case CanvasCommand.SetTransform set:
                        transform = set.Transform * canvasOrigin;
                        break;
                    case CanvasCommand.Clip clip when HasArea(transform):
                        drawing.Clip(clip.Path, transform, clip.FillRule);
                        break;
                    case CanvasCommand.FillPath fill when HasArea(transform):
                        drawing.FillPath(fill.Path, fill.Brush, Rectangle.Empty, transform, fill.FillRule);
                        break;
                    case CanvasCommand.FillTextLine fill:
                        drawing.DrawCanvasTextLayout(fill.Layout, Vector2.Transform(fill.Origin, transform), fill.Color);
                        break;
                    case CanvasCommand.FillOpaqueRectWithHardShadow fill when HasArea(transform):
                        var (source, shadow) = fill.GetTransforms(transform);
                        if (fill.CastsShadow)
                            drawing.FillPath(fill.Path, fill.ShadowColor, shadow);
                        drawing.FillPath(fill.Path, fill.Color, source);
                        break;
                    case CanvasCommand.ClearRect clear:
                        drawing.ClearCanvasRectangle(clear.X, clear.Y, clear.Width, clear.Height, transform);
                        break;
                    case CanvasCommand.FillPathDestinationOut erase when erase.Alpha != 0 && HasArea(transform):
                        drawing.FillPathDestinationOut(erase.Path, erase.Alpha, transform, erase.FillRule);
                        break;
                    case CanvasCommand.DrawBitmapNearest bitmap when HasArea(transform):
                        var destination = bitmap.Destination;
                        var bitmapTransform = Matrix.CreateTranslation(destination.X, destination.Y, 0) * transform;
                        var localBounds = new Rectangle(0, 0, destination.Width, destination.Height);
                        drawing.DrawImage(bitmap.Texture, bitmap.Source, localBounds, bitmapTransform, Color.White, ImageSamplingMode.Nearest);
                        break;
                    case CanvasCommand.FillHorizontalGradientRect fill when HasArea(transform):
                        var bounds = fill.Bounds;
                        foreach (var band in fill.Bands)
                        {
                            var bandTransform = Matrix.CreateScale(bounds.Width * (band.End - band.Start), bounds.Height, 1)
                                * Matrix.CreateTranslation(bounds.X + bounds.Width * band.Start, bounds.Y, 0) * transform;
                            drawing.FillUnitGradientRect(band.Paint, bandTransform);
                        }
                        break;
                    case CanvasCommand.StrokePath stroke:
                        drawing.StrokePathInUserSpace(stroke.Path, stroke.Brush, Rectangle.Empty, stroke.Width, transform,
                            stroke.Style ?? DefaultStrokeStyle);
                        break;
                }
            }
        }

        private static bool HasArea(Matrix transform) => (double)transform.M11 * transform.M22 != (double)transform.M12 * transform.M21;

        private static bool IsFiniteAffine2D(Matrix matrix) =>
            float.IsFinite(matrix.M11) && float.IsFinite(matrix.M12) &&
            float.IsFinite(matrix.M21) && float.IsFinite(matrix.M22) &&
            float.IsFinite(matrix.M41) && float.IsFinite(matrix.M42) &&
            matrix.M13 == 0 && matrix.M14 == 0 && matrix.M23 == 0 && matrix.M24 == 0 &&
            matrix.M31 == 0 && matrix.M32 == 0 && matrix.M33 == 1 && matrix.M34 == 0 &&
            matrix.M43 == 0 && matrix.M44 == 1;

    }
}
