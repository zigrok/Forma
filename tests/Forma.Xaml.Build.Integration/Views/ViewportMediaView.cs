// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Text.Json;
using Forma.Xaml;
using Microsoft.Xna.Framework;

namespace Forma.Xaml.Build.Integration.Views;

public sealed class ViewportMediaView : Container
{
    public ViewportMediaView() => FormaXamlLoader.Load(this);

    protected override void ArrangeChildren() => FitChildInRect(Children[0], Vector2.Zero, Size, rtl: false);

    internal static void Capture(string contractPath, string outputPath)
    {
        using var contract = JsonDocument.Parse(File.ReadAllBytes(contractPath));
        var view = new ViewportMediaView();
        var scope = NameScope.GetNameScope(view)!;
        var probes = contract.RootElement.GetProperty("queries").EnumerateObject()
            .Select(query => (query.Name, Probe: scope.Find<Control>(query.Name))).ToArray();
        using var context = new UIContext();
        context.Add(view);
        using var stream = File.Create(outputPath);
        using var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true });
        writer.WriteStartArray();
        foreach (var step in contract.RootElement.GetProperty("steps").EnumerateArray())
        {
            var viewport = new Vector2(step.GetProperty("width").GetInt32(), step.GetProperty("height").GetInt32());
            context.ViewportSize = viewport;
            view.Size = viewport;
            context.Layout();

            writer.WriteStartObject();
            foreach (var (name, probe) in probes)
            {
                writer.WriteStartObject(name);
                writer.WriteNumber("height", probe.Bounds.Height);
                writer.WriteNumber("opacity", probe.Opacity);
                writer.WriteEndObject();
            }
            writer.WriteEndObject();
        }
        writer.WriteEndArray();
    }
}
