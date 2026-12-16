// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using XamlX.Ast;
using XamlX.Parsers.SystemXamlMarkupExtensionParser;

namespace Forma.Authoring;

/// <summary>Projects the shared view model into the type binder and IL backend's object graph.</summary>
internal static class LoweredViewEmission
{
    internal static XamlDocument Project(FormaLoweredDocument view, FormaLoweredNode root, FormaLoweredScope scope,
        IReadOnlyCollection<string>? eventNames = null, IReadOnlyDictionary<int, string>? sourceMetadata = null,
        IReadOnlySet<(int Node, string Member)>? eventMembers = null)
    {
        var deferred = scope.Operations.Where(operation => operation.Kind is FormaLoweredOperationKind.Style or
            FormaLoweredOperationKind.Storyboard or FormaLoweredOperationKind.Trigger or FormaLoweredOperationKind.Transition or
            FormaLoweredOperationKind.AdaptiveCondition or FormaLoweredOperationKind.Template)
            .Select(operation => operation.NodeId).ToHashSet();
        deferred.UnionWith(view.Templates.Select(template => template.NodeId));
        var values = scope.Operations.Where(operation => operation.Kind is FormaLoweredOperationKind.Binding or FormaLoweredOperationKind.ResourceReference)
            .Select(operation => (operation.NodeId, view.Symbols[operation.MemberSymbolId.Value].Name)).ToHashSet();

        var result = new XamlDocument { Root = Build(root) };
        foreach (var alias in view.Namespaces) result.NamespaceAliases.Add(alias.Key, alias.Value);
        return result;

        bool EmitChild(FormaLoweredNode node) => node.ScopeId == scope.ScopeId && !deferred.Contains(node.Id);

        XamlAstObjectNode Build(FormaLoweredNode node)
        {
            var line = new LineInfo(node.SourceRange);
            var type = new XamlAstXmlTypeReference(line, node.XmlNamespace, node.TypeName);
            var target = new XamlAstObjectNode(line, type);
            foreach (var member in node.Members)
            {
                if (values.Contains((node.Id, member.Name)) || eventNames?.Contains(member.Name) == true ||
                    eventMembers?.Contains((node.Id.Value, member.Name)) == true)
                    continue;
                var origin = new LineInfo(member.SourceRange);
                if (member.IsDirective)
                {
                    if (member.Name == "Name") AddProperty("Name", new XamlAstTextNode(origin, member.Value.RawText, true), origin);
                    else if (member.Name != "Class" && member.Name != "DataType")
                        target.Children.Add(new XamlAstXmlDirective(origin, member.Namespace, member.Name,
                            [Literal(member.Value.RawText, origin)]));
                }
                else AddProperty(member.Name, Literal(member.Value.RawText, origin), origin, member.Namespace);
            }

            if (sourceMetadata?.TryGetValue(node.Id.Value, out var metadata) == true)
                AddProperty("XamlSource.Metadata", new XamlAstTextNode(line, metadata, true), line, "clr-namespace:Forma.Xaml;assembly=Forma");

            if (!string.IsNullOrWhiteSpace(node.Text))
                target.Children.Add(new XamlAstTextNode(line, node.Text, false));

            foreach (var child in node.Children.Select(id => view.Nodes[id.Value]).Where(EmitChild))
            {
                var separator = child.TypeName.IndexOf('.');
                if (separator < 0)
                    target.Children.Add(Build(child));
                else
                {
                    var origin = new LineInfo(child.SourceRange);
                    var owner = new XamlAstXmlTypeReference(origin, child.XmlNamespace, child.TypeName[..separator]);
                    var property = new XamlAstNamePropertyReference(origin, owner, child.TypeName[(separator + 1)..], type);
                    var contents = child.Children.Select(id => view.Nodes[id.Value]).Where(EmitChild)
                        .Select(value => (IXamlAstValueNode)Build(value)).ToList();
                    if (!string.IsNullOrWhiteSpace(child.Text))
                        contents.Insert(0, new XamlAstTextNode(origin, child.Text, false));
                    target.Children.Add(new XamlAstXamlPropertyValueNode(origin, property, contents));
                }
            }
            return target;

            void AddProperty(string name, IXamlAstValueNode value, LineInfo origin, string ns = "")
            {
                var separator = name.IndexOf('.');
                var owner = separator < 0 ? type
                    : new XamlAstXmlTypeReference(origin, ns.Length == 0 ? view.Namespaces.GetValueOrDefault("", node.XmlNamespace) : ns, name[..separator]);
                var property = new XamlAstNamePropertyReference(origin, owner, name[(separator + 1)..], type);
                target.Children.Add(new XamlAstXamlPropertyValueNode(origin, property, value));
            }
        }

        IXamlAstValueNode Literal(string text, LineInfo origin)
        {
            if (text.StartsWith("{}", StringComparison.Ordinal)) return new XamlAstTextNode(origin, text[2..], true);
            if (!text.StartsWith('{') && !text.StartsWith(@"\{", StringComparison.Ordinal))
                return new XamlAstTextNode(origin, text, true);
            return SystemXamlMarkupExtensionParser.Parse(origin, text, typeName =>
            {
                var separator = typeName.IndexOf(':');
                var prefix = separator < 0 ? "" : typeName[..separator];
                return new XamlAstXmlTypeReference(origin, view.Namespaces[prefix], typeName[(separator + 1)..]);
            });
        }
    }

    private sealed class LineInfo(FormaSourceRange source) : IXamlLineInfo
    {
        public int Line { get; set; } = source.StartLine;
        public int Position { get; set; } = source.StartColumn;
    }
}
