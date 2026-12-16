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
}
