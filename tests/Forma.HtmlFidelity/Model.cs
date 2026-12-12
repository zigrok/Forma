// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.Xna.Framework;

internal sealed record Document(Element Root, Rule[] Rules, Dictionary<string, string> Fonts);
internal sealed record FixtureData(MapSample Map, int MaximumSpeed);
internal sealed record MapSample(string Name, int Width, int Height, float[][] Walls);
internal sealed record Element(string Tag, Dictionary<string, string> Attributes, string Text, Element[] Children)
{
    public string? Id => Attributes.GetValueOrDefault("id");
}
internal sealed record SelectorTest(string Kind, string Name, string? Value);
internal sealed record Rule(SelectorTest[][] Parts, int? MaximumWidth, Dictionary<string, string> Properties);
internal sealed record BoxReport(float[] Bounds, string[] Lines, string? Font, float FontSize, string? Background);
internal sealed record FrameReport(string? Focus, Dictionary<string, BoxReport> Boxes, double RedrawMilliseconds,
    long AllocatedBytes, string CanvasBackend, string? ThorvgLinkMode, long SvgRasterizations);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(Document))]
[JsonSerializable(typeof(FixtureData))]
[JsonSerializable(typeof(FrameReport))]
internal partial class Protocol : JsonSerializerContext;

internal sealed partial class Style
{
    private static readonly HashSet<string> Inherited =
        ["color", "font-family", "font-size", "font-weight", "line-height", "letter-spacing", "text-align", "text-shadow"];
    private readonly Dictionary<string, string> _values;
    private readonly int _viewportWidth;
    private readonly int _viewportHeight;

    public Style(Document document, Element node, IReadOnlyList<Element> ancestors, Style? parent, int width, int height, string? focused)
    {
        _viewportWidth = width;
        _viewportHeight = height;
        _values = parent == null ? new() : parent._values.Where(pair => Inherited.Contains(pair.Key) || pair.Key.StartsWith("--", StringComparison.Ordinal)).ToDictionary();
        foreach (var rule in document.Rules)
        {
            if (rule.MaximumWidth >= width || rule.MaximumWidth == null)
                if (Matches(rule.Parts, node, ancestors, focused))
                    foreach (var property in rule.Properties) _values[property.Key] = property.Value;
        }
    }

    private static bool Matches(SelectorTest[][] parts, Element node, IReadOnlyList<Element> ancestors, string? focused)
    {
        if (!parts[^1].All(test => MatchesTest(test, node, focused))) return false;
        var ancestor = ancestors.Count - 1;
        for (var index = parts.Length - 2; index >= 0; index--)
        {
            while (ancestor >= 0 && !parts[index].All(test => MatchesTest(test, ancestors[ancestor], focused))) ancestor--;
            if (ancestor-- < 0) return false;
        }
        return true;
    }

    private static bool MatchesTest(SelectorTest test, Element node, string? focused) => test.Kind switch
    {
        "id" => node.Id == test.Name,
        "class" => node.Attributes.GetValueOrDefault("class", "").Split(' ').Contains(test.Name),
        "tag" => node.Tag == test.Name,
        "attribute" => node.Attributes.GetValueOrDefault(test.Name) == test.Value,
        "pseudo" when test.Name == ":root" => node.Tag == "html",
        "pseudo" when test.Name == ":focus-visible" => focused != null && node.Id == focused,
        "universal" => true,
        _ => throw new InvalidDataException($"Unsupported selector {test}"),
    };

    public string Get(string property, string fallback = "") =>
        _values.TryGetValue(property, out var value) ? Variables().Replace(value, match => _values[match.Groups[1].Value]) : fallback;
    public float Length(string property, float percentOf = 0, float fallback = 0) =>
        _values.ContainsKey(property) ? Resolve(Get(property), percentOf) : fallback;

    public float Resolve(string input, float percentOf)
    {
        if (input.StartsWith("clamp(", StringComparison.Ordinal))
        {
            var arguments = input[6..^1].Split(',', StringSplitOptions.TrimEntries);
            return Math.Max(Resolve(arguments[0], percentOf), Math.Min(Resolve(arguments[1], percentOf), Resolve(arguments[2], percentOf)));
        }
        if (input.EndsWith("vw", StringComparison.Ordinal)) return Number(input[..^2]) * _viewportWidth / 100;
        if (input.EndsWith("vh", StringComparison.Ordinal)) return Number(input[..^2]) * _viewportHeight / 100;
        if (input.EndsWith('%')) return Number(input[..^1]) * percentOf / 100;
        return input.EndsWith("px", StringComparison.Ordinal) ? Number(input[..^2]) : Number(input);
    }

    public Insets Edges(string property)
    {
        var parts = Get(property, "0").Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(value => Resolve(value, 0)).ToArray();
        return new Insets(
            Length(property + "-top", fallback: parts[0]),
            Length(property + "-right", fallback: parts.Length > 1 ? parts[1] : parts[0]),
            Length(property + "-bottom", fallback: parts.Length > 2 ? parts[2] : parts[0]),
            Length(property + "-left", fallback: parts.Length > 3 ? parts[3] : parts.Length > 1 ? parts[1] : parts[0]));
    }

    public static float Number(string value) => float.Parse(value, CultureInfo.InvariantCulture);
    public static Color Color(string value)
    {
        if (value == "transparent") return Microsoft.Xna.Framework.Color.Transparent;
        var packed = uint.Parse(value.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        if (value.Length == 7) return new Color((byte)(packed >> 16), (byte)(packed >> 8), (byte)packed, (byte)255);
        if (value.Length == 9) return new Color((byte)(packed >> 24), (byte)(packed >> 16), (byte)(packed >> 8), (byte)packed);
        throw new InvalidDataException($"Expected a six- or eight-digit CSS color: {value}");
    }

    [GeneratedRegex(@"var\((--[\w-]+)\)", RegexOptions.CultureInvariant)]
    private static partial Regex Variables();
}

internal readonly record struct Insets(float Top, float Right, float Bottom, float Left)
{
    public float Horizontal => Left + Right;
    public float Vertical => Top + Bottom;
}

internal readonly record struct Border(float Width, Color Color)
{
    public static Border Parse(string expression)
    {
        if (expression.Length == 0) return default;
        var parts = expression.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 3 || parts[1] != "solid") throw new InvalidDataException($"Unsupported border {expression}");
        return new Border(Style.Number(parts[0][..^2]), Style.Color(parts[2]));
    }
}

internal readonly record struct LayoutRect(float Left, float Top, float Right, float Bottom)
{
    public float Width => Right - Left;
    public float Height => Bottom - Top;

    public static LayoutRect Create(float left, float top, float width, float height)
        => new(left, top, left + width, top + height);
}
