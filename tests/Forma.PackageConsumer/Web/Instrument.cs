// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Xaml;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System.Diagnostics;

namespace Forma.PackageConsumer.Web;

public sealed record WebPaletteRow(string Name);

public sealed class WebInstrumentModel
{
    public IReadOnlyList<WebPaletteRow> PaletteRows { get; } = [new("Slate")];
}

public sealed class Instrument : Container
{
    protected override void ArrangeChildren() => FitChildInRect(Children[0], Vector2.Zero, Size, rtl: false);

    private static readonly DrawingPath Sample = DrawingPath.Parse("M4.5 4 H30 V29 H4.5 Z");
    private static readonly Color Active = new(52, 221, 92);
    private readonly Button _level;
    private bool _active;

    public Instrument()
    {
        DataContext = new WebInstrumentModel();
        FormaXamlLoader.Load(this);
        _level = NameScope.GetNameScope(this).Find<Button>("Level");
    }

    private void DrawSample(object? sender, CanvasDrawEventArgs frame)
        => frame.Drawing.FillPath(Sample, _active ? Active : Color.Red,
            Matrix.CreateTranslation(frame.Origin.X, frame.Origin.Y, 0));

    private void ChangeSample(object? sender, EventArgs args)
    {
        _active = !_active;
        _level.Text = _active ? "High" : "Medium";
    }

    internal static void Verify(GraphicsDeviceManager graphics)
    {
        if (!SvgRuntime.Health.IsAvailable || SvgRuntime.Health.BackendId != "thorvg")
            throw new InvalidOperationException("The web package must use the ThorVG SVG backend.");

        var device = graphics.GraphicsDevice;
        var view = new Instrument { Size = new Vector2(320, 180) };
        var scope = NameScope.GetNameScope(view);
        var canvas = scope.Find<CanvasView>("Paint");
        var canvasBackingSize = Point.Zero;
        canvas.Rendering += (_, _) => canvasBackingSize = new Point(device.Viewport.Width, device.Viewport.Height);
        var grid = (GridPanel)canvas.VisualParent!.VisualParent!;
        var image = scope.Find<Image>("Blueprint");
        var caption = scope.Find<Label>("Caption");
        var captionViewport = scope.Find<ScrollContainer>("CaptionViewport");
        var captions = scope.Find<TabContainer>("CaptionPages");
        var paletteFrame = scope.Find<Border>("PaletteFrame");
        var paletteTable = scope.Find<DataGrid>("PaletteTable")
            ?? throw new InvalidOperationException("The packaged HTML did not build the palette data grid.");
        captions.ShowHeader = false;
        captions.ContentPadding = new Thickness(0);
        using var ui = new UIContext { ViewportSize = new Vector2(320, 180) };
        ui.Add(view);
        ui.Layout();
        if (image.GlobalPosition.X - canvas.GlobalPosition.X != 116 || canvas.Bounds.Height != 54 || caption.FontColor != new Color(99, 231, 208))
            throw new InvalidOperationException($"The shipped stylesheet did not apply its wide grid or text style: canvas {canvas.Bounds}, SVG {image.Bounds}, caption {caption.FontColor}.");
        if (caption.CssLineHeight != XamlValueConverter.ParseCssLineHeight("1.25"))
            throw new InvalidOperationException("The shipped stylesheet did not apply the unitless line height.");
        if (captionViewport.Background is not LinearGradientBrush { GradientStops.Count: 2 })
            throw new InvalidOperationException("The shipped stylesheet did not apply the scroll viewport gradient.");
        captions.CurrentTab = 1;
        if (captions.GetTemplateChild("PART_Frame") is null || captions.GetTabControl(0).Visible || !captions.GetTabControl(1).Visible)
            throw new InvalidOperationException("Packaged HTML must preserve tab selection with a custom chrome template.");
        if (paletteTable.Background is not SolidColorBrush { Color: var tableColor } || tableColor != new Color(16, 32, 50) ||
            paletteTable.HeaderColor != new Color(34, 51, 68) || paletteTable.RuleColor != new Color(56, 73, 90) ||
            paletteTable.SelectedRowColor != new Color(24, 60, 77))
            throw new InvalidOperationException("The shipped stylesheet did not apply the data grid palette.");
        if (paletteFrame.BorderTopBrush is not SolidColorBrush { Color: var accent } || accent != new Color(56, 220, 236) ||
            paletteFrame.BorderBrush is not SolidColorBrush { Color: var outline } || outline != new Color(51, 72, 89) ||
            paletteFrame.BorderLeftBrush != null || paletteFrame.BorderThickness != new Thickness(1, 2, 1, 1))
            throw new InvalidOperationException("The packaged HTML did not resolve the per-side border brush or its fallback.");
        VerifyPaletteColumns();
        captions.CurrentTab = 0;

        DrawAndVerify(320, Color.Red);
        ui.ViewportSize = new Vector2(200, 180);
        view.Size = ui.ViewportSize;
        ui.InputModality = InputModality.Gamepad;
        ui.SetFocus(view._level);
        ui.InjectKeyPress(Keys.Enter);
        ui.InjectKeyRelease(Keys.Enter);
        ui.Layout();
        if (image.GlobalPosition.X != canvas.GlobalPosition.X || image.Bounds.Top <= canvas.Bounds.Top || grid.RowGap != 4 || canvas.Bounds.Height != 42 ||
            view._level.Text != "High" || ui.FocusedControl != view._level)
            throw new InvalidOperationException($"The shipped compact layout or bound input event failed: canvas {canvas.Bounds}, SVG {image.Bounds}, row gap {grid.RowGap}, level {view._level.Text}.");
        if (caption.CssLineHeight != XamlValueConverter.ParseCssLineHeight("18px"))
            throw new InvalidOperationException("The shipped stylesheet did not apply the compact pixel line height.");
        if (captionViewport.Background is not SolidColorBrush { Color: var color } || color != Color.Transparent)
            throw new InvalidOperationException("The compact stylesheet did not override the viewport gradient.");
        DrawAndVerify(200, Active);
        captions.CurrentTab = 1;
        VerifyPaletteColumns();
        captions.CurrentTab = 0;
        VerifyResourceRecovery();
        Console.WriteLine("Compiled HTML, responsive layout, fixed table columns, linked text style, Canvas 2D, input, ThorVG pixels and device reset verified.");
        MeasureRedraw();

        void VerifyPaletteColumns()
        {
            ui.Layout();
            ui.Layout();
            var firstHeader = paletteTable.GetColumnHeader(0).VisualBounds;
            var nextHeader = paletteTable.GetColumnHeader(1).VisualBounds;
            var firstCell = paletteTable.GetCell(0, 0);
            var nextCell = paletteTable.GetCell(0, 1);
            var widths = firstHeader.Width + nextHeader.Width;
            if (!paletteTable.UseFixedColumnLayout || widths <= 0 ||
                MathF.Abs(firstHeader.Width - widths * 0.25f) > 1 ||
                firstHeader.Left != firstCell.VisualBounds.Left || firstHeader.Width != firstCell.VisualBounds.Width ||
                nextHeader.Left != nextCell.VisualBounds.Left || nextHeader.Width != nextCell.VisualBounds.Width ||
                !nextCell.ClipToBounds)
                throw new InvalidOperationException(
                    $"The shipped fixed table did not align its header and cells. " +
                    $"Fixed {paletteTable.UseFixedColumnLayout}, table {paletteTable.Bounds}, viewport {paletteTable.Viewport}, " +
                    $"headers {firstHeader}, {nextHeader}, cells {firstCell.VisualBounds}, {nextCell.VisualBounds}, clip {nextCell.ClipToBounds}.");
        }

        void VerifyResourceRecovery()
        {
            var svgUploads = ui.SvgRasterDiagnostics.Uploads;
            var glyphUploads = ui.DynamicGlyphDiagnostics.Uploads;
            var resetObserved = false;
            device.DeviceReset += OnDeviceReset;
            try
            {
                graphics.PreferredBackBufferWidth += 16;
                graphics.ApplyChanges();
            }
            finally { device.DeviceReset -= OnDeviceReset; }

            if (!resetObserved || !ReferenceEquals(device, graphics.GraphicsDevice))
                throw new InvalidOperationException("The graphics resize did not reset the existing device.");
            DrawAndVerify(200, Active);
            if (svgUploads == 0 || ui.SvgRasterDiagnostics.Uploads <= svgUploads ||
                glyphUploads == 0 || ui.DynamicGlyphDiagnostics.Uploads <= glyphUploads ||
                ui.FocusedControl != view._level)
                throw new InvalidOperationException("Device reset did not restore cached SVGs, DynamicText and the focused control.");

            void OnDeviceReset(object? sender, EventArgs args) => resetObserved = true;
        }

        void MeasureRedraw()
        {
            using var target = new RenderTarget2D(device, 200, 180, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            device.SetRenderTarget(target);
            try
            {
                const int frames = 60;
                ui.Draw(device);
                var start = Stopwatch.GetTimestamp();
                var bytes = GC.GetAllocatedBytesForCurrentThread();
                for (var frame = 0; frame < frames; frame++)
                {
                    view._active = !view._active;
                    ui.Draw(device);
                }
                var allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
                var elapsed = Stopwatch.GetElapsedTime(start);
                Console.WriteLine(FormattableString.Invariant(
                    $"web redraw CPU {elapsed.TotalMilliseconds / frames:F3} ms/frame, {allocated / frames} managed bytes/frame"));
            }
            finally { device.SetRenderTarget(null); }
        }

        void DrawAndVerify(int width, Color expected)
        {
            using var target = new RenderTarget2D(device, width, 180, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            var pixels = new Color[width * 180];
            var canvasProbe = canvas.Bounds.Location + new Point(10, 10);
            var edgeProbe = canvas.Bounds.Location + new Point(4, 10);
            var blueprintInk = new Color(22, 74, 119);
            var visibleCanvas = Rectangle.Intersect(canvas.Bounds, new Rectangle(0, 0, target.Width, target.Height));
            var expectedBackingSize = new Point(visibleCanvas.Width * 2, visibleCanvas.Height * 2);
            canvasBackingSize = Point.Zero;
            for (var attempt = 0; attempt < 10; attempt++)
            {
                device.SetRenderTarget(target);
                try
                {
                    device.Clear(Color.Transparent);
                    ui.Draw(device);
                }
                finally { device.SetRenderTarget(null); }
                target.GetData(pixels);
                var edgeCoverage = pixels[edgeProbe.Y * width + edgeProbe.X].A;
                if (pixels[canvasProbe.Y * width + canvasProbe.X] == expected && edgeCoverage is >= 120 and <= 136 && pixels.Contains(blueprintInk))
                {
                    if (canvasBackingSize != expectedBackingSize)
                        throw new InvalidOperationException($"Expected Canvas backing {expectedBackingSize}, got {canvasBackingSize}.");
                    return;
                }
            }
            throw new InvalidOperationException($"Expected {expected} in the Canvas, got {pixels[canvasProbe.Y * width + canvasProbe.X]}. " +
                $"Canvas edge alpha {pixels[edgeProbe.Y * width + edgeProbe.X].A}. " +
                $"Expected SVG color present: {pixels.Contains(blueprintInk)}. Canvas {canvas.Bounds}, SVG {image.Bounds}.");
        }
    }
}
