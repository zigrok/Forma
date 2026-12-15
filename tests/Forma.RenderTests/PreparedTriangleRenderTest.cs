// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Forma.RenderTests;

[NonParallelizable]
[Platform(Exclude = "MacOsX", Reason = "SDL graphics-device creation must run on the macOS main thread; compilation remains validated here.")]
internal sealed class PreparedTriangleRenderTest : GraphicsDeviceTestFixtureBase
{
    [Test]
    public void PreparedTrianglesMatchPathAndKeepCanvasClippingAndState()
    {
        const int width = 48;
        const int height = 36;
        var premultiplied = Color.Cyan * .5f;
        var path = DrawingPath.Parse("M0 0 H28 V20 H0 Z");
        var deviceClip = DrawingPath.Parse("M4 4 H12 V12 H4 Z");
        var opacityMask = new DrawingLinearGradient(Vector2.Zero, Vector2.UnitX, Color.Transparent, Color.White);
        var effect = new DrawingColorMatrixEffect([
            1f, 0, 0, 0, 0,
            0, 1, 0, 0, 0,
            0, 0, 1, 0, 0,
            0, 0, 0, 1, 0,
        ]);
        using var host = new RenderTarget2D(gd, width, height, false, SurfaceFormat.Color, DepthFormat.None, 0,
            RenderTargetUsage.PreserveContents);
        using var ui = new UIContext { ViewportSize = new Vector2(width, height) };
        var canvas = new CanvasView { Position = new Vector2(7, 6), Size = new Vector2(20, 16), Antialias = true };
        var useTriangles = true;
        // The trailing triangle is outside the submitted prefix and must never enter the draw.
        var vertices = new VertexPositionColor[9];
        ui.Add(canvas);
        ui.Layout();
        canvas.Rendering += (_, frame) =>
        {
            var drawing = frame.Drawing;
            var origin = frame.Origin;
            var world = Matrix.CreateTranslation(origin.X, origin.Y, 0);
            SetRectangle(vertices, origin, premultiplied);
            vertices[6] = Vertex(origin, Color.Yellow);
            vertices[7] = Vertex(origin + new Vector2(14, 0), Color.Yellow);
            vertices[8] = Vertex(origin + new Vector2(0, 14), Color.Yellow);
            Assert.That(drawing.TryDrawTriangles(vertices, 0), Is.True);
            Assert.Throws<ArgumentOutOfRangeException>(() => drawing.TryDrawTriangles(vertices, 7));
            if (useTriangles) Assert.That(drawing.TryDrawTriangles(vertices, 6), Is.True);
            else drawing.FillPath(path, premultiplied, world);

            AssertRejected(() => drawing.MultiplyOpacity(.75f));
            AssertRejected(() => drawing.Clip(deviceClip, world));
            AssertRejected(() => drawing.SetOpacityMask(opacityMask));
            AssertRejected(() => drawing.SetEffect(effect));

            void AssertRejected(Action configure)
            {
                drawing.Save();
                try
                {
                    configure();
                    Assert.That(drawing.TryDrawTriangles(vertices, 6), Is.False);
                }
                finally { drawing.Restore(); }
            }
        };

        var actual = Render();
        useTriangles = false;
        var reference = Render();
        Assert.Multiple(() =>
        {
            Assert.That(actual, Is.EqualTo(reference), "The borrowed prefix matches the ordinary Forma path.");
            Assert.That(actual[10 * width + 11], Is.EqualTo(premultiplied));
            Assert.That(actual[10 * width + 32], Is.EqualTo(Color.Transparent), "Canvas scissor clips the overhanging geometry.");
        });

        Color[] Render()
        {
            gd.SetRenderTarget(host);
            try
            {
                gd.Clear(Color.Transparent);
                ui.Draw(gd);
            }
            finally { gd.SetRenderTarget(null); }
            var pixels = new Color[width * height];
            host.GetData(pixels);
            return pixels;
        }
    }

    private static void SetRectangle(VertexPositionColor[] vertices, Vector2 origin, Color color)
    {
        vertices[0] = Vertex(origin, color);
        vertices[1] = Vertex(origin + new Vector2(28, 0), color);
        vertices[2] = Vertex(origin + new Vector2(0, 20), color);
        vertices[3] = vertices[2];
        vertices[4] = vertices[1];
        vertices[5] = Vertex(origin + new Vector2(28, 20), color);
    }

    private static VertexPositionColor Vertex(Vector2 point, Color color) => new(new Vector3(point, 0), color);
}
