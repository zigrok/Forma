// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Xaml;
using Microsoft.Xna.Framework;

namespace Forma.Xaml.Build.Integration.Views;

public sealed class SvgObjectFitView : Container
{
    public SvgObjectFitView() => FormaXamlLoader.Load(this);

    protected override void ArrangeChildren() => FitChildInRect(Children[0], Vector2.Zero, Size, rtl: false);

    internal static void Verify()
    {
        var view = new SvgObjectFitView();
        using var ui = new UIContext();
        ui.Add(view);

        foreach (var scale in new[] { 1f, 1.25f, 1.5f, 1.75f, 2f, 2.5f })
        foreach (var width in new[] { 320, 200, 320 })
            view.VerifyFit(ui, width, scale);
    }

    public (Rectangle Roomy, Rectangle Narrow) VerifyFit(UIContext ui, int viewportWidth, float scale)
    {
        Size = ui.ViewportSize = new Vector2(viewportWidth, 80);
        ui.DisplayScale = scale;
        ui.Layout();

        var scope = NameScope.GetNameScope(this)!;
        var stretch = viewportWidth <= 200 ? ImageStretch.ScaleDown : ImageStretch.Contain;
        var roomyPlacement = stretch == ImageStretch.Contain
            ? new Rectangle(0, 4, 64, 32) : new Rectangle(16, 12, 32, 16);
        return (
            VerifyImage(scope.Find<Image>("Roomy"), new Rectangle(0, 0, 64, 40), roomyPlacement),
            VerifyImage(scope.Find<Image>("Narrow"), new Rectangle(64, 0, 16, 40), new Rectangle(64, 16, 16, 8)));

        Rectangle VerifyImage(Image image, Rectangle box, Rectangle placement)
        {
            if (image.ScalableSource is not SvgImageSource svg || svg.IntrinsicSize != new Vector2(32, 16))
                throw new InvalidOperationException($"{image.Name} did not load the embedded SVG.");
            var destination = image.GetImageLayout(svg.IntrinsicSize).Destination;
            if (image.Bounds != box || image.Stretch != stretch || destination != placement)
                throw new InvalidOperationException(
                    $"{image.Name} at {viewportWidth}px / {scale}×: expected {box}, {stretch}, {placement}; " +
                    $"got {image.Bounds}, {image.Stretch}, {destination}.");
            return new Rectangle((int)(placement.X * scale), (int)(placement.Y * scale),
                (int)(placement.Width * scale), (int)(placement.Height * scale));
        }
    }
}
