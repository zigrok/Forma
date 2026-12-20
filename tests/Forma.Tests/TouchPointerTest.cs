// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using NUnit.Framework;

namespace Forma.Tests;

public sealed class TouchPointerTest
{
    private static readonly GameTime Frame = new(TimeSpan.FromMilliseconds(16), TimeSpan.FromMilliseconds(16));

    [TestCase(2)]
    [TestCase(3)]
    public void SurfacePointsReachScaledButtonOncePerTap(int scale)
    {
        using var context = new UIContext { DisplayScale = scale / 2f };
        var pointer = new TouchPointer();
        var pixels = TouchPointer.ToPixels(new Vector2(437, 260), new Vector2(874, 402), new Point(874 * scale, 402 * scale));
        Assert.That(pixels, Is.EqualTo(new Point(437 * scale, 260 * scale)));
        var button = new Button { Position = new Vector2(820, 490), Size = new Vector2(108, 60) };
        int clicks = 0;
        button.Pressed += (_, _) => clicks++;
        context.Add(button);
        for (int i = 0; i < 2; i++)
        {
            pointer.Begin(1, pixels);
            pointer.Begin(2, Point.Zero);
            pointer.Cancel(2);
            pointer.End(1);
        }
        for (int i = 0; i < 5; i++) context.Update(Frame, pointer.Sample(context), default);
        Assert.That(clicks, Is.EqualTo(2));
        Assert.That(button.IsHovering, Is.False);
        Assert.That(context.InputModality, Is.EqualTo(InputModality.Touch));
    }

    [Test]
    public void CancelClearsCaptureWithoutClicking()
    {
        using var context = new UIContext();
        var pointer = new TouchPointer();
        var button = new Button { Size = new Vector2(150, 80) };
        int clicks = 0;
        button.Pressed += (_, _) => clicks++;
        context.Add(button);
        pointer.Begin(1, new Point(20, 20));
        context.Update(Frame, pointer.Sample(context), default);
        pointer.Cancel();
        context.Update(Frame, pointer.Sample(context), default);
        Assert.That(clicks, Is.Zero);
        pointer.Begin(3, new Point(20, 20));
        pointer.End(3);
        context.Update(Frame, pointer.Sample(context), default);
        context.Update(Frame, pointer.Sample(context), default);
        Assert.That(clicks, Is.EqualTo(1));
    }

    [Test]
    public void DragInsideTallButtonScrollsWithoutClickingOrJumpingOnFirstContact()
    {
        using var context = new UIContext();
        var pointer = new TouchPointer();
        var scroll = new ScrollContainer { Size = new Vector2(120, 100), ScrollDeadzone = 5 };
        var button = new Button { CustomMinimumSize = new Vector2(90, 350) };
        int clicks = 0;
        button.Pressed += (_, _) => clicks++;
        scroll.AddChild(button);
        context.Add(scroll);
        context.Layout();
        scroll.ScrollTo(new Vector2(0, 80));
        void Tick() => context.Update(Frame, pointer.Sample(context), default);
        Tick();
        pointer.Begin(5, new Point(50, 55));
        Tick();
        Assert.That(scroll.VerticalScroll, Is.EqualTo(80));
        pointer.Move(5, new Point(50, 35));
        Tick();
        Assert.That(scroll.VerticalScroll, Is.GreaterThan(80));
        pointer.End(5);
        Tick();
        Assert.That(clicks, Is.Zero);
    }

    [Test]
    public void JitterDoesNotMoveAPressButAnIntentionalDragUsesTheFinalLocation()
    {
        var pointer = new TouchPointer { MovementThreshold = 10 };
        pointer.Begin(8, new Point(100, 50));
        pointer.Sample();
        pointer.Move(8, new Point(104, 55));
        Assert.That(pointer.Sample().X, Is.EqualTo(100));
        pointer.Move(8, new Point(135, 51));
        pointer.End(8);
        Assert.That(pointer.Sample().X, Is.EqualTo(135));
    }

    [Test]
    public void SliderOwnsItsDragInsideAScrollingPage()
    {
        using var context = new UIContext();
        var pointer = new TouchPointer();
        var scroll = new ScrollContainer { Size = new Vector2(120, 100) };
        var panel = new Panel { CustomMinimumSize = new Vector2(90, 350) };
        var slider = new HSlider { Size = new Vector2(95, 55), MaxValue = 100 };
        panel.AddChild(slider);
        scroll.AddChild(panel);
        context.Add(scroll);
        context.Layout();
        void Tick() => context.Update(Frame, pointer.Sample(context), default);
        pointer.Begin(5, new Point(20, 30));
        Tick();
        pointer.Move(5, new Point(80, 20));
        Tick();
        pointer.End(5);
        Tick();
        Assert.That(slider.Value, Is.GreaterThan(50));
        Assert.That(scroll.VerticalScroll, Is.Zero);
    }
}
