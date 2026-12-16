// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Text.Json;

namespace Forma.Authoring;

/// <summary>Transports a structured view from an MSBuild frontend to the shared assembly injector.</summary>
public static class ViewInterchange
{
    private const int Version = 1;

    public static string Write(ViewDocument document, string sourceText = "") =>
        JsonSerializer.Serialize(new StoredDocument(Version, document.SourcePath, sourceText, document.Namespaces, Store(document.Root)));

    public static (ViewDocument Document, string SourceText) Read(string contents)
    {
        var stored = JsonSerializer.Deserialize<StoredDocument>(contents) ?? throw new InvalidDataException("Missing view document.");
        if (stored.Version != Version) throw new InvalidDataException($"Unsupported view document version {stored.Version}.");
        return (new ViewDocument(stored.Path, Restore(stored.Root, null), stored.Namespaces), stored.SourceText);
    }

    private static StoredNode Store(ViewObject node) =>
        new(node.XmlNamespace, node.TypeName, node.TemplateKind, node.ScopeId, node.Location, node.Text,
            node.Members.ToArray(), node.Children.Select(Store).ToArray());

    private static ViewObject Restore(StoredNode node, ViewObject? parent)
    {
        var value = node.TemplateKind == ViewTemplateKind.None
            ? new ViewObject(node.Namespace, node.Type, node.Location)
            : new ViewTemplateObject(node.Namespace, node.Type, node.Location, node.TemplateKind);
        value.Parent = parent;
        value.ScopeId = node.Scope;
        value.Text = node.Text;
        value.Members.AddRange(node.Members);
        value.Children.AddRange(node.Children.Select(child => Restore(child, value)));
        return value;
    }

    private sealed record StoredDocument(int Version, string Path, string SourceText,
        IReadOnlyDictionary<string, string> Namespaces, StoredNode Root);

    private sealed record StoredNode(string Namespace, string Type, ViewTemplateKind TemplateKind, int Scope,
        FormaSourceLocation Location, string? Text, ViewMember[] Members, StoredNode[] Children);
}
