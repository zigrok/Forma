// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using NUnit.Framework;

namespace Forma.RenderTests;

[NonParallelizable]
[Platform(Exclude = "MacOsX", Reason = "SDL graphics-device creation must run on the macOS main thread.")]
internal sealed class LineEditForegroundRenderTest : GraphicsDeviceTestFixtureBase
{
    [Test]
    public void SelectionBackgroundChangesOnlyTheHighlightAndRestoresLegacyPaint()
    {
        const int width = 116;
        const int height = 36;
        var highlight = new Color(51, 80, 115);
        using var face = UIFontFace.FromProjectFile(TestContext.CurrentContext.TestDirectory, "Fonts/Inter_Regular.ttf");
        using var ui = new UIContext { ViewportSize = new Vector2(width, height) };
        var field = new LineEdit
        {
            Flat = true, Text = "Value", UIFont = new DynamicUIFont(face, 16),
            FontColor = Color.Red, Size = new Vector2(width, height)
        };
        ui.Add(field);
        field.GrabFocus();
        field.Select(1, 3);
        using var target = new RenderTarget2D(gd, width, height, false, SurfaceFormat.Color,
            DepthFormat.None, 0, RenderTargetUsage.PreserveContents);

        var legacy = Draw();
        field.SelectionBackgroundColor = highlight;
        var styled = Draw();
        Assert.That(field.SelectedText, Is.EqualTo("al"));
        field.SelectionBackgroundColor = null;
        var restored = Draw();
        field.Deselect();
        field.SelectionBackgroundColor = highlight;
        var unselected = Draw();

        Assert.Multiple(() =>
        {
            Assert.That(styled, Is.Not.EqualTo(legacy));
            Assert.That(styled, Does.Contain(highlight));
            Assert.That(styled.Any(pixel => pixel.R > 200 && pixel.G == 0 && pixel.B == 0), Is.True);
            Assert.That(restored, Is.EqualTo(legacy));
            Assert.That(unselected, Does.Not.Contain(highlight));
        });

        Color[] Draw()
        {
            gd.SetRenderTarget(target);
            try
            {
                gd.Clear(Color.Transparent);
                ui.Draw(gd);
            }
            finally { gd.SetRenderTarget(null); }
            var pixels = new Color[width * height];
            target.GetData(pixels);
            return pixels;
        }
    }

    [Test]
    public void ForegroundPaintsEnteredTextAcrossInheritedScopeAndLeavesPlaceholderAndCaretThemed()
    {
        const int width = 116;
        const int height = 36;
        using var face = UIFontFace.FromProjectFile(TestContext.CurrentContext.TestDirectory, "Fonts/Inter_Regular.ttf");
        using var ui = new UIContext { ViewportSize = new Vector2(width, height) };
        ui.Theme.TextColor = Color.Blue;
        ui.Theme.DisabledTextColor = Color.Lime;
        ui.Theme.FocusColor = Color.Yellow;
        var root = new VBoxContainer { Foreground = Color.Red, Size = new Vector2(width, height) };
        var edit = new LineEdit
        {
            Flat = true, Text = "Value", PlaceholderText = "Hint", UIFont = new DynamicUIFont(face, 16),
            CustomMinimumSize = new Vector2(width, height)
        };
        root.AddChild(edit);
        ui.Add(root);
        using var target = new RenderTarget2D(gd, width, height, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);

        var inherited = Draw();
        root.Foreground = null;
        var fallback = Draw();
        edit.FontColor = Color.Red;
        edit.Text = "";
        var placeholder = Draw();
        edit.Text = "Value";
        edit.GrabFocus();
        var focused = Draw();

        Assert.Multiple(() =>
        {
            Assert.That(inherited.Any(pixel => pixel.R > 200 && pixel.G == 0 && pixel.B == 0), Is.True);
            Assert.That(fallback.Any(pixel => pixel.B > 200 && pixel.R == 0 && pixel.G == 0), Is.True);
            Assert.That(placeholder.Any(pixel => pixel.G > 200 && pixel.R == 0 && pixel.B == 0), Is.True);
            Assert.That(placeholder.Any(pixel => pixel.R > 200), Is.False);
            Assert.That(focused.Any(pixel => pixel.R > 200 && pixel.G > 200 && pixel.B == 0), Is.True);
        });

        Color[] Draw()
        {
            gd.SetRenderTarget(target);
            try
            {
                gd.Clear(Color.Transparent);
                ui.Draw(gd);
            }
            finally { gd.SetRenderTarget(null); }
            var pixels = new Color[width * height];
            target.GetData(pixels);
            return pixels;
        }
    }
}
