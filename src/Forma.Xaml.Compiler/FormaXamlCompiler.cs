// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Authoring;
using Mono.Cecil;
using XamlX.TypeSystem;

namespace Forma.Xaml.Compiler;

/// <summary>Compiles Forma XAML through the shared view emitter.</summary>
public sealed class FormaXamlCompiler
{
    private readonly FormaXamlParser _parser = new();
    private readonly ViewEmitter _emitter;

    public FormaXamlCompiler(IXamlTypeSystem typeSystem, string defaultAssemblyName, string? projectDirectory = null)
        : this(new ViewEmitter(typeSystem, defaultAssemblyName, projectDirectory)) { }

    private FormaXamlCompiler(ViewEmitter emitter) => _emitter = emitter;

    public static FormaXamlCompiler CreateSre(string? defaultAssemblyName = null) =>
        new(ViewEmitter.CreateSre(defaultAssemblyName));

    public ViewParseResult Parse(string source, string sourcePath, ViewValidationOptions? options = null) =>
        _parser.Parse(source, sourcePath, options);

    public FormaLoweredDocument Lower(string source, string sourcePath, ViewValidationOptions? options = null)
    {
        var result = Parse(source, sourcePath, options);
        if (!result.Success) throw new ViewCompilationException(result.Diagnostics);
        return new ViewLowerer().Lower(source, result.Document!);
    }

    public FormaCompiledCallbacks CompileSre(string source, string sourcePath, ViewValidationOptions? options = null) =>
        _emitter.CompileSre(Lower(source, sourcePath, options));

    public FormaCompiledCallbacks CompileSre(FormaLoweredDocument document) => _emitter.CompileSre(document);

    public void CompileCecil(string source, string sourcePath, CecilTypeSystem typeSystem, TypeDefinition generatedType,
        TypeDefinition contextType, ViewValidationOptions? options = null, IReadOnlyCollection<string>? eventMemberNames = null) =>
        CompileCecil(Lower(source, sourcePath, options), typeSystem, generatedType, contextType, eventMemberNames);

    public void CompileCecil(FormaLoweredDocument document, CecilTypeSystem typeSystem, TypeDefinition generatedType,
        TypeDefinition contextType, IReadOnlyCollection<string>? eventMemberNames = null, IReadOnlyDictionary<int, string>? sourceMetadata = null) =>
        _emitter.CompileCecil(document, typeSystem, generatedType, contextType, eventMemberNames, sourceMetadata);
}
