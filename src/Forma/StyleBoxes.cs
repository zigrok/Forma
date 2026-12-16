// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT
// API concepts are inspired by Godot Engine's scene/resources/style_box*.cpp;
// see THIRD-PARTY-NOTICES.md.

using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Forma
{
    /// <summary>Drawable theme surface inspired by Godot's StyleBox resource family.</summary>
    public abstract class StyleBox
    {
        public Thickness ContentMargin { get; set; }
        public abstract void Draw(UIRenderContext context, Rectangle bounds);
    }

    /// <summary>A no-op style box used to reserve content margins without drawing a surface.</summary>
    public sealed class StyleBoxEmpty : StyleBox
    {
        public override void Draw(UIRenderContext context, Rectangle bounds) { }
    }

    /// <summary>Color-filled style box with configurable border and rounded corners.</summary>
    public sealed class StyleBoxFlat : StyleBox
    {
        private const int MaximumCachedPaints = 32;
        private Dictionary<(Point Size, Vector2 Phase, float Scale), FractionalBorderPaint> _paintCache;

        public Color BackgroundColor { get; set; } = Color.White;
        public Color BorderColor { get; set; } = Color.Transparent;
        public int BorderWidth { get; set; }
        public int CornerRadius { get; set; }
        /// <summary>Uses physical pixel coverage for the rounded border and fill.</summary>
        public bool AntialiasChrome { get; set; }

        public override void Draw(UIRenderContext context, Rectangle bounds)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0) return;
            var limit = Math.Min(bounds.Width, bounds.Height) / 2;
            var radius = Math.Clamp(CornerRadius, 0, limit);
            var border = BorderColor.A == 0 ? 0 : Math.Clamp(BorderWidth, 0, limit);
            if (AntialiasChrome && radius > 0 && TryDrawCoverage(context, bounds, radius, border)) return;
            if (border == 0)
            {
                context.FillRounded(bounds, BackgroundColor, radius);
                return;
            }
            context.FillRounded(bounds, BorderColor, radius);
            var content = new Rectangle(bounds.X + border, bounds.Y + border, bounds.Width - border * 2, bounds.Height - border * 2);
            context.FillRounded(content, BackgroundColor, Math.Max(0, radius - border));
        }

        private bool TryDrawCoverage(UIRenderContext context, Rectangle bounds, int radius, int border)
        {
            if (!context.Drawing.HasDefaultPaintState) return false;
            var scale = context.DisplayScale;
            var inset = UIRenderContext.GetVisibleHairlineThickness(border, scale);
            if (Math.Min(bounds.Width, bounds.Height) <= inset * 2) return false;

            // Share coverage between equally sized controls at the same subpixel phase,
            // including controls that move by whole pixels as their list scrolls.
            var x = MathF.Round(bounds.X * scale * 8) / 8;
            var y = MathF.Round(bounds.Y * scale * 8) / 8;
            var offset = new Vector2(MathF.Floor(x), MathF.Floor(y));
            var phase = new Vector2(x, y) - offset;
            var size = new Point(bounds.Width, bounds.Height);
            var key = (size, phase, scale);
            _paintCache ??= new Dictionary<(Point, Vector2, float), FractionalBorderPaint>();
            if (!_paintCache.TryGetValue(key, out var paint))
            {
                if (_paintCache.Count >= MaximumCachedPaints) _paintCache.Clear();
                _paintCache.Add(key, paint = new FractionalBorderPaint());
            }
            return paint.TryDraw(context, phase / scale, size.ToVector2(), new Thickness(inset),
                new CornerRadius(radius), new CornerRadius(MathF.Max(0, radius - inset)),
                BorderColor, BackgroundColor, offset / scale);
        }
    }

    /// <summary>Texture-backed style surface, optionally rendered as a nine-patch.</summary>
    public sealed class StyleBoxTexture : StyleBox
    {
        public Texture2D Texture { get; set; }
        public Thickness PatchMargin { get; set; }
        public Color Modulate { get; set; } = Color.White;
        public override void Draw(UIRenderContext context, Rectangle bounds)
        {
            if (Texture == null) return;
            var left = System.Math.Max(0, System.Math.Min(Texture.Width, (int)PatchMargin.Left));
            var top = System.Math.Max(0, System.Math.Min(Texture.Height, (int)PatchMargin.Top));
            var right = System.Math.Max(0, System.Math.Min(Texture.Width - left, (int)PatchMargin.Right));
            var bottom = System.Math.Max(0, System.Math.Min(Texture.Height - top, (int)PatchMargin.Bottom));
            if (left == 0 && top == 0 && right == 0 && bottom == 0)
            {
                context.SpriteBatch.Draw(Texture, bounds, Modulate);
                return;
            }
            var middleSourceWidth = System.Math.Max(0, Texture.Width - left - right);
            var middleSourceHeight = System.Math.Max(0, Texture.Height - top - bottom);
            var middleDestinationWidth = System.Math.Max(0, bounds.Width - left - right);
            var middleDestinationHeight = System.Math.Max(0, bounds.Height - top - bottom);
            DrawPatch(context, new Rectangle(0, 0, left, top), new Rectangle(bounds.Left, bounds.Top, left, top));
            DrawPatch(context, new Rectangle(left, 0, middleSourceWidth, top), new Rectangle(bounds.Left + left, bounds.Top, middleDestinationWidth, top));
            DrawPatch(context, new Rectangle(Texture.Width - right, 0, right, top), new Rectangle(bounds.Right - right, bounds.Top, right, top));
            DrawPatch(context, new Rectangle(0, top, left, middleSourceHeight), new Rectangle(bounds.Left, bounds.Top + top, left, middleDestinationHeight));
            DrawPatch(context, new Rectangle(left, top, middleSourceWidth, middleSourceHeight), new Rectangle(bounds.Left + left, bounds.Top + top, middleDestinationWidth, middleDestinationHeight));
            DrawPatch(context, new Rectangle(Texture.Width - right, top, right, middleSourceHeight), new Rectangle(bounds.Right - right, bounds.Top + top, right, middleDestinationHeight));
            DrawPatch(context, new Rectangle(0, Texture.Height - bottom, left, bottom), new Rectangle(bounds.Left, bounds.Bottom - bottom, left, bottom));
            DrawPatch(context, new Rectangle(left, Texture.Height - bottom, middleSourceWidth, bottom), new Rectangle(bounds.Left + left, bounds.Bottom - bottom, middleDestinationWidth, bottom));
            DrawPatch(context, new Rectangle(Texture.Width - right, Texture.Height - bottom, right, bottom), new Rectangle(bounds.Right - right, bounds.Bottom - bottom, right, bottom));
        }
        private void DrawPatch(UIRenderContext context, Rectangle source, Rectangle destination)
        {
            if (source.Width > 0 && source.Height > 0 && destination.Width > 0 && destination.Height > 0)
                context.SpriteBatch.Draw(Texture, destination, source, Modulate);
        }
    }
}
