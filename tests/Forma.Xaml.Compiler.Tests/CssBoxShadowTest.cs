// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Xaml.Compiler.Html;
using Microsoft.Xna.Framework;

namespace Forma.Xaml.Compiler.Tests;

public sealed class CssBoxShadowTest
{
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
}
