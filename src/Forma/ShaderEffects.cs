// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Forma
{
    /// <summary>How a procedural overlay combines with the already painted control.</summary>
    public enum ShaderBlend
    {
        /// <summary>Composite premultiplied color over the control.</summary>
        Alpha,
        /// <summary>Add the overlay color weighted by source alpha.</summary>
        Additive,
        /// <summary>Brighten the destination using inverse destination color.</summary>
        Screen
    }

    /// <summary>Per-control inputs in logical units and seconds. The adapter applies display scaling.</summary>
    public readonly struct ShaderFrame
    {
        /// <summary>Control rectangle in logical coordinates.</summary>
        public Rectangle Bounds { get; }
        /// <summary>Control rectangle expanded by the registered overflow on all sides.</summary>
        public Rectangle PaintBounds { get; }
        /// <summary>Display pixels per logical unit.</summary>
        public float Scale { get; }
        /// <summary>Context time in seconds, frozen at zero for reduced motion.</summary>
        public float Time { get; }
        /// <summary>Seconds since this overlay became active, or float.MaxValue for reduced motion.</summary>
        public float Age { get; }
        /// <summary>Seconds since the last press, or float.MaxValue before a press or for reduced motion.</summary>
        public float PressAge { get; }
        /// <summary>Whether the control is pressed.</summary>
        public bool Pressed { get; }
        /// <summary>Whether the pointer is over the control.</summary>
        public bool Hovered { get; }
        /// <summary>Whether the control has focus.</summary>
        public bool Focused { get; }
        /// <summary>Whether the host requests a static effect.</summary>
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
    public sealed class ShaderEffects
    {
        /// <summary>Creates an empty registry. Use UIContext.ShaderEffects to register overlays for a view.</summary>
        public ShaderEffects() { }

        private readonly Dictionary<string, Definition> _definitions = new(StringComparer.Ordinal);
        internal sealed class Definition
        {
            internal Func<GraphicsDevice, Effect> Create { get; init; }
            internal Action<Effect, ShaderFrame> Bind { get; init; }
            internal int Overflow { get; init; }
            internal ShaderBlend Blend { get; init; }
        }

        /// <summary>
        /// Register a SpriteBatch effect with a MatrixTransform parameter.
        /// The factory transfers ownership of a new instance to the renderer.
        /// A null result requests the control's regular styling on this device.
        /// Adapters without procedural overlays retain the base style and never call the delegates.
        /// </summary>
        public void Register(string name, Func<GraphicsDevice, Effect> create, Action<Effect, ShaderFrame> bind,
            int overflow = 0, ShaderBlend blend = ShaderBlend.Alpha)
        {
            Add(name, new Definition
            {
                Create = create ?? throw new ArgumentNullException(nameof(create)),
                Bind = bind ?? throw new ArgumentNullException(nameof(bind)),
                Overflow = overflow,
                Blend = blend
            });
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
