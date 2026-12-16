// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

namespace Forma.Authoring;

/// <summary>Maps generated view text back to the authored location that produced it.</summary>
public sealed class ViewSourceMap
{
    private readonly SortedDictionary<int, (string? Path, int Line, int Column)> _lines = new();

    /// <summary>Project-relative paths of the stylesheets the view links; a change to one of them reconverts the view.</summary>
    public List<string> Dependencies { get; } = new();

    internal void Add(int generatedLine, int line, int column, string? path = null) => _lines[generatedLine] = (path, line, column);

    public FormaSourceLocation? Map(string htmlPath, int generatedLine)
    {
        (string? Path, int Line, int Column)? best = null;
        foreach (var pair in _lines)
        {
            if (pair.Key > generatedLine) break;
            best = pair.Value;
        }

        return best is { } found ? new FormaSourceLocation(found.Path ?? htmlPath, found.Line, found.Column) : null;
    }

    public string Serialize(string htmlPath) =>
        "source=" + htmlPath + "\n" + string.Concat(Dependencies.Select(d => "dep=" + d + "\n")) +
        string.Join('\n', _lines.Select(p => $"{p.Key}\t{p.Value.Line}\t{p.Value.Column}\t{p.Value.Path}"));

    /// <summary>Reads a sidecar written by <see cref="Serialize"/>; returns null when the text is not a map.</summary>
    public static (string HtmlPath, ViewSourceMap Map)? Parse(string text)
    {
        var lines = text.Split('\n');
        if (lines.Length == 0 || !lines[0].StartsWith("source=", StringComparison.Ordinal)) return null;
        var map = new ViewSourceMap();
        foreach (var line in lines.Skip(1))
        {
            if (line.StartsWith("dep=", StringComparison.Ordinal)) { map.Dependencies.Add(line.Substring(4)); continue; }
            var parts = line.Split('\t');
            if (parts.Length >= 3 && int.TryParse(parts[0], out var gen) && int.TryParse(parts[1], out var src) && int.TryParse(parts[2], out var col))
                map.Add(gen, src, col, parts.Length > 3 && parts[3].Length > 0 ? parts[3] : null);
        }

        return (lines[0].Substring("source=".Length), map);
    }

    /// <summary>Points a generated diagnostic at the authoring source when a sidecar map exists.</summary>
    public static FormaSourceLocation Remap(FormaSourceLocation location)
    {
        var sidecar = location.FilePath + ".fhtmlmap";
        if (!System.IO.File.Exists(sidecar) || Parse(System.IO.File.ReadAllText(sidecar)) is not { } parsed) return location;
        return parsed.Map.Map(parsed.HtmlPath, location.Line) ?? new FormaSourceLocation(parsed.HtmlPath, 1, 1);
    }
}
