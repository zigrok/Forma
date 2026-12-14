// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Forma.RenderTests;

[NonParallelizable]
[Platform(Exclude = "MacOsX", Reason = "SDL graphics-device creation must run on the macOS main thread; compilation remains validated here.")]
internal sealed class CanvasClearRenderTest : GraphicsDeviceTestFixtureBase
{
    [TestCase(true, RenderTargetUsage.PreserveContents, true, false)]
    [TestCase(false, RenderTargetUsage.PreserveContents, false, false)]
    [TestCase(true, RenderTargetUsage.DiscardContents, false, false)]
    [TestCase(true, RenderTargetUsage.PreserveContents, true, true)]
    [TestCase(false, RenderTargetUsage.PreserveContents, false, true)]
    [TestCase(true, RenderTargetUsage.DiscardContents, false, true)]
    public void DestinationWritesOnlyToAnIsolatedBacking(bool antialias, RenderTargetUsage usage, bool captureExpected, bool destinationOut)
    {
        const int width = 32;
        const int height = 24;
        var commands = new CanvasCommandList(
            new CanvasCommand.FillPath(DrawingPath.Parse("M0 0 H20 V12 H0 Z"), new SolidColorBrush(Color.Red)),
            destinationOut
                ? new CanvasCommand.FillPathDestinationOut(DrawingPath.Parse("M-4 2 H10 V10 H-4 Z"), 85)
                : new CanvasCommand.ClearRect(-4, 2, 14, 8));

        using var target = new RenderTarget2D(gd, width, height, false, SurfaceFormat.Color, DepthFormat.None, 0, usage);
        using var context = new UIContext { ViewportSize = new Vector2(width, height) };
        var canvas = new CanvasView { Position = new Vector2(6, 5), Size = new Vector2(20, 12), Antialias = antialias };
        var rejected = false;
        canvas.Rendering += (_, frame) =>
        {
            try { commands.Replay(frame.Drawing, frame.Origin); }
            catch (InvalidOperationException error) when (error.Message.Contains("isolated antialiased backing"))
            {
                rejected = true;
            }
        };
        context.Add(canvas);
        context.Layout();

        gd.SetRenderTarget(target);
        try
        {
            gd.Clear(Color.Blue);
            context.Draw(gd);
        }
        finally { gd.SetRenderTarget(null); }

        var pixels = new Color[width * height];
        target.GetData(pixels);
        var affected = captureExpected && destinationOut ? new Color(170, 0, 85) : Color.Blue;
        Assert.Multiple(() =>
        {
            Assert.That(rejected, Is.EqualTo(!captureExpected));
            Assert.That(At(4, 9), Is.EqualTo(Color.Blue), "The rectangle extends past the canvas, over the parent.");
            Assert.That(At(8, 9), Is.EqualTo(affected), "The parent must show through in proportion to the erased alpha.");
            Assert.That(At(20, 9), Is.EqualTo(captureExpected ? Color.Red : Color.Blue),
                "An unavailable backing must reject the list before drawing the preceding fill.");
        });

        Color At(int x, int y) => pixels[y * width + x];
    }
}
