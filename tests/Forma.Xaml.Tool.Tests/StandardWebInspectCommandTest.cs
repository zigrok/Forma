// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Text.Json;

namespace Forma.Xaml.Tool.Tests;

[NonParallelizable]
public sealed class StandardWebInspectCommandTest
{
    private string _directory = null!;

    [SetUp]
    public void SetUp()
    {
        _directory = Path.Combine(Path.GetTempPath(), $"forma-inspect-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_directory);
    }

    [TearDown]
    public void TearDown() => Directory.Delete(_directory, recursive: true);

    [TestCase(400, 48, "1")]
    [TestCase(280, 64, "2")]
    public void InspectReportsCompiledStyleBoxHierarchyAndAccessibility(int width, int buttonHeight, string stackingOrder)
    {
        var file = WriteView();
        File.WriteAllText(Path.Combine(_directory, "theme.css"), """
            button.action { height: 48px; z-index: 1; }
            @media (max-width: 300px) {
              button.action { height: 64px; z-index: 2; }
            }
            """);

        using var output = Run(0, "inspect", file, "--size", $"{width}x200", "--selector", "#Action");
        var report = output.RootElement;
        var boxes = report.GetProperty("boxes").EnumerateArray().ToArray();
        var panel = boxes.Single(box => box.GetProperty("name").GetString() == "Panel");
        var action = boxes.Single(box => box.GetProperty("name").GetString() == "Action");
        var bounds = action.GetProperty("bounds");
        var style = report.GetProperty("computedStyles").EnumerateArray().Single();
        var rule = style.GetProperty("style").GetProperty("winners").EnumerateArray()
            .Single(winner => winner.GetProperty("property").GetString() == "ZIndex");
        var accessibleAction = report.GetProperty("accessibility").GetProperty("nodes").EnumerateArray()
            .Single(node => node.GetProperty("automationId").GetString() == "fixture.continue");
        Assert.Multiple(() =>
        {
            Assert.That(report.GetProperty("diagnostics").GetArrayLength(), Is.Zero);
            Assert.That(report.GetProperty("viewport").GetProperty("width").GetInt32(), Is.EqualTo(width));
            Assert.That(action.GetProperty("parentId").GetInt32(), Is.EqualTo(panel.GetProperty("id").GetInt32()));
            Assert.That(bounds.GetProperty("width").GetInt32(), Is.EqualTo(width));
            Assert.That(bounds.GetProperty("height").GetInt32(), Is.EqualTo(buttonHeight));
            Assert.That(style.GetProperty("boxId").GetInt32(), Is.EqualTo(action.GetProperty("id").GetInt32()));
            Assert.That(rule.GetProperty("value").GetString(), Is.EqualTo(stackingOrder));
            Assert.That(rule.GetProperty("source").GetString(), Does.Contain("theme.css:"));
            Assert.That(accessibleAction.GetProperty("role").GetString(), Is.EqualTo("Button"));
            Assert.That(accessibleAction.GetProperty("name").GetString(), Is.EqualTo("Continue setup"));
            Assert.That(accessibleAction.GetProperty("actions").GetString(), Does.Contain("Press"));
            Assert.That(accessibleAction.GetProperty("bounds").GetProperty("height").GetInt32(), Is.EqualTo(buttonHeight));
        });
    }

    [Test]
    public void InspectAndValidateReportUnsupportedStandardCssAtItsImportedDeclaration()
    {
        var file = WriteView();
        File.WriteAllText(Path.Combine(_directory, "theme.css"), "@import 'effects.css';");
        File.WriteAllText(Path.Combine(_directory, "effects.css"), """
            button.action {
              filter: blur(2px);
            }
            """);

        using var validation = Run(1, "validate", "--format", "json", file);
        using var inspection = Run(1, "inspect", file);
        var report = inspection.RootElement;
        var diagnostic = report.GetProperty("diagnostics").EnumerateArray().Single();
        var location = diagnostic.GetProperty("location");
        Assert.Multiple(() =>
        {
            Assert.That(JsonElement.DeepEquals(diagnostic, validation.RootElement[0]), Is.True);
            Assert.That(diagnostic.GetProperty("message").GetString(), Does.Contain("'filter'"));
            Assert.That(location.GetProperty("filePath").GetString(), Is.EqualTo("effects.css"));
            Assert.That(location.GetProperty("line").GetInt32(), Is.EqualTo(2));
            Assert.That(location.GetProperty("column").GetInt32(), Is.EqualTo(3));
            Assert.That(report.TryGetProperty("boxes", out _), Is.False);
        });
    }

    private string WriteView()
    {
        var file = Path.Combine(_directory, "Inspection.html");
        File.WriteAllText(file, """
            <!doctype html>
            <link rel="stylesheet" href="theme.css">
            <main id="Panel" style="display: flex; flex-direction: column">
              <button id="Action" class="action" aria-label="Continue setup" data-automation-id="fixture.continue">Continue</button>
            </main>
            """);
        return file;
    }

    private static JsonDocument Run(int expectedExitCode, params string[] args)
    {
        var originalOutput = Console.Out;
        var originalError = Console.Error;
        using var output = new StringWriter();
        using var error = new StringWriter();
        try
        {
            Console.SetOut(output);
            Console.SetError(error);
            Assert.That(Forma.Html.Tool.Program.Main(args), Is.EqualTo(expectedExitCode), $"{error}\n{output}");
            Assert.That(error.ToString(), Is.Empty);
            return JsonDocument.Parse(output.ToString());
        }
        finally
        {
            Console.SetOut(originalOutput);
            Console.SetError(originalError);
        }
    }
}
