// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Forma;

/// <summary>
/// Bridges native contacts to a retained UI pointer. Feed events on the UI thread,
/// then pass one Sample per frame to UIContext.Update instead of a synthesized mouse.
/// The first finger owns capture. Other fingers cannot release or inherit it.
/// </summary>
public sealed class TouchPointer
{
    private readonly Queue<MouseState> _edges = new();
    private long? _owner;
    private Point _position;
    private bool _secondary;
    private bool _moving;

    /// <summary>Creates an idle pointer with no captured contact or pending input.</summary>
    public TouchPointer() { }

    /// <summary>Ignore small finger movements around the initial press, in drawable pixels.</summary>
    public float MovementThreshold { get; set; }

    private bool _cancel;
    private static readonly Point Outside = new(-32768, -32768);

    /// <summary>Map local surface coordinates to drawable pixels before UIContext applies DisplayScale.</summary>
    public static Point ToPixels(Vector2 location, Vector2 surface, Point drawable)
    {
        if (!(surface.X > 0 && surface.Y > 0 && drawable.X > 0 && drawable.Y > 0))
            throw new ArgumentOutOfRangeException(nameof(surface), "Both surfaces must have positive dimensions.");
        return new Point((int)MathF.Round(location.X * drawable.X / surface.X),
                         (int)MathF.Round(location.Y * drawable.Y / surface.Y));
    }

    /// <summary>Capture a press. Secondary contacts can drive a host camera instead of a UI click.</summary>
    public void Begin(long id, Point pixels, bool secondary = false)
    {
        if (_owner.HasValue) return;
        _owner = id;
        _position = pixels;
        _secondary = secondary;
        _moving = false;
        _edges.Enqueue(State(true));
    }

    /// <summary>Coalesce motion while preserving press and release positions.</summary>
    public void Move(long id, Point pixels)
    {
        if (_owner != id) return;
        if (!_moving && MovementThreshold > 0 &&
            Vector2.DistanceSquared(_position.ToVector2(), pixels.ToVector2()) < MovementThreshold * MovementThreshold)
            return;
        _moving = true;
        _position = pixels;
    }

    /// <summary>Queue a release at the last reported position.</summary>
    public void End(long id)
    {
        if (_owner != id) return;
        _edges.Enqueue(State(false));
        _owner = null;
    }

    /// <summary>Cancel a specific contact, or all pending input on interruption or resize.</summary>
    public void Cancel(long? id = null)
    {
        if (id.HasValue && id != _owner) return;
        _owner = null;
        _edges.Clear();
        _cancel = true;
    }

    /// <summary>Return one transition per update. Park the pointer after release so hover cannot linger.</summary>
    public MouseState Sample(UIContext context = null)
    {
        if (_cancel)
        {
            _cancel = false;
            context?.ResetPlatformInput();
        }
        if (context != null && (_edges.Count > 0 || _owner.HasValue))
        {
            context.TouchscreenAvailable = true;
            context.InputModality = InputModality.Touch;
        }
        if (_edges.Count > 0) return _edges.Dequeue();
        if (!_owner.HasValue) _position = Outside;
        return State(_owner.HasValue);
    }

    private MouseState State(bool down) => new(_position.X, _position.Y, 0,
        down && !_secondary ? ButtonState.Pressed : ButtonState.Released, ButtonState.Released,
        down && _secondary ? ButtonState.Pressed : ButtonState.Released, ButtonState.Released, ButtonState.Released);
}
