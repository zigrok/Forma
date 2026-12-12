// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma;
using Microsoft.Xna.Framework;

internal sealed class Painter(FontCache fonts, Action<Element, ICanvas2D> draw)
{
#if FIDELITY_THORVG
    private readonly List<ThorvgLayer> _svgCanvases = [];
#endif
    public Control Create(Box box, Vector2 parentOrigin)
    {
        var style = box.Style;
        var origin = new Vector2(box.Bounds.Left, box.Bounds.Top);
        var size = new Vector2(box.Bounds.Width, box.Bounds.Height);
        var node = new Control { Position = origin - parentOrigin, Size = size };
        var radius = style.Length("border-radius");
        var color = Style.Color(style.Get("background-color", "transparent"));
        var chrome = new Forma.Border
        {
            Size = size,
            CornerRadius = new CornerRadius(radius),
            Background = color.A > 0 ? new SolidColorBrush(Color.FromNonPremultiplied(color.R, color.G, color.B, color.A)) : null,
            BorderBrush = new SolidColorBrush(box.Border.Color != Color.Transparent ? box.Border.Color
                : box.Top.Color != Color.Transparent ? box.Top.Color : box.Bottom.Color),
            BorderThickness = new Thickness(box.Border.Width, box.Top.Width, box.Border.Width, box.Bottom.Width),
        };
        if (ParseShadow(style.Get("box-shadow")) is { } shadow) chrome.Shadows.Add(shadow);
        if (chrome.Background != null || chrome.BorderThickness != Thickness.Zero || chrome.Shadows.Count != 0)
            node.AddChild(chrome);

        if (box.Top.Width != box.Border.Width && box.Top.Color != box.Border.Color && box.Border.Width > 0)
        {
            var band = new Layer((layer, target) =>
            {
                var point = layer.GlobalPosition;
                var left = point + new Vector2(radius, 0);
                var right = point + new Vector2(size.X - radius, box.Top.Width);
                var shape = new DrawingPath().MoveTo(left).HorizontalTo(right.X + radius * .55f)
                    .LineTo(right + new Vector2(radius * .72f, 0)).HorizontalTo(left.X - radius * .72f).Close();
                target.FillPath(shape, box.Top.Color);
            }) { Size = size };
            node.AddChild(band);
        }

        var outline = Border.Parse(style.Get("outline"));
        if (outline.Width > 0)
        {
            var offset = style.Length("outline-offset");
            var extent = offset + outline.Width;
            node.AddChild(new Forma.Border
            {
                Position = new Vector2(-extent),
                Size = size + new Vector2(extent * 2),
                CornerRadius = new CornerRadius(radius + extent),
                BorderBrush = new SolidColorBrush(outline.Color),
                BorderThickness = new Thickness(outline.Width),
            });
        }

        if (box.Element.Tag == "canvas") node.AddChild(CreateCanvas(box, origin));
        if (box.Lines.Length > 0)
        {
            var font = fonts.Get(style);
            var lineHeight = fonts.LineHeight(style);
            var tracking = style.Length("letter-spacing");
            var centered = style.Get("text-align") == "center";
            var leading = (lineHeight - font.Face.GetMetrics(font.Size).LineHeight) / 2;
            var label = new Label
            {
                Text = string.Join('\n', box.Lines),
                UIFont = font,
                FontColor = Style.Color(style.Get("color", "#ffffff")),
                Padding = Thickness.Zero,
                Position = new Vector2(box.Content.Left - (centered ? tracking / 2 : 0), box.Content.Top + leading) - origin,
                Size = new Vector2(box.Content.Width, box.Content.Height),
                HorizontalAlignment = centered ? HorizontalAlignment.Center : HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                LineHeight = lineHeight,
                LetterSpacing = tracking,
            };
            if (ParseShadow(style.Get("text-shadow")) is { } textShadow)
                label.Effect = new DropShadowEffect
                {
                    Offset = textShadow.Offset,
                    BlurRadius = textShadow.BlurRadius,
                    Color = textShadow.Color,
                };
            node.AddChild(label);
        }

        var children = node;
        if (style.Get("overflow") is "auto" or "hidden")
        {
            children = new Control
            {
                Position = new Vector2(box.Border.Width, box.Top.Width),
                Size = new Vector2(size.X - box.Border.Width * 2, size.Y - box.Top.Width - box.Bottom.Width),
                ClipContents = true,
            };
            node.AddChild(children);
        }
        foreach (var child in box.Children)
            children.AddChild(Create(child, origin + (ReferenceEquals(children, node) ? Vector2.Zero : children.Position)));
        return node;
    }

    public Control CreateCanvas(Box box, Vector2 parentOrigin)
    {
#if FIDELITY_THORVG
        var layer = new ThorvgLayer(box.Element.Id == "speed-dial", canvas => draw(box.Element, canvas));
        _svgCanvases.Add(layer);
#else
        var layer = new Layer((element, target) => draw(box.Element,
            new Canvas2D(target, element.GlobalPosition, element.Size.X, element.Size.Y)));
#endif
        layer.Position = new Vector2(box.Content.Left, box.Content.Top) - parentOrigin;
        layer.Size = new Vector2(box.Content.Width, box.Content.Height);
        layer.ClipToBounds = true;
        return layer;
    }

    public void PrepareCanvases(int speed)
    {
#if FIDELITY_THORVG
        foreach (var canvas in _svgCanvases) canvas.Prepare(speed);
#endif
    }

    private static BoxShadow? ParseShadow(string expression)
    {
        if (expression.Length == 0) return null;
        var parts = expression.Split(' ');
        float Pixels(string value) => Style.Number(value[..^2]);
        return new BoxShadow(Style.Color(parts[3]), new Vector2(Pixels(parts[0]), Pixels(parts[1])), Pixels(parts[2]));
    }

    private sealed class Layer(Action<Layer, DrawingContext> draw) : DrawingElement
    {
        protected override void Draw(DrawingContext context) => draw(this, context);
    }
}
