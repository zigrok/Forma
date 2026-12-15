// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Forma.Tests;

public sealed class ModalControlReturnTest
{
    [TestCase(InputModality.Pointer)]
    [TestCase(InputModality.Keyboard)]
    [TestCase(InputModality.Gamepad)]
    public void AModalReturnsToTheSameControlInTheScrolledParent(InputModality dismissModality)
    {
        using var context = ModalInputBoundaryTest.CreateContext();
        var scroll = new ScrollContainer
        {
            Size = new Vector2(160, 110),
            FollowFocus = true,
            HorizontalScrollMode = ScrollBarVisibility.Disabled,
        };
        var content = new Panel { CustomMinimumSize = new Vector2(130, 300) };
        var backgroundEditor = new LineEdit
        {
            Position = new Vector2(10, 110),
            Size = new Vector2(120, 30),
            Text = "Draft name",
            DeselectOnFocusLoss = false,
        };
        var opener = new Button { Text = "Options", Position = new Vector2(10, 150), Size = new Vector2(100, 30) };
        content.AddChild(backgroundEditor);
        content.AddChild(opener);
        scroll.AddChild(content);
        context.Add(scroll);

        var modal = new Popup { Visible = false, Size = new Vector2(160, 110) };
        var editor = new LineEdit { Position = new Vector2(10, 10), Size = new Vector2(130, 30), AccessibilityLabel = "Name" };
        var cancel = new Button { Text = "Cancel", Position = new Vector2(10, 60), Size = new Vector2(100, 30) };
        editor.FocusNeighborBottom = cancel;
        cancel.FocusNext = opener;
        modal.AddChild(editor);
        modal.AddChild(cancel);
        context.Add(modal);
        var opens = 0;
        opener.Pressed += (_, _) =>
        {
            opens++;
            modal.PopupAt(new Vector2(200, 0));
            editor.GrabFocus();
        };
        cancel.Pressed += (_, _) => modal.Hide(PopupHideReason.Cancelled);

        context.Layout();
        scroll.ScrollTo(new Vector2(0, 100));
        context.Layout();
        backgroundEditor.GrabFocus();
        backgroundEditor.Select(0, 5);
        ModalInputBoundaryTest.Tick(context);
        var savedScroll = scroll.ScrollOffset;
        Assert.That(savedScroll.Y, Is.GreaterThan(0));

        context.InputModality = InputModality.Pointer;
        var openerPoint = opener.VisualBounds.Center;
        context.InjectPointerPress(openerPoint);
        context.InjectPointerRelease(openerPoint);
        ModalInputBoundaryTest.Tick(context);
        var during = AccessibilityTree.Capture(context);
        Assert.That(during.IsModalActive, Is.True);
        Assert.That(during.FocusedId, Is.EqualTo(editor.AccessibilityId));
        var editorNode = during.Nodes.Single(node => node.Id == editor.AccessibilityId);
        Assert.That(editorNode.Name, Is.EqualTo("Name"));
        Assert.That(editorNode.Role, Is.EqualTo(AccessibilityRole.TextBox));
        Assert.That(during.Nodes.Select(node => node.Id), Does.Not.Contain(opener.AccessibilityId));
        Assert.That(AccessibilityTree.TryPerformAction(context, opener.AccessibilityId, AccessibilityActions.Press), Is.False);

        context.InputModality = dismissModality;
        if (dismissModality == InputModality.Pointer)
        {
            context.InjectPointerPress(openerPoint);
            context.InjectPointerRelease(openerPoint);
        }
        else
        {
            // Forma accepts navigation keys; the host maps directional gamepad input to Down.
            context.InjectKeyPress(dismissModality == InputModality.Gamepad ? Keys.Down : Keys.Tab);
            Assert.That(context.FocusedControl, Is.SameAs(cancel));
            context.InjectKeyPress(Keys.Tab);
            Assert.That(context.FocusedControl, Is.SameAs(modal));
            context.InjectKeyPress(Keys.Tab, Keys.LeftShift);
            Assert.That(context.FocusedControl, Is.SameAs(cancel));
            context.InjectKeyPress(Keys.Enter);
            context.InjectKeyRelease(Keys.Enter);
        }

        ModalInputBoundaryTest.Tick(context);
        var returned = AccessibilityTree.Capture(context);
        Assert.Multiple(() =>
        {
            Assert.That(opens, Is.EqualTo(1));
            Assert.That(returned.IsModalActive, Is.False);
            Assert.That(returned.FocusedId, Is.EqualTo(opener.AccessibilityId));
            Assert.That(returned.Nodes.Select(node => node.Id), Does.Not.Contain(editor.AccessibilityId));
            Assert.That(scroll.ScrollOffset, Is.EqualTo(savedScroll));
            Assert.That(backgroundEditor.SelectedText, Is.EqualTo("Draft"));
            Assert.That(context.InputModality, Is.EqualTo(dismissModality));
        });
    }
}
