// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text.Json;
using Forma.Xaml;
using Forma.Html.Compiler;
using Microsoft.Xna.Framework;

using Forma.Authoring;

namespace Forma.Html.Tool;

internal static class InspectCommand
{
    internal const string Usage = $"       {Program.Command} inspect <View.html> [--selector <selector>] [--size WxH]  (standalone HTML, JSON output)";

    internal static int Run(string[] args)
    {
        if (args.Length > 0 && FormaHtmlSources.IsLegacy(args[0]))
        {
            Console.Error.WriteLine(FormaHtmlSources.LegacyDiagnostic(args[0]));
            return 1;
        }

        if (args.Length == 0 || !args[0].EndsWith(".html", StringComparison.OrdinalIgnoreCase) || args.Length % 2 == 0)
            return InvalidArguments();

        var viewport = new Vector2(1280, 720);
        string? selector = null;
        for (var i = 1; i < args.Length; i += 2)
        {
            var value = args[i + 1];
            switch (args[i])
            {
                case "--selector" when !string.IsNullOrWhiteSpace(value):
                    selector = value;
                    break;
                case "--size" when TryParseSize(value, out viewport):
                    break;
                default:
                    return InvalidArguments();
            }
        }

        var file = Path.GetFullPath(args[0]);
        if (!File.Exists(file))
        {
            Console.Error.WriteLine($"{file}: file not found.");
            return 2;
        }

        var (source, _) = Program.ConvertWebSource(file);
        if (!source.Succeeded)
            return ReportDiagnostics(source.Diagnostics);

        Control root;
        try
        {
            var document = new ViewDocument(file, source.Document!.Root, source.Document.Namespaces);
            var diagnostics = new List<FormaDiagnostic>();
            ViewValidator.Validate(document, new ViewValidationOptions { DataTypeAttribute = "data-type" }, diagnostics);
            if (diagnostics.Any(diagnostic => diagnostic.Severity == FormaDiagnosticSeverity.Error))
                return ReportDiagnostics(source.Diagnostics.Concat(diagnostics));
            var callbacks = ViewEmitter.CreateSre().CompileSre(new ViewLowerer().Lower("", document));
            root = (Control)callbacks.Build(null);
        }
        catch (ViewCompilationException error)
        {
            return ReportDiagnostics(source.Diagnostics.Concat(error.Diagnostics));
        }

        using var context = new UIContext { ViewportSize = viewport };
        context.Add(root);
        context.Layout();
        IReadOnlyList<Control> matches = selector == null ? [root] : StyleQuery.Select(root, selector);
        var boxes = StyleQuery.Select(root, "*");
        var boxIds = boxes.Select((control, index) => (control, index)).ToDictionary(entry => entry.control, entry => entry.index);
        var accessibility = AccessibilityTree.Capture(context);
        WriteJson(new
        {
            diagnostics = source.Diagnostics,
            viewport = new { width = (int)viewport.X, height = (int)viewport.Y },
            computedStyles = matches.Select(control => new { boxId = boxIds[control], style = StyleInspector.Inspect(control) }),
            boxes = boxes.Select((control, index) => new
            {
                id = index,
                parentId = control.VisualParent is { } parent && boxIds.TryGetValue(parent, out var parentId) ? parentId : (int?)null,
                control.Name,
                type = control.GetType().Name,
                control.Visible,
                bounds = Bounds(control.Bounds),
                visualBounds = Bounds(control.VisualBounds)
            }),
            accessibility = new
            {
                accessibility.FocusedId,
                accessibility.IsModalActive,
                nodes = accessibility.Nodes.Select(node => new
                {
                    node.Id,
                    node.ParentId,
                    role = node.Role.ToString(),
                    node.Name,
                    node.AutomationId,
                    node.Value,
                    actions = node.Actions.ToString(),
                    states = node.States.ToString(),
                    bounds = Bounds(node.Bounds)
                })
            }
        });
        return 0;
    }

    private static object Bounds(Rectangle bounds) => new { bounds.X, bounds.Y, bounds.Width, bounds.Height };

    private static bool TryParseSize(string value, out Vector2 viewport)
    {
        viewport = default;
        var dimensions = value.Split('x', 'X');
        if (dimensions.Length != 2 ||
            !int.TryParse(dimensions[0], NumberStyles.None, CultureInfo.InvariantCulture, out var width) ||
            !int.TryParse(dimensions[1], NumberStyles.None, CultureInfo.InvariantCulture, out var height) ||
            width <= 0 || height <= 0)
            return false;
        viewport = new Vector2(width, height);
        return true;
    }

    private static int InvalidArguments()
    {
        Console.Error.WriteLine(Usage);
        return 2;
    }

    private static int ReportDiagnostics(IEnumerable<FormaDiagnostic> diagnostics)
    {
        WriteJson(new { diagnostics });
        return 1;
    }

    private static void WriteJson(object value) => Console.WriteLine(JsonSerializer.Serialize(value, Program.JsonOptions));
}
