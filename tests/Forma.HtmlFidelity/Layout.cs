// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma;
using Microsoft.Xna.Framework;

internal sealed record Box(Element Element, Style Style, LayoutRect Bounds, LayoutRect Content,
    Border Border, Border Top, Border Bottom, string[] Lines, Box[] Children);
internal sealed record Styled(Element Element, Style Style, Styled[] Children);

internal sealed class Layout(Document document, int width, int height, string? focused, FontCache fonts, string mutation)
{
    public Box Create() => Measure(Cascade(document.Root, [], null), 0, 0, width);

    private Styled Cascade(Element element, Element[] ancestors, Style? parent)
    {
        var style = new Style(document, element, ancestors, parent, width, height, focused);
        return new Styled(element, style, element.Children.Select(child => Cascade(child, [.. ancestors, element], style))
            .Where(child => child.Style.Get("display") != "none").ToArray());
    }

    private Box Measure(Styled node, float x, float y, float available, bool stretch = true)
    {
        var s = node.Style;
        var margin = s.Edges("margin");
        var padding = s.Edges("padding");
        var border = Border.Parse(s.Get("border"));
        var top = Border.Parse(s.Get("border-top", s.Get("border")));
        var bottom = Border.Parse(s.Get("border-bottom", s.Get("border")));
        if (s.Get("border-color") is { Length: > 0 } borderColor)
        {
            var color = Style.Color(borderColor);
            border = border with { Color = color };
            top = top with { Color = color };
            bottom = bottom with { Color = color };
        }
        var outerWidth = s.Length("width", available, available - margin.Horizontal);
        if (!stretch && node.Element.Tag == "button")
            outerWidth = Math.Min(outerWidth, fonts.Measure(node.Element.Text, s) + padding.Horizontal + border.Width * 2);
        outerWidth = Math.Min(outerWidth, s.Length("max-width", available, outerWidth));
        x += margin.Left;
        y += margin.Top;
        if (mutation == "shift-preview" && node.Element.Id == "blueprint") x += 6;
        var contentX = x + border.Width + padding.Left;
        var contentY = y + top.Width + padding.Top;
        var contentWidth = Math.Max(0, outerWidth - padding.Horizontal - border.Width * 2);
        var lines = fonts.Lines(node.Element.Text, s, contentWidth);
        var lineHeight = fonts.LineHeight(s);
        var children = new List<Box>();
        var cursor = contentY + lines.Length * lineHeight;

        if (s.Get("display") == "grid" && node.Children.Length > 0)
        {
            var gap = s.Length("gap");
            var columns = Tracks(s.Get("grid-template-columns"), node.Children, contentWidth, gap);
            for (var index = 0; index < node.Children.Length; index += columns.Length)
            {
                var firstInRow = children.Count;
                var rowHeight = 0f;
                for (var column = 0; column < columns.Length && index + column < node.Children.Length; column++)
                {
                    var track = columns[column];
                    var child = node.Children[index + column];
                    var result = Measure(child, contentX + track.X, cursor, track.Width);
                    children.Add(result);
                    rowHeight = Math.Max(rowHeight, result.Bounds.Bottom + child.Style.Edges("margin").Bottom - cursor);
                }
                if (s.Get("align-items", "stretch") == "stretch")
                {
                    for (var item = firstInRow; item < children.Count; item++)
                    {
                        var child = children[item];
                        if (child.Style.Get("height").Length > 0) continue;
                        var bottomEdge = cursor + rowHeight - child.Style.Edges("margin").Bottom;
                        var difference = bottomEdge - child.Bounds.Bottom;
                        children[item] = child with
                        {
                            Bounds = new LayoutRect(child.Bounds.Left, child.Bounds.Top, child.Bounds.Right, bottomEdge),
                            Content = new LayoutRect(child.Content.Left, child.Content.Top, child.Content.Right, child.Content.Bottom + difference),
                        };
                    }
                }
                cursor += rowHeight;
                if (index + columns.Length < node.Children.Length) cursor += gap;
            }
        }
        else
        {
            foreach (var child in node.Children)
            {
                var result = Measure(child, contentX, cursor, contentWidth, stretch: false);
                cursor = result.Bounds.Bottom + child.Style.Edges("margin").Bottom;
                children.Add(result);
            }
        }

        var naturalHeight = cursor - y + padding.Bottom + bottom.Width;
        var preferredHeight = s.Length("height", fallback: naturalHeight);
        var outerHeight = Math.Max(s.Length("min-height"), Math.Min(preferredHeight, s.Length("max-height", fallback: preferredHeight)));
        return new Box(node.Element, s, LayoutRect.Create(x, y, outerWidth, outerHeight),
            LayoutRect.Create(contentX, contentY, contentWidth, Math.Max(0, outerHeight - padding.Vertical - top.Width - bottom.Width)),
            border, top, bottom, lines, children.ToArray());
    }

    private (float X, float Width)[] Tracks(string declaration, Styled[] children, float available, float gap)
    {
        // The spike resolves the fixture's subset of CSS track sizing, then asks Forma to arrange the columns.
        // GridPanel's intrinsic MinMax behavior is different from the CSS track-maximization step.
        var tokens = System.Text.RegularExpressions.Regex.Matches(declaration, @"minmax\([^)]*\)|[^ ]+").Select(match => match.Value).ToArray();
        if (tokens.Length == 1) return [(0, available)];
        var widths = new float[tokens.Length];
        var floors = new float[tokens.Length];
        var fractions = new float[tokens.Length];
        for (var i = 0; i < tokens.Length; i++)
        {
            var track = tokens[i];
            if (track == "auto")
            {
                widths[i] = fonts.Measure(children[i].Element.Text, children[i].Style);
                floors[i] = widths[i];
                continue;
            }
            var parts = track[7..^1].Split(',', StringSplitOptions.TrimEntries);
            floors[i] = Style.Number(parts[0].TrimEnd('p', 'x'));
            if (parts[1].EndsWith("fr", StringComparison.Ordinal))
                fractions[i] = Style.Number(parts[1][..^2]);
            else
                widths[i] = Style.Number(parts[1][..^2]);
        }
        var free = available - gap * (tokens.Length - 1) - floors.Sum();
        for (var i = 0; i < tokens.Length; i++)
        {
            if (fractions[i] > 0) continue;
            var extra = Math.Clamp(free, 0, widths[i] - floors[i]);
            widths[i] = floors[i] + extra;
            free -= extra;
        }
        var weight = fractions.Sum();
        for (var i = 0; i < tokens.Length; i++)
            if (fractions[i] > 0) widths[i] = floors[i] + Math.Max(0, free) * fractions[i] / weight;

        using var context = new UIContext { ViewportSize = new Vector2(available, 1) };
        var grid = new GridPanel { Size = context.ViewportSize, ColumnGap = gap };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridTrackSize.Pixels(1) });
        var probes = new Control[widths.Length];
        for (var i = 0; i < widths.Length; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridTrackSize.Pixels(widths[i]) });
            probes[i] = new Control();
            GridPanel.SetColumn(probes[i], i);
            grid.AddChild(probes[i]);
        }
        context.Add(grid);
        context.Layout();
        return probes.Select(probe => (probe.Position.X, probe.Size.X)).ToArray();
    }
}
