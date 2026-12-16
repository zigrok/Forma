// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Collections.Generic;

namespace Forma
{
    /// <summary>Represents a navigation region without changing its child's layout.</summary>
    public sealed class FocusGroup : OverlayPanel
    {
        private Control _remembered;

        /// <summary>Creates a group that remembers focus and contains directional navigation.</summary>
        public FocusGroup() { }

        /// <summary>The name of the child to focus when there is no remembered child.</summary>
        public string InitialFocusName { get; set; }
        /// <summary>Whether returning to this group restores the most recently focused eligible child.</summary>
        public bool RememberFocus { get; set; } = true;
        /// <summary>Whether directional navigation stays within the active group.</summary>
        public bool ContainDirectionalFocus { get; set; } = true;
        /// <summary>Whether focus is currently within this navigation region.</summary>
        public bool IsActive { get; private set; }
        /// <summary>The accessibility role identifying this region as a group.</summary>
        public override AccessibilityRole AccessibilityRole => AccessibilityRole.Group;

        /// <summary>Focuses the remembered child, the named initial child, or the first eligible child.</summary>
        public bool TryFocus()
        {
            var context = Context;
            if (context == null) return false;

            var eligible = new List<Control>();
            Collect(this, context, eligible);
            var target = RememberFocus && eligible.Contains(_remembered) ? _remembered
                : eligible.Find(control => control.Name == InitialFocusName);
            if (target == null && eligible.Count > 0) target = eligible[0];
            if (target == null) return false;

            context.SetFocus(target);
            return ReferenceEquals(context.FocusedControl, target);
        }

        internal void UpdateFocusedChild(Control target)
        {
            var isActive = target != null;
            if (isActive && RememberFocus) _remembered = target;
            if (IsActive == isActive) return;
            IsActive = isActive;
            SetPseudoState("group-active", isActive);
            SetData("group-active", isActive ? "true" : null);
            OnPropertyChanged(nameof(IsActive));
        }

        internal static FocusGroup Find(Control control)
        {
            for (var current = control; current != null; current = current.VisualParent)
                if (current is FocusGroup group) return group;
            return null;
        }

        private void Collect(Control control, UIContext context, List<Control> eligible)
        {
            if (context.CanFocus(control)) eligible.Add(control);
            foreach (var child in control.VisualChildren)
                if (child is not FocusGroup) Collect(child, context, eligible);
        }
    }
}
