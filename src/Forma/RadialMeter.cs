// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using System.Globalization;
using Microsoft.Xna.Framework;

namespace Forma
{
    /// <summary>A read-only semicircular range indicator with a needle and optional progress arc.</summary>
    public sealed class RadialMeter : DrawingElement
    {
        private const int ArcSteps = 60;
        private const int TickCount = 12;
        private const float Radius = 46;
        private static readonly DrawingPath[] Arcs = CreateArcs();
        private static readonly DrawingPath Ticks = CreateTicks();
        private static readonly DrawingPath Needle = new DrawingPath().MoveTo(new Vector2(-3, -1.2f))
            .LineTo(new Vector2(Radius - 2, 0)).LineTo(new Vector2(-3, 1.2f)).Close();
        private static readonly DrawingPath Pivot = new DrawingPath().MoveTo(new Vector2(-3, 0))
            .ArcTo(new Vector2(3), 0, false, true, new Vector2(3, 0))
            .ArcTo(new Vector2(3), 0, false, true, new Vector2(-3, 0)).Close();

        private readonly SolidColorBrush _trackBrush = new SolidColorBrush(new Color(48, 69, 93));
        private readonly SolidColorBrush _arcBrush = new SolidColorBrush(new Color(82, 230, 243));
        private readonly SolidColorBrush _tickBrush = new SolidColorBrush(new Color(174, 199, 222));
        private float _minimum;
        private float _maximum = 100;
        private float _value;

        public RadialMeter() => IsHitTestVisible = false;

        public float Minimum { get => _minimum; set => SetFinite(ref _minimum, value, nameof(Minimum)); }
        public float Maximum { get => _maximum; set => SetFinite(ref _maximum, value, nameof(Maximum)); }
        public float Value { get => _value; set => SetFinite(ref _value, value, nameof(Value)); }
        public Color TrackColor { get => _trackBrush.Color; set => _trackBrush.Color = value; }
        public Color ArcColor { get => _arcBrush.Color; set => _arcBrush.Color = value; }
        public Color TickColor { get => _tickBrush.Color; set => _tickBrush.Color = value; }
        public Color NeedleColor { get; set; } = Color.White;
        public bool ShowArc { get; set; } = true;

        public float Ratio => Maximum > Minimum
            ? (float)Math.Clamp(((double)Value - Minimum) / ((double)Maximum - Minimum), 0, 1)
            : 0;
        public float NeedleAngleRadians => MathF.PI * (1 + Ratio);
        public override AccessibilityRole AccessibilityRole => AccessibilityRole.ProgressBar;
        public override string AccessibilityValue => Value.ToString(CultureInfo.InvariantCulture);
        public override Vector2 GetMinimumSize() => Vector2.Max(CustomMinimumSize, new Vector2(40, 22));

        protected override void Draw(DrawingContext context)
        {
            var scale = MathF.Min(Size.X / 100, Size.Y / 54);
            if (scale <= 0) return;

            var origin = GlobalPosition + new Vector2(Size.X / 2, (Size.Y + 44 * scale) / 2);
            var transform = Matrix.CreateScale(scale, scale, 1) * Matrix.CreateTranslation(origin.X, origin.Y, 0);
            context.StrokePath(Arcs[ArcSteps], _trackBrush, Bounds, 3 * scale, transform);
            var arcIndex = (int)MathF.Round(Ratio * ArcSteps);
            if (ShowArc && arcIndex > 0)
                context.StrokePath(Arcs[arcIndex], _arcBrush, Bounds, 3 * scale, transform);
            context.StrokePath(Ticks, _tickBrush, Bounds, 1 * scale, transform);
            context.FillPath(Needle, NeedleColor, Matrix.CreateRotationZ(NeedleAngleRadians) * transform);
            context.FillPath(Pivot, ArcColor, transform);
        }

        private void SetFinite(ref float field, float value, string property)
        {
            if (!float.IsFinite(value)) throw new ArgumentOutOfRangeException(property);
            if (field == value) return;
            field = value;
            OnPropertyChanged(property);
        }

        private static DrawingPath[] CreateArcs()
        {
            var paths = new DrawingPath[ArcSteps + 1];
            for (var index = 1; index <= ArcSteps; index++)
            {
                var angle = MathF.PI * (1 + (float)index / ArcSteps);
                var arc = new DrawingPath().MoveTo(new Vector2(-Radius, 0))
                    .ArcTo(new Vector2(Radius), 0, false, true, Point(angle, Radius));
                arc.Freeze();
                paths[index] = arc;
            }
            return paths;
        }

        private static DrawingPath CreateTicks()
        {
            var path = new DrawingPath();
            for (var index = 0; index <= TickCount; index++)
            {
                var angle = MathF.PI * (1 + (float)index / TickCount);
                var outer = Radius - 5;
                var inner = outer - (index % 3 == 0 ? 6 : 3);
                path.MoveTo(Point(angle, inner)).LineTo(Point(angle, outer));
            }
            path.Freeze();
            return path;
        }

        private static Vector2 Point(float angle, float radius) => new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;
    }
}
