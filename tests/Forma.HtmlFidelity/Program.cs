// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Forma;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Graphics;

if (args.Length is < 8 or > 9)
    throw new ArgumentException("Expected document, asset directory, output PNG, report JSON, width, height, input mode, speed, and optional mutation.");

var document = JsonSerializer.Deserialize(File.ReadAllBytes(args[0]), Protocol.Default.Document)!;
var data = JsonSerializer.Deserialize(File.ReadAllBytes(Path.Combine(args[1], "sample.json")), Protocol.Default.FixtureData)!;
var width = int.Parse(args[4], CultureInfo.InvariantCulture);
var height = int.Parse(args[5], CultureInfo.InvariantCulture);
var mode = args[6];
var speed = int.Parse(args[7], CultureInfo.InvariantCulture);
var mutation = args.Length == 9 ? args[8] : "";
document.Root.Attributes["data-mode"] = mode;
document = document with { Root = Bind(document.Root, data, speed) };

using var fonts = new FontCache(document, args[1], mutation == "fallback-font");
using var focusContext = new UIContext { ViewportSize = new Vector2(width, height) };
var initial = new Layout(document, width, height, null, fonts, mutation).Create();
foreach (var box in Descendants(initial).Where(box => box.Element.Tag == "button"))
{
    focusContext.Add(new Button
    {
        Name = box.Element.Id!,
        Position = new Vector2(box.Bounds.Left, box.Bounds.Top),
        Size = new Vector2(box.Bounds.Width, box.Bounds.Height),
    });
}
focusContext.Layout();
if (mode == "controller")
{
    focusContext.InjectKeyPress(Keys.Tab);
    focusContext.InjectKeyRelease(Keys.Tab);
    focusContext.InjectKeyPress(Keys.Tab);
    focusContext.InjectKeyRelease(Keys.Tab);
    focusContext.InputModality = InputModality.Gamepad;
}
var focus = focusContext.FocusedControl?.Name;
var layout = focus == null ? initial : new Layout(document, width, height, focus, fonts, mutation).Create();
var boxes = Descendants(layout).Where(box => box.Element.Id != null).ToDictionary(box => box.Element.Id!);

#if FIDELITY_THORVG
var thorvg = SvgThorvgBackendDefaults.Verify();
if (!thorvg.IsAvailable || thorvg.LinkMode != SvgBackendLinkMode.Static)
    throw new InvalidOperationException(thorvg.Diagnostic);
var backend = thorvg.BackendId + " " + thorvg.Version;
var linkMode = thorvg.LinkMode.ToString();
#else
var backend = "Forma vectors";
string? linkMode = null;
#endif
using var game = new Game();
using var graphicsManager = new GraphicsDeviceManager(game) { GraphicsProfile = GraphicsProfile.HiDef };
((IGraphicsDeviceManager)graphicsManager).CreateDevice();
using var capture = new FrameCapture(game.GraphicsDevice, width, height);
var drawSpeed = speed;
var painter = new Painter(fonts, (element, canvas) => Fixtures.Draw(element, canvas, data, drawSpeed, mutation != "missing-glow"));
var drawTarget = boxes.GetValueOrDefault("speed-dial") ?? boxes["blueprint"];
using var benchUi = capture.CreateContext(painter.CreateCanvas(drawTarget, Vector2.Zero));
painter.PrepareCanvases(drawSpeed);
for (var i = 0; i < 8; i++) capture.Draw(benchUi);
var initialRasters = benchUi.SvgRasterDiagnostics.Rasterizations;

var stopwatch = new Stopwatch();
const int repetitions = 60;
var initialAllocation = GC.GetAllocatedBytesForCurrentThread();
stopwatch.Start();
for (var i = 0; i < repetitions; i++)
{
    if (drawTarget.Element.Id == "speed-dial") drawSpeed = i % (data.MaximumSpeed + 1);
    painter.PrepareCanvases(drawSpeed);
    capture.Draw(benchUi);
}
stopwatch.Stop();
var allocations = GC.GetAllocatedBytesForCurrentThread() - initialAllocation;

drawSpeed = speed;
using var ui = capture.CreateContext(painter.Create(layout, Vector2.Zero));
painter.PrepareCanvases(drawSpeed);
for (var i = 0; i < 4; i++) capture.Draw(ui);
capture.Save(args[2]);
if (drawTarget.Element.Id == "speed-dial")
{
    using var backgroundFile = File.OpenRead(Path.Combine(args[1], "assets", "race-frame.png"));
    using var backdrop = Texture2D.FromStream(game.GraphicsDevice, backgroundFile);
    capture.Draw(ui, backdrop);
    capture.Save(Path.Combine(Path.GetDirectoryName(args[2])!, "forma-composited.png"));
}
var report = new FrameReport(focus, boxes.ToDictionary(pair => pair.Key, pair =>
{
    var box = pair.Value;
    var font = box.Lines.Length > 0 ? fonts.Get(box.Style) : null;
    return new BoxReport([box.Bounds.Left, box.Bounds.Top, box.Bounds.Width, box.Bounds.Height], box.Lines,
        font?.Face.FamilyName, font?.Size ?? 0, box.Style.Get("background-color", "transparent"));
}), stopwatch.Elapsed.TotalMilliseconds / repetitions, allocations / repetitions, backend, linkMode,
    benchUi.SvgRasterDiagnostics.Rasterizations - initialRasters);
File.WriteAllBytes(args[3], JsonSerializer.SerializeToUtf8Bytes(report, Protocol.Default.FrameReport));

static Element Bind(Element node, FixtureData data, int speed) => node.Id switch
{
    "speed" => node with { Text = speed.ToString(CultureInfo.InvariantCulture) },
    "selected" or "map-name" => node with { Text = data.Map.Name },
    "dimensions" => node with { Text = FormattableString.Invariant($"{data.Map.Width} × {data.Map.Height}") },
    _ => node with { Children = node.Children.Select(child => Bind(child, data, speed)).ToArray() },
};

static IEnumerable<Box> Descendants(Box root)
{
    yield return root;
    foreach (var child in root.Children)
        foreach (var descendant in Descendants(child)) yield return descendant;
}
