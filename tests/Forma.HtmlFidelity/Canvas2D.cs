// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma;
using Microsoft.Xna.Framework;

internal interface ICanvas2D
{
    Vector2 Origin { get; }
    float Width { get; }
    float Height { get; }
    void Arc(float x, float y, float radius, float from, float to, Color color, float thickness, Brush? gradient = null);
    void Line(float x, float y, float endX, float endY, Color color, float thickness, bool round = false);
    void GlowLine(float x, float y, float endX, float endY, Color glow, Color color);
    void Fill(float x, float y, float width, float height, Color color);
    void Circle(float x, float y, float radius, Color fill, Color outline, float thickness);
}

/// <summary>Canvas operations translated to Forma vector drawing on the game graphics device.</summary>
internal sealed class Canvas2D(DrawingContext context, Vector2 origin, float width, float height) : ICanvas2D
{
    private static readonly StrokeStyle RoundCaps = new()
    {
        StartLineCap = StrokeLineCap.Round,
        EndLineCap = StrokeLineCap.Round,
    };

    public Vector2 Origin => origin;
    public float Width => width;
    public float Height => height;

    public void Arc(float x, float y, float radius, float from, float to, Color color, float thickness, Brush? gradient = null)
    {
        var center = origin + new Vector2(x, y);
        var start = center + Point(from, radius);
        var end = center + Point(to, radius);
        var path = new DrawingPath().MoveTo(start).ArcTo(new Vector2(radius), 0, to - from > 180, true, end);
        Stroke(path, gradient ?? new SolidColorBrush(color), thickness, true);
    }

    public void Line(float x, float y, float endX, float endY, Color color, float thickness, bool round = false)
    {
        var path = new DrawingPath().MoveTo(origin + new Vector2(x, y)).LineTo(origin + new Vector2(endX, endY));
        Stroke(path, new SolidColorBrush(color), thickness, round);
    }

    public void GlowLine(float x, float y, float endX, float endY, Color glow, Color color)
    {
        var path = new DrawingPath().MoveTo(origin + new Vector2(x, y)).LineTo(origin + new Vector2(endX, endY));
        // A narrow translucent falloff around the live path. It uses the same vector route as the needle.
        Stroke(path, new SolidColorBrush(glow * (10f / 255)), 15, true);
        Stroke(path, new SolidColorBrush(glow * (18f / 255)), 10, true);
        Stroke(path, new SolidColorBrush(glow * (23f / 255)), 6, true);
        Stroke(path, new SolidColorBrush(color), 2, true);
    }

    public void Fill(float x, float y, float width, float height, Color color)
    {
        var start = origin + new Vector2(x, y);
        var path = new DrawingPath().MoveTo(start).HorizontalTo(start.X + width)
            .VerticalTo(start.Y + height).HorizontalTo(start.X).Close();
        context.FillPath(path, color);
    }

    public void Circle(float x, float y, float radius, Color fill, Color outline, float thickness)
    {
        var center = origin + new Vector2(x, y);
        var path = new DrawingPath().MoveTo(center - new Vector2(radius, 0))
            .ArcTo(new Vector2(radius), 0, false, true, center + new Vector2(radius, 0))
            .ArcTo(new Vector2(radius), 0, false, true, center - new Vector2(radius, 0)).Close();
        context.FillPath(path, fill);
        Stroke(path, new SolidColorBrush(outline), thickness, true);
    }

    private void Stroke(DrawingPath path, Brush brush, float thickness, bool round)
        => context.StrokePath(path, brush, Rectangle.Empty, thickness, Matrix.Identity, round ? RoundCaps : null, .12f);

    private static Vector2 Point(float degrees, float radius)
    {
        var angle = MathHelper.ToRadians(degrees);
        return new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;
    }
}

internal static class Fixtures
{
    public static void Draw(Element target, ICanvas2D canvas, FixtureData data, int speed, bool glow)
    {
        if (target.Id == "blueprint") Blueprint(canvas, data.Map);
        if (target.Id == "speed-dial") Dial(canvas, speed, data.MaximumSpeed, glow);
    }

    private static void Dial(ICanvas2D canvas, int speed, int maxSpeed, bool glow)
    {
        var ratio = Math.Clamp((float)speed / maxSpeed, 0, 1);
        var x = canvas.Width / 2;
        var y = canvas.Height - 9;
        var radius = Math.Min(x - 11, y - 7);
        var angle = 180 + ratio * 180;
        var accent = new Color(82, 230, 243);
        canvas.Arc(x, y, radius, 180, 360, new Color(48, 69, 93), 4);
        if (ratio > 0)
        {
            var gradient = new LinearGradientBrush
            {
                StartPoint = canvas.Origin + new Vector2(x - radius, 0),
                EndPoint = canvas.Origin + new Vector2(x + radius, 0),
                RelativeCoordinates = false,
                GradientStops =
                [
                    new GradientStop(0, new Color(36, 126, 170)),
                    new GradientStop(.75f, accent),
                    new GradientStop(1, new Color(230, 251, 255)),
                ],
            };
            canvas.Arc(x, y, radius, 180, angle, Color.White, 4, gradient);
        }

        for (var tick = 0; tick <= 12; tick++)
        {
            var major = tick % 3 == 0;
            var radians = MathF.PI * (1 + tick / 12f);
            var inner = radius - (major ? 14 : 10);
            var outer = radius - 6;
            var color = tick / 12f <= ratio ? new Color(195, 232, 245) : new Color(104, 126, 150);
            canvas.Line(x + MathF.Cos(radians) * inner, y + MathF.Sin(radians) * inner,
                x + MathF.Cos(radians) * outer, y + MathF.Sin(radians) * outer, color, major ? 1.75f : 1);
        }

        var direction = angle * MathF.PI / 180;
        var needleX = x + MathF.Cos(direction) * (radius - 5);
        var needleY = y + MathF.Sin(direction) * (radius - 5);
        var needle = new Color(239, 250, 255);
        if (glow) canvas.GlowLine(x, y, needleX, needleY, accent, needle);
        else canvas.Line(x, y, needleX, needleY, needle, 2, true);
        canvas.Circle(x, y, 4, new Color(17, 38, 58), accent, 1.5f);
    }

    private static void Blueprint(ICanvas2D canvas, MapSample map)
    {
        var scale = Math.Min((canvas.Width - 42) / map.Width, (canvas.Height - 36) / map.Height);
        var halfWidth = map.Width / 2f;
        var halfHeight = map.Height / 2f;
        float X(float offset) => canvas.Width / 2 + offset * scale;
        float Y(float offset) => canvas.Height / 2 + offset * scale;
        var grid = new Color(24, 57, 75);
        var edge = new Color(69, 202, 221);
        var wall = new Color(133, 232, 242);
        canvas.Fill(X(-halfWidth), Y(-halfHeight), map.Width * scale, map.Height * scale, new Color(11, 32, 48));
        for (var offset = 16; offset < map.Width; offset += 16)
            Line(offset - halfWidth, -halfHeight, offset - halfWidth, halfHeight, grid, 1);
        for (var offset = 16; offset < map.Height; offset += 16)
            Line(-halfWidth, offset - halfHeight, halfWidth, offset - halfHeight, grid, 1);
        Line(-halfWidth, -halfHeight, halfWidth, -halfHeight, edge, 1.5f);
        Line(-halfWidth, -halfHeight, -halfWidth, halfHeight, edge, 1.5f);
        Line(halfWidth, -halfHeight, halfWidth, halfHeight, edge, 1.5f);
        Line(-halfWidth, halfHeight, halfWidth, halfHeight, edge, 1.5f);
        foreach (var coordinates in map.Walls)
            Line(coordinates[0], coordinates[1], coordinates[2], coordinates[3], wall, 2.5f, true);
        foreach (var x in new[] { -.38f, .38f })
            foreach (var y in new[] { -.32f, .32f })
                canvas.Fill(X(map.Width * x) - 3, Y(map.Height * y) - 3, 6, 6,
                    x < 0 ? new Color(108, 219, 176) : new Color(173, 158, 242));

        void Line(float x, float y, float endX, float endY, Color color, float thickness, bool round = false)
            => canvas.Line(X(x), Y(y), X(endX), Y(endY), color, thickness, round);
    }
}
