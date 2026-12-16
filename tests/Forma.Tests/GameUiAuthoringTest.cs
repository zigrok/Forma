// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Catalog;
using Forma.Testing;
using Forma.Xaml;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Forma.Tests;

public sealed class GameUiAuthoringTest
{
    [Test]
    public void StandardHtmlCatalogCanvasReflowsAndAcceptsSampleInput()
    {
        var story = StoryCatalog.Create(null).Single(item => item.Name == nameof(CanvasView));
        var view = (CanvasStoryView)story.Factory();
        using var context = new UIContext { ViewportSize = new Vector2(900, 420) };
        var input = new HeadlessInput(context);
        context.Add(view);
        context.Layout();
        var scope = NameScope.GetNameScope(view);
        var dial = scope.Find<CanvasView>("Dial");
        var readout = scope.Find<Label>("Readout");
        var blueprint = scope.Find<Image>("Blueprint");
        var button = scope.Find<Button>("ChangeLevel");

        Assert.That(blueprint.ScalableSource, Is.Not.Null);
        Assert.That(blueprint.GlobalPosition.X, Is.GreaterThan(dial.GlobalPosition.X));
        input.Click(button);
        Assert.That(readout.Text, Is.EqualTo("55%"));

        context.ViewportSize = new Vector2(420, 420);
        context.InputModality = InputModality.Gamepad;
        context.Layout();
        Assert.That(blueprint.GlobalPosition.X, Is.EqualTo(dial.GlobalPosition.X));
        Assert.That(blueprint.GlobalPosition.Y, Is.GreaterThan(dial.GlobalPosition.Y));
        Assert.That(context.FocusedControl, Is.SameAs(button));
        input.Gamepad(HeadlessGamepadButton.Accept);
        Assert.That(readout.Text, Is.EqualTo("85%"));
        input.Key(Keys.Enter);
        Assert.That(readout.Text, Is.EqualTo("25%"));
    }

    [Test]
    public void StandaloneCatalogStoryUpdatesTypedDialAndContainerWidth()
    {
        var story = StoryCatalog.Create(null).Single(item => item.Name == "Responsive Instrument Panel");
        var view = (InstrumentPanelStoryView)story.Factory();
        var scope = NameScope.GetNameScope(view);
        var dial = scope.Find<RadialMeter>("Dial");
        var preview = scope.Find<OverlayPanel>("Preview");
        var level = scope.Find<Slider>("Level");
        var previewWidth = scope.Find<Slider>("PreviewWidth");

        Assert.That(dial.Value, Is.EqualTo(76));
        view.Sample.Level = 24;
        view.Sample.PreviewWidth = 180;

        Assert.That(dial.Value, Is.EqualTo(24));
        Assert.That(dial.Ratio, Is.EqualTo(.2f).Within(.0001f));
        Assert.That(preview.Width, Is.EqualTo(180));
        using var context = new UIContext { ViewportSize = new Vector2(620, 460) };
        view.Size = context.ViewportSize;
        context.Add(view);
        context.Layout();
        Assert.That(preview.GetData("width-profile"), Is.EqualTo("compact"));

        view.SelectProfile("controller");
        context.Layout();

        Assert.That(preview.GetData("width-profile"), Is.EqualTo("wide"));
        Assert.That(dial.Value, Is.EqualTo(96));
        Assert.That(context.InputModality, Is.EqualTo(InputModality.Gamepad));
        Assert.That(AccessibilityTree.Capture(context).ToText(), Does.Contain("A to confirm").And.Not.Contain("Click to confirm"));

        level.Value = 48;
        previewWidth.Value = 220;
        context.Layout();
        Assert.That(view.Sample.Level, Is.EqualTo(48));
        Assert.That(dial.Value, Is.EqualTo(48));
        Assert.That(preview.GetData("width-profile"), Is.EqualTo("compact"));

        var input = new HeadlessInput(context);
        input.Click(scope.Find<Button>("Wide"));
        Assert.That(previewWidth.Value, Is.EqualTo(460));
        input.Click(scope.Find<Button>("Narrow"));
        Assert.That(previewWidth.Value, Is.EqualTo(180));
        input.Click(scope.Find<Button>("ResetLevel"));
        Assert.That(level.Value, Is.EqualTo(76));
    }

    [Test]
    public void RelativeOverlayExtentResizesAndCentersInsideSafeInsets()
    {
        using var context = new UIContext { ViewportSize = new Vector2(1000, 600) };
        var root = new OverlayPanel { Size = context.ViewportSize, SafeInsets = new Thickness(40, 20, 20, 40) };
        var card = new Control
        {
            CustomMinimumSize = new Vector2(240, 80),
            MaxWidth = 600,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
        };
        OverlayPanel.SetWidthFraction(card, .75f);
        root.AddChild(card);
        context.Add(root);
        context.Layout();

        Assert.That(card.Size, Is.EqualTo(new Vector2(600, 80)));
        Assert.That(card.Position, Is.EqualTo(new Vector2(210, 480)));

        root.Size = new Vector2(500, 400);
        context.Layout();
        Assert.That(card.Size, Is.EqualTo(new Vector2(330, 80)));
        Assert.That(card.Position, Is.EqualTo(new Vector2(95, 280)));
    }

    [Test]
    public void GroupsRestoreEligibleFocusAndContainArrows()
    {
        using var context = new UIContext { ViewportSize = new Vector2(500, 300) };
        var root = new Control { Size = context.ViewportSize };
        var tools = new FocusGroup { Size = new Vector2(100, 40), InitialFocusName = "Initial" };
        var first = new Button { Name = "First" };
        var initial = new Button { Name = "Initial" };
        var inspector = new FocusGroup { Position = new Vector2(180, 0), Size = new Vector2(100, 40) };
        var setting = new Button { Name = "Setting" };
        tools.AddChild(first);
        tools.AddChild(initial);
        inspector.AddChild(setting);
        root.AddChild(tools);
        root.AddChild(inspector);
        context.Add(root);
        context.Layout();

        Assert.That(tools.TryFocus(), Is.True);
        Assert.That(context.FocusedControl, Is.SameAs(initial));
        Assert.That(tools.IsActive, Is.True);
        Assert.That(context.MoveFocusDirectionally(Keys.Right), Is.False);
        context.SetFocus(first);
        Assert.That(context.MoveFocusGroup(root), Is.True);
        Assert.That(context.FocusedControl, Is.SameAs(setting));
        Assert.That(tools.IsActive, Is.False);
        Assert.That(context.MoveFocusGroup(root, backwards: true), Is.True);
        Assert.That(context.FocusedControl, Is.SameAs(first));
        context.SetFocus(setting);
        first.Visible = false;
        Assert.That(context.MoveFocusGroup(root), Is.True);
        Assert.That(context.FocusedControl, Is.SameAs(initial));
    }
}
