// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text.Json;
using Forma.Xaml;
using Microsoft.Xna.Framework;

namespace Forma.Xaml.Build.Integration.Views;

public sealed class FixedOpacityAnimationView : Container
{
    public FixedOpacityAnimationView() => FormaXamlLoader.Load(this);

    internal Control Tile => NameScope.GetNameScope(this)?.Find<Control>("Tile")
        ?? throw new InvalidOperationException("The compiled animation target is missing.");

    protected override void ArrangeChildren()
    {
        var tile = Tile;
        FitChildInRect(tile, Vector2.Zero, tile.GetMinimumSize(), rtl: false);
    }

    internal static void Capture(string[] times)
    {
        var view = new FixedOpacityAnimationView();
        using var context = new UIContext { SuppressPolledInput = true };
        context.Add(view);
        var samples = new List<float>(times.Length);
        view.Sample(context, times.Select(time => int.Parse(time, CultureInfo.InvariantCulture)),
            (_, opacity) => samples.Add(opacity));
        Console.WriteLine(JsonSerializer.Serialize(samples));
    }

    internal void Sample(UIContext context, IEnumerable<int> times, Action<int, float> capture)
    {
        var tile = Tile;
        var storyboard = (Storyboard)Resources["pulse"];
        using var clock = storyboard.Begin(this);
        var previous = TimeSpan.Zero;
        foreach (var time in times)
        {
            var elapsed = TimeSpan.FromMilliseconds(time);
            if (elapsed < previous)
                throw new ArgumentException("Sample times must be nonnegative and ordered.", nameof(times));
            context.Update(new GameTime(elapsed, elapsed - previous), default, default);
            capture(time, tile.Opacity);
            previous = elapsed;
        }
    }
}
