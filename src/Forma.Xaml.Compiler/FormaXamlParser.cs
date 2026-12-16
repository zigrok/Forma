// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Xml;
using System.Xml.Linq;
using Forma.Xaml;

using Forma.Authoring;

namespace Forma.Xaml.Compiler;

public sealed class FormaXamlParser
{
    private static readonly HashSet<string> SupportedDirectives = new(StringComparer.Ordinal)
    {
        "Class", "Name", "Key", "DataType",
    };
    public ViewParseResult Parse(string source, string sourcePath, ViewValidationOptions? options = null)
    {
        options ??= new ViewValidationOptions();
        var diagnostics = new List<FormaDiagnostic>();
        XDocument xml;
        try
        {
            xml = XDocument.Parse(source, LoadOptions.SetLineInfo | LoadOptions.PreserveWhitespace);
        }
        catch (XmlException exception)
        {
            diagnostics.Add(Diagnostic(FormaDiagnosticCodes.XmlSyntax, exception.Message, sourcePath, exception.LineNumber, exception.LinePosition));
            return new ViewParseResult(null, diagnostics);
        }

        if (xml.Root == null)
        {
            diagnostics.Add(Diagnostic(FormaDiagnosticCodes.XmlSyntax, "A XAML document requires one root element.", sourcePath, 1, 1));
            return new ViewParseResult(null, diagnostics);
        }

        var namespaces = xml.Root.Attributes().Where(attribute => attribute.IsNamespaceDeclaration)
            .ToDictionary(attribute => attribute.Name.LocalName == "xmlns" ? string.Empty : attribute.Name.LocalName, attribute => attribute.Value, StringComparer.Ordinal);
        var nextScopeId = 0;
        var root = BuildObject(xml.Root, sourcePath, diagnostics, true, 0, ref nextScopeId);
        var document = new ViewDocument(sourcePath, root, namespaces);
        ViewValidator.Validate(document, options, diagnostics);
        return new ViewParseResult(document, diagnostics);
    }

    private static ViewObject BuildObject(
        XElement element,
        string sourcePath,
        List<FormaDiagnostic> diagnostics,
        bool isRoot,
        int inheritedScopeId,
        ref int nextScopeId)
    {
        var location = Location(element, sourcePath);
        var templateKind = GetTemplateKind(element.Name.LocalName);
        var scopeId = templateKind == ViewTemplateKind.None ? inheritedScopeId : ++nextScopeId;
        ViewObject result = templateKind == ViewTemplateKind.None
            ? new ViewObject(element.Name.NamespaceName, element.Name.LocalName, location)
            : new ViewTemplateObject(element.Name.NamespaceName, element.Name.LocalName, location, templateKind);
        result.ScopeId = scopeId;
        result.Text = string.Concat(element.Nodes().OfType<XText>().Select(text => text.Value));
        foreach (var attribute in element.Attributes().Where(attribute => !attribute.IsNamespaceDeclaration))
        {
            var directive = attribute.Name.NamespaceName == XamlNamespaces.Xaml2006;
            result.Members.Add(new ViewMember(attribute.Name.NamespaceName, attribute.Name.LocalName, attribute.Value, Location(attribute, sourcePath), directive));
            if (directive && !SupportedDirectives.Contains(attribute.Name.LocalName))
                diagnostics.Add(Diagnostic(FormaDiagnosticCodes.UnsupportedDirective, $"Directive 'x:{attribute.Name.LocalName}' is not supported in Forma XAML v1.", Location(attribute, sourcePath)));
            if (directive && attribute.Name.LocalName == "Class" && !isRoot)
                diagnostics.Add(Diagnostic(FormaDiagnosticCodes.InvalidDirective, "x:Class is valid only on the document root.", Location(attribute, sourcePath)));
        }
        foreach (var child in element.Elements())
        {
            var childObject = BuildObject(child, sourcePath, diagnostics, false, scopeId, ref nextScopeId);
            childObject.Parent = result;
            result.Children.Add(childObject);
        }
        return result;
    }

    private static ViewTemplateKind GetTemplateKind(string typeName) => typeName switch
    {
        "DataTemplate" => ViewTemplateKind.Data,
        "ControlTemplate" => ViewTemplateKind.Control,
        "ItemsPanelTemplate" => ViewTemplateKind.ItemsPanel,
        _ => ViewTemplateKind.None,
    };

    private static FormaDiagnostic Diagnostic(string code, string message, FormaSourceLocation location) =>
        new(code, FormaDiagnosticSeverity.Error, message, location);

    private static FormaDiagnostic Diagnostic(string code, string message, string sourcePath, int line, int column) =>
        Diagnostic(code, message, new FormaSourceLocation(sourcePath, line, column));

    private static FormaSourceLocation Location(XObject value, string sourcePath)
    {
        var info = (IXmlLineInfo)value;
        var line = info.HasLineInfo() ? info.LineNumber : 1;
        var column = info.HasLineInfo() ? info.LinePosition : 1;
        var width = value switch
        {
            XAttribute attribute => attribute.Name.LocalName.Length + attribute.Value.Length + 3,
            XElement element => element.Name.LocalName.Length + 2,
            _ => 1,
        };
        return new FormaSourceLocation(sourcePath, line, column, line, column + width);
    }
}