// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

#if THORVG
using Forma.Xaml;
using Forma.Xaml.Build.Integration.Views;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Forma.SvgRenderSmoke;

internal static class CompiledSvgObjectFitCover
{
    internal static void Verify(GraphicsDevice device)
    {
        SvgThorvgBackendDefaults.Verify();
        using var ui = new UIContext { ViewportSize = new Vector2(160, 56) };
        var view = new SvgObjectFitCoverView { Position = new Vector2(16, 8), Size = new Vector2(144, 48) };
        ui.Add(view);
        ui.Layout();
        view.VerifyGeometry();

        using var target = new RenderTarget2D(device, 160, 56, false, SurfaceFormat.Color,
            DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        var pixels = new Color[target.Width * target.Height];
        // The first draw queues the SVG rasters; the second can sample the uploaded atlas.
        Capture(() => ui.Draw(device));
        Capture(() => ui.Draw(device));

        Rectangle[] paint =
        [
            new(16, 8, 32, 32), // Horizontally cropped cover.
            new(48, 8, 64, 16), // Vertically cropped cover.
            new(112, 16, 32, 16), // Contain, with clear letterbox rows above and below.
        ];
        for (var y = 0; y < target.Height; y++)
        for (var x = 0; x < target.Width; x++)
        {
            var inside = paint[0].Contains(x, y) || paint[1].Contains(x, y) || paint[2].Contains(x, y);
            var actual = Pixel(x, y);
            if (inside ? actual.A != 255 : actual != Color.Transparent)
                throw new InvalidOperationException(
                    $"{(inside ? "Inside" : "Outside")}-paint pixel ({x}, {y}): got {actual}.");
        }

        var frame = new Color(0x70, 0x20, 0x80);
        var red = new Color(0xe0, 0x20, 0x20);
        var green = new Color(0x20, 0x80, 0x20);
        var blue = new Color(0x20, 0x40, 0xe0);
        var orange = new Color(0xe0, 0x80, 0x20);
        RequirePixel(20, 12, frame);
        RequirePixel(20, 20, red);
        RequirePixel(44, 20, green);
        RequirePixel(20, 28, blue);
        RequirePixel(44, 28, orange);
        RequirePixel(52, 12, frame);
        RequirePixel(68, 12, red);
        RequirePixel(92, 12, green);
        RequirePixel(68, 20, blue);
        RequirePixel(92, 20, orange);
        RequirePixel(116, 20, frame);
        RequirePixel(122, 22, red);

        // Deliberately bypass Image's clip. Both exterior sentinels must now receive paint
        // from the same loaded SVG and resolved destination, demonstrating a detectable leak.
        var scope = NameScope.GetNameScope(view);
        var tall = scope.Find<Image>("Tall");
        var wide = scope.Find<Image>("Wide");
        using var unclipped = new UIRenderContext(device, new Theme());
        Capture(DrawUnclipped);
        Capture(DrawUnclipped);
        RequirePixel(8, 20, frame);
        RequirePixel(72, 4, frame);
        Console.WriteLine("Compiled SVG object-fit cover native: PASS; geometry, three exact paint regions, " +
            "12 color probes and both outside-paint negatives.");

        void DrawUnclipped()
        {
            unclipped.Begin();
            DrawSource(tall);
            DrawSource(wide);
            unclipped.End();
        }

        void DrawSource(Image image)
        {
            var source = image.ScalableSource;
            var destination = image.GetImageLayout(source.IntrinsicSize).Destination;
            unclipped.DrawScalableImage(source, destination, Color.White);
        }

        void Capture(Action draw)
        {
            device.SetRenderTarget(target);
            try
            {
                device.Clear(Color.Transparent);
                draw();
            }
            finally { device.SetRenderTarget(null); }
            target.GetData(pixels);
        }

        Color Pixel(int x, int y) => pixels[y * target.Width + x];

        void RequirePixel(int x, int y, Color expected)
        {
            var actual = Pixel(x, y);
            if (actual != expected)
                throw new InvalidOperationException($"Pixel ({x}, {y}): expected {expected}, got {actual}.");
        }
    }
}
#endif
