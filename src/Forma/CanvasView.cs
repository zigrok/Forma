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
        public Vector2 Origin { get; }
        public Vector2 Size { get; }
    }

    /// <summary>A clipped canvas that paints through a typed callback on Forma's vector renderer.</summary>
    public sealed class CanvasView : DrawingElement
    {
        public CanvasView() => ClipToBounds = true;

        /// <summary>Paints at twice the physical resolution and filters the result to the canvas bounds.</summary>
        /// <remarks>When the renderer cannot isolate the canvas, it draws directly. A retained replay
        /// containing <see cref="CanvasCommand.ClearRect"/> or <see cref="CanvasCommand.FillPathDestinationOut"/>
        /// requires the isolated backing.</remarks>
        public bool Antialias { get; set; }

        public event EventHandler<CanvasDrawEventArgs> Rendering;

        protected override void Draw(DrawingContext context)
        {
            var handler = Rendering;
            if (handler == null) return;
            context.DrawCanvas(Bounds, Antialias, () => handler(this, new CanvasDrawEventArgs(context, GlobalPosition, Size)));
        }
    }
}
