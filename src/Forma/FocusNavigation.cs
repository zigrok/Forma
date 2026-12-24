// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Forma
{
    /// <summary>Combines directional input into one eight-way step in screen coordinates.</summary>
    public static class FocusNavigation
    {
        /// <summary>Returns a direction on a new press only. Up is negative Y. Releasing half a
        /// diagonal or holding the stick steady does not produce another step.</summary>
        public static Vector2 PressedDirection(KeyboardState keyboard, KeyboardState previousKeyboard,
            GamePadState pad = default, GamePadState previousPad = default)
        {
            var keys = ArrowDirection(keyboard);
            if (NewAxis(keys, ArrowDirection(previousKeyboard))) return keys;
            var buttons = PadDirection(pad);
            if (NewAxis(buttons, PadDirection(previousPad))) return buttons;
            var stick = StickDirection(pad.ThumbSticks.Left);
            return NewAxis(stick, StickDirection(previousPad.ThumbSticks.Left)) ? stick : Vector2.Zero;
        }

        private static bool NewAxis(Vector2 current, Vector2 previous) =>
            (current.X != 0 && current.X != previous.X) || (current.Y != 0 && current.Y != previous.Y);

        internal static Vector2 ArrowDirection(KeyboardState state) => new Vector2(
            (state.IsKeyDown(Keys.Right) ? 1 : 0) - (state.IsKeyDown(Keys.Left) ? 1 : 0),
            (state.IsKeyDown(Keys.Down) ? 1 : 0) - (state.IsKeyDown(Keys.Up) ? 1 : 0));

        private static Vector2 PadDirection(GamePadState pad) => new Vector2(
            (pad.IsButtonDown(Buttons.DPadRight) ? 1 : 0) - (pad.IsButtonDown(Buttons.DPadLeft) ? 1 : 0),
            (pad.IsButtonDown(Buttons.DPadDown) ? 1 : 0) - (pad.IsButtonDown(Buttons.DPadUp) ? 1 : 0));

        private static Vector2 StickDirection(Vector2 stick)
        {
            if (stick.LengthSquared() < .25f) return Vector2.Zero;
            // Half an octant on either side of the nearest compass direction.
            const float tangent = .41421356f;
            return new Vector2(MathF.Abs(stick.X) < tangent * MathF.Abs(stick.Y) ? 0 : Math.Sign(stick.X),
                MathF.Abs(stick.Y) < tangent * MathF.Abs(stick.X) ? 0 : -Math.Sign(stick.Y));
        }
    }

    public sealed partial class UIContext
    {
        /// <summary>Moves focus along a screen-space vector within the active focus group and modal scope.</summary>
        public bool MoveFocusDirectionally(Vector2 direction)
        {
            var target = FindFocusTarget(FocusedControl, direction);
            if (target == null) return false;
            SetFocus(target);
            return FocusedControl == target;
        }

        /// <summary>Finds a focusable neighbor using live bounds without changing focus. Supply an
        /// optional candidate list to restrict navigation to a presenter's own actions. Explicit
        /// cardinal neighbors take precedence when eligible and inside the candidate set.</summary>
        public Control FindFocusTarget(Control origin, Vector2 direction, IReadOnlyList<Control> candidates = null)
        {
            if (!CanFocus(origin) || direction == Vector2.Zero || !float.IsFinite(direction.LengthSquared())) return null;
            var neighbor = direction.Y == 0 ? (direction.X < 0 ? origin.FocusNeighborLeft : origin.FocusNeighborRight)
                : direction.X == 0 ? (direction.Y < 0 ? origin.FocusNeighborTop : origin.FocusNeighborBottom) : null;
            if (candidates == null)
            {
                var controls = new List<Control>();
                var modal = GetActiveModalPopup();
                if (modal != null) CollectFocusable(modal, controls);
                else foreach (var root in _roots) CollectFocusable(root, controls);
                candidates = controls;
            }

            var from = origin.Bounds;
            if (from.Width <= 0 || from.Height <= 0) return null;
            var center = new Vector2(from.X + from.Width * .5f, from.Y + from.Height * .5f);
            var axis = Vector2.Normalize(direction);
            bool diagonal = axis.X != 0 && axis.Y != 0;
            Control best = null;
            float bestScore = float.PositiveInfinity;
            for (int i = 0; i < candidates.Count; i++)
            {
                var candidate = candidates[i];
                if (candidate == origin || !CanFocus(candidate) || !WithinDirectionalGroup(origin, candidate)) continue;
                var to = candidate.Bounds;
                if (to.Width <= 0 || to.Height <= 0) continue;
                if (candidate == neighbor) return candidate;
                var delta = new Vector2(to.X + to.Width * .5f, to.Y + to.Height * .5f) - center;
                float forward = Vector2.Dot(delta, axis);
                float lateral = MathF.Abs(delta.X * axis.Y - delta.Y * axis.X);
                // Require progress on both axes for a diagonal. A small overlap between
                // cardinal cones keeps staggered rows reachable with four directions.
                if (forward <= 0 || (diagonal ? lateral >= forward : lateral > forward * 1.25f)) continue;
                // Different widths or padding can move the center of a row by a few
                // pixels. Such an aligned neighbor is not a diagonal destination.
                if (diagonal && (MathF.Abs(delta.X) < Math.Min(from.Width, to.Width) * .5f ||
                                 MathF.Abs(delta.Y) < Math.Min(from.Height, to.Height) * .5f)) continue;
                float score = delta.LengthSquared() + lateral * lateral;
                if (score < bestScore) { bestScore = score; best = candidate; }
            }
            return best;
        }
    }
}
