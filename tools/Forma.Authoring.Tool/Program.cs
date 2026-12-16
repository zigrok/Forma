// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using System.Text.Json;
#if FORMA_HTML_TOOL
using Forma.Html.Compiler;
namespace Forma.Html.Tool;
#else
using Forma.Authoring;
using Forma.Xaml.Compiler;
namespace Forma.Xaml.Tool;
#endif

internal static class Program
{
#if FORMA_HTML_TOOL
    internal const string Command = "forma-html";
    private const string FormatName = "Forma HTML";
#else
    internal const string Command = "forma-xaml";
    private const string FormatName = "Forma XAML";
#endif

    public static int Main(string[] args)
    {
        try
        {
            if (args.Length == 0) return Usage();
            return args[0] switch
            {
                "validate" => Validate(args.Skip(1).ToArray()),
                "watch" => Watch(args.Skip(1).ToArray()),
#if !FORMA_HTML_TOOL
                "schema" => Schema(args.Skip(1).ToArray()),
                "lsp" => Lsp(args.Skip(1).ToArray()),
#else
                "format" => RetiredFormat(args.Skip(1).ToArray()),
                "docs" => Docs(args.Skip(1).ToArray()),
                "inspect" => InspectCommand.Run(args.Skip(1).ToArray()),
                "agent" => AgentCommands.Run(args.Skip(1).ToArray()),
                "mcp" => McpServer.Run(),
                "new" => NewCommand.Run(args.Skip(1).ToArray()),
#endif
                "preview" => Preview(args.Skip(1).ToArray()),
                "--help" or "-h" or "help" => Usage(0),
                _ => Usage(),
            };
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception.Message);
            return 2;
        }
    }

    private static int Validate(string[] args)
    {
#if FORMA_HTML_TOOL
        var options = ToolOptions.Parse(args, allowProjectWebViews: true);
#else
        var options = ToolOptions.Parse(args);
#endif
        if (options.Paths.Count == 0) return Usage();
#if FORMA_HTML_TOOL
        var sources = options.ProjectWebViews
            ? DiscoverProjectWebViews(options.Paths, options.Configuration).Distinct().ToArray()
            : DiscoverFiles(options.Paths).Select(path => new ValidationSource(path)).ToArray();
#else
        var sources = DiscoverFiles(options.Paths).Select(path => new ValidationSource(path)).ToArray();
#endif
        var diagnostics = ValidateSources(sources, options.RequireCompiledBindings);
        WriteDiagnostics(diagnostics, options.Format);
        var failed = diagnostics.Any(diagnostic => diagnostic.Severity == FormaDiagnosticSeverity.Error);
#if FORMA_HTML_TOOL
        if (options.Layout && !failed) return LayoutCheck(options, sources.Select(source => source.Path).Distinct(StringComparer.OrdinalIgnoreCase));
#endif
        return failed ? 1 : 0;
    }

#if FORMA_HTML_TOOL
    // forma-xaml validate --layout <View.html> [--lang l] [--scale n] [--size WxH]: after the markup validates, the project's layout host lays the
    // view out with the application's types and prints what is clipped or overflowing (Forma's UIContext.FindLayoutProblems). The host is the
    // "layoutHost" script in forma-preview.json, run as: <script> <view> [--lang l] [--scale n] [--size WxH]; exit 0 means no problems.
    private static int LayoutCheck(ToolOptions options, IEnumerable<string> paths)
    {
        var files = paths.Where(file => file.EndsWith(".html", StringComparison.OrdinalIgnoreCase)).ToArray();
        if (files.Length != 1) { Console.Error.WriteLine("validate --layout takes exactly one Forma .html view."); return 2; }
        var view = files[0];
        string? configPath = null;
        for (var probe = new DirectoryInfo(Path.GetDirectoryName(view)!); probe != null && configPath == null; probe = probe.Parent)
            if (File.Exists(Path.Combine(probe.FullName, "forma-preview.json"))) configPath = Path.Combine(probe.FullName, "forma-preview.json");
        if (configPath == null) { Console.Error.WriteLine("No forma-preview.json found above the view. Help: add {\"layoutHost\": \"tools/layout.sh\"} at the project root; the host lays the view out with your application's types and prints layout problems."); return 2; }
        using var config = JsonDocument.Parse(File.ReadAllText(configPath));
        var host = config.RootElement.TryGetProperty("layoutHost", out var hostElement) ? hostElement.GetString() : null;
        if (string.IsNullOrWhiteSpace(host)) { Console.Error.WriteLine($"{configPath}: \"layoutHost\" is missing. Help: name the script that lays a view out and prints UIContext.FindLayoutProblems findings."); return 2; }
        var hostPath = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(configPath)!, host));
        var start = new System.Diagnostics.ProcessStartInfo(hostPath) { WorkingDirectory = Path.GetDirectoryName(configPath)!, UseShellExecute = false };
        start.ArgumentList.Add(view);
        foreach (var (name, value) in new[] { ("--lang", options.Lang), ("--scale", options.Scale), ("--size", options.Size) })
            if (value != null) { start.ArgumentList.Add(name); start.ArgumentList.Add(value); }
        using var process = System.Diagnostics.Process.Start(start) ?? throw new InvalidOperationException("The layout host did not start.");
        process.WaitForExit();
        return process.ExitCode;
    }

#endif

    private static int Watch(string[] args)
    {
        var options = ToolOptions.Parse(args);
        if (options.Paths.Count == 0) return Usage();
        var files = DiscoverFiles(options.Paths).ToArray();
        var diagnostics = ValidateFiles(files, options.RequireCompiledBindings);
        WriteDiagnostics(diagnostics, options.Format);
        if (options.Once) return diagnostics.Any(d => d.Severity == FormaDiagnosticSeverity.Error) ? 1 : 0;
        var directories = files.Select(Path.GetDirectoryName).Where(path => path != null).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        using var finished = new ManualResetEventSlim();
        Console.CancelKeyPress += (_, eventArgs) => { eventArgs.Cancel = true; finished.Set(); };
        using var debounce = new Timer(_ => WriteDiagnostics(ValidateFiles(files, options.RequireCompiledBindings), options.Format));
        var watchers = directories.Select(directory =>
        {
            var watcher = new FileSystemWatcher(directory!) { NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName, EnableRaisingEvents = true };
            FileSystemEventHandler changed = (_, e) => { if (IsValidationFile(e.FullPath)) debounce.Change(150, Timeout.Infinite); };
            RenamedEventHandler renamed = (_, e) => { if (IsValidationFile(e.OldFullPath) || IsValidationFile(e.FullPath)) debounce.Change(150, Timeout.Infinite); };
            watcher.Changed += changed;
            watcher.Created += changed;
            watcher.Deleted += changed;
            watcher.Renamed += renamed;
            return watcher;
        }).ToArray();
        finished.Wait();
        foreach (var watcher in watchers) watcher.Dispose();
        return 0;
    }

    // forma-xaml preview <View.html> -o out.png [--state hover:#Id] [--lang ja] [--size 1280x720] [--scale 130] [--overlay]
    // Validates the view (stopping at the first error with its help line), then renders it with the project's preview host, named in the
    // nearest forma-preview.json: {"host": "tools/preview.sh"}. The host receives the view path, the output path and the remaining options.
    // Rendering needs the application's renderer, so it lives in the host; the host is a build-host tool and never ships.
    private static int Preview(string[] args)
    {
        var rest = args.ToList();
        var outputIndex = rest.FindIndex(a => a is "-o" or "--output");
        if (rest.Count == 0 || outputIndex < 0 || outputIndex + 1 >= rest.Count) { Console.Error.WriteLine($"usage: {Command} preview <view> -o <out.png> [--state s] [--lang l] [--size WxH] [--scale n] [--overlay]"); return 2; }
        var output = Path.GetFullPath(rest[outputIndex + 1]);
        rest.RemoveRange(outputIndex, 2);
        var view = Path.GetFullPath(rest[0]);
        rest.RemoveAt(0);
        if (!IsPreviewFile(view))
        {
            Console.Error.WriteLine($"Expected a {FormatName} view.");
            return 2;
        }
        if (!File.Exists(view)) { Console.Error.WriteLine($"{view}: file not found."); return 2; }
        var diagnostics = ValidateFiles(new[] { view }, requireCompiledBindings: false);
        if (diagnostics.Any(d => d.Severity == FormaDiagnosticSeverity.Error))
        {
            WriteDiagnostics(diagnostics, "human");
            return 1;
        }

        string? configPath = null;
        for (var probe = new DirectoryInfo(Path.GetDirectoryName(view)!); probe != null && configPath == null; probe = probe.Parent)
            if (File.Exists(Path.Combine(probe.FullName, "forma-preview.json"))) configPath = Path.Combine(probe.FullName, "forma-preview.json");
        if (configPath == null) { Console.Error.WriteLine("No forma-preview.json found above the view. Help: add {\"host\": \"tools/preview.sh\"} at the project root; the host renders the view with your application's renderer."); return 2; }
        using var config = JsonDocument.Parse(File.ReadAllText(configPath));
        var host = config.RootElement.TryGetProperty("host", out var hostElement) ? hostElement.GetString() : null;
        if (string.IsNullOrWhiteSpace(host)) { Console.Error.WriteLine($"{configPath}: \"host\" is missing. Help: name the script that renders a view."); return 2; }
        var hostPath = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(configPath)!, host));
        var start = new System.Diagnostics.ProcessStartInfo(hostPath) { WorkingDirectory = Path.GetDirectoryName(configPath)!, UseShellExecute = false };
        start.ArgumentList.Add(view);
        start.ArgumentList.Add(output);
        foreach (var argument in rest) start.ArgumentList.Add(argument);
        using var process = System.Diagnostics.Process.Start(start) ?? throw new InvalidOperationException("The preview host did not start.");
        process.WaitForExit();
        if (process.ExitCode == 0 && !File.Exists(output)) { Console.Error.WriteLine("The preview host succeeded but wrote no image."); return 1; }
        if (process.ExitCode == 0) Console.WriteLine(output);
        return process.ExitCode;
    }

#if FORMA_HTML_TOOL
    // forma-html docs --out <dir> [--check]: writes (or checks) the generated dialect reference, support matrix, cookbook and editor custom data.
    private static int Docs(string[] args)
    {
        var check = args.Contains("--check");
        var index = Array.IndexOf(args, "--out");
        if (index < 0 || index + 1 >= args.Length) return Usage();
        var directory = args[index + 1];
        var stale = 0;
        foreach (var (relative, content) in AgentKit.DocFiles())
        {
            var path = Path.Combine(directory, relative.Replace('/', Path.DirectorySeparatorChar));
            if (check)
            {
                if (!File.Exists(path) || File.ReadAllText(path) != content) { Console.Error.WriteLine($"{path}: out of date; run forma-xaml docs --out {directory}"); stale++; }
                continue;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content);
            Console.WriteLine(path);
        }

        return stale == 0 ? 0 : 1;
    }

    private static int RetiredFormat(string[] args)
    {
        var legacy = args.Where(FormaHtmlSources.IsLegacy).Select(FormaHtmlSources.LegacyDiagnostic).ToArray();
        if (legacy.Length > 0)
            WriteDiagnostics(legacy, "human");
        else
            Console.Error.WriteLine("The Forma legacy formatter has been removed. Use your project's HTML and CSS formatter.");
        return 1;
    }

#else
    private static int Schema(string[] args)
    {
        if (args.Length != 0 && args is not ["--json"]) return Usage();
        var exportedTypes = typeof(Control).Assembly.GetExportedTypes()
            .Where(type => type.Namespace?.StartsWith("Forma", StringComparison.Ordinal) == true)
            .OrderBy(type => type.Name, StringComparer.Ordinal)
            .ToArray();
        var controlTypes = exportedTypes.Where(type => type.IsClass && !type.IsAbstract && typeof(Control).IsAssignableFrom(type)).ToArray();
        var schema = new
        {
            namespaceUri = Forma.Xaml.XamlNamespaces.Forma,
            directives = new[] { "x:Class", "x:Name", "x:Key", "x:DataType" },
            markupExtensions = new[] { "Binding", "StaticResource", "DynamicResource" },
            typeClassifications = new
            {
                foundational = controlTypes.Where(type => !typeof(TemplatedControl).IsAssignableFrom(type)).Select(type => type.Name).ToArray(),
                templated = controlTypes.Where(type => typeof(TemplatedControl).IsAssignableFrom(type)).Select(type => type.Name).ToArray(),
                presenters = controlTypes.Where(type => type.Name.EndsWith("Presenter", StringComparison.Ordinal)).Select(type => type.Name).ToArray(),
            },
            contentModels = new Dictionary<string, string[]>
            {
                ["Container"] = ["Control"],
                ["ContentControl"] = ["Content"],
                ["ResourceDictionary"] = ["keyed resource", "merged dictionary"],
                ["ControlTemplate"] = ["one foundational visual root"],
                ["DataTemplate"] = ["one visual root"],
                ["ItemsPanelTemplate"] = ["one Container root"],
                ["DataGrid"] = ["DataGridColumn"],
            },
            brushes = exportedTypes.Where(type => type.IsClass && !type.IsAbstract && typeof(Brush).IsAssignableFrom(type)).Select(type => type.Name).ToArray(),
            geometry = exportedTypes.Where(type => type.IsClass && !type.IsAbstract && typeof(Geometry).IsAssignableFrom(type)).Select(type => type.Name).ToArray(),
            attachedProperties = exportedTypes.SelectMany(owner => owner.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
                .Where(method => method.Name.StartsWith("Set", StringComparison.Ordinal) && method.GetParameters().Length == 2 && typeof(Control).IsAssignableFrom(method.GetParameters()[0].ParameterType))
                .Select(method => $"{owner.Name}.{method.Name[3..]}"))
                .Distinct(StringComparer.Ordinal).OrderBy(name => name, StringComparer.Ordinal).ToArray(),
            adaptiveConditions = exportedTypes.Where(type => type.IsClass && !type.IsAbstract && type.Name.EndsWith("Condition", StringComparison.Ordinal)).Select(type => type.Name).ToArray(),
            templates = new[] { "ControlTemplate", "DataTemplate", "ItemsPanelTemplate", "ItemsPresenter", "ContentPresenter", "ScrollPresenter" },
            templateProperties = new[] { "Template", "ItemTemplate", "ItemsPanel", "TargetType", "RelativeSource=TemplatedParent" },
            bindingSources = new[] { "DataContext", "Self", "TemplatedParent", "FindAncestor" },
            selectors = new[] { "type", "*", ".class", "Type.class", "#name", "descendant", "> child", ", union", ":not(...)" },
            selectorBoundaries = new[] { "ordinary visual tree", "template-local visual tree", "projected logical content" },
            pseudoStates = new[] { "hover", "focus", "focus-within", "disabled", "pressed", "checked", "selected", "current", "expanded", "collapsed", "ascending", "descending" },
            templateParts = controlTypes.Where(type => typeof(TemplatedControl).IsAssignableFrom(type))
                .Select(type => new
                {
                    type = type.Name,
                    parts = type.GetCustomAttributes(typeof(TemplatePartAttribute), true).Cast<TemplatePartAttribute>()
                        .Select(part => new { part.Name, partType = part.PartType.Name, part.IsRequired }).ToArray(),
                }).Where(entry => entry.parts.Length != 0).ToArray(),
            dataGridColumns = exportedTypes.Where(type => type.IsClass && !type.IsAbstract && typeof(DataGridColumn).IsAssignableFrom(type)).Select(type => type.Name).ToArray(),
            dataGridBindings = new[] { "Binding", "SortBinding", "Children", "HasChildren", "IsExpanded" },
            dataGridSelection = new[] { "Row", "Cell", "Single", "Multi" },
            timelines = new[] { "FloatTimeline", "ColorTimeline", "Vector2Timeline", "ThicknessTimeline" },
            triggers = new[] { "PropertyTrigger", "EventTrigger" },
        };
        Console.WriteLine(JsonSerializer.Serialize(schema, JsonOptions));
        return 0;
    }

    private static int Lsp(string[] args)
    {
        if (args is not ["--stdio"]) return Usage();
        using var server = new StdioLanguageServer(Console.OpenStandardInput(), Console.OpenStandardOutput());
        server.Run();
        return 0;
    }

#endif

    private readonly record struct ValidationSource(string Path, string? ProjectRoot = null);

    internal static IReadOnlyList<FormaDiagnostic> ValidateFiles(IEnumerable<string> files, bool requireCompiledBindings) =>
        ValidateSources(files.Select(file => new ValidationSource(file)), requireCompiledBindings);

    private static IReadOnlyList<FormaDiagnostic> ValidateSources(IEnumerable<ValidationSource> sources, bool requireCompiledBindings)
    {
#if !FORMA_HTML_TOOL
        var parser = new FormaXamlParser();
#endif
        var diagnostics = new List<FormaDiagnostic>();
        foreach (var source in sources.OrderBy(source => source.Path, StringComparer.Ordinal))
        {
            var file = source.Path;
#if FORMA_HTML_TOOL
            if (FormaHtmlSources.IsLegacy(file))
            {
                diagnostics.Add(FormaHtmlSources.LegacyDiagnostic(file));
                continue;
            }
#endif
            if (!File.Exists(file))
            {
                diagnostics.Add(new FormaDiagnostic("FORMA1001", FormaDiagnosticSeverity.Error, "File does not exist.", new FormaSourceLocation(file, 1, 1)));
                continue;
            }
#if FORMA_HTML_TOOL
            var extension = Path.GetExtension(file);
            if (IsWebSource(extension))
            {
                var (result, _) = ConvertWebSource(file, source.ProjectRoot);
                diagnostics.AddRange(result.Diagnostics);
                continue;
            }

            diagnostics.Add(new FormaDiagnostic("FHTML1008", FormaDiagnosticSeverity.Error,
                "Expected a Forma HTML view or CSS stylesheet.", new FormaSourceLocation(file, 1, 1)));
#else
            if (!IsPreviewFile(file))
            {
                diagnostics.Add(new FormaDiagnostic("FORMA1002", FormaDiagnosticSeverity.Error, "Expected a Forma XAML view.", new FormaSourceLocation(file, 1, 1)));
                continue;
            }
            diagnostics.AddRange(parser.Parse(File.ReadAllText(file), file, new ViewValidationOptions { RequireCompiledBindings = requireCompiledBindings }).Diagnostics);
#endif
        }
        return diagnostics;
    }

#if FORMA_HTML_TOOL
    // Evaluated web views use their declaring project. Explicit paths use the nearest project.
    internal static (FormaHtmlResult Result, string RelativePath) ConvertWebSource(string file, string? projectRoot = null)
    {
        var directory = Path.GetDirectoryName(file)!;
        var root = projectRoot ?? directory;
        if (projectRoot == null)
            for (var probe = new DirectoryInfo(directory); probe != null; probe = probe.Parent)
                if (probe.EnumerateFiles("*.csproj").Any()) { root = probe.FullName; break; }
        var project = new FormaHtmlProject(root) { SuggestHtmlSpellings = true };
        var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
        var result = relative.EndsWith(".css", StringComparison.OrdinalIgnoreCase)
            ? project.ConvertSheet(relative)
            : FormaHtmlConverter.ReadView(File.ReadAllText(file), relative, project);
        return (result, relative);
    }

#endif

    internal static IEnumerable<string> DiscoverFiles(IEnumerable<string> paths)
    {
        var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var input in paths)
        {
            var path = Path.GetFullPath(input);
            if (File.Exists(path) && !path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)) files.Add(path);
            else
            {
                var directory = Directory.Exists(path) ? path : File.Exists(path) && Path.GetExtension(path).Equals(".csproj", StringComparison.OrdinalIgnoreCase) ? Path.GetDirectoryName(path)! : null;
                if (directory == null) { files.Add(path); continue; }
                foreach (var file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
                    if (IsDirectorySource(file) &&
                        !file.Split(Path.DirectorySeparatorChar).Any(segment => segment is "bin" or "obj"))
                        files.Add(Path.GetFullPath(file));
            }
        }
        return files;
    }

#if FORMA_HTML_TOOL
    private static IEnumerable<ValidationSource> DiscoverProjectWebViews(IEnumerable<string> paths, string? configuration)
    {
        var projects = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in paths.Select(Path.GetFullPath))
        {
            if (Directory.Exists(path))
                projects.UnionWith(Directory.EnumerateFiles(path, "*.csproj"));
            else if (File.Exists(path) && path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
                projects.Add(path);
        }
        if (projects.Count == 0)
            throw new ArgumentException("--project-web-views requires a .csproj or a directory containing a .csproj.");

        var host = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH");
        if (string.IsNullOrEmpty(host))
            host = Path.GetFileNameWithoutExtension(Environment.ProcessPath)?.Equals("dotnet", StringComparison.OrdinalIgnoreCase) == true
                ? Environment.ProcessPath
                : "dotnet";
        foreach (var project in projects.Order(StringComparer.Ordinal))
        {
            var root = Path.GetDirectoryName(project)!;
            var start = new ProcessStartInfo(host!)
            {
                WorkingDirectory = root,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            foreach (var argument in new[] { "msbuild", project, "-nologo", "-verbosity:quiet", "-getItem:FormaWebView" })
                start.ArgumentList.Add(argument);
            if (configuration != null)
                start.ArgumentList.Add("-property:Configuration=" + configuration);

            using var process = Process.Start(start) ?? throw new InvalidOperationException("MSBuild did not start.");
            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorsTask = process.StandardError.ReadToEndAsync();
            process.WaitForExit();
            var output = outputTask.GetAwaiter().GetResult();
            var errors = errorsTask.GetAwaiter().GetResult();
            if (process.ExitCode != 0)
                throw new InvalidOperationException($"Could not evaluate FormaWebView items in '{project}'. {(errors + output).Trim()}");

            using var result = JsonDocument.Parse(output);
            foreach (var item in result.RootElement.GetProperty("Items").GetProperty("FormaWebView").EnumerateArray())
            {
                var file = item.GetProperty("FullPath").GetString();
                if (file != null && (file.EndsWith(".html", StringComparison.OrdinalIgnoreCase) || FormaHtmlSources.IsLegacy(file)))
                    yield return new ValidationSource(file, root);
            }
        }
    }

    private static bool IsWebSource(string extension) =>
        extension.Equals(".html", StringComparison.OrdinalIgnoreCase) || extension.Equals(".css", StringComparison.OrdinalIgnoreCase);

    private static bool IsDirectorySource(string path) => FormaHtmlSources.IsLegacy(path);

    private static bool IsValidationFile(string path) =>
        IsWebSource(Path.GetExtension(path)) || IsDirectorySource(path);

    private static bool IsPreviewFile(string path) =>
        path.EndsWith(".html", StringComparison.OrdinalIgnoreCase) || FormaHtmlSources.IsLegacy(path);
#else
    private static bool IsDirectorySource(string path) => IsPreviewFile(path);
    private static bool IsValidationFile(string path) => IsPreviewFile(path);
    private static bool IsPreviewFile(string path) => path.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase);
#endif

    private static void WriteDiagnostics(IReadOnlyList<FormaDiagnostic> diagnostics, string format)
    {
        if (format == "human")
        {
            foreach (var diagnostic in diagnostics) Console.WriteLine(diagnostic);
            if (diagnostics.All(diagnostic => diagnostic.Severity == FormaDiagnosticSeverity.Info)) Console.WriteLine($"{FormatName} validation succeeded.");
            return;
        }
        if (format == "json")
        {
            Console.WriteLine(JsonSerializer.Serialize(diagnostics, JsonOptions));
            return;
        }
        var results = diagnostics.Select(diagnostic => new
        {
            ruleId = diagnostic.Code,
            level = diagnostic.Severity.ToString().ToLowerInvariant(),
            message = new { text = diagnostic.Message },
            locations = new[] { new { physicalLocation = new { artifactLocation = new { uri = diagnostic.Location.FilePath }, region = new { startLine = diagnostic.Location.Line, startColumn = diagnostic.Location.Column } } } },
        });
        var sarif = new { version = "2.1.0", runs = new[] { new { tool = new { driver = new { name = Command } }, results } } };
        Console.WriteLine(JsonSerializer.Serialize(sarif, JsonOptions));
    }

    private static int Usage(int exitCode = 2)
    {
        Console.Error.WriteLine($"Usage: {Command} validate [--format human|json|sarif] [--require-compiled-bindings] <project|directory|file...>");
        Console.Error.WriteLine($"       {Command} watch [--once] [--format human|json|sarif] <project|directory|file...>");
#if FORMA_HTML_TOOL
        Console.Error.WriteLine($"       {Command} validate --project-web-views [--configuration <name>] <project|directory>");
        Console.Error.WriteLine($"       {Command} validate --layout [--lang l] [--scale n] [--size WxH] <View.html>");
        Console.Error.WriteLine($"       {Command} preview <View.html> -o <out.png> [--state s] [--lang l] [--size WxH] [--scale n]");
        Console.Error.WriteLine(InspectCommand.Usage);
        Console.Error.WriteLine($"       {Command} docs --out <dir> [--check]");
        Console.Error.WriteLine($"       {Command} agent install|update|doctor [--target codex|opencode|claude|agents-md|all] [--scope project|user]");
        Console.Error.WriteLine($"       {Command} mcp");
        Console.Error.WriteLine($"       {Command} new screen <Name> [--dir <directory>] [--namespace <Namespace>]");
#else
        Console.Error.WriteLine($"       {Command} preview <View.xaml> -o <out.png>");
        Console.Error.WriteLine($"       {Command} schema [--json]");
        Console.Error.WriteLine($"       {Command} lsp --stdio");
#endif
        return exitCode;
    }

    internal static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true };

    private sealed class ToolOptions
    {
        public List<string> Paths { get; } = [];
        public string Format { get; private set; } = "human";
        public bool RequireCompiledBindings { get; private set; }
        public bool Once { get; private set; }
        public bool Layout { get; private set; }
        public bool ProjectWebViews { get; private set; }
        public string? Configuration { get; private set; }
        public string? Lang { get; private set; }
        public string? Scale { get; private set; }
        public string? Size { get; private set; }

        public static ToolOptions Parse(string[] args, bool allowProjectWebViews = false)
        {
            var result = new ToolOptions();
            for (var index = 0; index < args.Length; index++)
            {
                if (args[index] == "--format" && index + 1 < args.Length) result.Format = args[++index];
                else if (args[index] == "--require-compiled-bindings") result.RequireCompiledBindings = true;
                else if (args[index] == "--once") result.Once = true;
                else if (args[index] == "--layout") result.Layout = true;
                else if (args[index] == "--project-web-views" && allowProjectWebViews) result.ProjectWebViews = true;
                else if (args[index] is "--lang" or "--scale" or "--size" && index + 1 < args.Length)
                {
                    var name = args[index];
                    var value = args[++index];
                    if (name == "--lang") result.Lang = value; else if (name == "--scale") result.Scale = value; else result.Size = value;
                }
                else if (args[index] is "--configuration" or "--reference")
                {
                    if (++index >= args.Length) throw new ArgumentException($"{args[index - 1]} requires a value.");
                    if (args[index - 1] == "--configuration") result.Configuration = args[index];
                }
                else if (args[index].StartsWith('-')) throw new ArgumentException($"Unknown option '{args[index]}'.");
                else result.Paths.Add(args[index]);
            }
            if (result.Format is not ("human" or "json" or "sarif")) throw new ArgumentException($"Unknown output format '{result.Format}'.");
            return result;
        }
    }
}
