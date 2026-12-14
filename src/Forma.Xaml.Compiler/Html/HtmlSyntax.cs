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
    public const string UnknownProperty = "FHTML2001";
    public const string UnsupportedUnit = "FHTML2002";
    public const string InvalidValue = "FHTML2003";
    public const string UnsupportedSelector = "FHTML2004";
    public const string RejectedProperty = "FHTML2005";
    public const string PreferHtmlSpelling = "FHTML3001";
    public const string ApproximatedProperty = "FHTML3002";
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
    internal FormaSourceLocation? NameSource { get; init; }
    internal FormaSourceLocation? ValueSource { get; init; }
    internal InlineStyleSource? InlineStyleSource { get; init; }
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
    // Standard HTML keeps decoded DOM text as well as the normalized Text consumed by the lowerer.
    internal string? DomText { get; init; }
    internal FormaSourceLocation? TextSource { get; init; }
    internal IReadOnlyList<CssDeclaration> StructuralStyles { get; set; } = [];
    internal GeneratedText? BeforeText { get; set; }
    internal GeneratedText? AfterText { get; set; }

    public string? Attr(string name) => Attributes.FirstOrDefault(a => string.Equals(a.Name, name, StringComparison.Ordinal))?.Value;
}

internal sealed record GeneratedText(string Text, CssDeclaration Source);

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
    internal FormaSourceLocation? NameSource { get; init; }
    internal FormaSourceLocation? ValueSource { get; init; }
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
    internal FormaSourceLocation? ImportSource { get; init; }
    /// <summary>The @keyframes block this rule is a frame of (its selector is from, to or a percentage).</summary>
    public string? Keyframes { get; set; }
}

/// <summary>A small strict HTML parser: elements, attributes, text, comments and one style block. Anything else is an error.</summary>
public sealed class HtmlParser
{
    private static readonly HashSet<string> VoidElements = new(StringComparer.Ordinal) { "br", "hr", "img", "input", "meta", "link" };

    private readonly bool _keepComments;
    private readonly string _source;
    private readonly string _path;
    private readonly List<FormaDiagnostic> _diagnostics;
    private int _index;
    private int _line = 1;
    private int _column = 1;

    public HtmlParser(string source, string path, List<FormaDiagnostic> diagnostics, bool keepComments = false)
    {
        _keepComments = keepComments;
        _source = source;
        _path = path;
        _diagnostics = diagnostics;
    }

    public List<HtmlNode> Parse()
    {
        var roots = new List<HtmlNode>();
        ParseChildren(null, roots);
        return roots;
    }

    private void ParseChildren(string? closing, List<HtmlNode> into)
    {
        while (_index < _source.Length)
        {
            if (Peek("<!--"))
            {
                var end = _source.IndexOf("-->", _index, StringComparison.Ordinal);
                if (end < 0) { Error(FormaHtmlDiagnosticCodes.Syntax, "Unterminated comment."); _index = _source.Length; return; }
                if (_keepComments) into.Add(new HtmlNode { IsComment = true, Text = _source.Substring(_index + 4, end - _index - 4), Line = _line, Column = _column });
                Advance(end + 3 - _index);
                continue;
            }

            if (Peek("<!"))
            {
                var end = _source.IndexOf('>', _index);
                Advance((end < 0 ? _source.Length : end + 1) - _index);
                continue;
            }

            if (Peek("</"))
            {
                var line = _line;
                var column = _column;
                Advance(2);
                var name = ReadName();
                SkipSpace();
                if (!Take('>')) Error(FormaHtmlDiagnosticCodes.Syntax, "Expected '>' to end the closing tag.");
                if (closing == null || !string.Equals(name, closing, StringComparison.Ordinal))
                    _diagnostics.Add(Diagnostic(FormaHtmlDiagnosticCodes.Syntax, $"Unexpected closing tag </{name}>.", line, column));
                return;
            }

            if (Peek("<"))
            {
                var element = ParseElement();
                if (element != null) into.Add(element);
                continue;
            }

            var textLine = _line;
            var textColumn = _column;
            var start = _index;
            while (_index < _source.Length && _source[_index] != '<') Advance(1);
            var text = CollapseWhitespace(_source.Substring(start, _index - start));
            if (text.Length > 0) into.Add(new HtmlNode { IsText = true, Text = text, Line = textLine, Column = textColumn });
        }

        if (closing != null) Error(FormaHtmlDiagnosticCodes.Syntax, $"Missing closing tag </{closing}>.");
    }

    private HtmlNode? ParseElement()
    {
        var line = _line;
        var column = _column;
        Advance(1);
        var name = ReadName();
        if (name.Length == 0)
        {
            _diagnostics.Add(Diagnostic(FormaHtmlDiagnosticCodes.Syntax, "Expected an element name after '<'.", line, column));
            return null;
        }

        var node = new HtmlNode { Name = name, Line = line, Column = column };
        var selfClosed = false;
        while (true)
        {
            SkipSpace();
            if (_index >= _source.Length) { Error(FormaHtmlDiagnosticCodes.Syntax, $"Unterminated tag <{name}>."); return node; }
            if (Take('>')) break;
            if (Peek("/>")) { Advance(2); selfClosed = true; break; }
            var attrLine = _line;
            var attrColumn = _column;
            var attrName = ReadAttributeName();
            if (attrName.Length == 0) { Error(FormaHtmlDiagnosticCodes.Syntax, "Expected an attribute name."); Advance(1); continue; }
            var value = string.Empty;
            SkipSpace();
            if (Take('='))
            {
                SkipSpace();
                if (_index < _source.Length && (_source[_index] == '"' || _source[_index] == '\''))
                {
                    var quote = _source[_index];
                    Advance(1);
                    var start = _index;
                    while (_index < _source.Length && _source[_index] != quote) Advance(1);
                    value = DecodeEntities(_source.Substring(start, _index - start));
                    if (!Take(quote)) Error(FormaHtmlDiagnosticCodes.Syntax, $"Unterminated value of attribute '{attrName}'.");
                }
                else
                {
                    Error(FormaHtmlDiagnosticCodes.Syntax, $"The value of attribute '{attrName}' must be quoted.");
                }
            }

            node.Attributes.Add(new HtmlAttribute(attrName, value, attrLine, attrColumn));
        }

        if (selfClosed || VoidElements.Contains(name)) return node;
        if (name is "style" or "f-resources")
        {
            var closing = "</" + name + ">";
            var end = _source.IndexOf(closing, _index, StringComparison.Ordinal);
            if (end < 0) { Error(FormaHtmlDiagnosticCodes.Syntax, $"Missing closing tag {closing}."); _index = _source.Length; return node; }
            var textLine = _line;
            var textColumn = _column;
            var text = _source.Substring(_index, end - _index);
            Advance(end + closing.Length - _index);
            node.Children.Add(new HtmlNode { IsText = true, Text = text, Line = textLine, Column = textColumn });
            return node;
        }

        ParseChildren(name, node.Children);
        return node;
    }

    private string ReadName()
    {
        var start = _index;
        while (_index < _source.Length && (char.IsLetterOrDigit(_source[_index]) || _source[_index] is '-' or '_' or ':' or '.')) Advance(1);
        return _source.Substring(start, _index - start);
    }

    private string ReadAttributeName()
    {
        var start = _index;
        while (_index < _source.Length && !char.IsWhiteSpace(_source[_index]) && _source[_index] is not ('=' or '>' or '/' or '"' or '\'')) Advance(1);
        return _source.Substring(start, _index - start);
    }

    private void SkipSpace() { while (_index < _source.Length && char.IsWhiteSpace(_source[_index])) Advance(1); }
    private bool Peek(string value) => string.CompareOrdinal(_source, _index, value, 0, value.Length) == 0;
    private bool Take(char value) { if (_index < _source.Length && _source[_index] == value) { Advance(1); return true; } return false; }

    private void Advance(int count)
    {
        for (var i = 0; i < count && _index < _source.Length; i++)
        {
            if (_source[_index] == '\n') { _line++; _column = 1; } else _column++;
            _index++;
        }
    }

    private void Error(string code, string message) => _diagnostics.Add(Diagnostic(code, message, _line, _column));

    private FormaDiagnostic Diagnostic(string code, string message, int line, int column) =>
        new(code, FormaDiagnosticSeverity.Error, message, new FormaSourceLocation(_path, line, column));

    private static string CollapseWhitespace(string text)
    {
        var builder = new StringBuilder();
        var space = false;
        foreach (var ch in text)
        {
            if (char.IsWhiteSpace(ch)) { space = true; continue; }
            if (space && builder.Length > 0) builder.Append(' ');
            space = false;
            builder.Append(ch);
        }
        return DecodeEntities(builder.ToString());
    }

    private static string DecodeEntities(string text) =>
        text.Replace("&lt;", "<", StringComparison.Ordinal).Replace("&gt;", ">", StringComparison.Ordinal)
            .Replace("&quot;", "\"", StringComparison.Ordinal).Replace("&apos;", "'", StringComparison.Ordinal)
            .Replace("&amp;", "&", StringComparison.Ordinal);
}

/// <summary>A strict CSS parser: rules with declarations. At-rules other than a single supported @media form are rejected.</summary>
public sealed class CssParser
{
    private readonly string _source;
    private readonly string _path;
    private readonly int _lineOffset;
    private readonly int _baseColumn;
    private readonly bool _standard;
    private readonly List<FormaDiagnostic> _diagnostics;
    private HtmlAttribute? _inlineAttribute;
    private int _index;

    public CssParser(string source, string path, int firstLine, List<FormaDiagnostic> diagnostics)
        : this(source, path, firstLine, diagnostics, standard: false)
    {
    }

    internal CssParser(string source, string path, int firstLine, List<FormaDiagnostic> diagnostics, bool standard, int firstColumn = 1)
    {
        _source = standard ? source.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n') : source;
        _path = path;
        _lineOffset = firstLine - 1;
        _baseColumn = firstColumn;
        _diagnostics = diagnostics;
        _standard = standard;
    }

    public List<CssRule> ParseStylesheet()
    {
        var rules = new List<CssRule>();
        ParseRules(rules, null);
        return rules;
    }

    public static List<CssDeclaration> ParseDeclarations(string text, string path, int line, int column, List<FormaDiagnostic> diagnostics)
    {
        var parser = new CssParser(text, path, line, diagnostics, standard: false, firstColumn: column);
        var list = new List<CssDeclaration>();
        parser.ParseDeclarationList(list, topLevel: true);
        return list;
    }

    internal static List<CssDeclaration> ParseInlineStyle(HtmlAttribute attribute, string path, List<FormaDiagnostic> diagnostics)
    {
        var parser = new CssParser(attribute.Value, path, attribute.Line, diagnostics, standard: false) { _inlineAttribute = attribute };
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
                if (_standard && _source.AsSpan(_index).StartsWith("@import", StringComparison.OrdinalIgnoreCase))
                {
                    var remaining = _source[start..];
                    var import = Regex.Match(remaining, """\A@import\s+(?:url\(\s*(?:'([^']+)'|"([^"]+)"|([^\s)'"]+))\s*\)|'([^']+)'|"([^"]+)")\s*;""", RegexOptions.IgnoreCase);
                    if (import.Success)
                    {
                        var url = import.Groups.Cast<Group>().Skip(1).Single(group => group.Success);
                        if (media == null && rules.All(rule => rule.ImportPath != null))
                            rules.Add(new CssRule
                            {
                                Path = _path, Line = LineOf(start), Column = ColumnOf(start), ImportPath = url.Value,
                                ImportSource = SourceRange(start + url.Index, start + url.Index + url.Length),
                            });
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

                var mediaComparison = _standard ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
                if (!header.StartsWith("@media", mediaComparison) || media != null)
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
            var readContentString = _standard && colon >= 0 &&
                _source.AsSpan(start, colon - start).TrimEnd().Equals("content", StringComparison.OrdinalIgnoreCase);
            // A declaration ends at ';' or at the rule's '}', but braces inside the value ({StaticResource Key}) belong to the value.
            var end = _source.Length;
            for (int i = _index, depth = 0; i < _source.Length; i++)
            {
                var ch = _source[i];
                if (readContentString && i > colon && ch is '\'' or '"')
                {
                    i = ContentStringEnd(i);
                    continue;
                }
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

            var name = _source.AsSpan(start, colon - start).TrimEnd().ToString();
            var rawValue = _source.AsSpan(colon + 1, end - colon - 1);
            var trimmedValue = readContentString ? rawValue.TrimStart(" \t\r\n\f") : rawValue.TrimStart();
            var valueStart = end - trimmedValue.Length;
            var value = (readContentString ? trimmedValue.TrimEnd(" \t\r\n\f") : trimmedValue.TrimEnd()).ToString();
            if (value.EndsWith("!important", StringComparison.Ordinal))
                Error(FormaHtmlDiagnosticCodes.RejectedConstruct, "!important is not part of the dialect; Forma orders rules by specificity and declaration order.", start);
            var nameSource = SourceRange(start, start + name.Length);
            var valueSource = SourceRange(valueStart, valueStart + value.Length);
            var anchor = nameSource ?? SourcePoint(start);
            into.Add(new CssDeclaration(name, value, anchor.Line, anchor.Column)
            {
                Path = _path,
                NameSource = nameSource,
                ValueSource = valueSource,
            });
            _index = end;
            if (_index < _source.Length && _source[_index] == ';') _index++;
        }
    }

    private int ContentStringEnd(int start)
    {
        var quote = _source[start];
        for (var i = start + 1; i < _source.Length; i++)
        {
            if (_source[i] == quote) return i;
            if (_source[i] is '\n' or '\f') break;
            if (_source[i] == '\\') i++;
        }

        // A malformed string must not consume later rules during error recovery.
        return start;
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
        var lineStart = _source.AsSpan(0, index).LastIndexOf('\n');
        var column = index - (lineStart + 1) + 1;
        return LineOf(index) == _lineOffset + 1 ? column + _baseColumn - 1 : column;
    }

    private FormaSourceLocation? SourceRange(int start, int end) =>
        _inlineAttribute != null ? _inlineAttribute.InlineStyleSource?.Range(start, end)
            : _standard ? new(_path, LineOf(start), ColumnOf(start), LineOf(end), ColumnOf(end))
            : null;

    private FormaSourceLocation SourcePoint(int offset)
    {
        if (_inlineAttribute is not { } attribute) return new(_path, LineOf(offset), ColumnOf(offset));
        var anchor = attribute.InlineStyleSource?.Range(offset, offset) ?? attribute.ValueSource ?? attribute.NameSource;
        return new(_path, anchor?.Line ?? attribute.Line, anchor?.Column ?? attribute.Column);
    }

    private void Error(string code, string message, int index) =>
        _diagnostics.Add(new FormaDiagnostic(code, FormaDiagnosticSeverity.Error, message, SourcePoint(index)));
}
