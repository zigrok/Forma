// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

namespace Forma.Authoring;

public enum ViewTemplateKind
{
    None,
    Data,
    Control,
    ItemsPanel,
}

public sealed record ViewMember(
    string Namespace,
    string Name,
    string Value,
    FormaSourceLocation Location,
    bool IsDirective);

public class ViewObject
{
    public ViewObject(string xmlNamespace, string typeName, FormaSourceLocation location)
    {
        XmlNamespace = xmlNamespace;
        TypeName = typeName;
        Location = location;
    }

    public string XmlNamespace { get; }
    public string TypeName { get; }
    public FormaSourceLocation Location { get; }
    public string? Text { get; set; }
    public ViewObject? Parent { get; internal set; }
    public int ScopeId { get; internal set; }
    public virtual ViewTemplateKind TemplateKind => ViewTemplateKind.None;
    public bool IsPropertyElement => TypeName.Contains('.', StringComparison.Ordinal);
    public List<ViewMember> Members { get; } = [];
    public List<ViewObject> Children { get; } = [];

    public string? FindDirective(string name) =>
        Members.FirstOrDefault(member => member.IsDirective && member.Name == name)?.Value;

    public string? FindMember(string name) =>
        Members.FirstOrDefault(member => !member.IsDirective && member.Name == name)?.Value;
}

public sealed class ViewTemplateObject : ViewObject
{
    public ViewTemplateObject(
        string xmlNamespace,
        string typeName,
        FormaSourceLocation location,
        ViewTemplateKind templateKind)
        : base(xmlNamespace, typeName, location)
    {
        if (templateKind == ViewTemplateKind.None) throw new ArgumentOutOfRangeException(nameof(templateKind));
        TemplateKind = templateKind;
    }

    public override ViewTemplateKind TemplateKind { get; }
    public IEnumerable<ViewObject> ContentRoots => Children.Where(child => !child.IsPropertyElement);
}

public sealed class ViewDocument
{
    public ViewDocument(string sourcePath, ViewObject root, IReadOnlyDictionary<string, string> namespaces)
    {
        SourcePath = sourcePath;
        Root = root;
        Namespaces = namespaces;
    }

    public string SourcePath { get; }
    public ViewObject Root { get; }
    public IReadOnlyDictionary<string, string> Namespaces { get; }
    public string? RootClass => Root.FindDirective("Class");
    public string? DataType => Root.FindDirective("DataType");
    public IEnumerable<ViewTemplateObject> Templates => DescendantsAndSelf().OfType<ViewTemplateObject>();
    public IEnumerable<ViewObject> DescendantsAndSelf()
    {
        var stack = new Stack<ViewObject>();
        stack.Push(Root);
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            yield return current;
            for (var index = current.Children.Count - 1; index >= 0; index--) stack.Push(current.Children[index]);
        }
    }
}

public sealed class ViewValidationOptions
{
    public bool RequireCompiledBindings { get; init; }
    public string DataTypeAttribute { get; init; } = "x:DataType";
    public Func<string, string, Type?>? TypeResolver { get; init; }
}

public sealed class ViewParseResult
{
    public ViewParseResult(ViewDocument? document, IReadOnlyList<FormaDiagnostic> diagnostics)
    {
        Document = document;
        Diagnostics = diagnostics;
    }

    public ViewDocument? Document { get; }
    public IReadOnlyList<FormaDiagnostic> Diagnostics { get; }
    public bool Success => Document != null && !Diagnostics.Any(diagnostic => diagnostic.Severity == FormaDiagnosticSeverity.Error);
}