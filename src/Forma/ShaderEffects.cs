// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace Forma
{
    /// <summary>How a procedural overlay combines with the already painted control.</summary>
    public enum ShaderBlend { Alpha, Additive, Screen }

    /// <summary>Per-control inputs in logical units and seconds. The adapter applies display scaling.</summary>
    public readonly struct ShaderFrame
    {
        public Rectangle Bounds { get; }
        public Rectangle PaintBounds { get; }
        public float Scale { get; }
        public float Time { get; }
        public float Age { get; }
        public float PressAge { get; }
        public bool Pressed { get; }
        public bool Hovered { get; }
        public bool Focused { get; }
        public bool ReducedMotion { get; }

        internal ShaderFrame(Control control, int overflow, double now, double start, double press, bool reduced)
        {
            Bounds = control.Bounds;
            var paint = Bounds;
            paint.Inflate(overflow, overflow);
            PaintBounds = paint;
            Scale = control.Context.DisplayScale;
            ReducedMotion = reduced;
            Time = reduced ? 0 : (float)now;
            Age = reduced ? float.MaxValue : (float)(now - start);
            PressAge = reduced || press < 0 ? float.MaxValue : (float)(now - press);
            Pressed = control.IsPseudoStateActive("pressed");
            Focused = control.IsPseudoStateActive("focus");
            Hovered = control.IsPseudoStateActive("hover");
        }
    }

    /// <summary>Application resources scoped to a single UI context. Register before drawing.</summary>
    public sealed partial class ShaderEffects
    {
        private readonly Dictionary<string, Definition> _definitions = new(StringComparer.Ordinal);
        internal sealed partial class Definition
        {
            internal int Overflow { get; init; }
            internal ShaderBlend Blend { get; init; }
        }

        internal void Add(string name, Definition definition)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Specify a shader name.", nameof(name));
            if (definition.Overflow < 0 || definition.Overflow > 256) throw new ArgumentOutOfRangeException(nameof(definition.Overflow));
            _definitions.Add(name, definition);
        }

        internal Definition Find(string name) => _definitions.TryGetValue(name, out var entry) ? entry : null;
    }

    internal sealed class ShaderClock
    {
        private ShaderEffects.Definition _current;
        private double _start, _press;
        private bool _held;
        private long _lastDraw;

        internal ShaderFrame Sample(Control control, ShaderEffects.Definition definition, long draw)
        {
            double now = control.Context.CurrentTime.TotalSeconds;
            if (definition != _current || draw > _lastDraw + 1 || now < _start)
            {
                _current = definition;
                _start = now;
                _press = -1;
                _held = false;
            }
            _lastDraw = draw;
            bool down = control.IsPseudoStateActive("pressed");
            if (down && !_held) _press = now;
            _held = down;
            return new ShaderFrame(control, definition.Overflow, now, _start, _press, control.Context.ReducedMotion);
        }
    }

    public sealed partial class UIContext
    {
        /// <summary>Named procedural overlays available to styles in this context.</summary>
        public ShaderEffects ShaderEffects { get; } = new ShaderEffects();
        internal long ShaderDraw { get; private set; }
    }

    public sealed partial class UIRenderContext
    {
        // Adapters without a shader implementation retain the base control paint.
        internal void PaintShader(ShaderEffects.Definition definition, ShaderFrame frame)
        {
            if (frame.Bounds.Width > 0 && frame.Bounds.Height > 0 && !IsOutsideActiveClip(frame.PaintBounds))
                DrawShader(definition, frame);
        }
        partial void DrawShader(ShaderEffects.Definition definition, ShaderFrame frame);
        partial void ReleaseShaders();
    }
}
