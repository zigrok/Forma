// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Text.Json;
using System.Text.Json.Serialization;
using Forma.Xaml;
using Microsoft.Xna.Framework;

namespace Forma.Xaml.Build.Integration.Views;

public abstract class ScrollGeometryReplay : Container
{
    protected override void ArrangeChildren()
    {
        var scrollport = Children[0];
        FitChildInRect(scrollport, Vector2.Zero, scrollport.GetBoundDesiredSize(), rtl: false);
    }

    internal void Capture(string contractPath, string outputPath)
    {
        using var contract = JsonDocument.Parse(File.ReadAllBytes(contractPath));
        var scope = NameScope.GetNameScope(this)!;
        var scrollport = scope.Find<ScrollContainer>("Scrollport");
        var probes = contract.RootElement.GetProperty("probes").EnumerateArray()
            .Select(id => id.GetString()!)
            .Select(id => (Id: id, Control: scope.Find<Control>(id))).ToArray();
        var hasText = contract.RootElement.TryGetProperty("textProbe", out var textProbe);

        using var face = hasText ? UIFontFace.FromMemory(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Exo2-Variable.ttf"))) : null;
        using var context = new UIContext();
        if (face != null)
        {
            context.Theme.FontFamily = new UIFontFamily([new DynamicUIFont(face, 16, UIFontHinting.None)]);
            context.Theme.FontHinting = UIFontHinting.None;
        }
        context.Add(this);
        var height = contract.RootElement.GetProperty("height").GetInt32();
        var samples = contract.RootElement.GetProperty("steps").EnumerateArray().Select(step =>
        {
            var stepHeight = step.TryGetProperty("height", out var overrideHeight) ? overrideHeight.GetInt32() : height;
            Size = context.ViewportSize = new Vector2(step.GetProperty("width").GetInt32(), stepHeight);
            context.Layout();
            if (step.TryGetProperty("scrollTop", out var scrollTop))
            {
                scrollport.VerticalScroll = scrollTop.GetInt32();
                context.Layout();
            }

            return new
            {
                scrollTop = scrollport.ScrollOffset.Y,
                maxScrollTop = scrollport.MaxScrollOffset.Y,
                boxes = probes.ToDictionary(probe => probe.Id, probe =>
                {
                    var control = probe.Control;
                    return new[] { control.GlobalPosition.X, control.GlobalPosition.Y, control.Size.X, control.Size.Y };
                }),
                text = hasText ? CaptureText(scope.Find<Label>(textProbe.GetProperty("id").GetString()!), textProbe) : null,
                hits = step.TryGetProperty("hitProbes", out var hitProbes)
                    ? CaptureHits(context, scope, hitProbes) : null,
            };
        }).ToArray();
        File.WriteAllText(outputPath, JsonSerializer.Serialize(samples, new JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        }));
    }

    private static Dictionary<string, bool> CaptureHits(UIContext context, NameScope scope, JsonElement probes) =>
        probes.EnumerateArray().ToDictionary(probe => probe.GetProperty("id").GetString()!, probe =>
        {
            var point = new Point(probe.GetProperty("x").GetInt32(), probe.GetProperty("y").GetInt32());
            var target = scope.Find<Control>(probe.GetProperty("target").GetString()!);
            for (var hit = context.HitTest(point); hit != null; hit = hit.VisualParent)
                if (hit == target) return true;
            return false;
        });

    private static object CaptureText(Label label, JsonElement probe)
    {
        var value = label.AccessibilityName;
        var tops = probe.GetProperty("tokens").EnumerateArray().Select(token =>
        {
            var index = value.IndexOf(token.GetString()!, StringComparison.Ordinal);
            var bounds = label.GetCharacterBounds(index);
            if (bounds.IsEmpty) throw new InvalidOperationException($"No character bounds for {token}.");
            return bounds.Y;
        }).ToArray();
        return new { value, lineTops = tops.Select(top => top - tops[0]).ToArray() };
    }
}
