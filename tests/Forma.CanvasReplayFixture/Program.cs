// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Text.Json;
using Forma;
using Forma.Xaml;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

if (args is ["--validate-gradient-stops", var gradientFixture])
{
    using var definition = JsonDocument.Parse(File.ReadAllText(gradientFixture));
    var count = 0;
    foreach (var sample in definition.RootElement.GetProperty("cases").EnumerateArray())
    {
        foreach (var operation in SampleCommands(definition.RootElement, sample).EnumerateArray())
        {
            if (operation.GetProperty("op").GetString() != "fillHorizontalGradientRect") continue;
            _ = GradientRect(operation);
            count++;
        }
    }
    Console.WriteLine($"Validated stop insertion and rejection for {count} gradient rectangles.");
    return;
}

if (args.Length != 3)
    throw new ArgumentException("Expected the command fixture path, output directory and runtime label.");

var (commandFile, outputDirectory, runtime) = (args[0], args[1], args[2]);
Directory.CreateDirectory(outputDirectory);
using var json = JsonDocument.Parse(File.ReadAllText(commandFile));
var fixture = json.RootElement;
var viewport = Vector(fixture.GetProperty("viewport"));
var origin = Vector(fixture.GetProperty("origin"));
var canvasSize = Vector(fixture.GetProperty("canvas"));
using var textFace = fixture.TryGetProperty("font", out var fontData)
    ? UIFontFace.FromMemory(Convert.FromBase64String(File.ReadAllText(
        Path.Combine(Path.GetDirectoryName(Path.GetFullPath(commandFile))!, fontData.GetProperty("file").GetString()!))))
    : null;
var textFont = textFace is null ? null : new DynamicUIFont(textFace, fontData.GetProperty("size").GetSingle(), UIFontHinting.None);
var textLayout = new TextLayoutEngine();
var paths = fixture.GetProperty("paths").EnumerateObject().ToDictionary(entry => entry.Name, entry =>
{
    var path = ReadPath(entry.Value);
    path.Freeze();
    return path;
});

using var game = new Game();
_ = new GraphicsDeviceManager(game) { GraphicsProfile = GraphicsProfile.HiDef };
((IGraphicsDeviceManager)game.Services.GetService(typeof(IGraphicsDeviceManager))).CreateDevice();
var device = game.GraphicsDevice;
using var bitmap = fixture.TryGetProperty("bitmap", out var bitmapData)
    ? new Texture2D(device, bitmapData.GetProperty("width").GetInt32(), bitmapData.GetProperty("height").GetInt32())
    : null;
if (bitmap != null)
    bitmap.SetData(BitmapPixels(bitmapData, bitmap.Width * bitmap.Height));
foreach (var sample in fixture.GetProperty("cases").EnumerateArray())
{
    var commands = SampleCommands(fixture, sample);
    var replay = new CanvasCommandList(commands.EnumerateArray().Select(operation => Parse(operation, sample)).ToArray());
    using var ui = new UIContext { ViewportSize = viewport };
    var view = new Probe.ReplayView(replay) { Position = origin, Size = canvasSize };
    ui.Add(view);
    ui.Layout();
    using var target = new RenderTarget2D(device, (int)viewport.X, (int)viewport.Y, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
    device.SetRenderTarget(target);
    try
    {
        device.Clear(new Color(16, 32, 50));
        ui.Draw(device);
    }
    finally { device.SetRenderTarget(null); }
    var id = sample.GetProperty("id").GetString();
    using var stream = File.Create(Path.Combine(outputDirectory, $"{runtime}-{id}.png"));
    target.SaveAsPng(stream, (int)viewport.X, (int)viewport.Y);
    Console.WriteLine($"{runtime} replay {id} {view.CanvasBounds}");
}

static JsonElement SampleCommands(JsonElement fixture, JsonElement sample) =>
    sample.TryGetProperty("commands", out var commands) ? commands : fixture.GetProperty("commands");

CanvasCommand Parse(JsonElement operation, JsonElement sample)
{
    var name = operation.GetProperty("op").GetString();
    return name switch
    {
        "save" => new CanvasCommand.Save(),
        "restore" => new CanvasCommand.Restore(),
        "setTransform" => new CanvasCommand.SetTransform(Transform(operation.GetProperty("matrix"), sample)),
        "transform" => new CanvasCommand.TransformBy(Transform(operation.GetProperty("matrix"), sample)),
        "clip" => new CanvasCommand.Clip(ResolvePath(operation), Rule(operation)),
        "fill" => new CanvasCommand.FillPath(ResolvePath(operation), Brush(operation), Rule(operation)),
        "fillPathDestinationOut" => new CanvasCommand.FillPathDestinationOut(
            ResolvePath(operation), operation.GetProperty("alpha").GetByte(), Rule(operation)),
        "fillText" => TextLine(operation),
        "fillOpaqueRectWithHardShadow" => new CanvasCommand.FillOpaqueRectWithHardShadow(
            Rect(operation.GetProperty("rect")), XamlValueConverter.ParseColor(operation.GetProperty("color").GetString()),
            XamlValueConverter.ParseColor(operation.GetProperty("shadowColor").GetString()), Vector(operation.GetProperty("shadowOffset"))),
        "clearRect" => ClearRect(operation.GetProperty("rect")),
        "fillHorizontalGradientRect" => GradientRect(operation),
        "drawImage" => operation.GetProperty("sampling").GetString() == "nearest"
            ? new CanvasCommand.DrawBitmapNearest(bitmap ?? throw new InvalidDataException("drawImage needs a fixture bitmap."),
                Rect(operation.GetProperty("source")), Rect(operation.GetProperty("destination")))
            : throw new InvalidDataException("The drawImage fixture requires explicit nearest sampling."),
        "stroke" => new CanvasCommand.StrokePath(ResolvePath(operation), Brush(operation), operation.GetProperty("width").GetSingle(), Stroke(operation)),
        _ => throw new InvalidDataException($"Unknown Canvas command '{name}'."),
    };
}

CanvasCommand.FillTextLine TextLine(JsonElement operation)
{
    var font = textFont ?? throw new InvalidDataException("fillText needs a pinned fixture face.");
    var layout = textLayout.Layout(font, operation.GetProperty("text").GetString()!,
        new TextLayoutOptions(direction: TextDirection.LeftToRight));
    var alignment = operation.GetProperty("align").GetString() switch
    {
        "left" => HorizontalAlignment.Left,
        "center" => HorizontalAlignment.Center,
        "right" => HorizontalAlignment.Right,
        _ => throw new InvalidDataException("Unsupported fillText alignment."),
    };
    var baseline = operation.GetProperty("baseline").GetString() switch
    {
        "top" => CanvasTextBaseline.Top,
        "alphabetic" => CanvasTextBaseline.Alphabetic,
        _ => throw new InvalidDataException("Unsupported fillText baseline."),
    };
    return new CanvasCommand.FillTextLine(layout, Vector(operation.GetProperty("position")),
        XamlValueConverter.ParseColor(operation.GetProperty("color").GetString()), alignment, baseline);
}

DrawingPath ResolvePath(JsonElement operation) => paths[operation.GetProperty("path").GetString()!];
static DrawingPath ReadPath(JsonElement definition)
{
    if (definition.ValueKind == JsonValueKind.String) return DrawingPath.Parse(definition.GetString());
    var path = new DrawingPath();
    foreach (var segment in definition.EnumerateArray())
    {
        var args = segment.GetProperty("args");
        switch (segment.GetProperty("op").GetString())
        {
            case "moveTo": path.MoveTo(Vector(args)); break;
            case "lineTo": path.LineTo(Vector(args)); break;
            case "closePath": path.Close(); break;
            case "arc":
                path.Arc(Vector(args), args[2].GetSingle(), args[3].GetDouble(), args[4].GetDouble(), args[5].GetBoolean());
                break;
            case "ellipse":
                path.Ellipse(Vector(args), new Vector2(args[2].GetSingle(), args[3].GetSingle()), args[4].GetDouble(),
                    args[5].GetDouble(), args[6].GetDouble(), args[7].GetBoolean());
                break;
            default: throw new InvalidDataException("Unsupported Canvas path segment.");
        }
    }
    return path;
}

static SolidColorBrush Brush(JsonElement operation) => new SolidColorBrush(XamlValueConverter.ParseColor(operation.GetProperty("color").GetString()));
static FillRule Rule(JsonElement operation) => operation.TryGetProperty("rule", out var value) && value.GetString() == "evenodd"
    ? FillRule.EvenOdd : FillRule.NonZero;

static CanvasCommand.ClearRect ClearRect(JsonElement rect)
    => new(rect[0].GetSingle(), rect[1].GetSingle(), rect[2].GetSingle(), rect[3].GetSingle());

static CanvasCommand.FillHorizontalGradientRect GradientRect(JsonElement operation)
{
    var bounds = Rect(operation.GetProperty("rect"));
    var stops = new List<GradientStop>();
    foreach (var stop in operation.GetProperty("stops").EnumerateArray())
    {
        var offset = stop[0].ValueKind == JsonValueKind.Number ? stop[0].GetSingle() : stop[0].GetString() switch
        {
            "NaN" => float.NaN,
            "Infinity" => float.PositiveInfinity,
            "-Infinity" => float.NegativeInfinity,
            _ => throw new InvalidDataException("Expected a numeric stop offset or a named nonfinite control."),
        };
        var color = XamlValueConverter.ParseColor(stop[1].GetString());
        if (stop.GetArrayLength() == 2)
        {
            stops.Add(new GradientStop(offset, color));
            continue;
        }
        try { _ = new GradientStop(offset, color); }
        catch (ArgumentOutOfRangeException error) when (error.ParamName == "offset") { continue; }
        throw new InvalidDataException($"The invalid gradient stop offset {stop[0]} was accepted.");
    }
    return new CanvasCommand.FillHorizontalGradientRect(bounds, stops);
}

static Color[] BitmapPixels(JsonElement bitmap, int count)
{
    var rgba = bitmap.GetProperty("rgba");
    if (rgba.GetArrayLength() != count * 4) throw new InvalidDataException("Incorrect RGBA length for fixture bitmap.");
    var pixels = new Color[count];
    for (var i = 0; i < pixels.Length; i++)
    {
        var offset = i * 4;
        pixels[i] = new Color(rgba[offset].GetByte(), rgba[offset + 1].GetByte(), rgba[offset + 2].GetByte(), rgba[offset + 3].GetByte());
    }
    return pixels;
}

static StrokeStyle Stroke(JsonElement operation)
{
    var cap = operation.GetProperty("cap").GetString() switch
    {
        "butt" => StrokeLineCap.Butt,
        "round" => StrokeLineCap.Round,
        "square" => StrokeLineCap.Square,
        var unknown => throw new InvalidDataException($"Unknown line cap '{unknown}'."),
    };
    return new StrokeStyle
    {
        StartLineCap = cap,
        EndLineCap = cap,
        LineJoin = operation.GetProperty("join").GetString() switch
        {
            "miter" => StrokeLineJoin.Miter,
            "round" => StrokeLineJoin.Round,
            "bevel" => StrokeLineJoin.Bevel,
            var unknown => throw new InvalidDataException($"Unknown line join '{unknown}'."),
        },
        MiterLimit = operation.TryGetProperty("miterLimit", out var miterLimit) ? miterLimit.GetSingle() : 10,
    };
}

static Matrix Transform(JsonElement source, JsonElement sample)
{
    var input = source.ValueKind == JsonValueKind.String ? sample.GetProperty("matrix") : source;
    var values = input.EnumerateArray().Select(value => value.GetSingle()).ToArray();
    var matrix = Matrix.Identity;
    (matrix.M11, matrix.M12, matrix.M21, matrix.M22, matrix.M41, matrix.M42)
        = (values[0], values[1], values[2], values[3], values[4], values[5]);
    return matrix;
}
static Vector2 Vector(JsonElement source) => new Vector2(source[0].GetSingle(), source[1].GetSingle());
static Rectangle Rect(JsonElement source) => new Rectangle(source[0].GetInt32(), source[1].GetInt32(), source[2].GetInt32(), source[3].GetInt32());

namespace Probe
{
    public sealed class ReplayView : Container
    {
        private readonly CanvasCommandList _commands;
        private readonly CanvasView _canvas;

        public ReplayView(CanvasCommandList commands)
        {
            _commands = commands;
            FormaXamlLoader.Load(this);
            _canvas = NameScope.GetNameScope(this).Find<CanvasView>("Sample");
        }

        public Rectangle CanvasBounds => _canvas.Bounds;
        protected override void ArrangeChildren() => FitChildInRect(Children[0], Vector2.Zero, Size, rtl: false);
        private void RenderStroke(object sender, CanvasDrawEventArgs frame) => _commands.Replay(frame.Drawing, frame.Origin);
    }
}
