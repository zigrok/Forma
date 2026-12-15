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

    internal List<HtmlNode> Roots { get; } = new();

    internal StandardHtmlDocument(string source, string path, List<FormaDiagnostic> diagnostics)
    {
        var styleContentPositions = new Dictionary<int, TextPosition>();
        var attributePositions = new Dictionary<(int TagIndex, string Name), TextPosition>();
        _document = new AngleSharp.Html.Parser.HtmlParser(new()
        {
            IsKeepingSourceReferences = true,
            IsPreservingAttributeNames = true,
            OnToken = (token, range) =>
            {
                if (token is not HtmlTagToken tag || tag.Type != HtmlTokenType.StartTag) return;

                // The start tag ends where its raw CSS text begins.
                if (tag.Name == "style")
                    styleContentPositions[tag.Position.Index] = range.End;

                foreach (var attribute in tag.Attributes)
                    attributePositions.TryAdd((tag.Position.Index, attribute.Name), attribute.Position);
            },
        }).ParseDocument(source);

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
        if (view.Attributes.Count == 0 && view.Children.Count == 1 && !view.Children[0].IsText)
            view = view.Children[0];
        Roots.Add(view);

        HtmlNode ConvertElement(IElement element)
        {
            var (line, column) = Position(element);
            var node = new HtmlNode { Name = element.LocalName, Line = line, Column = column };
            _elements.Add(node, element);
            var sourceReference = element.SourceReference;
            foreach (var attribute in element.Attributes)
            {
                var name = attribute.Name;
                if (name.StartsWith("data-bind-", StringComparison.Ordinal)) name = "bind:" + name[10..];
                else if (name.StartsWith("data-on-", StringComparison.Ordinal)) name = "on" + name[8..].Replace("-", "", StringComparison.Ordinal);
                else if (name == "data-forma-browser-only") continue;

                var (attributeLine, attributeColumn) = sourceReference is not null &&
                    attributePositions.TryGetValue((sourceReference.Position.Index, attribute.Name), out var position)
                    ? (position.Line, position.Column)
                    : (line, column);
                node.Attributes.Add(new HtmlAttribute(name, attribute.Value, attributeLine, attributeColumn));
            }

            var (textLine, textColumn) = (line, column);
            if (element.LocalName == "style" && sourceReference is not null &&
                styleContentPositions.TryGetValue(sourceReference.Position.Index, out var contentPosition))
                (textLine, textColumn) = (contentPosition.Line, contentPosition.Column);

            var children = element is IHtmlTemplateElement template ? template.Content.ChildNodes : element.ChildNodes;
            foreach (var child in children)
            {
                if (child is IElement nested && !BrowserOnly(nested))
                {
                    if (nested.LocalName == "script") Error(nested, "Mark browser-only scripts with data-forma-browser-only.");
                    else node.Children.Add(ConvertElement(nested));
                }
                else if (child.NodeType == NodeType.Text)
                {
                    var text = element.LocalName is "style" or "f-resources" ? child.TextContent : HtmlSpace().Replace(child.TextContent, " ").Trim(' ');
                    if (text.Length > 0) node.Children.Add(new HtmlNode { IsText = true, Text = text, Line = textLine, Column = textColumn });
                }
            }
            return node;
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

    public void Dispose() => _document.Dispose();

    private static bool BrowserOnly(IElement element) => element.HasAttribute("data-forma-browser-only");

    private static (int Line, int Column) Position(IElement element) => element.SourceReference is { } reference
        ? (reference.Position.Line, reference.Position.Column)
        : (1, 1);

    [GeneratedRegex("[\\t\\n\\f\\r ]+")]
    private static partial Regex HtmlSpace();
}
