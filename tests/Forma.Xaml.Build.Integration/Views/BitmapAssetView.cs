// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Runtime.CompilerServices;
using Forma.Xaml;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Forma.Xaml.Build.Integration.Views;

public sealed class BitmapAssetView : Container
{
    private const string TextureKey = "forma.bitmap:Integration:bitmap-probe";

    public BitmapAssetView() => FormaXamlLoader.Load(this);

    private Image Bitmap => NameScope.GetNameScope(this)!.Find<Image>("Bitmap");

    protected override void ArrangeChildren() => FitChildInRect(Children[0], Vector2.Zero, Size, rtl: false);

    internal static void VerifyResourceBinding()
    {
        using var ui = new UIContext();
        var view = new BitmapAssetView();
        ui.Add(view);
        view.VerifyTexture(null);

        // Exercise resource replacement on the build-task-compiled view without a GraphicsDevice.
        var supplied = (Texture2D)RuntimeHelpers.GetUninitializedObject(typeof(Texture2D));
        var replacement = (Texture2D)RuntimeHelpers.GetUninitializedObject(typeof(Texture2D));
        ui.Resources[TextureKey] = supplied;
        view.VerifyTexture(supplied);
        ui.Resources[TextureKey] = replacement;
        view.VerifyTexture(replacement);
        ui.Resources.Remove(TextureKey);
        view.VerifyTexture(null);
    }

    public static void VerifyPixels(GraphicsDevice device)
    {
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Assets", "bitmap-probe.png"));
        using var texture = Texture2D.FromStream(device, stream);
        if (texture.Width != 4 || texture.Height != 2)
            throw new InvalidOperationException($"Expected the regular loader to decode a 4×2 texture, got {texture.Width}×{texture.Height}.");

        var view = new BitmapAssetView { Position = new Vector2(2, 2), Size = new Vector2(4, 2) };
        using var ui = new UIContext { ViewportSize = new Vector2(8, 6) };
        ui.Resources[TextureKey] = texture;
        ui.Add(view);
        view.VerifyTexture(texture);
        using var target = new RenderTarget2D(device, 8, 6, false, SurfaceFormat.Color, DepthFormat.None, 0,
            RenderTargetUsage.PreserveContents);
        device.SetRenderTarget(target);
        try
        {
            device.Clear(Color.Transparent);
            ui.Draw(device);
        }
        finally { device.SetRenderTarget(null); }

        var pixels = new Color[target.Width * target.Height];
        target.GetData(pixels);
        var expectedBounds = new Rectangle(2, 2, 4, 2);
        if (view.Bitmap.Bounds != expectedBounds || ui.SvgRasterDiagnostics.EntryCount != 0)
            throw new InvalidOperationException($"Expected a bitmap at {expectedBounds} without an SVG cache entry; got {view.Bitmap.Bounds}.");
        Color[] expectedColors = [Color.Red, Color.Lime, Color.Blue, Color.Yellow];
        for (var y = 0; y < target.Height; y++)
        for (var x = 0; x < target.Width; x++)
        {
            var expected = expectedBounds.Contains(x, y)
                ? expectedColors[(y - 2) * 2 + (x - 2) / 2] : Color.Transparent;
            var actual = pixels[y * target.Width + x];
            if (actual != expected)
                throw new InvalidOperationException($"Bitmap pixel ({x}, {y}) must be {expected}, got {actual}.");
        }
        Console.WriteLine("Compiled HTML bitmap asset: PASS; Texture2D.FromStream, 4×2 exact RGBA pixels and transparent guard.");
    }

    private void VerifyTexture(Texture2D? texture)
    {
        if (!ReferenceEquals(Bitmap.Texture, texture) || Bitmap.ScalableSource != null ||
            Bitmap.AccessibilityLabel != "Four-color bitmap")
            throw new InvalidOperationException("Compiled bitmap img did not resolve the assigned texture and alt text.");
    }
}
