// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Security.Cryptography;
using System.Text;
using Forma.Authoring;
using Forma.Authoring.Build;
using Forma.Xaml.Compiler;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace Forma.Xaml.Build;

/// <summary>Parses XAML sources into the interchange format consumed by the shared injector.</summary>
public sealed class PrepareFormaXaml : FormaBuildTask
{
    [Required] public ITaskItem[] XamlFiles { get; set; } = [];
    [Required] public string ProjectDirectory { get; set; } = string.Empty;
    [Required] public string OutputDirectory { get; set; } = string.Empty;
    public bool RequireCompiledBindings { get; set; }
    public bool Authoring { get; set; }
    public string? AuthoringSourceRoot { get; set; }
    [Output] public ITaskItem[] Views { get; private set; } = [];

    public override bool Execute()
    {
        if (Authoring && (string.IsNullOrWhiteSpace(AuthoringSourceRoot) || !Path.IsPathFullyQualified(AuthoringSourceRoot)))
        {
            Log.LogError("Authoring requires an explicit absolute FormaXamlSourceRoot.");
            return false;
        }

        Directory.CreateDirectory(OutputDirectory);
        var prepared = new List<ITaskItem>();
        var parser = new FormaXamlParser();
        var options = new ViewValidationOptions { RequireCompiledBindings = RequireCompiledBindings };
        var success = true;
        foreach (var file in XamlFiles)
        {
            var input = file.GetMetadata("FullPath");
            var source = ReadSource(file, Authoring);
            var identity = Path.GetRelativePath(ProjectDirectory, input).Replace('\\', '/');
            try
            {
                if (Authoring)
                {
                    identity = AuthoringSourceIdentity.RelativeDocument(AuthoringSourceRoot!, input);
                    _ = new XamlSourceDocument(identity, source);
                }
            }
            catch (Exception error) when (error is ArgumentException or System.Xml.XmlException)
            {
                Log.LogError(error.Message);
                return false;
            }

            var result = parser.Parse(AuthoringSourceText.ParserText(source), identity, options);
            var valid = LogDiagnostics(result.Diagnostics);
            success &= valid;
            if (!valid || result.Document == null) continue;
            var id = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
            var output = Path.Combine(OutputDirectory, id + ".formaview");
            WriteIfChanged(output, ViewInterchange.Write(result.Document, source));
            var item = new TaskItem(output);
            if (Authoring) item.SetMetadata("EmitAuthoringMetadata", "true");
            prepared.Add(item);
        }
        Views = prepared.ToArray();
        return success;
    }
}
