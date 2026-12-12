// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

#if FIDELITY_THORVG
using System.Text;
using Forma;
using Microsoft.Xna.Framework;

internal sealed class ThorvgLayer(bool animated, Action<ICanvas2D> draw) : Control
{
    private readonly Image _image = new() { ExpandMode = TextureRectExpandMode.IgnoreSize, Stretch = ImageStretch.Fill };
    private int? _lastState;

    public void Prepare(int speed)
    {
        var state = animated ? speed : 0;
        if (_lastState == state) return;
        if (_lastState == null)
        {
            _image.Size = Size;
            AddChild(_image);
        }
        var canvas = new SvgCanvas(Size.X, Size.Y);
        draw(canvas);
        _image.ScalableSource = canvas.Complete();
        _lastState = state;
    }
}

/// <summary>Compares the same canvas operations through Forma's existing ThorVG SVG profile.</summary>
internal sealed class SvgCanvas(float width, float height) : ICanvas2D
{
    private readonly StringBuilder _shapes = new();
    private int _gradients;

    public Vector2 Origin => Vector2.Zero;
    public float Width => width;
    public float Height => height;

    public SvgImageSource Complete()
    {
        var header = FormattableString.Invariant(
            $"<svg xmlns='http://www.w3.org/2000/svg' width='{MathF.Ceiling(width)}' height='{MathF.Ceiling(height)}' viewBox='0 0 {width} {height}' preserveAspectRatio='none'>");
        return SvgImageSource.FromMemory(Encoding.UTF8.GetBytes(header + _shapes + "</svg>"));
    }

    public void Arc(float x, float y, float radius, float from, float to, Color color, float thickness, Brush? gradient = null)
    {
        var start = Point(x, y, radius, from);
        var end = Point(x, y, radius, to);
        var stroke = ColorHex(color);
        if (gradient is LinearGradientBrush linear)
        {
            var id = $"dial-gradient-{_gradients++}";
            Add($"<defs><linearGradient id='{id}' gradientUnits='userSpaceOnUse' x1='{linear.StartPoint.X}' y1='{linear.StartPoint.Y}' x2='{linear.EndPoint.X}' y2='{linear.EndPoint.Y}'>");
            foreach (var stop in linear.GradientStops)
                Add($"<stop offset='{stop.Offset}' stop-color='{ColorHex(stop.Color)}' stop-opacity='{Alpha(stop.Color)}'/>");
            Add($"</linearGradient></defs>");
            stroke = $"url(#{id})";
        }
        Add($"<path d='M {start.X} {start.Y} A {radius} {radius} 0 {(to - from > 180 ? 1 : 0)} 1 {end.X} {end.Y}' fill='none' stroke='{stroke}' stroke-width='{thickness}' stroke-linecap='round'/>");
    }

    public void Line(float x, float y, float endX, float endY, Color color, float thickness, bool round = false)
        => Add($"<line x1='{x}' y1='{y}' x2='{endX}' y2='{endY}' stroke='{ColorHex(color)}' stroke-opacity='{Alpha(color)}' stroke-width='{thickness}' stroke-linecap='{(round ? "round" : "butt")}'/>");

    public void GlowLine(float x, float y, float endX, float endY, Color glow, Color color)
    {
        Line(x, y, endX, endY, new Color(glow.R, glow.G, glow.B, (byte)10), 15, true);
        Line(x, y, endX, endY, new Color(glow.R, glow.G, glow.B, (byte)18), 10, true);
        Line(x, y, endX, endY, new Color(glow.R, glow.G, glow.B, (byte)23), 6, true);
        Line(x, y, endX, endY, color, 2, true);
    }

    public void Fill(float x, float y, float width, float height, Color color)
        => Add($"<rect x='{x}' y='{y}' width='{width}' height='{height}' fill='{ColorHex(color)}' fill-opacity='{Alpha(color)}'/>");

    public void Circle(float x, float y, float radius, Color fill, Color outline, float thickness)
        => Add($"<circle cx='{x}' cy='{y}' r='{radius}' fill='{ColorHex(fill)}' stroke='{ColorHex(outline)}' stroke-width='{thickness}'/>");

    private void Add(FormattableString markup) => _shapes.Append(FormattableString.Invariant(markup));
    private static string ColorHex(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";
    private static float Alpha(Color color) => color.A / 255f;

    private static Vector2 Point(float x, float y, float radius, float degrees)
    {
        var angle = MathHelper.ToRadians(degrees);
        return new Vector2(x + MathF.Cos(angle) * radius, y + MathF.Sin(angle) * radius);
    }
}
#endif
