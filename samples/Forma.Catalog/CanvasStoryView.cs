// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using System.Globalization;
using Forma.Xaml;
using Microsoft.Xna.Framework;

namespace Forma.Catalog;

public sealed class CanvasStoryView : Container
{
    protected override void ArrangeChildren() => FitChildInRect(Children[0], Vector2.Zero, Size, rtl: false);

    private static readonly int[] Levels = [25, 55, 85];
    private static readonly DrawingPath Track = DrawingPath.Parse("M-56 0 A56 56 0 0 1 56 0");
    private static readonly DrawingPath Needle = DrawingPath.Parse("M0 0 H45");
    private static readonly SolidColorBrush TrackBrush = new(new Color(52, 78, 94));
    private static readonly SolidColorBrush NeedleBrush = new(new Color(98, 231, 207));
    private static readonly StrokeStyle Rounded = new() { StartLineCap = StrokeLineCap.Round, EndLineCap = StrokeLineCap.Round };
    private readonly Label _readout;
    private int _sample;

    public CanvasStoryView()
    {
        FormaXamlLoader.Load(this);
        _readout = NameScope.GetNameScope(this).Find<Label>("Readout");
    }

    private void ChangeLevel(object sender, EventArgs args)
    {
        _sample = (_sample + 1) % Levels.Length;
        _readout.Text = Levels[_sample].ToString(CultureInfo.InvariantCulture) + "%";
    }

    private void DrawDial(object sender, CanvasDrawEventArgs args)
    {
        var scale = Math.Min(args.Size.X / 124, args.Size.Y / 72);
        if (scale <= 0) return;
        var center = args.Origin + new Vector2(args.Size.X / 2, (args.Size.Y + 56 * scale) / 2);
        var placement = Matrix.CreateScale(scale) * Matrix.CreateTranslation(center.X, center.Y, 0);
        var angle = MathHelper.Pi * (1 + Levels[_sample] / 100f);
        args.Drawing.StrokePath(Track, TrackBrush, Rectangle.Empty, 5, placement, Rounded);
        args.Drawing.StrokePath(Needle, NeedleBrush, Rectangle.Empty, 3, Matrix.CreateRotationZ(angle) * placement, Rounded);
    }
}
