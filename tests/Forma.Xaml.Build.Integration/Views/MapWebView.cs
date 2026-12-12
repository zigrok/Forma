// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Xaml;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Forma.Xaml.Build.Integration.Views;

public sealed class WebMapModel
{
    public string Name { get; set; } = "Signal Yard";
}

public sealed class MapWebView : Container
{
    protected override void ArrangeChildren() => FitChildInRect(Children[0], Vector2.Zero, Size, rtl: false);

    private int _opens;

    public MapWebView() => FormaXamlLoader.Load(this);

    private void OpenMap(object? sender, EventArgs args) => _opens++;

    internal static void Verify()
    {
        var view = new MapWebView { DataContext = new WebMapModel(), Size = new Vector2(640, 360) };
        var scope = NameScope.GetNameScope(view)!;
        var name = scope.Find<Label>("MapName");
        var open = scope.Find<Button>("OpenMap");
        using var ui = new UIContext { ViewportSize = new Vector2(640, 360) };
        ui.Add(view);
        ui.Layout();
        if (name.Text != "Signal Yard" || name.FontColor != new Color(0x47, 0xe4, 0xff))
            throw new InvalidOperationException("Compiled HTML must bind typed data and apply its linked CSS.");
        if (open.GlobalPosition.X - name.GlobalPosition.X != 168 || name.GlobalPosition.Y != open.GlobalPosition.Y)
            throw new InvalidOperationException($"Wide columns must use the bounded track and gap: {name.GlobalPosition}, {open.GlobalPosition}.");
        ui.SetFocus(open);
        ui.InjectKeyPress(Keys.Enter);
        ui.InjectKeyRelease(Keys.Enter);
        if (view._opens != 1)
            throw new InvalidOperationException("Compiled HTML must route its typed click handler.");
        ui.ViewportSize = new Vector2(360, 360);
        view.Size = ui.ViewportSize;
        ui.Layout();
        if (name.GlobalPosition.X != open.GlobalPosition.X || open.GlobalPosition.Y <= name.GlobalPosition.Y)
            throw new InvalidOperationException($"Compact grid must flow into one column: {name.GlobalPosition}, {open.GlobalPosition}.");
        ui.ViewportSize = new Vector2(640, 360);
        view.Size = ui.ViewportSize;
        ui.Layout();
        if (open.GlobalPosition.X - name.GlobalPosition.X != 168)
            throw new InvalidOperationException("Wide grid columns must return when the media query stops matching.");
    }
}
