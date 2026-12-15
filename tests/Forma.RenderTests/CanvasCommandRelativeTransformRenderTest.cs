// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Forma.RenderTests;

[NonParallelizable]
[Platform(Exclude = "MacOsX", Reason = "SDL graphics-device creation must run on the macOS main thread; compilation remains validated here.")]
internal sealed class CanvasCommandRelativeTransformRenderTest : GraphicsDeviceTestFixtureBase
{
    // https://html.spec.whatwg.org/multipage/canvas.html#transformations
    // New transforms act on coordinates first; restore retrieves the saved current transformation matrix.
    [Test]
    public void RelativeTransformsComposeInCanvasOrderAndRestoreTheSavedTransform()
    {
        const int width = 64;
        const int height = 48;
        var square = DrawingPath.Parse("M1 1 H5 V5 H1 Z");
        var commands = new CanvasCommandList(
            new CanvasCommand.SetTransform(Matrix.CreateScale(2, 3, 1)),
            new CanvasCommand.Save(),
            new CanvasCommand.TransformBy(Matrix.CreateTranslation(6, 2, 0)),
            new CanvasCommand.TransformBy(Matrix.CreateScale(3, 1, 1)),
            new CanvasCommand.FillPath(square, new SolidColorBrush(Color.Red)),
            new CanvasCommand.Restore(),
            new CanvasCommand.TransformBy(Matrix.CreateTranslation(0, 7, 0)),
            new CanvasCommand.FillPath(square, new SolidColorBrush(Color.Lime)),
            new CanvasCommand.SetTransform(Matrix.Identity),
            new CanvasCommand.FillPath(square, new SolidColorBrush(Color.Blue)));

        using var target = new RenderTarget2D(gd, width, height, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        using var context = new UIContext { ViewportSize = new Vector2(width, height) };
        var canvas = new CanvasView { Position = new Vector2(7, 4), Size = new Vector2(54, 44) };
        canvas.Rendering += (_, frame) => commands.Replay(frame.Drawing, frame.Origin);
        context.Add(canvas);
        context.Layout();

        gd.SetRenderTarget(target);
        try
        {
            gd.Clear(Color.Transparent);
            context.Draw(gd);
        }
        finally { gd.SetRenderTarget(null); }

        var pixels = new Color[width * height];
        target.GetData(pixels);
        Assert.Multiple(() =>
        {
            Assert.That(At(28, 16), Is.EqualTo(Color.Red));
            Assert.That(At(52, 16), Is.EqualTo(Color.Transparent), "Reversed multiplication puts the red fill here.");
            Assert.That(At(13, 32), Is.EqualTo(Color.Lime));
            Assert.That(At(27, 36), Is.EqualTo(Color.Transparent), "The saved scope's transform must not leak.");
            Assert.That(At(10, 7), Is.EqualTo(Color.Blue), "Replacing the transform retains the canvas origin.");
        });

        Color At(int x, int y) => pixels[y * width + x];
    }
}
