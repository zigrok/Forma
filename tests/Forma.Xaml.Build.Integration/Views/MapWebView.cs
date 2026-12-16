// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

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
    private int _attachments;
    private int _detachments;

    protected override void OnContextChanged(UIContext? previous, UIContext? current)
    {
        base.OnContextChanged(previous, current);
        if (current != null) _attachments++;
        else if (previous != null) _detachments++;
    }

    public MapWebView() => ViewLoader.Load(this);

    private void OpenMap(object? sender, EventArgs args) => _opens++;

    internal static void Verify()
    {
        var view = new MapWebView { DataContext = new WebMapModel(), Size = new Vector2(640, 360) };
        var card = view.FindName<Border>("MapCard");
        var grid = (GridPanel)card.VisualParent!;
        var name = view.FindName<Label>("MapName");
        var open = view.FindName<Button>("OpenMap");
        using var ui = new UIContext { ViewportSize = new Vector2(640, 360) };
        ui.Add(view);
        ui.Layout();
        if (name.Text != "Signal Yard" || name.FontColor != new Color(0x47, 0xe4, 0xff))
            throw new InvalidOperationException("Compiled HTML must bind typed data and apply its linked CSS.");
        ThemeResources.Apply(view, "dark");
        if (name.FontColor != new Color(34, 51, 68, 128) ||
            !Equals(view.Resources["map-ink.color"], new Color(68, 102, 136, 128)))
            throw new InvalidOperationException("Compiled CSS must normalize the themed foreground at assignment while keeping the scalar token straight.");
        view.Resources["map-ink.color"] = new Color(12, 32, 46, 128);
        if (name.FontColor != new Color(6, 16, 23, 128))
            throw new InvalidOperationException("Replacing a CSS foreground token must update its compiled nullable Color property.");
        if (card.CornerRadius != new CornerRadius(2, 4, 6, 8))
            throw new InvalidOperationException("Compiled CSS must apply the four corner radii in CSS order.");
        if (card.Bounds.Height != 90)
            throw new InvalidOperationException($"The card must use one quarter of the viewport height: {card.Bounds.Height}.");
        ui.ViewportSize = new Vector2(640, 900);
        ui.Layout();
        if (card.Bounds.Height != 120)
            throw new InvalidOperationException($"Resizing only the viewport must update the card and respect its CSS clamp: {card.Bounds.Height}.");
        ui.ViewportSize = new Vector2(640, 280);
        ui.Layout();
        if (card.Bounds.Height != 51)
            throw new InvalidOperationException($"The CSS height query must update the card without resizing the view: {card.Bounds.Height}.");
        if (open.GlobalPosition.X - card.GlobalPosition.X != 168 || card.GlobalPosition.Y != open.GlobalPosition.Y)
            throw new InvalidOperationException($"Wide columns must use the bounded track and gap: {card.GlobalPosition}, {open.GlobalPosition}.");
        ui.SetFocus(open);
        ui.InjectKeyPress(Keys.Enter);
        ui.InjectKeyRelease(Keys.Enter);
        if (view._opens != 1)
            throw new InvalidOperationException("Compiled HTML must route its typed click handler.");
        ui.ViewportSize = new Vector2(360, 360);
        view.Size = ui.ViewportSize;
        ui.Layout();
        if (card.GlobalPosition.X != open.GlobalPosition.X || open.GlobalPosition.Y <= card.GlobalPosition.Y)
            throw new InvalidOperationException($"Compact grid must flow into one column: {card.GlobalPosition}, {open.GlobalPosition}.");
        if (card.Bounds.Height != 72)
            throw new InvalidOperationException($"A fixed height in a media query must override the viewport height: {card.Bounds.Height}.");
        if (grid.RowGap != 12 || grid.ColumnGap != 12)
            throw new InvalidOperationException("The compact grid must apply the adaptive CSS gap.");
        ui.ViewportSize = new Vector2(640, 360);
        view.Size = ui.ViewportSize;
        ui.Layout();
        if (open.GlobalPosition.X - card.GlobalPosition.X != 168)
            throw new InvalidOperationException("Wide grid columns must return when the media query stops matching.");
        if (card.Bounds.Height != 90)
            throw new InvalidOperationException($"The viewport height must return when the media query stops matching: {card.Bounds.Height}.");
        if (grid.RowGap != 8 || grid.ColumnGap != 8)
            throw new InvalidOperationException("The default grid gap must return when the media query stops matching.");
        if (!ui.Remove(view) || view._attachments != 1 || view._detachments != 1)
            throw new InvalidOperationException("The compiled HTML root must receive the shared view lifecycle callbacks.");
    }
}
