// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Forma.Xaml.Compiler.Tests;

public sealed class CascadeHostStateTest
{
    [Test]
    public void CompiledViewMatchesCascadeAfterHostScaleLocaleAndControllerChanges()
    {
        var start = Stopwatch.GetTimestamp();
        var assemblyPath = typeof(CascadeHostStateTest).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(attribute => attribute.Key == "FormaXamlIntegrationAssembly").Value!;
        var type = Assembly.LoadFrom(assemblyPath).GetType(
            "Forma.Xaml.Build.Integration.Views.CascadeHostStateView", throwOnError: true)!;
        var view = (Control)Activator.CreateInstance(type)!;
        var applyHostState = type.GetMethod("ApplyHostState")!.CreateDelegate<Action<UIContext>>(view);
        var updateController = type.GetMethod("UpdateController")!.CreateDelegate<Action<UIContext, GamePadState>>(view);
        var first = view.FindName<Button>("First")!;
        var second = view.FindName<Button>("Second")!;
        var third = view.FindName<Button>("Third")!;
        var sample = view.FindName<Control>("Sample")!;
        var nearer = view.FindName<Control>("Nearer")!;
        var outside = view.FindName<Control>("Outside")!;
        var viewport = new Vector2(400, 240);
        using var context = new UIContext { ViewportSize = viewport };
        context.Add(view);

        var path = Path.Combine(TestContext.CurrentContext.TestDirectory, "Fixtures", "cascade-host-state.json");
        using var scenario = JsonDocument.Parse(File.ReadAllText(path));
        var ready = Stopwatch.GetTimestamp();
        double hostMs = 0, checkMs = 0;
        int index = 0;
        foreach (var step in scenario.RootElement.EnumerateArray())
        {
            var stepStart = Stopwatch.GetTimestamp();
            if (step.TryGetProperty("width", out var width))
                context.ViewportSize = viewport = new Vector2(width.GetSingle(), viewport.Y);
            if (step.TryGetProperty("scale", out var scale))
                context.DisplayScale = scale.GetSingle();
            if (step.TryGetProperty("locale", out var locale))
                context.ApplicationCulture = CultureInfo.GetCultureInfo(locale.GetString()!);
            applyHostState(context);
            context.Layout();
            hostMs += Stopwatch.GetElapsedTime(stepStart).TotalMilliseconds;
            var checkStart = Stopwatch.GetTimestamp();

            if (step.TryGetProperty("pointer", out var pointer))
            {
                context.InputModality = InputModality.Pointer;
                applyHostState(context);
                var target = view.FindName<Button>(pointer.GetString()!)!;
                var position = context.ToPhysicalPointerPosition(target.Bounds.Center);
                context.InjectPointerPress(position);
                context.InjectPointerRelease(position);
            }

            if (step.TryGetProperty("pad", out var pad))
            {
                var button = pad.GetString() switch
                {
                    "Down" => Buttons.DPadDown,
                    "Up" => Buttons.DPadUp,
                    "Neutral" => (Buttons)0,
                    _ => throw new InvalidOperationException($"Unknown controller state: {pad}")
                };
                updateController(context, new GamePadState(Vector2.Zero, Vector2.Zero, 0, 0, button));
            }

            context.Layout();
            var input = context.InputModality.ToString().ToLowerInvariant();
            var actual = JsonSerializer.SerializeToElement<object?[]>(
                [context.FocusedControl?.Name, input, sample.Opacity, first.Opacity, second.Opacity]);
            var expected = step.GetProperty("expected");
            Assert.Multiple(() =>
            {
                Assert.That(JsonElement.DeepEquals(actual, expected), Is.True, $"Step {index}: expected {expected}, actual {actual}");
                Assert.That(nearer.Opacity, Is.EqualTo(step.GetProperty("nearer").GetSingle()), $"Nearer sample, step {index}");
                Assert.That(outside.Opacity, Is.EqualTo(0.75f), $"Unscoped sample, step {index}");
                Assert.That(third.Opacity, Is.EqualTo(1f), $"Unfocused third button, step {index}");
                Assert.That(context.ViewportSize, Is.EqualTo(viewport), $"Logical viewport, step {index}");
                var bounds = first.Bounds;
                Assert.That(new Point(bounds.Width, bounds.Height), Is.EqualTo(new Point(400, 32)), $"Logical button size, step {index}");
                Assert.That(view.GetData("input"), Is.EqualTo(input), $"Host input, step {index}");
            });
            checkMs += Stopwatch.GetElapsedTime(checkStart).TotalMilliseconds;
            TestContext.Progress.WriteLine($"Cascade step {index}: {actual}");
            TestContext.Progress.WriteLine(FormattableString.Invariant($"Cascade inherited {index++}: {nearer.Opacity:R}"));
        }
        TestContext.Progress.WriteLine(FormattableString.Invariant(
            $"Cascade timing ms: setup={Stopwatch.GetElapsedTime(start, ready).TotalMilliseconds:F3} host={hostMs:F3} check={checkMs:F3}"));
    }
}
