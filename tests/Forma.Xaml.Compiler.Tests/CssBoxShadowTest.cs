// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.ComponentModel;
using Forma.Xaml.Compiler.Html;
using Microsoft.Xna.Framework;

namespace Forma.Xaml.Compiler.Tests;

public sealed class CssBoxShadowTest
{
    [Test]
    public void SharpOuterShadowWptAdaptationPreservesStyleAndBorderBox()
    {
        var root = SharpOuterShadowFixture.Load();
        using var context = new UIContext
        {
            ViewportSize = new Vector2(SharpOuterShadowFixture.Width, SharpOuterShadowFixture.Height),
        };
        context.Add(root);
        context.Layout();

        for (int index = 0; index < SharpOuterShadowFixture.Cases.Length; index++)
        {
            var (name, x, y, spread) = SharpOuterShadowFixture.Cases[index];
            var border = root.FindName<Border>(name)!;
            var shadow = border.Shadows.Single();
            var expected = SharpOuterShadowFixture.Bounds(index);
            Assert.Multiple(() =>
            {
                Assert.That(border.GlobalPosition, Is.EqualTo(new Vector2(expected.X, expected.Y)), name);
                Assert.That(border.Size, Is.EqualTo(new Vector2(expected.Width, expected.Height)), name);
                Assert.That(shadow.Offset, Is.EqualTo(new Vector2(x, y)), name);
                Assert.That(shadow.BlurRadius, Is.Zero, name);
                Assert.That(shadow.SpreadRadius, Is.EqualTo(spread), name);
                Assert.That(shadow.Color, Is.EqualTo(Color.Black), name);
                Assert.That(shadow.Inset, Is.False, name);
                Assert.That(shadow.ExcludeBorderBox, Is.True, name);
            });
        }
    }

    [TestCase("paint.html", true)]
    [TestCase("paint.fhtml", false)]
    public void StandardOuterShadowOptsIntoKnockoutAndInsetAndNativeShadowsKeepTheirModes(string path, bool knockout)
    {
        const string markup = """
            <style>
                f-border.styled { box-shadow: 0 8px 22px #01040b75; }
            </style>
            <div>
                <f-border id="Inline" style="box-shadow: 0 8px 0 #01040b75, 1px 2px 0 #112233 inset"></f-border>
                <f-border id="Styled" class="styled"></f-border>
                <f-border id="Native" f:ShadowsText="0,8,0,0,#7501040B"></f-border>
            </div>
            """;
        var result = FormaHtmlConverter.Convert(markup, path);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, path + ".xaml").Build(null);
        var inline = root.FindName<Border>("Inline")!;
        var styled = root.FindName<Border>("Styled")!;
        var native = root.FindName<Border>("Native")!;
        var roundTrip = new Border { ShadowsText = inline.ShadowsText };

        Assert.Multiple(() =>
        {
            Assert.That(inline.Shadows, Has.Count.EqualTo(2));
            Assert.That(styled.Shadows, Has.Count.EqualTo(1));
            Assert.That(inline.Shadows[0].Color, Is.EqualTo(new Color(1, 4, 11, 117)));
            Assert.That(inline.Shadows[0].ExcludeBorderBox, Is.EqualTo(knockout));
            Assert.That(styled.Shadows[0].ExcludeBorderBox, Is.EqualTo(knockout));
            Assert.That(styled.Shadows[0].BlurRadius, Is.EqualTo(22f));
            Assert.That(inline.Shadows[1].Inset, Is.True);
            Assert.That(inline.Shadows[1].ExcludeBorderBox, Is.False);
            Assert.That(native.Shadows[0].ExcludeBorderBox, Is.False);
            Assert.That(roundTrip.ShadowsText, Is.EqualTo(inline.ShadowsText));
        });
    }

    [TestCase("halo.html", "0 0 7px currentColor", "css-centered")]
    [TestCase("halo.html", "1px 0 7px #123456", "knockout")]
    [TestCase("halo.html", "0 0 7px 1px #123456", "knockout")]
    [TestCase("halo.html", "0 0 7px #123456 inset", "inset")]
    [TestCase("halo.html", "0 0 0 #123456", "knockout")]
    [TestCase("halo.fhtml", "0 0 7px #123456", null)]
    public void CenteredStandardOuterBlurUsesItsOwnPaintMode(string path, string css, string? expectedMode)
    {
        var result = FormaHtmlConverter.Convert($"<f-border style=\"box-shadow: {css}\"></f-border>", path);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var border = (Border)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, path + ".xaml").Build(null);
        var roundTrip = new Border { ShadowsText = border.ShadowsText };
        Assert.Multiple(() =>
        {
            if (expectedMode == null)
                Assert.That(border.ShadowsText.Split(','), Has.Length.EqualTo(5));
            else
                Assert.That(border.ShadowsText, Does.EndWith("," + expectedMode));
            Assert.That(roundTrip.ShadowsText, Is.EqualTo(border.ShadowsText));
        });
    }

    [Test]
    public void StandardShadowPaintUsesLiveTypedColorAndOmittedColorWhileLegacyDefaultsToBlack()
    {
        const string markup = """
            <meta name="f-namespace" content="t=clr-namespace:Forma.Xaml.Compiler.Tests;assembly=Forma.Xaml.Compiler.Tests">
            <style>
                f-border.swatch { box-shadow: 0 0 0 2px CURRENTcolor, 0 0 0 4px; }
            </style>
            <f-border data-type="t:ShadowTintModel" style="color: #223344">
                <f-border id="Swatch" class="swatch" data-bind-foreground="Tint"></f-border>
            </f-border>
            """;
        var result = FormaHtmlConverter.Convert(markup, "swatch.html");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (Border)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "swatch.xaml").Build(null);
        var swatch = root.FindName<Border>("Swatch")!;
        var model = new ShadowTintModel { Tint = Color.Cyan };
        root.DataContext = model;
        Assert.Multiple(() =>
        {
            Assert.That(root.Foreground, Is.EqualTo(new Color(34, 51, 68)));
            Assert.That(swatch.Foreground, Is.EqualTo(Color.Cyan));
            Assert.That(swatch.Shadows.Select(shadow => shadow.UsesCurrentColor), Is.All.True);
            Assert.That(new Border { ShadowsText = swatch.ShadowsText }.ShadowsText, Is.EqualTo(swatch.ShadowsText));
        });
        model.Tint = Color.Orange;
        Assert.That(swatch.Foreground, Is.EqualTo(Color.Orange));

        var legacy = FormaHtmlConverter.Convert("""<f-border style="box-shadow: 0 0 6px"></f-border>""", "swatch.fhtml");
        Assert.That(legacy.Succeeded, Is.True, string.Join("\n", legacy.Diagnostics));
        var legacyBorder = (Border)FormaXamlCompiler.CreateSre().CompileSre(legacy.Xaml, "legacy.xaml").Build(null);
        Assert.Multiple(() =>
        {
            Assert.That(legacyBorder.Shadows.Single().UsesCurrentColor, Is.False);
            Assert.That(legacyBorder.Shadows.Single().Color, Is.EqualTo(Color.Black));
        });
    }
}

public sealed class ShadowTintModel : INotifyPropertyChanged
{
    private Color? _tint;
    public Color? Tint
    {
        get => _tint;
        set
        {
            if (_tint == value) return;
            _tint = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Tint)));
        }
    }
    public event PropertyChangedEventHandler? PropertyChanged;
}
