// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma;

internal sealed class FontCache(Document document, string assets, bool forceFallback) : IDisposable
{
    private readonly Dictionary<string, UIFontFace> _faces = [];
    private readonly Dictionary<(string Family, float Size, float Weight), DynamicUIFont> _fonts = [];
    private readonly TextLayoutEngine _engine = new();

    public DynamicUIFont Get(Style style)
    {
        var family = forceFallback ? "Orbitron" : style.Get("font-family", "Exo");
        var size = style.Length("font-size", fallback: 16);
        var weight = Style.Number(style.Get("font-weight", "400"));
        if (_fonts.TryGetValue((family, size, weight), out var font)) return font;
        if (!_faces.TryGetValue(family, out var face))
        {
            face = UIFontFace.FromMemory(File.ReadAllBytes(Path.Combine(assets, document.Fonts[family])));
            _faces.Add(family, face);
        }

        var variation = face.VariationAxes.Any(axis => axis.Tag == "wght")
            ? new[] { new UIFontVariationCoordinate("wght", weight) }
            : Array.Empty<UIFontVariationCoordinate>();
        font = new DynamicUIFont(face, size, UIFontHinting.None, variation);
        _fonts.Add((family, size, weight), font);
        return font;
    }

    public float Measure(string text, Style style)
        => _engine.Layout(Get(style), text).Size.X + style.Length("letter-spacing") * text.Length;

    public float LineHeight(Style style)
    {
        var declaration = style.Get("line-height", "normal");
        if (declaration == "normal") return Get(style).Size * 1.2f;
        return declaration.EndsWith("px", StringComparison.Ordinal)
            ? style.Resolve(declaration, 0)
            : Style.Number(declaration) * Get(style).Size;
    }

    public string[] Lines(string text, Style style, float available)
    {
        if (text.Length == 0) return [];
        if (style.Get("white-space") == "nowrap") return [text];
        var lines = new List<string>();
        var line = "";
        foreach (var word in text.Split(' '))
        {
            var candidate = line.Length == 0 ? word : line + " " + word;
            if (line.Length > 0 && Measure(candidate, style) > available + .001f)
            {
                lines.Add(line);
                line = word;
            }
            else line = candidate;
        }
        lines.Add(line);
        return lines.ToArray();
    }

    public void Dispose()
    {
        _engine.Clear();
        foreach (var face in _faces.Values) face.Dispose();
    }
}
