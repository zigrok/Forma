// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

internal sealed class FrameCapture : IDisposable
{
    private const int Density = 2;
    private readonly GraphicsDevice _device;
    private readonly int _width;
    private readonly int _height;
    private readonly RenderTarget2D _target;
    private readonly SpriteBatch _sprites;
    public FrameCapture(GraphicsDevice device, int width, int height)
    {
        _device = device;
        _width = width;
        _height = height;
        _target = new RenderTarget2D(device, width * Density, height * Density, false,
            SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        _sprites = new SpriteBatch(device);
    }

    public UIContext CreateContext(Control root)
    {
        var context = new UIContext
        {
            ViewportSize = new Vector2(_width, _height),
            DisplayScale = Density,
            ThemeIconRenderingPolicy = ThemeIconRenderingPolicy.BitmapAtlas,
        };
        context.Add(root);
        return context;
    }

    public void Draw(UIContext ui, Texture2D? backdrop = null)
    {
        _device.SetRenderTarget(_target);
        _device.Clear(Color.Transparent);
        if (backdrop != null)
        {
            _sprites.Begin(samplerState: SamplerState.PointClamp);
            _sprites.Draw(backdrop, new Rectangle(0, 0, _target.Width, _target.Height), Color.White);
            _sprites.End();
        }
        ui.Draw(_device);
        _device.SetRenderTarget(null);
    }

    public void Save(string path)
    {
        var physical = new Color[_target.Width * _target.Height];
        _target.GetData(physical);
        var logical = new Color[_width * _height];
        for (var y = 0; y < _height; y++)
        {
            for (var x = 0; x < _width; x++)
            {
                var r = 0;
                var g = 0;
                var b = 0;
                var a = 0;
                for (var yy = 0; yy < Density; yy++)
                {
                    for (var xx = 0; xx < Density; xx++)
                    {
                        var pixel = physical[(y * Density + yy) * _target.Width + x * Density + xx];
                        r += pixel.R;
                        g += pixel.G;
                        b += pixel.B;
                        a += pixel.A;
                    }
                }
                logical[y * _width + x] = a == 0 ? Color.Transparent
                    : new Color(Straight(r, a), Straight(g, a), Straight(b, a), (byte)((a + Density) / (Density * Density)));
            }
        }

        using var rgba = new Texture2D(_device, _width, _height);
        rgba.SetData(logical);
        using var stream = File.Create(path);
        rgba.SaveAsPng(stream, _width, _height);
    }

    private static byte Straight(int premultiplied, int alpha) => (byte)Math.Min(255, (premultiplied * 255 + alpha / 2) / alpha);

    public void Dispose()
    {
        _sprites.Dispose();
        _target.Dispose();
    }
}
