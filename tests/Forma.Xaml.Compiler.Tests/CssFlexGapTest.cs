// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Xml.Linq;
using Forma.Xaml.Compiler.Html;
using Microsoft.Xna.Framework;

namespace Forma.Xaml.Compiler.Tests;

public sealed class CssFlexGapTest
{
    [TestCase("row", "")]
    [TestCase("column", "")]
    [TestCase("row", "flex-wrap: wrap;")]
    [TestCase("column", "flex-wrap: wrap;")]
    public void StandardFlexUsesZeroGapForImplicitAndNormalValues(string direction, string wrapping)
    {
        var result = FormaHtmlConverter.Convert($$"""
            <style>
              div.flex { display: flex; flex-direction: {{direction}}; {{wrapping}} }
              div.normal { gap: normal; }
            </style>
            <main>
              <div id="Implicit" class="flex">
                <div style="width: 24px; height: 20px"></div>
                <div style="width: 24px; height: 20px"></div>
              </div>
              <div id="Normal" class="flex normal">
                <div style="width: 24px; height: 20px"></div>
                <div style="width: 24px; height: 20px"></div>
              </div>
            </main>
            """, "flex.html");
        var root = Build(result);
        using var context = new UIContext { ViewportSize = new Vector2(320, 200) };
        context.Theme.Separation = 13;
        context.Add(root);
        foreach (var name in new[] { "Implicit", "Normal" })
        {
            var flex = root.FindName<Control>(name)!;
            flex.Size = new Vector2(100, 100);
            context.Layout();
            var first = flex.Children[0].Bounds;
            var second = flex.Children[1].Bounds;
            Assert.That(direction == "row" ? second.X - first.Right : second.Y - first.Bottom, Is.Zero, name);
        }
    }

    [Test]
    public void StandardFlexPreservesAuthoredGapAndExplicitNativeSeparation()
    {
        var result = FormaHtmlConverter.Convert("""
            <style>
              div.flex { display: flex; gap: 8px; }
            </style>
            <main>
              <div id="Stylesheet" class="flex"></div>
              <div id="Inline" class="flex" style="gap: 3px"></div>
              <div id="NativeValue" style="display: flex" f:Separation="12"></div>
              <f-control id="NativeBox" type="VBoxContainer"></f-control>
            </main>
            """, "flex.html");
        var root = Build(result);
        Assert.Multiple(() =>
        {
            Assert.That(root.FindName<HBoxContainer>("Stylesheet")!.Separation, Is.EqualTo(8));
            Assert.That(root.FindName<HBoxContainer>("Inline")!.Separation, Is.EqualTo(3));
            Assert.That(root.FindName<HBoxContainer>("NativeValue")!.Separation, Is.EqualTo(12));
            Assert.That(float.IsNaN(root.FindName<VBoxContainer>("NativeBox")!.Separation), Is.True);
        });
    }

    [Test]
    public void LegacyFlexKeepsItsThemeDefault()
    {
        var result = FormaHtmlConverter.Convert("""
            <main>
              <div id="Legacy" style="display: flex; flex-direction: column"></div>
            </main>
            """, "flex.fhtml");
        var root = Build(result);
        Assert.That(float.IsNaN(root.FindName<VBoxContainer>("Legacy")!.Separation), Is.True);
    }

    [TestCase("flex.html", "", "0")]
    [TestCase("flex.html", "; gap: normal", "0")]
    [TestCase("flex.html", "; gap: 5px", "5")]
    [TestCase("flex.fhtml", "", null)]
    public void BoundFlexListKeepsTheSameGapDefaultAsOtherFlexLayouts(string path, string gap, string? expected)
    {
        var result = FormaHtmlConverter.Convert($$"""
            <meta name="f-namespace" content="t=clr-namespace:Forma.Xaml.Compiler.Tests;assembly=Forma.Xaml.Compiler.Tests">
            <div data-type="t:ListModel">
              <ul id="L" bind:items="Rows" style="display: flex; flex-direction: column{{gap}}">
                <template data-type="t:RowModel"><div><span bind:text="Name"></span></div></template>
              </ul>
            </div>
            """, path);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var panel = XDocument.Parse(result.Xaml).Descendants()
            .Single(element => element.Name.LocalName == "ItemsPanelTemplate")
            .Elements().Single();
        Assert.Multiple(() =>
        {
            Assert.That(panel.Name.LocalName, Is.EqualTo("VBoxContainer"));
            Assert.That(panel.Attribute("Separation")?.Value, Is.EqualTo(expected));
        });
    }

    [Test]
    public void ResponsiveFlexGapStillReportsItsStructuralLimitation()
    {
        var result = FormaHtmlConverter.Convert("""
            <style>
              div.flex { display: flex; gap: 8px; }
              @media (max-width: 300px) { div.flex { gap: 4px; } }
            </style>
            <div class="flex"></div>
            """, "flex.html");
        var diagnostic = result.Diagnostics.Single(item => item.Code == FormaHtmlDiagnosticCodes.RejectedProperty);
        Assert.Multiple(() =>
        {
            Assert.That(diagnostic.Location.Line, Is.EqualTo(3));
            Assert.That(diagnostic.Message, Does.Contain("'gap' requires a static structural rule"));
        });
    }

    private static Control Build(FormaHtmlResult result)
    {
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        return (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "flex.xaml").Build(null);
    }
}
