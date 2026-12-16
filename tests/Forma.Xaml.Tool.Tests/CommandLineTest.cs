// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Text.Json;
using System.Text.RegularExpressions;
using HtmlProgram = Forma.Html.Tool.Program;
using Forma.Html.Tool;

namespace Forma.Xaml.Tool.Tests;

[NonParallelizable]
public sealed class CommandLineTest
{
    private string _directory = null!;

    [SetUp]
    public void SetUp()
    {
        _directory = Path.Combine(Path.GetTempPath(), $"forma-cli-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_directory);
    }

    [TearDown]
    public void TearDown() => Directory.Delete(_directory, true);

    [TestCase("json", "\"code\": \"FHTML2005\"")]
    [TestCase("sarif", "\"ruleId\": \"FHTML2005\"")]
    public void ValidateChecksHtmlFilesAndReportsHelpLines(string format, string expected)
    {
        var view = Path.Combine(_directory, "View.html");
        File.WriteAllText(view, "<div style=\"position: absolute\"></div>");
        var originalOut = Console.Out;
        using var output = new StringWriter();
        try
        {
            Console.SetOut(output);
            Assert.That(HtmlProgram.Main(new[] { "validate", "--format", format, view }), Is.EqualTo(1));
        }
        finally { Console.SetOut(originalOut); }

        Assert.That(output.ToString(), Does.Contain(expected));
        Assert.That(output.ToString(), Does.Contain("Help:"));

        var sheet = Path.Combine(_directory, "theme.css");
        File.WriteAllText(sheet, "span { color: #000000; }");
        Console.SetOut(TextWriter.Null);
        try { Assert.That(HtmlProgram.Main(new[] { "validate", sheet }), Is.EqualTo(0)); }
        finally { Console.SetOut(originalOut); }
    }

    [Test]
    public void ValidateOptsIntoEvaluatedProjectWebViewsAndTheirLinkedStyles()
    {
        var project = Path.Combine(_directory, "App.csproj");
        var views = Directory.CreateDirectory(Path.Combine(_directory, "Views"));
        File.WriteAllText(project, """
            <Project>
              <Import Project="ViewPaths.props" />
              <ItemGroup Condition="'$(Configuration)' == 'Release'">
                <FormaWebView Include="$(ViewPattern)" />
                <FormaWebView Remove="Views/UnrelatedView.html" />
              </ItemGroup>
              <Target Name="Build"><Error Text="Discovery must not run targets." /></Target>
            </Project>
            """);
        File.WriteAllText(Path.Combine(_directory, "ViewPaths.props"), """
            <Project><PropertyGroup><ViewPattern>Views/*View.html</ViewPattern></PropertyGroup></Project>
            """);
        File.WriteAllText(Path.Combine(views.FullName, "Nested.csproj"), "<Project />");
        File.WriteAllText(Path.Combine(views.FullName, "StatusView.html"), """
            <!doctype html>
            <link rel="stylesheet" href="../theme.css">
            <main><span class="notice">Status</span></main>
            """);
        File.WriteAllText(Path.Combine(_directory, "theme.css"), """
            @import 'effects.css';
            :root { --status-color: #336699; }
            .notice { color: var(--status-color); }
            """);
        File.WriteAllText(Path.Combine(_directory, "effects.css"), """
            :root { --base-color: #4499bb; }
            .notice {
              color: var(--base-color);
              filter: blur(2px);
            }
            """);
        File.WriteAllText(Path.Combine(views.FullName, "UnrelatedView.html"), "<video></video>");
        File.WriteAllText(Path.Combine(_directory, "website.html"), "<video></video>");
        File.WriteAllText(Path.Combine(_directory, "website.css"), "@container (width > 0px) { div { opacity: 1; } }");
        File.WriteAllText(Path.Combine(_directory, "Legacy.fhtml"), "<div style=\"position: absolute\"></div>");

        var originalOut = Console.Out;
        using var output = new StringWriter();
        try
        {
            Console.SetOut(output);
            foreach (var input in new[] { _directory, project })
            {
                Assert.That(HtmlProgram.Main(["validate", "--format", "json", input]), Is.EqualTo(1));
                using (var legacy = JsonDocument.Parse(output.ToString()))
                    Assert.That(legacy.RootElement.GetArrayLength(), Is.EqualTo(1));
                output.GetStringBuilder().Clear();

                Assert.That(HtmlProgram.Main(["validate", "--project-web-views", "--configuration", "Debug", "--format", "json", input]), Is.Zero);
                using (var debug = JsonDocument.Parse(output.ToString()))
                    Assert.That(debug.RootElement.GetArrayLength(), Is.Zero);
                output.GetStringBuilder().Clear();

                Assert.That(HtmlProgram.Main(["validate", "--project-web-views", "--configuration", "Release", "--format", "json", input]), Is.EqualTo(1));
                using var diagnostics = JsonDocument.Parse(output.ToString());
                Assert.That(diagnostics.RootElement.GetArrayLength(), Is.EqualTo(1));
                var location = diagnostics.RootElement.EnumerateArray()
                    .Single(entry => entry.GetProperty("message").GetString()!.Contains("'filter'", StringComparison.Ordinal))
                    .GetProperty("location");
                Assert.That(location.GetProperty("filePath").GetString(), Is.EqualTo("effects.css"));
                Assert.That(location.GetProperty("line").GetInt32(), Is.EqualTo(4));
                Assert.That(location.GetProperty("column").GetInt32(), Is.EqualTo(3));
                output.GetStringBuilder().Clear();
            }
        }
        finally { Console.SetOut(originalOut); }
    }

    [Test]
    public void ValidateProjectWebViewsReportsImportedAndInlineCssWarningLocations()
    {
        File.WriteAllText(Path.Combine(_directory, "App.csproj"), """
            <Project><ItemGroup><FormaWebView Include="Status.html" /></ItemGroup></Project>
            """);
        File.WriteAllText(Path.Combine(_directory, "Status.html"), """
            <!doctype html>
            <link rel="stylesheet" href="theme.css">
            <style data-note=">">.local { text-shadow: 0px 2px 9px #112233; }</style>
            <main><span class="shared">Shared</span><span class="local">Local</span></main>
            """);
        File.WriteAllText(Path.Combine(_directory, "theme.css"), "@import 'effects.css';");
        File.WriteAllText(Path.Combine(_directory, "effects.css"), """
            .shared {
              text-shadow: 0px 2px 18px #112233;
            }
            """);

        var originalOut = Console.Out;
        using var output = new StringWriter();
        try
        {
            Console.SetOut(output);
            Assert.That(HtmlProgram.Main(["validate", "--project-web-views", "--format", "json", _directory]), Is.Zero);
        }
        finally { Console.SetOut(originalOut); }

        using var data = JsonDocument.Parse(output.ToString());
        var diagnostics = data.RootElement.EnumerateArray().ToArray();
        Assert.That(diagnostics.Select(diagnostic => diagnostic.GetProperty("code").GetString()), Is.All.EqualTo("FHTML3002"));
        Assert.That(diagnostics.Select(diagnostic => diagnostic.GetProperty("severity").GetInt32()), Is.All.EqualTo(1));
        Assert.That(diagnostics.Select(diagnostic =>
        {
            var location = diagnostic.GetProperty("location");
            return (location.GetProperty("filePath").GetString(), location.GetProperty("line").GetInt32(), location.GetProperty("column").GetInt32());
        }), Is.EquivalentTo(new[] { ("effects.css", 2, 3), ("Status.html", 3, 31) }));
    }

    private static int Quiet(params string[] args)
    {
        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            Console.SetOut(TextWriter.Null);
            Console.SetError(TextWriter.Null);
            return HtmlProgram.Main(args);
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    [Test]
    public void AgentInstall_WritesTheSkillAndTheMarkedBlock_DoctorChecksThem_UpdateRepairsThem()
    {
        File.WriteAllText(Path.Combine(_directory, "AGENTS.md"), "# Project\n\nKeep this.\n");
        File.WriteAllText(Path.Combine(_directory, "forma-preview.json"), "{ \"host\": \"host.sh\" }");
        File.WriteAllText(Path.Combine(_directory, "host.sh"), "#!/bin/sh\n");

        Assert.That(Quiet("agent", "doctor", "--dir", _directory), Is.EqualTo(1), "nothing is installed yet");
        Assert.That(Quiet("agent", "install", "--dir", _directory), Is.EqualTo(0));
        Assert.That(File.ReadAllText(Path.Combine(_directory, ".opencode", "skills", "forma-ui", "SKILL.md")), Does.StartWith("---\nname: forma-ui"));
        Assert.That(File.Exists(Path.Combine(_directory, ".claude", "skills", "forma-ui", "references", "support-matrix.md")), Is.True);
        var codexSkill = Path.Combine(_directory, ".agents", "skills", "forma-ui");
        Assert.That(File.ReadAllText(Path.Combine(codexSkill, "SKILL.md")), Does.Contain("TakeFrameDiagnostics()"));
        var projectNotes = Path.Combine(codexSkill, "project-notes.md");
        File.WriteAllText(projectNotes, "Project-owned notes.");
        var agents = File.ReadAllText(Path.Combine(_directory, "AGENTS.md"));
        Assert.That(agents, Does.Contain("Keep this."));
        Assert.That(agents, Does.Contain("forma-agent:begin"));
        Assert.That(Quiet("agent", "doctor", "--dir", _directory), Is.EqualTo(0));

        File.AppendAllText(Path.Combine(_directory, ".opencode", "skills", "forma-ui", "SKILL.md"), "tampered");
        Assert.That(Quiet("agent", "doctor", "--dir", _directory), Is.EqualTo(1), "an edited skill is out of date");
        Assert.That(Quiet("agent", "update", "--dir", _directory), Is.EqualTo(0));
        Assert.That(File.ReadAllText(projectNotes), Is.EqualTo("Project-owned notes."));
        Assert.That(Quiet("agent", "doctor", "--dir", _directory), Is.EqualTo(0));
        Assert.That(Quiet("agent", "install", "--dir", _directory), Is.EqualTo(0));
        Assert.That(File.ReadAllText(Path.Combine(_directory, "AGENTS.md")).Split("forma-agent:begin").Length, Is.EqualTo(2), "the block is replaced, not duplicated");
    }

    [Test]
    public void AgentAuthoring_InstallsAValidStandardHtmlExample()
    {
        Assert.That(Quiet("agent", "install", "--target", "codex", "--dir", _directory), Is.EqualTo(0));
        var authoringPath = Path.Combine(_directory, ".agents", "skills", "forma-ui", "references", "authoring.md");
        var example = Regex.Match(File.ReadAllText(authoringPath), @"```html\s+(?<html>[\s\S]*?)```");
        Assert.That(example.Success, Is.True);
        var html = example.Groups["html"].Value;
        Assert.That(html, Does.StartWith("<!doctype html>").And.Contain("data-bind-text=").And.Contain("data-on-click="));

        var viewPath = Path.Combine(_directory, "PauseView.html");
        File.WriteAllText(viewPath, html);
        File.WriteAllText(Path.Combine(_directory, "pause.css"), ".pause-menu { display: flex; }");
        Assert.That(Quiet("validate", viewPath), Is.EqualTo(0));
    }

    private static string DocsDirectory()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "docs", "html-css-dialect.md"))) return Path.Combine(directory.FullName, "docs");
        throw new InvalidOperationException("The Forma docs directory was not found.");
    }

    [Test]
    public void TheCommittedGeneratedDocs_MatchTheGenerator_AndEveryLinkInLlmsTxtResolves()
    {
        var docs = DocsDirectory();
        foreach (var (relative, content) in AgentKit.DocFiles())
        {
            var path = Path.Combine(docs, relative.Replace('/', Path.DirectorySeparatorChar));
            Assert.That(File.Exists(path), Is.True, $"{relative} is missing; run: forma-xaml docs --out docs");
            Assert.That(File.ReadAllText(path).ReplaceLineEndings("\n"), Is.EqualTo(content.ReplaceLineEndings("\n")), $"{relative} is out of date; run: forma-xaml docs --out docs");
        }

        foreach (System.Text.RegularExpressions.Match link in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(Path.Combine(docs, "llms.txt")), @"\]\(([^)]+)\)"))
            Assert.That(File.Exists(Path.Combine(docs, link.Groups[1].Value)), Is.True, $"llms.txt links to {link.Groups[1].Value}, which does not exist.");
    }

    [Test]
    public void NewScreen_WritesAViewThatValidates_AndRefusesToOverwrite()
    {
        Assert.That(Quiet("new", "screen", "Pause", "--dir", _directory, "--namespace", "Demo"), Is.EqualTo(0));
        Assert.That(File.Exists(Path.Combine(_directory, "PauseViewModel.cs")), Is.True);
        Assert.That(Quiet("validate", Path.Combine(_directory, "PauseView.html")), Is.EqualTo(0));
        Assert.That(Quiet("new", "screen", "Pause", "--dir", _directory), Is.EqualTo(1));
        Assert.That(Quiet("new", "screen", "pause", "--dir", _directory), Is.EqualTo(2));
    }

    [TestCase(".fhtml")]
    [TestCase(".FCSS")]
    public void LegacySourcesGiveMigrationDiagnosticsInValidationPreviewAndBuild(string extension)
    {
        var source = Path.Combine(_directory, "Retired" + extension);
        File.WriteAllText(source, string.Empty);
        foreach (var args in new[]
        {
            new[] { "validate", source },
            new[] { "validate", _directory },
            new[] { "watch", "--once", source },
            new[] { "preview", source, "-o", Path.Combine(_directory, "unexpected.png") },
            new[] { "inspect", source },
            new[] { "format", source },
        })
        {
            Assert.That(Quiet(args), Is.EqualTo(1));
        }

        var targets = Path.GetFullPath(Path.Combine(DocsDirectory(), "..", "src", "Forma.Html.Build",
            "buildTransitive", "Forma.Html.Build.targets"));
        var project = Path.Combine(_directory, "App.csproj");
        var item = extension == ".fhtml" ? string.Empty : $"<ItemGroup><FormaWebView Include=\"{Path.GetFileName(source)}\" /></ItemGroup>";
        File.WriteAllText(project, $"""
            <Project>
              {item}
              <Import Project="{System.Security.SecurityElement.Escape(targets)}" />
            </Project>
            """);
        var start = new System.Diagnostics.ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            WorkingDirectory = _directory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in new[] { "msbuild", project, "-nologo", "-t:FormaRejectLegacyWebSources" })
            start.ArgumentList.Add(argument);
        using var process = System.Diagnostics.Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        Assert.That(process.WaitForExit(30000), Is.True);
        Assert.That(process.ExitCode, Is.Not.Zero);
        Assert.That(output.Result + errors.Result, Does.Contain("FHTML1007").And.Contain("FormaWebView"));
    }

    [Test]
    public void TheMcpServer_ListsToolsAndRunsValidateAndServesTheReference()
    {
        var tools = (System.Text.Json.Nodes.JsonObject)McpServer.Handle("tools/list", null);
        Assert.That(tools["tools"]!.AsArray().Select(t => (string)t!["name"]!), Is.EquivalentTo(new[] { "validate", "preview" }));

        var view = Path.Combine(_directory, "View.html");
        File.WriteAllText(view, "<div style=\"position: absolute\"></div>");
        var call = new System.Text.Json.Nodes.JsonObject { ["name"] = "validate", ["arguments"] = new System.Text.Json.Nodes.JsonObject { ["paths"] = new System.Text.Json.Nodes.JsonArray(view) } };
        var text = (string)((System.Text.Json.Nodes.JsonObject)McpServer.Handle("tools/call", call))["content"]![0]!["text"]!;
        Assert.That(text, Does.Contain("FHTML2005"));
        Assert.That(text, Does.Contain("Help:"));

        var read = new System.Text.Json.Nodes.JsonObject { ["uri"] = "forma-docs://html-css-support-matrix.md" };
        Assert.That((string)((System.Text.Json.Nodes.JsonObject)McpServer.Handle("resources/read", read))["contents"]![0]!["text"]!, Does.Contain("support matrix"));
    }

    [Test]
    public void Preview_ValidatesThenRunsTheProjectHostWithTheViewOutputAndOptions()
    {
        if (OperatingSystem.IsWindows()) Assert.Ignore("The preview host is a /bin/sh script and needs Unix file modes.");
        File.WriteAllText(Path.Combine(_directory, "forma-preview.json"), "{ \"host\": \"host.sh\" }");
        var host = Path.Combine(_directory, "host.sh");
        File.WriteAllText(host, "#!/bin/sh\necho \"$@\" > \"$(dirname \"$2\")/args.txt\"\necho png > \"$2\"\n");
        File.SetUnixFileMode(host, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        var view = Path.Combine(_directory, "View.html");
        File.WriteAllText(view, "<div><span>x</span></div>");
        var picture = Path.Combine(_directory, "out.png");
        var originalOut = Console.Out;
        try
        {
            Console.SetOut(TextWriter.Null);
            Assert.That(HtmlProgram.Main(new[] { "preview", view, "-o", picture, "--state", "hover:#Play", "--lang", "ja" }), Is.EqualTo(0));
            Assert.That(File.Exists(picture), Is.True);
            Assert.That(File.ReadAllText(Path.Combine(_directory, "args.txt")), Does.Contain("--state hover:#Play --lang ja"));

            File.WriteAllText(view, "<div style=\"position: absolute\"></div>");
            File.Delete(picture);
            Assert.That(HtmlProgram.Main(new[] { "preview", view, "-o", picture }), Is.EqualTo(1), "an invalid view is reported, not rendered");
            Assert.That(File.Exists(picture), Is.False);
        }
        finally { Console.SetOut(originalOut); }
    }

    [Test]
    public void ValidateLayout_RunsTheLayoutHostWithTheViewAndOptions_AndPassesItsExitCodeThrough()
    {
        if (OperatingSystem.IsWindows()) Assert.Ignore("The layout host is a /bin/sh script and needs Unix file modes.");
        var view = Path.Combine(_directory, "View.html");
        File.WriteAllText(view, "<div><span>x</span></div>");
        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            Console.SetOut(TextWriter.Null);
            var error = new StringWriter();
            Console.SetError(error);
            Assert.That(HtmlProgram.Main(new[] { "validate", "--layout", view }), Is.EqualTo(2), "no forma-preview.json");

            File.WriteAllText(Path.Combine(_directory, "forma-preview.json"), "{ \"host\": \"host.sh\" }");
            Assert.That(HtmlProgram.Main(new[] { "validate", "--layout", view }), Is.EqualTo(2), "no layoutHost entry");
            Assert.That(error.ToString(), Does.Contain("layoutHost"));

            File.WriteAllText(Path.Combine(_directory, "forma-preview.json"), "{ \"layoutHost\": \"layout.sh\" }");
            var host = Path.Combine(_directory, "layout.sh");
            File.WriteAllText(host, "#!/bin/sh\necho \"$@\" > \"$(dirname \"$1\")/layout-args.txt\"\nexit 1\n");
            File.SetUnixFileMode(host, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            Assert.That(HtmlProgram.Main(new[] { "validate", "--layout", view, "--lang", "pt-BR", "--scale", "130", "--size", "1280x720" }), Is.EqualTo(1), "the host's exit code is the result");
            Assert.That(File.ReadAllText(Path.Combine(_directory, "layout-args.txt")), Does.Contain("--lang pt-BR --scale 130 --size 1280x720"));

            File.WriteAllText(view, "<div style=\"position: absolute\"></div>");
            File.Delete(Path.Combine(_directory, "layout-args.txt"));
            Assert.That(HtmlProgram.Main(new[] { "validate", "--layout", view }), Is.EqualTo(1), "an invalid view is reported, not laid out");
            Assert.That(File.Exists(Path.Combine(_directory, "layout-args.txt")), Is.False);
        }
        finally { Console.SetOut(originalOut); Console.SetError(originalError); }
    }

    [TestCase("human")]
    [TestCase("json")]
    [TestCase("sarif")]
    public void ValidateWritesStableDiagnosticFormat(string format)
    {
        var path = Path.Combine(_directory, "Invalid.xaml");
        File.WriteAllText(path, "<Control xmlns='https://forma.dev/xaml' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' x:Uid='bad' />");
        var originalOut = Console.Out;
        var originalError = Console.Error;
        using var output = new StringWriter();
        using var error = new StringWriter();
        try
        {
            Console.SetOut(output);
            Console.SetError(error);
            Assert.That(Program.Main(new[] { "validate", "--format", format, path }), Is.EqualTo(1));
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }

        var text = output.ToString();
        Assert.That(error.ToString(), Is.Empty);
        if (format == "human")
        {
            Assert.Multiple(() =>
            {
                Assert.That(text, Does.Contain("Invalid.xaml(1,"));
                Assert.That(text, Does.Contain("FXAML1003"));
            });
            return;
        }

        using var document = JsonDocument.Parse(text);
        if (format == "json")
        {
            var diagnostic = document.RootElement[0];
            Assert.Multiple(() =>
            {
                Assert.That(diagnostic.GetProperty("code").GetString(), Is.EqualTo("FXAML1003"));
                Assert.That(diagnostic.GetProperty("location").GetProperty("line").GetInt32(), Is.EqualTo(1));
            });
            return;
        }

        var result = document.RootElement.GetProperty("runs")[0].GetProperty("results")[0];
        Assert.Multiple(() =>
        {
            Assert.That(document.RootElement.GetProperty("version").GetString(), Is.EqualTo("2.1.0"));
            Assert.That(result.GetProperty("ruleId").GetString(), Is.EqualTo("FXAML1003"));
            Assert.That(result.GetProperty("locations")[0].GetProperty("physicalLocation").GetProperty("region").GetProperty("startLine").GetInt32(), Is.EqualTo(1));
        });
    }

    [Test]
    public void SchemaDescribesTemplateFirstTypesBindingsSelectorsAndDataGrid()
    {
        var originalOut = Console.Out;
        using var output = new StringWriter();
        try
        {
            Console.SetOut(output);
            Assert.That(Program.Main(new[] { "schema", "--json" }), Is.Zero);
        }
        finally
        {
            Console.SetOut(originalOut);
        }

        using var document = JsonDocument.Parse(output.ToString());
        var root = document.RootElement;
        static string[] Values(JsonElement element) => element.EnumerateArray().Select(value => value.GetString()!).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(Values(root.GetProperty("typeClassifications").GetProperty("foundational")), Does.Contain("Border"));
            Assert.That(Values(root.GetProperty("typeClassifications").GetProperty("templated")), Does.Contain("Button"));
            Assert.That(Values(root.GetProperty("brushes")), Does.Contain("SolidColorBrush"));
            Assert.That(Values(root.GetProperty("attachedProperties")), Does.Contain("GridPanel.Row"));
            Assert.That(Values(root.GetProperty("bindingSources")), Does.Contain("TemplatedParent"));
            Assert.That(Values(root.GetProperty("pseudoStates")), Does.Contain("ascending"));
            Assert.That(Values(root.GetProperty("dataGridColumns")), Does.Contain("DataGridExpanderColumn"));
            Assert.That(root.GetProperty("templateParts").EnumerateArray().Any(entry => entry.GetProperty("type").GetString() == "DataGrid"), Is.True);
        });
    }
}
