// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Text.Json;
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

        using var context = new UIContext();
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
            };
        }).ToArray();
        File.WriteAllText(outputPath, JsonSerializer.Serialize(samples, new JsonSerializerOptions { WriteIndented = true }));
    }
}
