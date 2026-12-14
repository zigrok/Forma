// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Collections.Generic;
using System.Reflection;
using Forma;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using NUnit.Framework;

namespace Forma.RenderTests
{
    [NonParallelizable]
    [Platform(Exclude = "MacOsX", Reason = "SDL graphics-device creation must run on the macOS main thread; compilation remains validated here.")]
    internal sealed class UIRenderTest : GraphicsDeviceTestFixtureBase
    {
        [Test]
        public void DifferentlySizedAntialiasedCanvasesReuseTargetsAcrossFrames()
        {
            using var host = new RenderTarget2D(gd, 120, 66, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            var firstTargets = new List<RenderTarget2D>();
            var secondTargets = new List<RenderTarget2D>();
            var first = new CanvasView { Position = new Vector2(4, 4), Size = new Vector2(24, 16), Antialias = true };
            var second = new CanvasView { Position = new Vector2(32, 4), Size = new Vector2(36, 20), Antialias = true };
            var root = new Control { Size = new Vector2(80, 44) };
            root.AddChild(first);
            root.AddChild(second);
            var shape = DrawingPath.Parse("M0 0 H1 V1 H0 Z");
            var paint = true;
            first.Rendering += (_, frame) => Observe(frame, firstTargets, Color.Lime);
            second.Rendering += (_, frame) => Observe(frame, secondTargets, Color.Yellow);
            var pixels = new Color[host.Width * host.Height];

            using (var ui = new UIContext { DisplayScale = 1.5f, ViewportSize = root.Size })
            {
                ui.Add(root);
                for (var frame = 0; frame < 4; frame++)
                {
                    paint = frame % 2 == 0;
                    DrawFrame(ui);
                    Assert.That(pixels[8 * host.Width + 8], Is.EqualTo(paint ? Color.Lime : Color.Blue));
                    Assert.That(pixels[8 * host.Width + 50], Is.EqualTo(paint ? Color.Yellow : Color.Blue));
                }

                var distinct = new HashSet<RenderTarget2D>(firstTargets, ReferenceEqualityComparer.Instance);
                distinct.UnionWith(secondTargets);
                TestContext.Out.WriteLine($"Frames: 4; canvas callbacks: {firstTargets.Count + secondTargets.Count}; distinct capture targets: {distinct.Count}.");
                Assert.Multiple(() =>
                {
                    Assert.That(firstTargets, Has.Count.EqualTo(4));
                    Assert.That(secondTargets, Has.Count.EqualTo(4));
                    Assert.That((firstTargets[0].Width, firstTargets[0].Height), Is.EqualTo((72, 48)));
                    Assert.That((secondTargets[0].Width, secondTargets[0].Height), Is.EqualTo((108, 60)));
                    Assert.That(distinct, Has.Count.EqualTo(2));
                });

                first.Size = new Vector2(28, 18);
                DrawFrame(ui);
                Assert.That(firstTargets[0].IsDisposed, Is.True);
                Assert.That((firstTargets[4].Width, firstTargets[4].Height), Is.EqualTo((84, 54)));
                Assert.That(secondTargets[4], Is.SameAs(secondTargets[0]));
                Assert.That(firstTargets[4].IsDisposed, Is.False);
                Assert.That(secondTargets[0].IsDisposed, Is.False);
            }

            Assert.That(firstTargets[4].IsDisposed, Is.True);
            Assert.That(secondTargets[0].IsDisposed, Is.True);

            void Observe(CanvasDrawEventArgs frame, List<RenderTarget2D> targets, Color color)
            {
                var bindings = gd.GetRenderTargets();
                Assert.That(bindings, Has.Length.EqualTo(1));
                var capture = (RenderTarget2D)bindings[0].RenderTarget;
                Assert.That(capture, Is.Not.SameAs(host));
                targets.Add(capture);
                if (!paint) return;
                var transform = Matrix.CreateScale(frame.Size.X, frame.Size.Y, 1) *
                    Matrix.CreateTranslation(frame.Origin.X, frame.Origin.Y, 0);
                frame.Drawing.FillPath(shape, color, transform);
            }

            void DrawFrame(UIContext ui)
            {
                gd.SetRenderTarget(host);
                try
                {
                    gd.Clear(Color.Blue);
                    ui.Draw(gd);
                }
                finally { gd.SetRenderTarget(null); }
                host.GetData(pixels);
            }
        }

        [Test]
        public void RoundedOutlinePaintsOutsideTheControlsUnchangedHitBounds()
        {
            using var target = new RenderTarget2D(gd, 80, 60, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            using var context = new UIContext { ViewportSize = new Vector2(80, 60) };
            var accent = new Color(36, 212, 255);
            var fill = new Color(16, 32, 50);
            var control = new Border
            {
                Position = new Vector2(15, 15),
                Size = new Vector2(48, 28),
                CornerRadius = new CornerRadius(5),
                Background = new SolidColorBrush(fill),
                OutlineWidth = 2,
                OutlineOffset = 3,
                OutlineBrush = new SolidColorBrush(accent),
            };
            context.Add(control);
            context.Layout();
            gd.SetRenderTarget(target);
            try
            {
                gd.Clear(Color.Transparent);
                context.Draw(gd);
            }
            finally { gd.SetRenderTarget(null); }
            var pixels = new Color[target.Width * target.Height];
            target.GetData(pixels);
            Assert.Multiple(() =>
            {
                Assert.That(At(39, 10), Is.EqualTo(accent));
                Assert.That(At(39, 11), Is.EqualTo(accent));
                Assert.That(At(39, 12), Is.EqualTo(Color.Transparent));
                Assert.That(At(10, 10), Is.EqualTo(Color.Transparent), "The outline follows the rounded corners.");
                Assert.That(At(39, 25), Is.EqualTo(fill));
                Assert.That(control.Bounds, Is.EqualTo(new Rectangle(15, 15, 48, 28)));
                Assert.That(control.ContainsPoint(new Point(39, 10)), Is.False);
            });

            Color At(int x, int y) => pixels[y * target.Width + x];
        }

        [Test]
        public void CanvasReplayWithInsufficientCallerSlotsRejectsBeforePainting()
        {
            const int width = 40;
            const int height = 24;
            var rejected = new CanvasCommandList(
                new CanvasCommand.FillPath(DrawingPath.Parse("M2 2 H10 V10 H2 Z"), new SolidColorBrush(Color.Red)),
                new CanvasCommand.Save(), new CanvasCommand.Save(), new CanvasCommand.Restore(), new CanvasCommand.Restore());
            var accepted = new CanvasCommandList(
                new CanvasCommand.Save(),
                new CanvasCommand.FillPath(DrawingPath.Parse("M14 2 H22 V10 H14 Z"), new SolidColorBrush(Color.Lime)),
                new CanvasCommand.Restore());
            using var target = new RenderTarget2D(gd, width, height, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            using var context = new UIContext { ViewportSize = new Vector2(width, height) };
            var canvas = new CanvasView { Size = context.ViewportSize, Antialias = true };
            canvas.Rendering += (_, frame) =>
            {
                var callerDepth = DrawingContextLimits.MaximumStateDepth - 1;
                for (var level = 0; level < callerDepth; level++) frame.Drawing.Save();
                try
                {
                    Assert.Throws<InvalidOperationException>(() => rejected.Replay(frame.Drawing, frame.Origin));
                    Assert.Throws<ArgumentOutOfRangeException>(() => accepted.Replay(frame.Drawing, new Vector2(float.NaN, 0)));
                    accepted.Replay(frame.Drawing, frame.Origin);
                }
                finally
                {
                    for (var level = 0; level < callerDepth; level++) frame.Drawing.Restore();
                }
            };
            context.Add(canvas);
            context.Layout();
            gd.SetRenderTarget(target);
            try
            {
                gd.Clear(Color.Transparent);
                context.Draw(gd);
            }
            finally { gd.SetRenderTarget(null); }
            var pixels = new Color[width * height];
            target.GetData(pixels);
            Assert.Multiple(() =>
            {
                Assert.That(pixels[5 * width + 5], Is.EqualTo(Color.Transparent));
                Assert.That(pixels[5 * width + 17], Is.EqualTo(Color.Lime));
            });
        }

        [TestCase(1)]
        [TestCase(2)] // WPT save/restore clip.2 uses repeated clips in one saved state.
        public void CanvasReplayRestoresTransformAndClipBeforeLaterCommands(int clipCount)
        {
            const int width = 64;
            const int height = 48;
            var transform = Matrix.CreateScale(2, 1, 1) * Matrix.CreateTranslation(4, 3, 0);
            var callerMarker = DrawingPath.Parse("M45 20 H48 V25 H45 Z");
            var clip = DrawingPath.Parse("M1 1 H9 V9 H1 Z");
            var commands = new CanvasCommandList([
                new CanvasCommand.Save(),
                new CanvasCommand.SetTransform(transform),
                .. Enumerable.Repeat(new CanvasCommand.Clip(clip), clipCount),
                new CanvasCommand.FillPath(DrawingPath.Parse("M0 0 H14 V14 H0 Z"), new SolidColorBrush(Color.Red)),
                new CanvasCommand.Restore(),
                new CanvasCommand.Save(),
                new CanvasCommand.SetTransform(Matrix.CreateScale(0, 1, 1)),
                new CanvasCommand.Clip(clip),
                new CanvasCommand.SetTransform(Matrix.Identity),
                new CanvasCommand.FillPath(DrawingPath.Parse("M16 12 H22 V18 H16 Z"), new SolidColorBrush(Color.Magenta)),
                new CanvasCommand.Restore(),
                new CanvasCommand.FillPath(DrawingPath.Parse("M24 21 H32 V28 H24 Z"), new SolidColorBrush(Color.Lime)),
            ]);
            using var target = new RenderTarget2D(gd, width, height, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            using var context = new UIContext { ViewportSize = new Vector2(width, height) };
            var canvas = new CanvasView { Position = new Vector2(6, 4), Size = new Vector2(50, 30), Antialias = true };
            canvas.Rendering += (_, frame) =>
            {
                commands.Replay(frame.Drawing, frame.Origin);
                frame.Drawing.FillPath(callerMarker, Color.Blue, Matrix.CreateTranslation(frame.Origin.X, frame.Origin.Y, 0));
            };
            context.Add(canvas);
            context.Layout();
            gd.SetRenderTarget(target);
            try
            {
                gd.Clear(Color.Transparent);
                context.Draw(gd);
            }
            finally { gd.SetRenderTarget(null); }
            var pixels = new Color[width * height];
            target.GetData(pixels);
            Assert.Multiple(() =>
            {
                Assert.That(pixels[9 * width + 13], Is.EqualTo(Color.Red));
                Assert.That(pixels[9 * width + 11], Is.EqualTo(Color.Transparent));
                Assert.That(pixels[19 * width + 25], Is.EqualTo(Color.Magenta), "A singular clip leaves the previous clip in place.");
                Assert.That(pixels[28 * width + 34], Is.EqualTo(Color.Lime));
                Assert.That(pixels[26 * width + 52], Is.EqualTo(Color.Blue));
            });
        }

        [TestCase(false, 1, 4, 4)]
        [TestCase(true, 1, 4, 4)]
        [TestCase(false, 2, 4, 4)]
        [TestCase(true, 2, 2, 8)]
        [TestCase(false, -2, 4, 4)]
        [TestCase(true, -2, 2, 8)]
        [TestCase(false, 0, 0, 4)]
        [TestCase(true, 0, 0, 0)]
        public void CanvasStrokeCanTransformItsWidthInUserSpace(bool userSpace, int scaleX, int horizontal, int vertical)
        {
            const int width = 96;
            const int height = 48;
            var color = new Color(255, 91, 34);
            var brush = new SolidColorBrush(color);
            var path = DrawingPath.Parse("M8 10 H26 V30");
            var transform = scaleX == 1 ? Matrix.Identity :
                Matrix.CreateScale(scaleX, .5f, 1) * Matrix.CreateTranslation(scaleX < 0 ? 72 : 8, 8, 0);
            using var target = new RenderTarget2D(gd, width, height, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            using var context = new UIContext { ViewportSize = new Vector2(width, height) };
            var canvas = new CanvasView { Size = context.ViewportSize, Antialias = true };
            canvas.Rendering += (_, frame) =>
            {
                if (userSpace)
                    frame.Drawing.StrokePathInUserSpace(path, brush, canvas.Bounds, 4, transform);
                else
                    frame.Drawing.StrokePath(path, brush, canvas.Bounds, 4, transform);
            };
            context.Add(canvas);
            context.Layout();
            gd.SetRenderTarget(target);
            try
            {
                gd.Clear(Color.Transparent);
                context.Draw(gd);
            }
            finally { gd.SetRenderTarget(null); }

            var pixels = new Color[width * height];
            target.GetData(pixels);
            var horizontalX = scaleX switch { 0 => 20, 1 => 18, _ => 40 };
            var verticalY = scaleX == 1 ? 21 : 20;
            var measuredHorizontal = 0;
            var measuredVertical = 0;
            for (var y = 0; y < height; y++)
                if (pixels[y * width + horizontalX] == color) measuredHorizontal++;
            for (var x = 0; x < width; x++)
                if (pixels[verticalY * width + x] == color) measuredVertical++;
            Assert.Multiple(() =>
            {
                Assert.That(measuredHorizontal, Is.EqualTo(horizontal));
                Assert.That(measuredVertical, Is.EqualTo(vertical));
                if (userSpace && scaleX == 0) Assert.That(pixels, Is.All.EqualTo(Color.Transparent));
            });
        }

        [Test]
        public void RoundedBorderSideSectorsCoverTheEntireRingWithoutChangingStraightEdges()
        {
            const int width = 41;
            const int height = 27;
            using var target = new RenderTarget2D(gd, width, height, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            var fill = new Color(9, 21, 36);
            var edge = new Color(83, 103, 138);
            var accent = new Color(82, 230, 243);
            var widths = new Thickness(1, 2, 1, 1);
            var uniform = Paint(widths, null);
            var sameColor = Paint(widths, edge);
            var mixed = Paint(widths, accent);
            var equalWidths = Paint(new Thickness(1), null);
            var equalWidthsWithSide = Paint(new Thickness(1), edge);
            var absentTop = Paint(new Thickness(1, 0, 1, 1), null);
            var absentTopWithSide = Paint(new Thickness(1, 0, 1, 1), accent);

            Assert.Multiple(() =>
            {
                Assert.That(sameColor, Is.EqualTo(uniform), "An explicit side brush cannot leave holes in a uniformly colored ring.");
                Assert.That(equalWidthsWithSide, Is.EqualTo(equalWidths), "All equal-width sides cover the same corner shape.");
                Assert.That(absentTopWithSide, Is.EqualTo(absentTop), "A zero-width side leaves its rounded neighbors intact.");
                Assert.That(mixed[0], Is.EqualTo(Color.Transparent));
                Assert.That(mixed[2 * width + 2], Is.EqualTo(accent), "The corner ring continues inside the straight top strip.");
                Assert.That(mixed[width + 12], Is.EqualTo(accent), "The top owns the straight 2 px accent.");
                Assert.That(mixed[8 * width], Is.EqualTo(edge), "The left edge retains its own fallback brush.");
                Assert.That(mixed[8 * width + 8], Is.EqualTo(fill), "The interior is untouched.");
            });

            Color[] Paint(Thickness thickness, Color? top)
            {
                using var context = new UIContext { ViewportSize = new Vector2(width, height) };
                context.Add(new Border
                {
                    Size = new Vector2(width, height),
                    Background = new SolidColorBrush(fill),
                    BorderBrush = new SolidColorBrush(edge),
                    BorderTopBrush = top is { } color ? new SolidColorBrush(color) : null,
                    BorderThickness = thickness,
                    CornerRadius = new CornerRadius(6),
                });
                context.Layout();
                gd.SetRenderTarget(target);
                try
                {
                    gd.Clear(Color.Transparent);
                    context.Draw(gd);
                }
                finally { gd.SetRenderTarget(null); }

                var pixels = new Color[width * height];
                target.GetData(pixels);
                return pixels;
            }
        }

        [Test]
        public void DeepRoundedBordersWithVisibleOverflowPaintWithoutOffscreenClips()
        {
            using var target = new RenderTarget2D(gd, 48, 48, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            var fill = new Color(45, 156, 176);
            var leaf = new Color(248, 10, 36);
            var pixels = new Color[target.Width * target.Height];

            Render(6, clipRoundedContents: false);
            Assert.Multiple(() =>
            {
                Assert.That(At(1, 1), Is.EqualTo(leaf), "The child still paints in the outer corner.");
                Assert.That(At(34, 1), Is.EqualTo(Color.Transparent), "Rounded paint still leaves the opposite corner clear.");
                Assert.That(At(20, 20), Is.EqualTo(fill));
            });

            Render(1, clipRoundedContents: true);
            Assert.Multiple(() =>
            {
                Assert.That(At(1, 1), Is.EqualTo(Color.Transparent), "An opted-in clip still masks the child's corner.");
                Assert.That(At(9, 9), Is.EqualTo(leaf));
            });

            Color At(int x, int y) => pixels[y * target.Width + x];

            void Render(int depth, bool clipRoundedContents)
            {
                using var context = new UIContext { ViewportSize = new Vector2(target.Width, target.Height) };
                Control child = new ColorRect
                {
                    Color = leaf,
                    CustomMinimumSize = new Vector2(12, 12),
                    HorizontalSizeFlags = SizeFlags.ShrinkBegin,
                    VerticalSizeFlags = SizeFlags.ShrinkBegin,
                };
                for (var i = 0; i < depth; i++)
                {
                    var border = new Border
                    {
                        Size = new Vector2(36, 36),
                        CornerRadius = new CornerRadius(11),
                        Background = new SolidColorBrush(fill),
                        ClipRoundedContents = clipRoundedContents,
                    };
                    border.AddChild(child);
                    child = border;
                }
                context.Add(child);
                context.Layout();
                gd.SetRenderTarget(target);
                try
                {
                    gd.Clear(Color.Transparent);
                    context.Draw(gd);
                }
                finally { gd.SetRenderTarget(null); }
                target.GetData(pixels);
            }
        }

        [Test]
        public void ScrollbarColorsDrawTransparentTrackAndMoveTheThumb()
        {
            const int width = 80;
            const int height = 60;
            var track = new Color(18, 31, 43);
            var thumb = new Color(107, 107, 107);
            using var target = new RenderTarget2D(gd, width, height);
            using var context = new UIContext { ViewportSize = new Vector2(width, height) };
            var scroll = new ScrollContainer
            {
                Size = context.ViewportSize,
                HorizontalScrollMode = ScrollBarVisibility.Disabled,
                ShowVerticalStepButtons = false,
                ScrollBarColors = new ScrollBarColors(thumb, Color.Transparent),
                Background = new SolidColorBrush(track),
                Content = new Control { CustomMinimumSize = new Vector2(20, 100) },
            };
            context.Add(scroll);
            context.Layout();

            var pixels = new Color[width * height];
            Render();
            const int gutterCenter = width - 7;
            Assert.Multiple(() =>
            {
                Assert.That(pixels[10 * width + gutterCenter], Is.EqualTo(thumb));
                Assert.That(pixels[10 * width + width - 1], Is.EqualTo(track));
                Assert.That(pixels[50 * width + gutterCenter], Is.EqualTo(track));
            });

            scroll.ScrollTo(scroll.MaxScrollOffset);
            context.Layout();
            Render();
            Assert.Multiple(() =>
            {
                Assert.That(pixels[10 * width + gutterCenter], Is.EqualTo(track));
                Assert.That(pixels[50 * width + gutterCenter], Is.EqualTo(thumb));
            });

            void Render()
            {
                gd.SetRenderTarget(target);
                try
                {
                    gd.Clear(Color.Transparent);
                    context.Draw(gd);
                }
                finally { gd.SetRenderTarget(null); }
                target.GetData(pixels);
            }
        }

        [Test]
        public void StandardButtonColorPaintsNativeAndTemplatedTextThroughDisabledState()
        {
            const int width = 184;
            const int height = 54;
            using var target = new RenderTarget2D(gd, width, height, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            using var context = new UIContext { ViewportSize = new Vector2(width, height) };
            using var face = UIFontFace.FromProjectFile(TestContext.CurrentContext.TestDirectory, "Fonts/Inter_Regular.ttf");
            var font = new DynamicUIFont(face, 20, UIFontHinting.None);
            context.Theme.FontFamily = new UIFontFamily(new[] { font });
            var defaultInk = new Color(41, 177, 222);
            var disabledInk = new Color(118, 113, 121);
            var enabledInk = new Color(89, 232, 95);
            var authoredDisabledInk = new Color(255, 119, 119);
            var captionInk = new Color(255, 231, 143);
            context.Theme.TextColor = defaultInk;
            context.Theme.DisabledTextColor = disabledInk;
            var plain = new Button
            {
                Text = "Paint",
                UIFont = font,
                Flat = true,
                Position = new Vector2(4, 6),
                Size = new Vector2(80, 40),
            };
            var caption = new Label
            {
                Text = "Paint",
                UIFont = font,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };
            var custom = new Button
            {
                Text = "Paint",
                Position = new Vector2(100, 6),
                Size = new Vector2(80, 40),
                Template = new ControlTemplate(typeof(Button), _ => caption),
            };
            context.Add(plain);
            context.Add(custom);
            context.Layout();
            var plainBounds = plain.Bounds;
            var customBounds = custom.Bounds;

            DrawAndCheck(defaultInk, defaultInk);
            plain.CssTextColor = enabledInk;
            custom.CssTextColor = enabledInk;
            DrawAndCheck(enabledInk, enabledInk);
            plain.Enabled = false;
            custom.Enabled = false;
            caption.Enabled = false;
            plain.CssTextColor = authoredDisabledInk;
            custom.CssTextColor = authoredDisabledInk;
            DrawAndCheck(authoredDisabledInk, authoredDisabledInk);
            caption.FontColor = captionInk;
            DrawAndCheck(authoredDisabledInk, captionInk);
            plain.CssTextColor = null;
            custom.CssTextColor = null;
            DrawAndCheck(disabledInk, disabledInk);
            Assert.That(plain.Bounds, Is.EqualTo(plainBounds));
            Assert.That(custom.Bounds, Is.EqualTo(customBounds));

            void DrawAndCheck(Color expectedPlain, Color expectedCustom)
            {
                gd.SetRenderTarget(target);
                try
                {
                    gd.Clear(Color.Transparent);
                    context.Draw(gd);
                }
                finally { gd.SetRenderTarget(null); }
                var pixels = new Color[width * height];
                target.GetData(pixels);
                var plainPixels = 0;
                var customPixels = 0;
                for (var y = 0; y < height; y++)
                    for (var x = 0; x < width; x++)
                    {
                        var pixel = pixels[y * width + x];
                        if (x < width / 2 && IsGlyphColor(pixel, expectedPlain)) plainPixels++;
                        if (x >= width / 2 && IsGlyphColor(pixel, expectedCustom)) customPixels++;
                    }
                Assert.Multiple(() =>
                {
                    Assert.That(plainPixels, Is.GreaterThan(0), $"Native text uses {expectedPlain}.");
                    Assert.That(customPixels, Is.GreaterThan(0), $"Templated caption uses {expectedCustom}.");
                });
            }

            static bool IsGlyphColor(Color pixel, Color ink) => pixel.A >= 128 &&
                System.Math.Abs(pixel.R - ink.R * pixel.A / 255f) <= 2 &&
                System.Math.Abs(pixel.G - ink.G * pixel.A / 255f) <= 2 &&
                System.Math.Abs(pixel.B - ink.B * pixel.A / 255f) <= 2;
        }

        [Test]
        public void RangeAccentFollowsKeyboardValueAndMirrorsInRtl()
        {
            using var target = new RenderTarget2D(gd, 100, 24, false, SurfaceFormat.Color, DepthFormat.None);
            using var context = new UIContext { ViewportSize = new Vector2(100, 24) };
            var accent = new Color(69, 202, 221);
            var slider = new HSlider { Size = context.ViewportSize, AccentColor = accent, Value = 25 };
            context.Add(slider);
            context.Layout();

            var initial = Draw();
            Assert.Multiple(() =>
            {
                Assert.That(At(initial, 18, 12), Is.EqualTo(accent));
                Assert.That(At(initial, 70, 12), Is.Not.EqualTo(accent));
                Assert.That(At(initial, 29, 7), Is.EqualTo(accent));
            });
            context.SetFocus(slider);
            context.InjectKeyPress(Keys.End);
            context.InjectKeyRelease(Keys.End);
            var updated = Draw();
            Assert.Multiple(() =>
            {
                Assert.That(slider.Value, Is.EqualTo(slider.MaxValue));
                Assert.That(At(updated, 70, 12), Is.EqualTo(accent));
                Assert.That(At(updated, 92, 7), Is.EqualTo(accent));
            });

            slider.LayoutDirection = LayoutDirection.RightToLeft;
            slider.Value = 25;
            context.Layout();
            var mirrored = Draw();
            Assert.Multiple(() =>
            {
                Assert.That(At(mirrored, 18, 12), Is.Not.EqualTo(accent));
                Assert.That(At(mirrored, 89, 12), Is.EqualTo(accent));
                Assert.That(At(mirrored, 71, 7), Is.EqualTo(accent));
            });

            Color[] Draw()
            {
                gd.SetRenderTarget(target);
                try
                {
                    gd.Clear(Color.Transparent);
                    context.Draw(gd);
                }
                finally { gd.SetRenderTarget(null); }
                var pixels = new Color[target.Width * target.Height];
                target.GetData(pixels);
                return pixels;
            }

            Color At(Color[] pixels, int x, int y) => pixels[y * target.Width + x];
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CanvasViewClipsDrawsAndIsolatesUnbalancedState(bool fastRectangle)
        {
            using var target = new RenderTarget2D(gd, 32, 16);
            using var ui = new UIContext { ViewportSize = new Vector2(32, 16) };
            var shape = DrawingPath.Parse("M0 0 H32 V16 H0 Z");
            var sample = Color.Red;
            var first = new CanvasView { Size = new Vector2(8, 8) };
            first.Rendering += (_, frame) =>
            {
                frame.Drawing.Save();
                frame.Drawing.MultiplyOpacity(.5f);
                if (fastRectangle)
                {
                    frame.Drawing.Clip(DrawingPath.Parse("M0 0 H6 V8 H0 Z"), Matrix.Identity);
                    frame.Drawing.FillRectangle(new Rectangle(0, 0, 32, 16), sample);
                }
                else frame.Drawing.FillPath(shape, sample);
            };
            var second = new CanvasView { Position = new Vector2(16, 0), Size = new Vector2(8, 8) };
            second.Rendering += (_, frame) =>
            {
                if (fastRectangle) frame.Drawing.FillRectangle(new Rectangle(0, 0, 32, 16), Color.Blue);
                else frame.Drawing.FillPath(shape, Color.Blue);
            };
            ui.Add(first);
            ui.Add(second);

            var pixels = new Color[32 * 16];
            DrawFrame();
            Assert.That(pixels[4 + 4 * 32].R, Is.InRange(125, 130));
            Assert.That(pixels[12 + 4 * 32], Is.EqualTo(Color.Transparent));
            if (fastRectangle) Assert.That(pixels[7 + 4 * 32], Is.EqualTo(Color.Transparent));
            Assert.That(pixels[20 + 4 * 32], Is.EqualTo(Color.Blue));
            sample = Color.Lime;
            DrawFrame();
            Assert.That(pixels[4 + 4 * 32].G, Is.InRange(125, 130));
            Assert.That(pixels[20 + 4 * 32], Is.EqualTo(Color.Blue));

            void DrawFrame()
            {
                gd.SetRenderTarget(target);
                try
                {
                    gd.Clear(Color.Transparent);
                    ui.Draw(gd);
                }
                finally { gd.SetRenderTarget(null); }
                target.GetData(pixels);
            }
        }

        [Test]
        public void AntialiasedCanvasFiltersSubpixelEdgesAndPreservesOutsidePixels()
        {
            using var target = new RenderTarget2D(gd, 32, 16, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            using var ui = new UIContext { ViewportSize = new Vector2(32, 16) };
            var canvas = new CanvasView { Position = new Vector2(6, 0), Size = new Vector2(12, 12), Antialias = true };
            var shape = DrawingPath.Parse("M4.5 2 H22 V10 H4.5 Z");
            var ink = Color.Red;
            var backingSize = Point.Zero;
            canvas.Rendering += (_, frame) =>
            {
                var backing = (RenderTarget2D)gd.GetRenderTargets()[0].RenderTarget;
                backingSize = new Point(backing.Width, backing.Height);
                frame.Drawing.FillPath(shape, ink, Matrix.CreateTranslation(frame.Origin.X, frame.Origin.Y, 0));
            };
            ui.Add(canvas);
            var pixels = new Color[32 * 16];

            DrawFrame();
            Assert.That(backingSize, Is.EqualTo(new Point(24, 24)));
            Assert.That(pixels[10 + 6 * 32].R, Is.InRange(120, 136));
            Assert.That(pixels[11 + 6 * 32], Is.EqualTo(Color.Red));
            Assert.That(pixels[18 + 6 * 32], Is.EqualTo(Color.Blue));

            ink = Color.Lime;
            canvas.Size = new Vector2(14, 12);
            DrawFrame();
            Assert.That(backingSize, Is.EqualTo(new Point(28, 24)));
            Assert.That(pixels[10 + 6 * 32].G, Is.InRange(120, 136));
            Assert.That(pixels[11 + 6 * 32], Is.EqualTo(Color.Lime));
            Assert.That(pixels[19 + 6 * 32], Is.EqualTo(Color.Lime));
            Assert.That(pixels[20 + 6 * 32], Is.EqualTo(Color.Blue));

            // At 1.5× the viewport's physical right edge is at a fractional logical coordinate.
            // The capture starts at (9, 0) and stops at the physical viewport's (25, 16).
            ui.DisplayScale = 1.5f;
            DrawFrame(25);
            Assert.That(backingSize, Is.EqualTo(new Point(32, 32)));
            Assert.That(pixels[24 + 9 * 32], Is.EqualTo(Color.Lime));
            Assert.That(pixels[25 + 9 * 32], Is.EqualTo(Color.Blue));

            void DrawFrame(int viewportWidth = 32)
            {
                gd.SetRenderTarget(target);
                try
                {
                    gd.Clear(Color.Blue);
                    gd.Viewport = new Viewport(0, 0, viewportWidth, target.Height);
                    ui.Draw(gd);
                }
                finally { gd.SetRenderTarget(null); }
                target.GetData(pixels);
            }
        }

        [Test]
        public void CanvasSampleRedrawLeavesLayoutSettledAndResizeUpdatesDrawingBoundsOnce()
        {
            const int targetWidth = 80;
            const int targetHeight = 56;
            var initialSize = new Vector2(40, 24);
            var resizedSize = new Vector2(64, 40);
            var bar = DrawingPath.Parse("M0 0 H1 V1 H0 Z");
            var fraction = 0.25f;
            var rootLayouts = 0;
            var canvasLayouts = 0;
            var drawCount = 0;
            var frameSize = Vector2.Zero;
            var root = new Control { Size = initialSize };
            var canvas = new CanvasView { Antialias = true };
            canvas.SetAnchorsAndOffsets(0, 0, 1, 1);
            root.AddChild(canvas);
            root.LayoutChanged += (_, _) => rootLayouts++;
            canvas.LayoutChanged += (_, _) => canvasLayouts++;
            canvas.Rendering += (_, frame) =>
            {
                drawCount++;
                frameSize = frame.Size;
                // Extend the geometry past the bottom edge to check the canvas clip after resizing.
                var transform = Matrix.CreateScale(frame.Size.X * fraction, frame.Size.Y + 8, 1) *
                    Matrix.CreateTranslation(frame.Origin.X, frame.Origin.Y, 0);
                frame.Drawing.FillPath(bar, Color.Lime, transform);
            };
            using var target = new RenderTarget2D(gd, targetWidth, targetHeight, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            using var ui = new UIContext { ViewportSize = initialSize, SuppressPolledInput = true };
            ui.Add(root);
            var pixels = new Color[targetWidth * targetHeight];

            DrawFrame();
            var initialRootLayouts = rootLayouts;
            var initialCanvasLayouts = canvasLayouts;
            Assert.That(frameSize, Is.EqualTo(initialSize));
            Assert.That(Pixel(7, 12), Is.EqualTo(Color.Lime));
            Assert.That(Pixel(14, 12), Is.EqualTo(Color.Blue));

            AdvanceSample(0.5f, 1);
            Assert.That(frameSize, Is.EqualTo(initialSize));
            Assert.That(Pixel(14, 12), Is.EqualTo(Color.Lime));
            Assert.That(Pixel(24, 12), Is.EqualTo(Color.Blue));

            AdvanceSample(0.75f, 2);
            Assert.That(frameSize, Is.EqualTo(initialSize));
            Assert.That(Pixel(24, 12), Is.EqualTo(Color.Lime));
            Assert.That(Pixel(38, 12), Is.EqualTo(Color.Blue));
            Assert.That(Pixel(7, 32), Is.EqualTo(Color.Blue));
            Assert.That(rootLayouts, Is.EqualTo(initialRootLayouts));
            Assert.That(canvasLayouts, Is.EqualTo(initialCanvasLayouts));
            Assert.That(ui.IsSettled, Is.True);
            var samplesOnlyLayouts = (rootLayouts - initialRootLayouts, canvasLayouts - initialCanvasLayouts);

            ui.ViewportSize = resizedSize;
            root.Size = resizedSize;
            DrawFrame();
            Assert.That(frameSize, Is.EqualTo(resizedSize));
            Assert.That(Pixel(38, 12), Is.EqualTo(Color.Lime));
            Assert.That(Pixel(51, 12), Is.EqualTo(Color.Blue));
            Assert.That(Pixel(7, 32), Is.EqualTo(Color.Lime));
            Assert.That(Pixel(7, 43), Is.EqualTo(Color.Blue));
            var expectedResizeLayouts = (initialRootLayouts + 1, initialCanvasLayouts + 1);
            Assert.That((rootLayouts, canvasLayouts), Is.EqualTo(expectedResizeLayouts));

            DrawFrame();
            Assert.That((rootLayouts, canvasLayouts), Is.EqualTo(expectedResizeLayouts));
            Assert.That(ui.IsSettled, Is.True);
            Assert.That(drawCount, Is.EqualTo(5));
            TestContext.Out.WriteLine($"Canvas frames: {drawCount}; sample-only update + draw root/canvas layouts: {samplesOnlyLayouts}; " +
                $"resize root/canvas layouts: ({rootLayouts - initialRootLayouts}, {canvasLayouts - initialCanvasLayouts}); new frame {frameSize}.");

            void AdvanceSample(float nextFraction, int tick)
            {
                fraction = nextFraction;
                Assert.That(ui.IsSettled, Is.True);
                var step = TimeSpan.FromSeconds(1d / 60);
                ui.Update(new GameTime(step * tick, step), default, default);
                Assert.That((rootLayouts, canvasLayouts), Is.EqualTo((initialRootLayouts, initialCanvasLayouts)));
                DrawFrame();
            }

            Color Pixel(int x, int y) => pixels[y * targetWidth + x];

            void DrawFrame()
            {
                gd.SetRenderTarget(target);
                try
                {
                    gd.Clear(Color.Blue);
                    ui.Draw(gd);
                }
                finally { gd.SetRenderTarget(null); }
                target.GetData(pixels);
            }
        }

        [Test]
        public void SubViewportContainer_RendersHostedUiIntoAnIsolatedTarget()
        {
            using var parentTarget = new RenderTarget2D(gd, 64, 64, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            using var ui = new UIContext();
            using var viewport = new SubViewportContainer
            {
                Position = new Vector2(8, 8),
                Size = new Vector2(32, 32),
                Stretch = true,
                ViewportClearColor = Color.Transparent
            };
            viewport.ViewportContext.Add(new ColorRect { Size = new Vector2(32, 32), Color = Color.Red });
            ui.Add(viewport);

            gd.SetRenderTarget(parentTarget);
            try
            {
                gd.Clear(Color.Blue);
                ui.Draw(gd);
            }
            finally
            {
                gd.SetRenderTarget(null);
            }
            var pixels = new Color[64 * 64];
            parentTarget.GetData(pixels);

            Assert.That(pixels[16 + 16 * 64], Is.EqualTo(Color.Red));
            Assert.That(pixels[48 + 48 * 64], Is.EqualTo(Color.Blue));
        }

        [Test]
        public void UIContext_DisplayScaleRendersLogicalCoordinatesInPhysicalPixels()
        {
            using var renderTarget = new RenderTarget2D(gd, 64, 64, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            using var ui = new UIContext { DisplayScale = 2f, ViewportSize = new Vector2(32, 32) };
            var root = new ColorRect { Size = new Vector2(20, 20), Color = Color.Red, ClipContents = true };
            root.AddChild(new ColorRect { Position = new Vector2(16, 16), Size = new Vector2(16, 16), Color = Color.Lime });
            ui.Add(root);

            gd.SetRenderTarget(renderTarget);
            gd.Clear(Color.Blue);
            ui.Draw(gd);
            gd.SetRenderTarget(null);
            var pixels = new Color[64 * 64];
            renderTarget.GetData(pixels);

            Assert.That(pixels[30 + 30 * 64], Is.EqualTo(Color.Red));
            Assert.That(pixels[36 + 36 * 64], Is.EqualTo(Color.Lime));
            Assert.That(pixels[50 + 36 * 64], Is.EqualTo(Color.Blue));
        }

        [Test]
        public void UIContext_FractionalDisplayScaleKeepsHairlineBordersVisible()
        {
            using var renderTarget = new RenderTarget2D(gd, 85, 85, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            using var ui = new UIContext { DisplayScale = .85f, ViewportSize = new Vector2(100, 100) };
            ui.Add(new Panel
            {
                Position = new Vector2(3, 3),
                Size = new Vector2(30, 30),
                BackgroundColor = Color.Blue,
                BorderColor = Color.Red,
                BorderWidth = 1
            });
            ui.Add(new Border
            {
                Position = new Vector2(43, 43),
                Size = new Vector2(30, 30),
                BorderBrush = new SolidColorBrush(Color.Lime),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(3)
            });

            gd.SetRenderTarget(renderTarget);
            gd.Clear(Color.Blue);
            ui.Draw(gd);
            gd.SetRenderTarget(null);
            var pixels = new Color[85 * 85];
            renderTarget.GetData(pixels);

            Assert.That(pixels[15 + 3 * 85], Is.EqualTo(Color.Red), "The SpriteBatch hairline disappeared at 85% scale.");
            Assert.That(pixels[49 + 37 * 85], Is.EqualTo(Color.Lime), "The rounded vector hairline disappeared at 85% scale.");
        }

        [Test]
        public void UIContext_DisplayFontResolverUsesDensityAtlasAtLogicalSize()
        {
            using var logicalTexture = new Texture2D(gd, 1, 1);
            logicalTexture.SetData(new[] { Color.Red });
            using var densityTexture = new Texture2D(gd, 2, 2);
            densityTexture.SetData(new[] { Color.Lime, Color.Lime, Color.Lime, Color.Lime });
            var logicalFont = CreateSingleGlyphFont(logicalTexture, 1);
            var densityFont = CreateSingleGlyphFont(densityTexture, 2);
            using var renderTarget = new RenderTarget2D(gd, 8, 8, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            using var ui = new UIContext
            {
                DisplayScale = 2f,
                ViewportSize = new Vector2(4, 4),
                DisplayFontResolver = (font, scale) => font == logicalFont && scale == 2f ? densityFont : null
            };
            ui.Add(new Label
            {
                Position = Vector2.One,
                Size = new Vector2(2, 2),
                Padding = new Thickness(0),
                Font = logicalFont,
                FontColor = Color.White,
                Text = "A"
            });

            gd.SetRenderTarget(renderTarget);
            gd.Clear(Color.Blue);
            ui.Draw(gd);
            gd.SetRenderTarget(null);
            var pixels = new Color[8 * 8];
            renderTarget.GetData(pixels);

            Assert.That(pixels[2 + 2 * 8], Is.EqualTo(Color.Lime));
            Assert.That(pixels[3 + 3 * 8], Is.EqualTo(Color.Lime));
            Assert.That(pixels[4 + 2 * 8], Is.EqualTo(Color.Blue));
        }

        [Test]
        public void CatalogDensityFontsProvideDoubleResolutionAtlases()
        {
            var logicalFont = content.Load<SpriteFont>("Fonts/Catalog");
            var densityFont = content.Load<SpriteFont>("Fonts/Catalog@2x");
            var logicalCodeFont = content.Load<SpriteFont>("Fonts/CatalogCode");
            var densityCodeFont = content.Load<SpriteFont>("Fonts/CatalogCode@2x");

            Assert.That(densityFont.LineSpacing, Is.InRange(logicalFont.LineSpacing * 1.9f, logicalFont.LineSpacing * 2.1f));
            Assert.That(densityCodeFont.LineSpacing, Is.InRange(logicalCodeFont.LineSpacing * 1.9f, logicalCodeFont.LineSpacing * 2.1f));
            Assert.That(GetFontTexture(densityFont).Width, Is.GreaterThan(GetFontTexture(logicalFont).Width));
            Assert.That(GetFontTexture(densityFont).Height, Is.GreaterThan(GetFontTexture(logicalFont).Height));
            Assert.That(GetFontTexture(densityCodeFont).Width, Is.GreaterThan(GetFontTexture(logicalCodeFont).Width));
            Assert.That(GetFontTexture(densityCodeFont).Height, Is.GreaterThan(GetFontTexture(logicalCodeFont).Height));
            Assert.That(logicalFont.DefaultCharacter, Is.EqualTo('?'));
            Assert.That(densityFont.DefaultCharacter, Is.EqualTo('?'));
            Assert.That(logicalCodeFont.DefaultCharacter, Is.EqualTo('?'));
            Assert.That(densityCodeFont.DefaultCharacter, Is.EqualTo('?'));
            Assert.DoesNotThrow(() => logicalFont.MeasureString("café 🔎"));
            Assert.DoesNotThrow(() => densityFont.MeasureString("café 🔎"));
            Assert.DoesNotThrow(() => logicalCodeFont.MeasureString("using Forma;"));
            Assert.DoesNotThrow(() => densityCodeFont.MeasureString("using Forma;"));

            using var renderTarget = new RenderTarget2D(gd, 256, 64);
            using var ui = new UIContext
            {
                DisplayScale = 2f,
                ViewportSize = new Vector2(128, 32),
                DisplayFontResolver = (font, scale) => font == logicalFont && scale > 1f ? densityFont : null
            };
            ui.Add(new LineEdit { Font = logicalFont, Text = "café 🔎", Size = new Vector2(128, 32) });

            gd.SetRenderTarget(renderTarget);
            Assert.DoesNotThrow(() => ui.Draw(gd));
            gd.SetRenderTarget(null);
        }

        [Test]
        public void DefaultThemeIcons_LoadLazilySharePerDeviceAndRecreateAfterLastOwnerDisposes()
        {
            var first = new DefaultThemeIconResources(gd);
            var second = new DefaultThemeIconResources(gd);
            Assert.That(first.Diagnostics.AtlasCount, Is.Zero);
            Assert.That(DefaultThemeIconResources.ManifestIconCount, Is.EqualTo(79));

            first.Ensure(1f, ThemeIconRenderingPolicy.BitmapAtlas);
            var firstIcon = first.Theme.GetIcon("arrow", nameof(OptionButton)) ?? throw new AssertionException("Default OptionButton arrow is missing.");
            Assert.That(first.Theme.GetIcon("decrement", nameof(HScrollBar)), Is.Not.Null);
            Assert.That(first.Theme.GetIcon("increment", nameof(HScrollBar)), Is.Not.Null);
            Assert.That(first.Theme.GetIcon("decrement", nameof(VScrollBar)), Is.Not.Null);
            Assert.That(first.Theme.GetIcon("increment", nameof(VScrollBar)), Is.Not.Null);
            Assert.That(first.Diagnostics.ActiveDensity, Is.EqualTo(1));
            Assert.That(first.Diagnostics.AtlasCount, Is.EqualTo(1));
            Assert.That(first.Diagnostics.TextureBytes, Is.GreaterThan(0));

            second.Ensure(1.25f, ThemeIconRenderingPolicy.BitmapAtlas);
            var sharedIcon = second.Theme.GetIcon("arrow", nameof(OptionButton)) ?? throw new AssertionException("Shared OptionButton arrow is missing.");
            Assert.That(sharedIcon.Texture, Is.SameAs(firstIcon.Texture));
            Assert.That(second.Diagnostics.Generation, Is.EqualTo(1));
            second.Ensure(1.25f, ThemeIconRenderingPolicy.BitmapAtlas);
            Assert.That(second.Diagnostics.Generation, Is.EqualTo(1), "Warm cache access must not decode or create another texture.");

            second.Ensure(1.5f, ThemeIconRenderingPolicy.BitmapAtlas);
            var densityIcon = second.Theme.GetIcon("arrow", nameof(OptionButton)) ?? throw new AssertionException("2x OptionButton arrow is missing.");
            Assert.That(densityIcon.Density, Is.EqualTo(2));
            Assert.That(densityIcon.LogicalSize, Is.EqualTo(firstIcon.LogicalSize));
            Assert.That(densityIcon.Texture, Is.Not.SameAs(firstIcon.Texture));
            Assert.That(second.Diagnostics.AtlasCount, Is.EqualTo(2));
            Assert.That(second.Diagnostics.Generation, Is.EqualTo(2));
            densityIcon.Texture.Dispose();
            second.Ensure(2f, ThemeIconRenderingPolicy.BitmapAtlas);
            var recreatedDensityIcon = second.Theme.GetIcon("arrow", nameof(OptionButton)) ?? throw new AssertionException("Recreated 2x OptionButton arrow is missing.");
            Assert.That(recreatedDensityIcon.Texture, Is.Not.SameAs(densityIcon.Texture));
            Assert.That(second.Diagnostics.Generation, Is.EqualTo(3));

            var originalTexture = firstIcon.Texture;
            first.Dispose();
            Assert.That(originalTexture.IsDisposed, Is.False);
            second.Dispose();
            Assert.That(originalTexture.IsDisposed, Is.True);

            using var replacement = new DefaultThemeIconResources(gd);
            replacement.Ensure(1f, ThemeIconRenderingPolicy.BitmapAtlas);
            var replacementIcon = replacement.Theme.GetIcon("arrow", nameof(OptionButton)) ?? throw new AssertionException("Recreated OptionButton arrow is missing.");
            Assert.That(replacementIcon.Texture, Is.Not.SameAs(originalTexture));
            Assert.That(replacementIcon.Texture.IsDisposed, Is.False);
        }

        [Test]
        public void DefaultThemeIcons_IsolateCachesForSeparateGraphicsDevices()
        {
            using var secondGame = new Game();
            _ = new GraphicsDeviceManager(secondGame) { GraphicsProfile = GraphicsProfile.HiDef };
            ((IGraphicsDeviceManager)secondGame.Services.GetService(typeof(IGraphicsDeviceManager))).CreateDevice();
            using var first = new DefaultThemeIconResources(gd);
            using var second = new DefaultThemeIconResources(secondGame.GraphicsDevice);

            first.Ensure(1f, ThemeIconRenderingPolicy.BitmapAtlas);
            second.Ensure(1f, ThemeIconRenderingPolicy.BitmapAtlas);
            var firstIcon = first.Theme.GetIcon("arrow", nameof(OptionButton)) ?? throw new AssertionException("First-device arrow is missing.");
            var secondIcon = second.Theme.GetIcon("arrow", nameof(OptionButton)) ?? throw new AssertionException("Second-device arrow is missing.");

            Assert.That(firstIcon.Texture, Is.Not.SameAs(secondIcon.Texture));
            Assert.That(firstIcon.Texture.GraphicsDevice, Is.SameAs(gd));
            Assert.That(secondIcon.Texture.GraphicsDevice, Is.SameAs(secondGame.GraphicsDevice));
        }

        [Test]
        public void ThemeIconDrawing_DoesNotLeakTextureOrColorStateIntoFollowingPrimitives()
        {
            using var iconTexture = new Texture2D(gd, 1, 1);
            iconTexture.SetData(new[] { Color.Red });
            using var renderTarget = new RenderTarget2D(gd, 8, 4, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            using var renderer = new UIRenderContext(gd, new Theme());
            var icon = new ThemeIcon(iconTexture, new Rectangle(0, 0, 1, 1), new Point(2, 2));

            gd.SetRenderTarget(renderTarget);
            gd.Clear(Color.Blue);
            renderer.Begin();
            renderer.Icon(icon, new Rectangle(0, 0, 2, 2), Color.White);
            renderer.Fill(new Rectangle(4, 0, 2, 2), Color.Lime);
            renderer.End();
            gd.SetRenderTarget(null);
            var pixels = new Color[8 * 4];
            renderTarget.GetData(pixels);

            Assert.That(pixels[0], Is.EqualTo(Color.Red));
            Assert.That(pixels[4], Is.EqualTo(Color.Lime));
            Assert.That(pixels[3], Is.EqualTo(Color.Blue));
        }

        private static SpriteFont CreateSingleGlyphFont(Texture2D texture, int glyphSize)
        {
            return (SpriteFont)Activator.CreateInstance(
                typeof(SpriteFont),
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null,
                [
                    texture,
                    new List<Rectangle> { new Rectangle(0, 0, glyphSize, glyphSize) },
                    new List<Rectangle> { new Rectangle(0, 0, glyphSize, glyphSize) },
                    new List<char> { 'A' },
                    glyphSize,
                    0f,
                    new List<Vector3> { new Vector3(0, glyphSize, 0) },
                    null,
                ],
                null);
        }

        private static Texture2D GetFontTexture(SpriteFont font) =>
            (Texture2D)typeof(SpriteFont)
                .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Single(field => typeof(Texture2D).IsAssignableFrom(field.FieldType))
                .GetValue(font);

        [Test]
        [Ignore("Requires a drawable desktop graphics context; run from the interactive visual test runner.")]
        public void ClipContents_PreventsChildRenderingOutsideItsParent()
        {
            using var renderTarget = new RenderTarget2D(gd, 32, 32);
            using var ui = new UIContext();
            var root = new Panel
            {
                Size = new Vector2(20, 20),
                BackgroundColor = Color.Red,
                BorderWidth = 0,
                ClipContents = true
            };
            root.AddChild(new ColorRect
            {
                Position = new Vector2(16, 16),
                Size = new Vector2(16, 16),
                Color = Color.Lime
            });
            ui.Add(root);

            gd.SetRenderTarget(renderTarget);
            gd.Clear(Color.Blue);
            ui.Draw(gd);
            gd.SetRenderTarget(null);
            var pixels = new Color[32 * 32];
            renderTarget.GetData(pixels);

            Assert.That(pixels[18 + 18 * 32], Is.EqualTo(Color.Lime));
            Assert.That(pixels[25 + 18 * 32], Is.EqualTo(Color.Blue));
        }
    }
}
