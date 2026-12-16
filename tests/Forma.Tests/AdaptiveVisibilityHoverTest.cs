// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Xaml;
using Microsoft.Xna.Framework;

namespace Forma.Tests;

public sealed class AdaptiveVisibilityHoverTest
{
    [Test]
    public void HidingHoveredButtonOnGamepadSwitchRestoresItsVisibilityAndPointerBehavior()
    {
        using var context = new UIContext { ViewportSize = new Vector2(320, 200), InputModality = InputModality.Pointer };
        var root = new Control { Size = context.ViewportSize };
        var button = new Button { Position = new Vector2(12, 12), Size = new Vector2(80, 44), TooltipText = "idle" };
        root.AddChild(button);
        button.MouseEntered += (_, _) => button.Classes.Add("pointer-current");
        button.MouseExited += (_, _) => button.Classes.Remove("pointer-current");
        var presses = 0;
        button.Pressed += (_, _) => presses++;

        var tooltip = new ViewProperty<string>(nameof(Control.TooltipText), target => ((Control)target).TooltipText,
            (target, value) => ((Control)target).TooltipText = value);
        var hoverStyle = new Style("Button.pointer-current:hover");
        hoverStyle.AddSetter(new StyleSetter<string>(tooltip, "hovered"));
        var visible = new ViewProperty<bool>(nameof(Control.Visible), target => ((Control)target).Visible,
            (target, value) => ((Control)target).Visible = value);
        var gamepadStyle = new Style("Button") { Condition = new AdaptiveCondition { InputModality = InputModality.Gamepad } };
        gamepadStyle.AddSetter(new StyleSetter<bool>(visible, false));
        using var attachment = StyleEngine.Attach(root, new[] { hoverStyle, gamepadStyle });
        context.Add(root);
        context.Layout();
        var point = button.Bounds.Center;
        context.InjectPointerMove(point);
        Assert.That(button.IsHovered(), Is.True);
        Assert.That(button.TooltipText, Is.EqualTo("hovered"));

        for (var cycle = 0; cycle < 2; cycle++)
        {
            context.InputModality = InputModality.Gamepad;
            Assert.Multiple(() =>
            {
                Assert.That(button.Visible, Is.False);
                Assert.That(button.IsHovered(), Is.False);
                Assert.That(button.Classes.Contains("pointer-current"), Is.False);
                Assert.That(button.TooltipText, Is.EqualTo("idle"));
            });

            context.InputModality = InputModality.Pointer;
            Assert.That(button.Visible, Is.True);
            Assert.That(button.TooltipText, Is.EqualTo("idle"));
            context.InjectPointerMove(point);
            Assert.That(button.TooltipText, Is.EqualTo("hovered"));
            context.InjectPointerPress(point);
            context.InjectPointerRelease(point);
            Assert.That(presses, Is.EqualTo(cycle + 1));
        }
    }

    [Test]
    public void DetachingAControlDuringAnAdaptiveSetterReleasesTheInFlightValue()
    {
        using var context = new UIContext { ViewportSize = new Vector2(320, 200), InputModality = InputModality.Pointer };
        var root = new Control { Size = context.ViewportSize };
        var button = new Button { Position = new Vector2(12, 12), Size = new Vector2(80, 44) };
        root.AddChild(button);
        button.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(Control.Visible) && !button.Visible && button.VisualParent == root)
                root.RemoveChild(button);
        };
        var visible = new ViewProperty<bool>(nameof(Control.Visible), target => ((Control)target).Visible,
            (target, value) => ((Control)target).Visible = value);
        var gamepadStyle = new Style("Button") { Condition = new AdaptiveCondition { InputModality = InputModality.Gamepad } };
        gamepadStyle.AddSetter(new StyleSetter<bool>(visible, false));
        using var attachment = StyleEngine.Attach(root, new[] { gamepadStyle });
        context.Add(root);
        context.InjectPointerMove(button.Bounds.Center);

        context.InputModality = InputModality.Gamepad;
        Assert.Multiple(() =>
        {
            Assert.That(button.VisualParent, Is.Null);
            Assert.That(button.Visible, Is.True);
            Assert.That(button.IsHovered(), Is.False);
        });

        context.InputModality = InputModality.Pointer;
        root.AddChild(button);
        context.InjectPointerMove(button.Bounds.Center);
        Assert.That(button.Visible, Is.True);
        Assert.That(button.IsHovered(), Is.True);
    }

}
