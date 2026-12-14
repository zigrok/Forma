// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Runtime.CompilerServices;
using System.Text.Json;

namespace Forma.Xaml.Compiler.Html;

/// <summary>Resolves standard HTML bitmap URLs to resources supplied by the host content pipeline.</summary>
internal static class StandardHtmlBitmapAssets
{
    internal const string ManifestName = "forma-bitmap-assets.json";
    private static readonly ConditionalWeakTable<FormaHtmlProject, Manifest> Manifests = new();

    private sealed record Manifest(Dictionary<string, string>? ResourceKeys, string? Error = null);

    internal static string? Resolve(FormaHtmlProject? project, string document, HtmlAttribute source,
        List<FormaDiagnostic> diagnostics)
    {
        var manifest = project == null ? null : Manifests.GetValue(project, ReadManifest);
        if (manifest?.Error is { } error)
            return Report(FormaHtmlDiagnosticCodes.LinkTarget,
                $"{ManifestName}: {error} Help: the project-root manifest maps project-relative bitmap paths to host texture resource keys.");
        if (manifest?.ResourceKeys is not { } keys)
            return Report(FormaHtmlDiagnosticCodes.RejectedConstruct,
                $"Bitmap <img> requires a project with {ManifestName}. Help: map the bitmap to a host texture resource or use an SVG.");
        if (Normalize(document, source.Value) is not { } path)
            return Report(FormaHtmlDiagnosticCodes.LinkTarget,
                $"Bitmap source '{source.Value}' must be a local .png, .jpg or .jpeg path inside the project without a query or fragment. Help: use a path relative to the HTML file or a single leading slash for the project root.");
        if (!keys.TryGetValue(path, out var key))
            return Report(FormaHtmlDiagnosticCodes.LinkTarget,
                $"Bitmap source '{source.Value}' resolves to '{path}', which is not in {ManifestName}. Help: map it to the resource key supplied by the host.");
        return key;

        string? Report(string code, string message)
        {
            diagnostics.Add(new FormaDiagnostic(code, FormaDiagnosticSeverity.Error, message,
                source.ValueSource ?? new FormaSourceLocation(document, source.Line, source.Column)));
            return null;
        }
    }

    private static Manifest ReadManifest(FormaHtmlProject project)
    {
        try
        {
            using var stream = File.OpenRead(Path.Combine(project.BaseDirectory, ManifestName));
            using var document = JsonDocument.Parse(stream);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                return new(null, "Expected a JSON object mapping project-relative bitmap paths to resource keys.");

            var keys = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var entry in document.RootElement.EnumerateObject())
            {
                if (Normalize(string.Empty, entry.Name) != entry.Name)
                    return new(null, $"'{entry.Name}' must be a canonical project-relative .png, .jpg or .jpeg path.");
                if (entry.Value.ValueKind != JsonValueKind.String || entry.Value.GetString() is not { Length: > 0 } key ||
                    !key.All(character => char.IsAsciiLetterOrDigit(character) || character is '.' or '_' or ':' or '/' or '-'))
                    return new(null, $"'{entry.Name}' needs a nonempty resource key with only ASCII letters, digits, '.', '_', ':', '/' or '-'.");
                if (!keys.TryAdd(entry.Name, key))
                    return new(null, $"Bitmap path '{entry.Name}' is declared more than once.");
            }
            return new(keys);
        }
        catch (FileNotFoundException) { return new(null); }
        catch (DirectoryNotFoundException) { return new(null); }
        catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException)
        {
            return new(null, error.Message);
        }
    }

    private static string? Normalize(string document, string source)
    {
        if (source.Length == 0 || source.StartsWith("//", StringComparison.Ordinal) ||
            source.Any(character => char.IsWhiteSpace(character) || char.IsControl(character) ||
                character is '\\' or ':' or '?' or '#' or '%'))
            return null;

        var path = FormaHtmlProject.Resolve(document, source);
        return Path.GetExtension(path)?.ToLowerInvariant() is ".png" or ".jpg" or ".jpeg" ? path : null;
    }
}
