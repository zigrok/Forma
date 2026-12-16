// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Xaml;
using Microsoft.Xna.Framework;

namespace Forma.Tests;

public sealed class UIFrameDiagnosticsTest
{
    [Test]
    public void WorkAccumulatesAcrossUpdatesAndResetsOnlyAtTheHostsBoundary()
    {
        using var context = new UIContext { ViewportSize = new Vector2(320, 200), FrameDiagnosticsEnabled = true };
        var root = new Container();
        var label = new Label { Text = "Diagnostics fixture" };
        root.AddChild(label);
        context.Add(root);
        using var style = StyleEngine.Attach(label, [new Style("Label")]);

        context.Update(new GameTime(), default, default);
        context.Update(new GameTime(), default, default);
        context.Remove(root);
        var snapshot = context.TakeFrameDiagnostics();

        Assert.Multiple(() =>
        {
            Assert.That(snapshot.Update.Count, Is.EqualTo(2));
            Assert.That(snapshot.Layout.Count, Is.EqualTo(2));
            Assert.That(snapshot.ArrangedControls, Is.GreaterThanOrEqualTo(2));
            Assert.That(snapshot.Attachment.Count, Is.EqualTo(2));
            Assert.That(snapshot.Detachment.Count, Is.EqualTo(2));
            Assert.That(snapshot.StyleEvaluation.Count, Is.GreaterThan(0));
            Assert.That(snapshot.Draw.Count, Is.Zero);
            Assert.That(context.TakeFrameDiagnostics(), Is.EqualTo(default(UIFrameDiagnostics)));
        });
    }

    [Test]
    public void DisabledAndSeparateContextsDoNotShareOrRetainSamples()
    {
        using var enabled = new UIContext { FrameDiagnosticsEnabled = true };
        using var disabled = new UIContext();
        var label = new Label();

        enabled.Add(label);
        enabled.Remove(label);
        disabled.Add(label);
        disabled.Layout();
        Assert.That(disabled.FrameRecorder, Is.Null);
        Assert.That(disabled.TakeFrameDiagnostics(), Is.EqualTo(default(UIFrameDiagnostics)));
        Assert.That(enabled.TakeFrameDiagnostics().Detachment.Count, Is.EqualTo(1));

        enabled.Layout();
        enabled.FrameDiagnosticsEnabled = false;
        Assert.That(enabled.FrameRecorder, Is.Null);
        enabled.FrameDiagnosticsEnabled = true;
        Assert.That(enabled.TakeFrameDiagnostics(), Is.EqualTo(default(UIFrameDiagnostics)));
    }

    [Test]
    public void TimerAndProgressPaintUpdatesKeepTheArrangedTree()
    {
        using var context = new UIContext { ViewportSize = new Vector2(320, 200), FrameDiagnosticsEnabled = true };
        var root = new VBoxContainer { Foreground = Color.White };
        var timer = new Label { Text = "0:05" };
        var progress = new ProgressBar();
        root.AddChild(timer);
        root.AddChild(progress);
        context.Add(root);
        context.Layout();
        context.Layout();
        var timerBounds = timer.Bounds;
        context.TakeFrameDiagnostics();
        var foregroundChanges = 0;
        timer.PropertyChanged += (_, args) => { if (args.PropertyName == nameof(Control.Foreground)) foregroundChanges++; };

        root.Foreground = Color.Orange;
        timer.Opacity = .8f;
        progress.FillColor = Color.Cyan;
        progress.Value = 40;
        context.Layout();

        Assert.That(timer.Foreground, Is.EqualTo(Color.Orange));
        Assert.That(foregroundChanges, Is.EqualTo(1));
        Assert.That(timer.Bounds, Is.EqualTo(timerBounds));
        Assert.That(progress.Ratio, Is.EqualTo(.4f));
        Assert.That(context.TakeFrameDiagnostics().ArrangedControls, Is.Zero);

        timer.Text = "10:05";
        context.Layout();
        Assert.That(context.TakeFrameDiagnostics().ArrangedControls, Is.GreaterThan(0));
    }
}
