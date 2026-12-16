// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Text;
using System.Text.RegularExpressions;

namespace Forma.Xaml.Compiler.Html;

/// <summary>Stable diagnostic codes of the HTML and CSS authoring front end.</summary>
public static class FormaHtmlDiagnosticCodes
{
    public const string Syntax = "FHTML1001";
    public const string UnknownElement = "FHTML1002";
    public const string UnknownAttribute = "FHTML1003";
    public const string RejectedConstruct = "FHTML1004";
    public const string Structure = "FHTML1005";
    public const string LinkTarget = "FHTML1006";
    public const string LegacyFormat = "FHTML1007";
    public const string UnknownProperty = "FHTML2001";
    public const string UnsupportedUnit = "FHTML2002";
    public const string InvalidValue = "FHTML2003";
    public const string UnsupportedSelector = "FHTML2004";
    public const string RejectedProperty = "FHTML2005";
    public const string PreferHtmlSpelling = "FHTML3001";
    public const string ApproximatedProperty = "FHTML3002";
}

public static class FormaHtmlSources
{
    public const string MigrationHelp = "Forma no longer accepts .fhtml or .fcss. Help: migrate views to .html declared as FormaWebView, and link local .css stylesheets.";

    public static bool IsLegacy(string path) =>
        Path.GetExtension(path).Equals(".fhtml", StringComparison.OrdinalIgnoreCase) ||
        Path.GetExtension(path).Equals(".fcss", StringComparison.OrdinalIgnoreCase);

    public static FormaDiagnostic LegacyDiagnostic(string path) =>
        new(FormaHtmlDiagnosticCodes.LegacyFormat, FormaDiagnosticSeverity.Error, MigrationHelp, new FormaSourceLocation(path, 1, 1));
}

public sealed class HtmlAttribute
{
    public HtmlAttribute(string name, string value, int line, int column)
    {
        Name = name;
        Value = value;
        Line = line;
        Column = column;
    }

    public string Name { get; }
    public string Value { get; }
    public int Line { get; }
    public int Column { get; }
}

public sealed class HtmlNode
{
    public string Name { get; init; } = string.Empty;
    public string Text { get; init; } = string.Empty;
    public bool IsText { get; init; }
    public bool IsComment { get; init; }
    public int Line { get; init; }
    public int Column { get; init; }
    public List<HtmlAttribute> Attributes { get; } = new();
    public List<HtmlNode> Children { get; } = new();
    internal IReadOnlyList<CssDeclaration> StructuralStyles { get; set; } = [];

    public string? Attr(string name) => Attributes.FirstOrDefault(a => string.Equals(a.Name, name, StringComparison.Ordinal))?.Value;
}

public sealed class CssDeclaration
{
    public CssDeclaration(string name, string value, int line, int column)
    {
        Name = name;
        Value = value;
        Line = line;
        Column = column;
    }

    public string Name { get; }
    public string Value { get; }
    public int Line { get; }
    public int Column { get; }
    public string Path { get; set; } = string.Empty;
}

public sealed class CssRule
{
    public string Selector { get; init; } = string.Empty;
    public string Path { get; init; } = string.Empty;
    public int Line { get; init; }
    public int Column { get; init; }
    public List<CssDeclaration> Declarations { get; } = new();
    public string? Media { get; init; }
    internal string? ImportPath { get; init; }
    /// <summary>The @keyframes block this rule is a frame of (its selector is from, to or a percentage).</summary>
    public string? Keyframes { get; set; }
}

/// <summary>A strict CSS parser: rules with declarations. At-rules other than a single supported @media form are rejected.</summary>
public sealed class CssParser
{
    private readonly string _source;
    private readonly string _path;
    private readonly int _lineOffset;
    private readonly int _baseColumn;
    private readonly List<FormaDiagnostic> _diagnostics;
    private int _index;

    public CssParser(string source, string path, int firstLine, List<FormaDiagnostic> diagnostics, int firstColumn = 1)
    {
        _source = source;
        _path = path;
        _lineOffset = firstLine - 1;
        _baseColumn = firstColumn;
        _diagnostics = diagnostics;
    }

    public List<CssRule> ParseStylesheet()
    {
        var rules = new List<CssRule>();
        ParseRules(rules, null);
        return rules;
    }

    public static List<CssDeclaration> ParseDeclarations(string text, string path, int line, int column, List<FormaDiagnostic> diagnostics)
    {
        var parser = new CssParser(text, path, line, diagnostics, firstColumn: column);
        var list = new List<CssDeclaration>();
        parser.ParseDeclarationList(list, topLevel: true);
        return list;
    }

    private void ParseRules(List<CssRule> rules, string? media)
    {
        while (true)
        {
            SkipTrivia();
            if (_index >= _source.Length || _source[_index] == '}') return;
            var start = _index;
            if (_source[_index] == '@')
            {
                if (_source.AsSpan(_index).StartsWith("@import", StringComparison.OrdinalIgnoreCase))
                {
                    var remaining = _source[start..];
                    var import = Regex.Match(remaining, """\A@import\s+(?:url\(\s*(?:'([^']+)'|"([^"]+)"|([^\s)'"]+))\s*\)|'([^']+)'|"([^"]+)")\s*;""", RegexOptions.IgnoreCase);
                    if (import.Success)
                    {
                        var path = import.Groups.Cast<Group>().Skip(1).Single(group => group.Success).Value;
                        if (media == null && rules.All(rule => rule.ImportPath != null))
                            rules.Add(new CssRule { Path = _path, Line = LineOf(start), Column = ColumnOf(start), ImportPath = path });
                        else
                            Error(FormaHtmlDiagnosticCodes.RejectedConstruct, "@import must precede style rules and appear outside @media.", start);
                        _index += import.Length;
                        continue;
                    }

                    Error(FormaHtmlDiagnosticCodes.RejectedConstruct, "@import requires an unconditional local stylesheet URL.", start);
                    var end = _source.IndexOf(';', start);
                    if (end < 0) return;
                    _index = end + 1;
                    continue;
                }
                var open = _source.IndexOf('{', _index);
                var header = open < 0 ? string.Empty : _source.Substring(_index, open - _index).Trim();
                if (header.StartsWith("@keyframes", StringComparison.Ordinal) && media == null)
                {
                    var frameName = header.Substring("@keyframes".Length).Trim();
                    _index = open + 1;
                    var frames = new List<CssRule>();
                    ParseRules(frames, null);
                    foreach (var frame in frames) frame.Keyframes = frameName;
                    rules.AddRange(frames);
                    if (_index < _source.Length && _source[_index] == '}') _index++;
                    continue;
                }

                if (!header.StartsWith("@media", StringComparison.OrdinalIgnoreCase) || media != null)
                {
                    Error(FormaHtmlDiagnosticCodes.RejectedConstruct, $"At-rule '{(header.Length == 0 ? "@" : header.Split(' ')[0])}' is not part of the dialect; supported are one @media block (input modality, prefers-reduced-motion, prefers-color-scheme, viewport width) and @keyframes. Help: move the construct into a rule or remove it.", start);
                    SkipBlock();
                    continue;
                }

                _index = open + 1;
                ParseRules(rules, header.Substring("@media".Length).Trim());
                if (_index < _source.Length && _source[_index] == '}') _index++;
                continue;
            }

            var braceIndex = _source.IndexOf('{', _index);
            if (braceIndex < 0) { Error(FormaHtmlDiagnosticCodes.Syntax, "Expected '{' after a selector.", start); return; }
            var selector = _source.Substring(_index, braceIndex - _index).Trim();
            var rule = new CssRule { Selector = selector, Path = _path, Line = LineOf(start), Column = ColumnOf(start), Media = media };
            _index = braceIndex + 1;
            ParseDeclarationList(rule.Declarations, topLevel: false);
            if (_index < _source.Length && _source[_index] == '}') _index++;
            else Error(FormaHtmlDiagnosticCodes.Syntax, "Missing '}' at the end of a rule.", _index);
            rules.Add(rule);
        }
    }

    private void ParseDeclarationList(List<CssDeclaration> into, bool topLevel)
    {
        while (true)
        {
            SkipTrivia();
            if (_index >= _source.Length || (!topLevel && _source[_index] == '}')) return;
            var start = _index;
            var colon = _source.IndexOf(':', _index);
            // A declaration ends at ';' or at the rule's '}', but braces inside the value ({StaticResource Key}) belong to the value.
            var end = _source.Length;
            for (int i = _index, depth = 0; i < _source.Length; i++)
            {
                var ch = _source[i];
                if (ch == '{') depth++;
                else if (ch == '}' && depth > 0) depth--;
                else if (ch == '}' && !topLevel) { end = i; break; }
                else if (ch == ';' && depth == 0) { end = i; break; }
            }
            if (colon < 0 || colon > end)
            {
                Error(FormaHtmlDiagnosticCodes.Syntax, "Expected 'property: value'.", start);
                _index = Math.Min(_source.Length, end + (end < _source.Length && _source[end] == ';' ? 1 : 0));
                if (end >= _source.Length) return;
                continue;
            }

            var name = _source.Substring(_index, colon - _index).Trim();
            var value = _source.Substring(colon + 1, end - colon - 1).Trim();
            if (value.EndsWith("!important", StringComparison.Ordinal))
                Error(FormaHtmlDiagnosticCodes.RejectedConstruct, "!important is not part of the dialect; Forma orders rules by specificity and declaration order.", start);
            into.Add(new CssDeclaration(name, value, LineOf(start), ColumnOf(start)) { Path = _path });
            _index = end;
            if (_index < _source.Length && _source[_index] == ';') _index++;
        }
    }

    private void SkipBlock()
    {
        var depth = 0;
        while (_index < _source.Length)
        {
            if (_source[_index] == '{') depth++;
            else if (_source[_index] == '}') { depth--; if (depth <= 0) { _index++; return; } }
            _index++;
        }
    }

    private void SkipTrivia()
    {
        while (_index < _source.Length)
        {
            if (char.IsWhiteSpace(_source[_index])) { _index++; continue; }
            if (string.CompareOrdinal(_source, _index, "/*", 0, 2) == 0)
            {
                var end = _source.IndexOf("*/", _index + 2, StringComparison.Ordinal);
                _index = end < 0 ? _source.Length : end + 2;
                continue;
            }
            return;
        }
    }

    private int LineOf(int index)
    {
        var line = 1;
        for (var i = 0; i < index && i < _source.Length; i++) if (_source[i] == '\n') line++;
        return line + _lineOffset;
    }

    private int ColumnOf(int index)
    {
        var lineStart = _source.LastIndexOf('\n', Math.Max(0, Math.Min(index, _source.Length - 1)));
        var column = index - (lineStart + 1) + 1;
        return LineOf(index) == _lineOffset + 1 ? column + _baseColumn - 1 : column;
    }

    private void Error(string code, string message, int index) =>
        _diagnostics.Add(new FormaDiagnostic(code, FormaDiagnosticSeverity.Error, message, new FormaSourceLocation(_path, LineOf(index), ColumnOf(index))));
}
