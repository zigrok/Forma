// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using Microsoft.Xna.Framework;

namespace Forma
{
    /// <summary>Transient drawing access for a canvas frame, measured in logical pixels.</summary>
    public sealed class CanvasDrawEventArgs : EventArgs
    {
        internal CanvasDrawEventArgs(DrawingContext drawing, Vector2 origin, Vector2 size)
        {
            Drawing = drawing;
            Origin = origin;
            Size = size;
        }

        /// <summary>The active drawing context. Use it only from inside the callback.</summary>
        public DrawingContext Drawing { get; }
        /// <summary>The canvas origin in the owning UI context’s logical coordinates.</summary>
        public Vector2 Origin { get; }
        /// <summary>The width and height of the canvas in logical pixels.</summary>
        public Vector2 Size { get; }
    }

    /// <summary>A clipped canvas that paints through a typed callback on Forma's vector renderer.</summary>
    public sealed class CanvasView : DrawingElement
    {
        /// <summary>Creates a canvas with clipping enabled.</summary>
        public CanvasView() => ClipToBounds = true;

        /// <summary>Paints at twice the physical resolution and filters the result to the canvas bounds.</summary>
        public bool Antialias { get; set; }

        /// <summary>Raised while the canvas is drawing. The event data is valid only during the callback.</summary>
        public event EventHandler<CanvasDrawEventArgs> Rendering;

        /// <summary>Invokes the drawing callback within the canvas bounds.</summary>
        protected override void Draw(DrawingContext context)
        {
            var handler = Rendering;
            if (handler == null) return;
            context.DrawCanvas(Bounds, Antialias, () => handler(this, new CanvasDrawEventArgs(context, GlobalPosition, Size)));
        }
    }
}
