// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Authoring;
using Forma.Html.Compiler;
using Forma.Authoring.Build;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace Forma.Html.Build;

/// <summary>
/// Converts declared .html views and their linked .css to canonical XAML in the intermediate directory.
/// Shared stylesheets are parsed once per build and expanded in the context of each linking view.
/// </summary>
public sealed class ConvertFormaHtml : FormaBuildTask
{
    [Required] public ITaskItem[] HtmlFiles { get; set; } = [];
    [Required] public string OutputDirectory { get; set; } = string.Empty;
    [Required] public string ProjectDirectory { get; set; } = string.Empty;
    public bool EmitOrigins { get; set; } = true;
    public bool RequireCompiledBindings { get; set; }
    [Output] public ITaskItem[] Views { get; private set; } = [];
    [Output] public ITaskItem[] LinkedStylesheets { get; private set; } = [];

    public override bool Execute()
    {
        Directory.CreateDirectory(OutputDirectory);
        var project = new FormaHtmlProject(ProjectDirectory) { EmitOrigins = EmitOrigins };
        var generated = new List<ITaskItem>();
        var success = true;
        var reported = new HashSet<string>(StringComparer.Ordinal);
        IEnumerable<FormaDiagnostic> Fresh(IEnumerable<FormaDiagnostic> diagnostics) => diagnostics.Where(d => reported.Add(d.ToString()));
        foreach (var file in HtmlFiles)
        {
            var path = file.GetMetadata("FullPath");
            var relative = Path.GetRelativePath(ProjectDirectory, path).Replace(Path.DirectorySeparatorChar, '/');
            var result = FormaHtmlConverter.ReadView(File.ReadAllText(path), relative, project);
            success &= LogDiagnostics(Fresh(result.Diagnostics));
            if (!result.Succeeded) continue;
            var validation = new List<FormaDiagnostic>();
            ViewValidator.Validate(result.Document!, new ViewValidationOptions
            {
                RequireCompiledBindings = RequireCompiledBindings,
                DataTypeAttribute = "data-type",
            }, validation);
            if (!LogDiagnostics(Fresh(validation))) { success = false; continue; }

            var id = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(relative)));
            var output = Path.Combine(OutputDirectory, id + ".formaview");
            WriteIfChanged(output, ViewInterchange.Write(result.Document!));
            var item = new TaskItem(output);
            item.SetMetadata("SourceView", relative);
            generated.Add(item);
        }

        Views = generated.ToArray();
        LinkedStylesheets = project.Sheets.Where(sheet => sheet.Exists &&
            sheet.Path.EndsWith(".css", StringComparison.OrdinalIgnoreCase)).Select(sheet => new TaskItem(sheet.Path)).ToArray();
        return success;
    }
}
