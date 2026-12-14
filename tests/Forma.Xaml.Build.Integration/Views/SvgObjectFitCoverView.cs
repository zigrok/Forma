// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Xaml;
using Microsoft.Xna.Framework;

namespace Forma.Xaml.Build.Integration.Views;

public sealed class SvgObjectFitCoverView : Container
{
    public SvgObjectFitCoverView() => FormaXamlLoader.Load(this);

    protected override void ArrangeChildren() => FitChildInRect(Children[0], Vector2.Zero, Size, rtl: false);

    internal static void Verify()
    {
        using var ui = new UIContext { ViewportSize = new Vector2(160, 56) };
        var view = new SvgObjectFitCoverView { Size = new Vector2(144, 48) };
        ui.Add(view);
        ui.Layout();
        view.VerifyGeometry();
        view.Position = new Vector2(16, 8);
        ui.Layout();
        view.VerifyGeometry();
        Console.WriteLine("Compiled SVG object-fit cover: PASS; both crop axes and contain control.");
    }

    public void VerifyGeometry()
    {
        var scope = NameScope.GetNameScope(this)!;
        var origin = GlobalPosition;
        VerifyImage("Tall", ImageStretch.Cover, new Rectangle(0, 0, 32, 32), new Rectangle(-16, 0, 64, 32));
        VerifyImage("Wide", ImageStretch.Cover, new Rectangle(32, 0, 64, 16), new Rectangle(32, -8, 64, 32));
        VerifyImage("Control", ImageStretch.Contain, new Rectangle(96, 0, 32, 32), new Rectangle(96, 8, 32, 16));

        void VerifyImage(string id, ImageStretch fit, Rectangle box, Rectangle destination)
        {
            box.Offset((int)origin.X, (int)origin.Y);
            destination.Offset((int)origin.X, (int)origin.Y);
            var image = scope.Find<Image>(id);
            if (image.ScalableSource is not SvgImageSource svg || svg.IntrinsicSize != new Vector2(32, 16))
                throw new InvalidOperationException($"{id}: missing 32×16 SVG source.");
            var actual = image.GetImageLayout(svg.IntrinsicSize).Destination;
            if (image.Stretch != fit || image.Bounds != box || actual != destination)
                throw new InvalidOperationException($"{id}: expected {fit}, box {box}, destination {destination}; " +
                    $"got {image.Stretch}, box {image.Bounds}, destination {actual}.");
        }
    }
}
