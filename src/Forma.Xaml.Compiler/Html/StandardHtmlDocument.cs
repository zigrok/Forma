// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Text.RegularExpressions;
using AngleSharp.Css.Dom;
using AngleSharp.Css.Parser;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using AngleSharp.Html.Parser.Tokens;
using AngleSharp.Text;

namespace Forma.Xaml.Compiler.Html;

/// <summary>Reads browser HTML on the build host and adapts it to Forma's typed lowering pipeline.</summary>
internal sealed partial class StandardHtmlDocument : IDisposable
{
    private readonly IDocument _document;
    private readonly Dictionary<HtmlNode, IElement> _elements = new();

    private readonly record struct AttributeSource(FormaSourceLocation? Name, FormaSourceLocation? Value, int ValueStart = 0, int ValueLength = 0);

    internal List<HtmlNode> Roots { get; } = new();

    internal StandardHtmlDocument(string source, string path, List<FormaDiagnostic> diagnostics)
    {
        var styleContentPositions = new Dictionary<int, TextPosition>();
        var tokens = new List<(HtmlToken Token, TextPosition Start)>();
        var startTags = new Dictionary<int, int>();
        var attributeSources = new Dictionary<(int Tag, string Name), AttributeSource>();
        _document = new AngleSharp.Html.Parser.HtmlParser(new()
        {
            IsKeepingSourceReferences = true,
            IsPreservingAttributeNames = true,
            OnToken = (token, range) =>
            {
                if (token is HtmlTagToken { Type: HtmlTokenType.StartTag } tag)
                {
                    startTags.TryAdd(token.Position.Index, tokens.Count);
                    foreach (var attribute in tag.Attributes)
                        attributeSources.TryAdd((tag.Position.Index, attribute.Name), ReadAttributeSource(source, path, attribute));
                }
                tokens.Add((token, range.Start));

                // The start tag ends where its raw CSS text begins.
                if (token.Type == HtmlTokenType.StartTag && token.Name == "style")
                    styleContentPositions[token.Position.Index] = range.End;
            },
        }).ParseDocument(source);

        var textSources = new Dictionary<IText, FormaSourceLocation>();
        var cursor = 0;
        var synchronized = true;
        ReadTextSources(_document);

        foreach (var node in _document.Head!.Children)
        {
            if (BrowserOnly(node)) continue;
            if (node.LocalName == "title" || (node.LocalName == "meta" &&
                !(node.GetAttribute("name") ?? string.Empty).StartsWith("f-", StringComparison.Ordinal))) continue;
            if (node.LocalName == "script")
            {
                Error(node, "Mark browser-only scripts with data-forma-browser-only; bind native behavior with data-on-click or a typed host.");
                continue;
            }
            Roots.Add(ConvertElement(node));
        }

        var body = _document.Body!;
        var view = ConvertElement(body);
        if (view.Attributes.Count == 0)
        {
            var content = view.Children.Where(child => !child.IsText || child.Text.Length > 0).ToArray();
            if (content.Length == 1 && !content[0].IsText) view = content[0];
        }
        Roots.Add(view);

        HtmlNode ConvertElement(IElement element)
        {
            var (line, column) = Position(element);
            var node = new HtmlNode { Name = element.LocalName, Line = line, Column = column };
            _elements.Add(node, element);
            foreach (var attribute in element.Attributes)
            {
                var name = attribute.Name;
                if (name.StartsWith("data-bind-", StringComparison.Ordinal)) name = "bind:" + name[10..];
                else if (name.StartsWith("data-on-", StringComparison.Ordinal)) name = "on" + name[8..].Replace("-", "", StringComparison.Ordinal);
                else if (name == "data-forma-browser-only") continue;
                AttributeSource location = default;
                if (element.SourceReference is { } reference)
                    attributeSources.TryGetValue((reference.Position.Index, attribute.Name), out location);
                node.Attributes.Add(new HtmlAttribute(name, attribute.Value, location.Name?.Line ?? line, location.Name?.Column ?? column)
                {
                    NameSource = location.Name, ValueSource = location.Value,
                    InlineStyleSource = name == "style" && location.Value is { } value
                        ? InlineStyleSource.Create(source.AsSpan(location.ValueStart, location.ValueLength), attribute.Value, value)
                        : null,
                });
            }

            var (textLine, textColumn) = (line, column);
            if (element.LocalName == "style" && element.SourceReference is { } sourceReference &&
                styleContentPositions.TryGetValue(sourceReference.Position.Index, out var contentPosition))
                (textLine, textColumn) = (contentPosition.Line, contentPosition.Column);
            if (textLine < 1 || textColumn < 1)
                (textLine, textColumn) = AuthoredContainerPosition(element);

            foreach (var child in ChildrenOf(element))
            {
                if (child is IElement nested && !BrowserOnly(nested))
                {
                    if (nested.LocalName == "script") Error(nested, "Mark browser-only scripts with data-forma-browser-only.");
                    else node.Children.Add(ConvertElement(nested));
                }
                else if (child is IText textNode)
                {
                    var text = element.LocalName is "style" or "f-resources" ? textNode.Data : CollapseText(textNode.Data);
                    textSources.TryGetValue(textNode, out var location);
                    node.Children.Add(new HtmlNode
                    {
                        IsText = true, Text = text, DomText = textNode.Data, TextSource = location,
                        Line = location?.Line ?? textLine, Column = location?.Column ?? textColumn,
                    });
                }
            }
            return node;
        }

        void ReadTextSources(INode node)
        {
            // The DOM owns tree order; only assign a range when the next source tokens
            // account for all the text in the DOM node. HTML recovery can reorder or merge
            // nodes across markup. A later authored start tag can restore synchronization.
            if (node is IElement { SourceReference: { } reference } &&
                startTags.TryGetValue(reference.Position.Index, out var startTag))
            {
                synchronized = startTag >= cursor;
                if (synchronized) cursor = startTag + 1;
            }

            if (cursor >= tokens.Count) return;

            var next = tokens[cursor].Token;
            if (node is IText text)
            {
                if (!synchronized) return;

                var first = cursor;
                var remaining = text.Data.AsSpan();
                while (cursor + 1 < tokens.Count && tokens[cursor].Token is { Type: HtmlTokenType.Character } token &&
                    remaining.StartsWith(token.Data, StringComparison.Ordinal))
                {
                    remaining = remaining[token.Data.Length..];
                    cursor++;
                    if (!remaining.IsEmpty) continue;

                    var start = tokens[first].Start;
                    // Use the next token's start: AngleSharp's reported end can be one
                    // code unit short when character data ends with a bare CR.
                    var end = tokens[cursor].Start;
                    textSources.Add(text, new FormaSourceLocation(path, start.Line, start.Column, end.Line, end.Column));
                    return;
                }
                synchronized = false;
                return;
            }

            if ((node.NodeType == NodeType.Comment && next.Type == HtmlTokenType.Comment) ||
                (node.NodeType == NodeType.DocumentType && next.Type == HtmlTokenType.Doctype))
                cursor++;

            foreach (var child in ChildrenOf(node))
                ReadTextSources(child);

            if (synchronized && cursor < tokens.Count && node is IElement element &&
                tokens[cursor].Token is { Type: HtmlTokenType.EndTag } endTag && endTag.Name == element.LocalName)
                cursor++;
        }

        void Error(IElement element, string message)
        {
            var (line, column) = Position(element);
            diagnostics.Add(new FormaDiagnostic(FormaHtmlDiagnosticCodes.RejectedConstruct, FormaDiagnosticSeverity.Error,
                message, new FormaSourceLocation(path, line, column)));
        }
    }

    internal void ResolveStructuralStyles(IReadOnlyList<CssRule> rules, Func<CssDeclaration, bool> filter)
    {
        var parser = new CssSelectorParser();
        var candidates = new List<(ISelector Selector, CssDeclaration[] Declarations)>();
        foreach (var rule in rules)
        {
            if (rule.Media != null || rule.Keyframes != null || rule.Selector.Contains(':')) continue;
            var declarations = rule.Declarations.Where(filter).ToArray();
            if (declarations.Length == 0) continue;
            foreach (var selector in rule.Selector.Split(',', StringSplitOptions.TrimEntries))
            {
                var parsed = parser.ParseSelector(selector);
                if (parsed != null) candidates.Add((parsed, declarations));
            }
        }

        foreach (var (node, element) in _elements)
        {
            var winners = new Dictionary<string, CssDeclaration>(StringComparer.Ordinal);
            foreach (var (_, declarations) in candidates
                .Where(candidate => candidate.Selector.Match(element, _document.DocumentElement))
                .OrderBy(candidate => candidate.Selector.Specificity.Ids)
                .ThenBy(candidate => candidate.Selector.Specificity.Classes)
                .ThenBy(candidate => candidate.Selector.Specificity.Tags))
            {
                foreach (var declaration in declarations)
                    winners[declaration.Name] = declaration;
            }
            node.StructuralStyles = winners.Values.ToArray();
        }
    }

    internal IEnumerable<(HtmlNode Node, bool HasElementChildren)> Match(ISelector selector) =>
        _elements.Where(entry => selector.Match(entry.Value, _document.DocumentElement))
            .Select(entry => (entry.Key, entry.Value.Children.Length != 0));

    internal static string CollapseText(string text) => HtmlSpace().Replace(text, " ").Trim(' ');

    public void Dispose() => _document.Dispose();

    private static bool BrowserOnly(IElement element) => element.HasAttribute("data-forma-browser-only");

    // AngleSharp keeps the name's start and the decoded value. Read the authored name
    // and the spelling inside the quotes (or the unquoted token) using that anchor.
    private static AttributeSource ReadAttributeSource(string source, string path, HtmlAttributeToken attribute)
    {
        var position = attribute.Position;
        var cursor = position.Index + attribute.Name.Length;
        if (position.Index < 0 || cursor > source.Length ||
            !source.AsSpan(position.Index, attribute.Name.Length).SequenceEqual(attribute.Name))
            return default;

        var name = new FormaSourceLocation(path, position.Line, position.Column, position.Line, position.Column + attribute.Name.Length);

        while (cursor < source.Length && IsHtmlSpace(source[cursor])) cursor++;
        if (cursor == source.Length || source[cursor] != '=') return new(name, null);
        cursor++;
        while (cursor < source.Length && IsHtmlSpace(source[cursor])) cursor++;
        if (cursor == source.Length) return new(name, null);

        var quote = source[cursor] is '\'' or '"' ? source[cursor++] : '\0';
        var start = cursor;
        while (cursor < source.Length &&
            (quote != '\0' ? source[cursor] != quote : !IsHtmlSpace(source[cursor]) && source[cursor] != '>'))
            cursor++;

        var line = position.Line;
        var column = position.Column;
        Advance(position.Index, start);
        var startLine = line;
        var startColumn = column;
        Advance(start, cursor);
        return new(name, new FormaSourceLocation(path, startLine, startColumn, line, column), start, cursor - start);

        void Advance(int from, int to)
        {
            for (var i = from; i < to; i++)
            {
                if (source[i] is '\r' or '\n')
                {
                    if (source[i] == '\r' && i + 1 < to && source[i + 1] == '\n') i++;
                    line++;
                    column = 1;
                }
                else column++;
            }
        }
    }

    private static bool IsHtmlSpace(char c) => c is ' ' or '\t' or '\n' or '\r' or '\f';

    private static INodeList ChildrenOf(INode node) =>
        node is IHtmlTemplateElement template ? template.Content.ChildNodes : node.ChildNodes;

    private static (int Line, int Column) Position(IElement element) => element.SourceReference is { } reference
        ? (reference.Position.Line, reference.Position.Column)
        : (1, 1);

    // Text moved or merged by recovery may have no single source span. Use the
    // authored container's start as a point, or the start of the file for an
    // implied body with no authored ancestor. TextSource stays unset.
    private static (int Line, int Column) AuthoredContainerPosition(IElement element)
    {
        for (IElement? ancestor = element.ParentElement; ancestor != null; ancestor = ancestor.ParentElement)
            if (ancestor.SourceReference?.Position is { Line: > 0, Column: > 0 } position)
                return (position.Line, position.Column);
        return (1, 1);
    }

    [GeneratedRegex("[\\t\\n\\f\\r ]+")]
    private static partial Regex HtmlSpace();
}
