// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Forma.Tests;

public sealed class FocusNavigationTest
{
    private static Button At(int x, int y) => new() { Position = new Vector2(x, y), Size = new Vector2(32, 32) };

    [Test]
    public void ChordMovesOnceAndTabStillUsesTreeOrder()
    {
        using var context = new UIContext { ViewportSize = new Vector2(500, 500) };
        var start = At(50, 250);
        var far = At(350, 30);
        var up = At(53, 150);
        var diagonal = At(170, 120);
        var right = At(150, 250);
        foreach (var item in new[] { start, far, up, diagonal, right }) context.Add(item);
        context.Layout();
        start.GrabFocus();
        var chord = new KeyboardState(Keys.Up, Keys.Right);
        context.Update(new GameTime(), default, chord);
        Assert.That(context.FocusedControl, Is.SameAs(diagonal));
        context.Update(new GameTime(), default, chord);
        context.Update(new GameTime(), default, new KeyboardState(Keys.Right));
        Assert.That(context.FocusedControl, Is.SameAs(diagonal));
        context.Update(new GameTime(), default, new KeyboardState(Keys.Tab));
        Assert.That(context.FocusedControl, Is.SameAs(right));
    }

    [Test]
    public void GeometryRespectsEligibilityOverridesAndCandidateScope()
    {
        using var context = new UIContext { ViewportSize = new Vector2(500, 500) };
        var a = At(20, 50);
        var b = At(90, 50);
        var c = At(200, 50);
        foreach (var item in new[] { a, c, b }) context.Add(item);
        context.Layout();
        a.GrabFocus();
        Assert.That(context.FindFocusTarget(a, Vector2.UnitX), Is.SameAs(b));
        b.Enabled = false;
        Assert.That(context.FindFocusTarget(a, Vector2.UnitX), Is.SameAs(c));
        b.Enabled = true;
        b.Visible = false;
        Assert.That(context.FindFocusTarget(a, Vector2.UnitX), Is.SameAs(c));
        b.Visible = true;
        a.FocusNeighborRight = c;
        Assert.That(context.FindFocusTarget(a, Vector2.UnitX), Is.SameAs(c));
        Assert.That(context.FindFocusTarget(a, Vector2.UnitX, new[] { a, b }), Is.SameAs(b));
        Assert.That(context.MoveFocusDirectionally(-Vector2.UnitX), Is.False);
        Assert.That(context.FocusedControl, Is.SameAs(a));
    }

    [Test]
    public void InputUsesScreenCoordinatesAndReleaseDoesNotMove()
    {
        var stick = new GamePadState(new Vector2(.7f, .7f), Vector2.Zero, 0, 0, (Buttons)0);
        var pad = new GamePadState(Vector2.Zero, Vector2.Zero, 0, 0, Buttons.DPadUp | Buttons.DPadRight);
        foreach (var sample in new[] { pad, stick })
        {
            Assert.That(FocusNavigation.PressedDirection(default, default, sample), Is.EqualTo(new Vector2(1, -1)));
            Assert.That(FocusNavigation.PressedDirection(default, default, sample, sample), Is.EqualTo(Vector2.Zero));
        }
        var up = new GamePadState(Vector2.Zero, Vector2.Zero, 0, 0, Buttons.DPadUp);
        Assert.That(FocusNavigation.PressedDirection(default, default, up, pad), Is.EqualTo(Vector2.Zero));
    }
}
