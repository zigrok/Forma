// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Forma.Xaml;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Forma.CompiledWeb.PackageConsumer;

public sealed record ProbeRow(string Name);

public sealed class ProbeModel : INotifyPropertyChanged
{
    public ObservableCollection<ProbeRow> Rows { get; } = [new("First")];
    public string Status { get; private set; } = "Idle";
    public event PropertyChangedEventHandler? PropertyChanged;

    public void Activate()
    {
        Status = "Active";
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Status)));
        Rows.Add(new ProbeRow("Second"));
    }
}

public sealed class ProbeView : Container
{
    private readonly ProbeModel _model = new();
    private int _activations;
    private string? _paintedStatus;

    public ProbeView()
    {
        DataContext = _model;
        FormaXamlLoader.Load(this);
    }

    protected override void ArrangeChildren() => FitChildInRect(Children[0], Vector2.Zero, Size, rtl: false);

    private void Activate(object? sender, EventArgs args)
    {
        ++_activations;
        _model.Activate();
    }

    private void DrawSample(object? sender, CanvasDrawEventArgs frame)
    {
        Require(sender is CanvasView canvas && frame.Size == canvas.Size && frame.Origin == canvas.GlobalPosition,
            "typed Canvas event arguments");
        _paintedStatus = _model.Status;
    }

    public static void Main()
    {
        var viewport = new Vector2(320, 220);
        using var ui = new UIContext { ViewportSize = viewport };
        var view = new ProbeView { Size = viewport };
        ui.Add(view);
        ui.Layout();
        var names = NameScope.GetNameScope(view)!;
        var state = names.Find<Label>("State");
        var action = names.Find<Button>("Action");
        var rows = names.Find<DataGrid>("Rows");
        var canvas = names.Find<CanvasView>("Paint");

        Require(state.Text == "Idle", "initial typed state");
        Require(CellText(0) == "First", "initial typed row");
        Require(canvas.CustomMinimumSize == new Vector2(48, 32),
            $"linked CSS supplies the Canvas size; got {canvas.CustomMinimumSize}");
        Require(action.GetData("i18n") == "probe.activate", "compiled locale key");
        Localization.Apply(view, key => key == "probe.activate" ? "Ativar" : throw new InvalidOperationException(key));
        Require(action.Text == "Ativar", "Portuguese localization");
        DispatchCanvas();
        Require(view._paintedStatus == "Idle", "Canvas callback sees initial state");

        ui.SetFocus(action);
        ui.InjectKeyPress(Keys.Enter);
        ui.InjectKeyRelease(Keys.Enter);
        ui.Layout();
        Require(view._activations == 1, "typed action fires once");
        Require(state.Text == "Active", "observable typed state update");
        Require(CellText(0) == "First" && CellText(1) == "Second", "typed row inserted and realized");
        Localization.Apply(view, key => key == "probe.activate" ? "Activate" : throw new InvalidOperationException(key));
        Require(action.Text == "Activate" && ui.FocusedControl == action, "English localization preserves focus");
        DispatchCanvas();
        Require(view._paintedStatus == "Active", "Canvas callback sees updated state");
        Console.WriteLine("PASS: typed state, action, repeat insertion, localization, and Canvas callback");

        string CellText(int index)
        {
            var presenter = (ContentPresenter)rows.GetCell(index, 0).GetTemplateChild(ContentControl.ContentPresenterPartName);
            return ((Label)presenter.PresentedControl).Text;
        }

        void DispatchCanvas()
        {
            var callback = CanvasRendering(canvas);
            Require(callback != null, "generated Canvas subscription");
            callback!(canvas, CreateCanvasFrame(null, canvas.GlobalPosition, canvas.Size));
        }
    }

    // Exercise the actual generated subscription without initializing a graphics device.
    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = nameof(CanvasView.Rendering))]
    private static extern ref EventHandler<CanvasDrawEventArgs>? CanvasRendering(CanvasView canvas);

    [UnsafeAccessor(UnsafeAccessorKind.Constructor)]
    private static extern CanvasDrawEventArgs CreateCanvasFrame(DrawingContext? drawing, Vector2 origin, Vector2 size);

    private static void Require(bool condition, string assertion)
    {
        if (!condition) throw new InvalidOperationException(assertion);
    }
}
