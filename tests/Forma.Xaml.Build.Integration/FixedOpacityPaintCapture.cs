// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using Forma.Xaml.Build.Integration.Views;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Forma.Xaml.Build.Integration;

internal static class FixedOpacityPaintCapture
{
    internal static void Run(string contractPath, string output)
    {
        var contractBytes = File.ReadAllBytes(contractPath);
        using var contract = JsonDocument.Parse(contractBytes);
        var root = contract.RootElement;
        var viewport = root.GetProperty("viewport");
        var (width, height) = (viewport[0].GetInt32(), viewport[1].GetInt32());
        var rectangle = root.GetProperty("tile");
        var tileBounds = new Rectangle(rectangle[0].GetInt32(), rectangle[1].GetInt32(),
            rectangle[2].GetInt32(), rectangle[3].GetInt32());
        var clear = root.GetProperty("backdrop");
        var backdrop = new Color(clear[0].GetByte(), clear[1].GetByte(), clear[2].GetByte(), clear[3].GetByte());
        var times = root.GetProperty("timesMs").EnumerateArray().Select(time => time.GetInt32()).ToArray();
        var negativeTime = root.GetProperty("negativeTimeMs").GetInt32();
        var samples = new List<float>(times.Length);

        Directory.CreateDirectory(output);
        var manifestPath = Path.Combine(output, "manifest.json");
        if (File.Exists(manifestPath))
            throw new IOException($"Capture already exists at {manifestPath}; use a fresh output directory.");

        using var game = new Game();
        var manager = new GraphicsDeviceManager(game) { GraphicsProfile = GraphicsProfile.HiDef };
        ((IGraphicsDeviceManager)manager).CreateDevice();
        var device = game.GraphicsDevice;
        using var target = new RenderTarget2D(device, width, height, false, SurfaceFormat.Color,
            DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        var pixels = new Color[width * height];
        using var ui = new UIContext { ViewportSize = new Vector2(width, height), SuppressPolledInput = true };

        CaptureFrame("clear", Rectangle.Empty);
        var view = CreateView();
        ui.Add(view);
        view.Sample(ui, times, (time, opacity) =>
        {
            VerifyBounds(view);
            CaptureFrame($"t{time}", tileBounds);
            samples.Add(opacity);
        });
        ui.Remove(view);

        // Keep the same compiled CSS and base opacity; the negative never starts its storyboard.
        var control = CreateView();
        ui.Add(control);
        var midpoint = TimeSpan.FromMilliseconds(negativeTime);
        ui.Update(new GameTime(midpoint, midpoint), default, default);
        VerifyBounds(control);
        CaptureFrame($"no-animation-t{negativeTime}", tileBounds);

        var assembly = typeof(FixedOpacityPaintCapture).Assembly;
        using var fixture = assembly.GetManifestResourceStream("FixedOpacityAnimation.html")
            ?? throw new InvalidOperationException("The shared HTML fixture is missing.");
        var runtime = assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(metadata => metadata.Key == "FormaRuntime").Value;
        File.WriteAllText(manifestPath, JsonSerializer.Serialize(new
        {
            runtime,
            fixtureSha256 = Convert.ToHexStringLower(SHA256.HashData(fixture)),
            contractSha256 = Convert.ToHexStringLower(SHA256.HashData(contractBytes)),
            timesMs = times,
            opacity = samples,
            negative = new { timeMs = negativeTime, opacity = control.Tile.Opacity },
        }));

        FixedOpacityAnimationView CreateView() => new()
        {
            Position = new Vector2(tileBounds.X, tileBounds.Y),
            Size = new Vector2(width - tileBounds.X, height - tileBounds.Y),
        };

        void VerifyBounds(FixedOpacityAnimationView sample)
        {
            if (sample.Tile.Bounds != tileBounds)
                throw new InvalidOperationException($"Expected {tileBounds}; the compiled tile is {sample.Tile.Bounds}.");
        }

        void CaptureFrame(string id, Rectangle paintedBounds)
        {
            device.SetRenderTarget(target);
            try
            {
                device.Clear(Color.Magenta);
                device.Clear(backdrop);
                ui.Draw(device);
            }
            finally { device.SetRenderTarget(null); }

            target.GetData(pixels);
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var pixel = pixels[y * width + x];
                if ((!paintedBounds.Contains(x, y) && pixel != backdrop) || pixel.A != byte.MaxValue)
                    throw new InvalidOperationException($"{id} clear guard at ({x}, {y}): got {pixel}, backdrop {backdrop}.");
            }

            using var stream = File.Create(Path.Combine(output, $"{id}.png"));
            target.SaveAsPng(stream, width, height);
        }
    }
}
