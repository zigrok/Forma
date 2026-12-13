// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using Microsoft.Xna.Framework;

namespace Forma
{
    /// <summary>A typed operation in an opt-in Canvas replay.</summary>
    public abstract record CanvasCommand
    {
        private CanvasCommand() { }

        public sealed record Save : CanvasCommand;
        public sealed record Restore : CanvasCommand;
        /// <summary>Sets an absolute 2D affine transform in canvas-local coordinates.</summary>
        public sealed record SetTransform(Matrix Transform) : CanvasCommand;
        public sealed record Clip(DrawingPath Path, FillRule FillRule = FillRule.NonZero) : CanvasCommand;
        public sealed record FillPath(DrawingPath Path, SolidColorBrush Brush, FillRule FillRule = FillRule.NonZero) : CanvasCommand;
        public sealed record StrokePath(DrawingPath Path, SolidColorBrush Brush, float Width, StrokeStyle Style = null) : CanvasCommand;
    }

    /// <summary>Replays existing paths and solid brushes without parsing markup or drawing data at render time.</summary>
    /// <remarks>Command order is captured at construction. Path, brush and stroke style objects are reused by reference.</remarks>
    public sealed class CanvasCommandList
    {
        private readonly CanvasCommand[] _commands;
        private readonly int _maximumStateDepth;

        public CanvasCommandList(params CanvasCommand[] commands)
        {
            ArgumentNullException.ThrowIfNull(commands);
            _commands = (CanvasCommand[])commands.Clone();
            var depth = 0;
            foreach (var command in _commands)
            {
                switch (command)
                {
                    case null:
                        throw new ArgumentException("Canvas commands cannot be null.", nameof(commands));
                    case CanvasCommand.Save:
                        if (++depth > DrawingContextLimits.MaximumStateDepth)
                            throw new ArgumentException("Canvas commands exceed the drawing state depth limit.", nameof(commands));
                        _maximumStateDepth = Math.Max(_maximumStateDepth, depth);
                        break;
                    case CanvasCommand.Restore:
                        if (depth == 0) throw new ArgumentException("Canvas restore requires a matching save.", nameof(commands));
                        depth--;
                        break;
                    case CanvasCommand.SetTransform set when !IsFiniteAffine2D(set.Transform):
                        throw new ArgumentException("A Canvas transform must be a finite 2D affine matrix.", nameof(commands));
                }
            }
            if (depth != 0) throw new ArgumentException("Canvas save requires a matching restore.", nameof(commands));
        }

        /// <summary>Draws relative to the canvas origin and restores the caller's drawing state.</summary>
        /// <exception cref="InvalidOperationException">The caller has too few remaining drawing state slots.</exception>
        public void Replay(DrawingContext drawing, Vector2 origin)
        {
            ArgumentNullException.ThrowIfNull(drawing);
            if (!float.IsFinite(origin.X) || !float.IsFinite(origin.Y)) throw new ArgumentOutOfRangeException(nameof(origin));
            if (_maximumStateDepth > drawing.RemainingStateDepth)
                throw new InvalidOperationException("Canvas replay exceeds the remaining drawing state depth.");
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
                    case CanvasCommand.StrokePath stroke:
                        drawing.StrokePathInUserSpace(stroke.Path, stroke.Brush, Rectangle.Empty, stroke.Width, transform, stroke.Style);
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
