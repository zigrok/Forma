// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Xaml.Compiler;
using Forma.Xaml.Compiler.Html;
using NUnit.Framework;

namespace Forma.Xaml.Compiler.Tests;

public sealed class RowModel { public string Name { get; set; } = "n"; public string Mode { get; set; } = "m"; }
public sealed class ListModel { public List<RowModel> Rows { get; } = new() { new RowModel { Name = "a" }, new RowModel { Name = "b" } }; public int Picked { get; set; } }

public sealed class FormaHtmlConverterTest
{
    private const string Menu = """
        <style>
          button.primary { min-width: 120px; min-height: 40px; }
          button.primary:hover { font-weight: bold; }
        </style>
        <div id="Root">
          <div id="Panel" class="panel" style="border-width: 1px; padding: 16px 18px; border-radius: 3px; min-width: 380px">
            <div style="display: flex; flex-direction: column; gap: 10px">
              <button id="Play" class="primary" tabindex="-1" aria-label="Start" onclick="OnPlay">Play</button>
              <span class="hint" style="flex-grow: 1"></span>
            </div>
          </div>
        </div>
        """;

    private static FormaHtmlResult Convert(string html) => FormaHtmlConverter.Convert(html, "view.fhtml");

    private static string Squash(string xaml) => System.Text.RegularExpressions.Regex.Replace(xaml, @"\s+", " ").Replace("\" />", "\"/>").Replace("\">", "\" >").Trim();

    [Test]
    public void Typography_ConvertsLabelSpacingAndTabularNumbers()
    {
        var result = Convert("""<span style="line-height: 1.4; letter-spacing: 2px; font-variant-numeric: tabular-nums">120</span>""");

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain("LineHeightMultiplier=\"1.4\""));
        Assert.That(result.Xaml, Does.Contain("LetterSpacing=\"2\""));
        Assert.That(result.Xaml, Does.Contain("TabularNumbers=\"True\""));
    }

    [Test]
    public void ResponsiveOverlayLowersBoundsAndRejectsInvalidSizes()
    {
        var result = Convert("""<f-overlay><span style="width: clamp(120px, 80%, 360px); height: min(90px, 50%)">Test</span></f-overlay>""");

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain("OverlayPanel.WidthFraction=\"0.8\""));
        Assert.That(result.Xaml, Does.Contain("OverlayPanel.HeightFraction=\"0.5\""));
        Assert.That(result.Xaml, Does.Contain("CustomMinimumSize=\"120,0\""));
        Assert.That(result.Xaml, Does.Contain("CustomMaximumSize=\"360,90\""));
        Assert.That(Convert("""<f-overlay><span style="width: 140%">Test</span></f-overlay>""").Succeeded, Is.False);
    }

    [Test]
    public void MeterAndVectorColorsKeepCssChannelOrderAndTypedThemeResources()
    {
        var result = Convert("""
            <style>
              :root { --accent: #47E4FF; }
              f-radial-meter { accent-color: var(--accent); }
              progress { background-color: #253A4D80; }
              f-ellipse { stroke: var(--accent); fill: #112233; }
            </style>
            <div><f-radial-meter></f-radial-meter><progress></progress><f-ellipse></f-ellipse></div>
            """);

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(Squash(result.Xaml), Does.Contain("Property=\"ArcColor\" Value=\"{DynamicResource accent.color}\""));
        Assert.That(Squash(result.Xaml), Does.Contain("Property=\"TrackColor\" Value=\"#80253A4D\""));
        Assert.That(Squash(result.Xaml), Does.Contain("Property=\"Stroke\" Value=\"{DynamicResource accent}\""));
        Assert.DoesNotThrow(() => FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "meter-paint.fhtml.xaml"));
    }

    [Test]
    public void RadialMeter_ConvertsRangeBindingAndAccessibleLabel()
    {
        var result = Convert("""<f-radial-meter aria-label="Speed" bind:value="Speed" f:Maximum="120"></f-radial-meter>""");

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain("<RadialMeter"));
        Assert.That(result.Xaml, Does.Contain("Value=\"{Binding Speed}\""));
        Assert.That(result.Xaml, Does.Contain("Maximum=\"120\""));
        Assert.That(result.Xaml, Does.Contain("AccessibilityLabel=\"Speed\""));
    }

    [Test]
    public void Spike_ConvertsContainersButtonsLabelsStylesAndFlexToCanonicalXaml()
    {
        var result = Convert(Menu);

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var xaml = Squash(result.Xaml);
        Assert.Multiple(() =>
        {
            Assert.That(xaml, Does.Contain("<Container xmlns=\"https://forma.dev/xaml\""));
            Assert.That(xaml, Does.Contain("<Border x:Name=\"Panel\" Classes=\"panel\" BorderThickness=\"1\" Padding=\"18,16\" CornerRadius=\"3\" CustomMinimumSize=\"380,0\" >"));
            Assert.That(xaml, Does.Contain("<VBoxContainer Separation=\"10\" >"));
            Assert.That(xaml, Does.Contain("<Button x:Name=\"Play\" Classes=\"primary\" FocusMode=\"None\" AccessibilityLabel=\"Start\" Pressed=\"OnPlay\" Text=\"Play\"/>"));
            Assert.That(xaml, Does.Contain("<Label Classes=\"hint\" VerticalSizeFlags=\"Expand\"/>"));
            Assert.That(xaml, Does.Contain("Selector=\"Button.primary\""));
            Assert.That(xaml, Does.Contain("Selector=\"Button.primary:hover\""));
            Assert.That(xaml, Does.Contain("<Setter Property=\"CustomMinimumSize\" Value=\"120,40\"/>"));
            Assert.That(xaml, Does.Contain("<Setter Property=\"FontWeight\" Value=\"Bold\"/>"));
        });
    }

    [Test]
    public void ConvertedXaml_IsAValidView_AndStylesApply()
    {
        var result = Convert(Menu.Replace(" onclick=\"OnPlay\"", string.Empty));

        var root = (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "view.fhtml.xaml").Build(null);
        var play = (Button)NameScope.GetNameScope(root)!.Find("Play")!;

        Assert.That(play.Text, Is.EqualTo("Play"));
        Assert.That(play.FocusMode, Is.EqualTo(FocusMode.None));
        Assert.That(play.CustomMinimumSize, Is.EqualTo(new Microsoft.Xna.Framework.Vector2(120, 40)));
    }

    [Test]
    public void TabContainerTemplate_ReplacesChromeAndPreservesPageSelection()
    {
        var result = FormaHtmlConverter.Convert("""
            <!doctype html>
            <html>
            <head>
              <template for="f-tab-container" id="page-chrome">
                <f-border part="frame"></f-border>
              </template>
            </head>
            <body>
              <div>
                <div id="Pages" role="tablist" style="-f-Template: template(page-chrome)">
                  <div role="tabpanel" id="First"></div>
                  <div role="tabpanel" id="Second"></div>
                </div>
              </div>
            </body>
            </html>
            """, "tab-template.html");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "tab-template.html.xaml").Build(null);
        var tabs = (TabContainer)NameScope.GetNameScope(root)!.Find("Pages")!;
        using var context = new UIContext();
        context.Add(root);
        context.Layout();

        Assert.That(tabs.GetTemplateChild("PART_Frame"), Is.TypeOf<Border>());
        Assert.That(tabs.GetTabControl(0).Visible, Is.True);
        Assert.That(tabs.GetTabControl(1).Visible, Is.False);
        tabs.CurrentTab = 1;
        Assert.That(tabs.GetTabControl(0).Visible, Is.False);
        Assert.That(tabs.GetTabControl(1).Visible, Is.True);
    }

    [Test]
    public void CssColors_AreConvertedFromRrggbbaaToForma()
    {
        var result = Convert("""<div style="background-color: #33CDFF80; padding: 4px"><span>x</span></div>""");

        Assert.That(result.Xaml, Does.Contain("Background=\"#8033CDFF\""));
    }

    [Test]
    public void Bindings_NeedAPath_AndSupportAMode()
    {
        var ok = Convert("""<div><span bind:text="Name; mode=TwoWay"></span></div>""");
        var bad = Convert("""<div><span bind:text="1 + 2"></span></div>""");

        Assert.That(ok.Xaml, Does.Contain("Text=\"{Binding Name, Mode=TwoWay}\""));
        Assert.That(bad.Diagnostics.Single().Code, Is.EqualTo(FormaHtmlDiagnosticCodes.InvalidValue));
    }

    [Test]
    public void Media_LowersToAnAdaptiveCondition_AndTransitionsToStyleTransitions()
    {
        var result = Convert("""
            <style>
              @media (input-modality: pointer) { button.a:hover { opacity: 0.5; } }
              button.b { transition: opacity 150ms; }
            </style>
            <div><button class="a">A</button><button class="b">B</button></div>
            """);

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain("<AdaptiveCondition"));
        Assert.That(result.Xaml, Does.Contain("InputModality=\"Pointer\""));
        Assert.That(result.Xaml, Does.Contain("<FloatTransition"));
        Assert.That(result.Xaml, Does.Contain("Duration=\"00:00:00.1500000\""));
    }

    [Test]
    public void CustomProperties_LowerToLiveResourcesWhereThePropertyCanObserveThem()
    {
        var result = Convert("""
            <style>
              :root { --gap: 12px; --accent: #FF8800; }
              button.a { color: var(--accent); }
            </style>
            <div style="display: flex; gap: var(--gap)"><button class="a">A</button></div>
            """);

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain("Separation=\"{DynamicResource gap}\""));
        Assert.That(result.Xaml, Does.Contain("Value=\"{DynamicResource accent.color}\""));
        Assert.That(result.Xaml, Does.Contain("<x:Single x:Key=\"gap\">12</x:Single>"));
    }

    [TestCase("""<div><script>alert(1)</script></div>""", FormaHtmlDiagnosticCodes.UnknownElement, 1, 6)]
    [TestCase("""<div style="position: absolute"></div>""", FormaHtmlDiagnosticCodes.RejectedProperty, 1, 13)]
    [TestCase("""<div style="width: calc(1px + 2px)"></div>""", FormaHtmlDiagnosticCodes.UnsupportedUnit, 1, 13)]
    [TestCase("""<div style="min-width: 2em"></div>""", FormaHtmlDiagnosticCodes.UnsupportedUnit, 1, 13)]
    [TestCase("""<div style="filter: blur(2px)"></div>""", FormaHtmlDiagnosticCodes.RejectedProperty, 1, 13)]
    [TestCase("""<div style="background: url(x.png)"></div>""", FormaHtmlDiagnosticCodes.RejectedProperty, 1, 13)]
    [TestCase("""<div foo="bar"></div>""", FormaHtmlDiagnosticCodes.UnknownAttribute, 1, 6)]
    [TestCase("""<div><button onclick="doIt()"></button></div>""", FormaHtmlDiagnosticCodes.InvalidValue, 1, 14)]
    [TestCase("""<div><blink></blink></div>""", FormaHtmlDiagnosticCodes.UnknownElement, 1, 6)]
    [TestCase("<div>\n<style>\n a b + c { color: #000000 }\n</style></div>", FormaHtmlDiagnosticCodes.UnsupportedSelector, 3, 2)]
    [TestCase("<div style=\"float: left\"></div>", FormaHtmlDiagnosticCodes.RejectedProperty, 1, 13)]
    public void RejectedConstructs_FailWithAStableCodeAndAnHtmlLocation(string html, string code, int line, int column)
    {
        var result = Convert(html);

        Assert.That(result.Succeeded, Is.False);
        var error = result.Diagnostics.First(d => d.Code == code);
        Assert.Multiple(() =>
        {
            Assert.That(error.Location.FilePath, Is.EqualTo("view.fhtml"));
            Assert.That(error.Location.Line, Is.EqualTo(line));
            Assert.That(error.Location.Column, Is.EqualTo(column));
            Assert.That(error.Message, Is.Not.Empty);
        });
    }

    [Test]
    public void AnErrorInALaterStage_IsMappedBackToTheHtmlLine()
    {
        var html = "<div>\n  <button id=\"A\">One</button>\n  <button\n          id=\"A\">Two</button>\n</div>";
        var result = Convert(html);
        Assert.That(result.Succeeded, Is.True);

        var parsed = new FormaXamlParser().Parse(result.Xaml, "view.fhtml.xaml", new FormaXamlParseOptions());
        var duplicate = parsed.Diagnostics.First(d => d.Code == FormaDiagnosticCodes.DuplicateName);
        var mapped = result.Map.Map("view.fhtml", duplicate.Location.Line);

        Assert.That(mapped, Is.Not.Null);
        Assert.That(mapped!.Line, Is.EqualTo(3)); // the second <button> starts on line 3
    }

    [Test]
    public void SourceMapSidecar_RoundTripsAndRemapsDiagnostics()
    {
        var result = Convert("<div>\n<button f:Bad=\"1\">Go</button></div>");
        var dir = Path.Combine(Path.GetTempPath(), "forma-html-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var xamlPath = Path.Combine(dir, "view.fhtml.xaml");
            File.WriteAllText(xamlPath, result.Xaml);
            File.WriteAllText(xamlPath + ".fhtmlmap", result.Map.Serialize("src/view.fhtml"));
            var badLine = result.Xaml.Split('\n').ToList().FindIndex(l => l.Contains("Bad=")) + 1;

            var remapped = FormaHtmlSourceMap.Remap(new FormaSourceLocation(xamlPath, badLine, 1));

            Assert.That(remapped.FilePath, Is.EqualTo("src/view.fhtml"));
            Assert.That(remapped.Line, Is.EqualTo(2));
        }
        finally { Directory.Delete(dir, true); }
    }

    private static Control Build(string html)
    {
        var result = Convert(html);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        return (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "view.fhtml.xaml").Build(null);
    }

    private static T Find<T>(Control root, string name) where T : Control => (T)NameScope.GetNameScope(root)!.Find(name)!;

    [Test]
    public void Grid_LowersToAGridPanelWithTracksAndPlacement()
    {
        var root = Build("""
            <div style="display: grid; grid-template-columns: 120px 1fr 2fr" id="G">
              <span id="A">a</span><span id="B">b</span><span id="C">c</span>
              <span id="D" style="grid-column: 2 / span 2">d</span>
            </div>
            """);

        var grid = (GridPanel)root;
        Assert.That(grid.ColumnDefinitions.Count, Is.EqualTo(3));
        Assert.That(GridPanel.GetColumn(Find<Label>(root, "D")), Is.EqualTo(1));
        Assert.That(GridPanel.GetRow(Find<Label>(root, "D")), Is.EqualTo(1));
        Assert.That(GridPanel.GetColumnSpan(Find<Label>(root, "D")), Is.EqualTo(2));
    }

    [Test]
    public void Table_LowersToAGridPanelByRowAndCell()
    {
        var root = Build("""
            <table>
              <thead><tr><th>Name</th><th>Score</th></tr></thead>
              <tbody><tr><td id="N">Ana</td><td id="S">10</td></tr></tbody>
            </table>
            """);

        var table = (GridPanel)root;
        Assert.That(table.ColumnDefinitions.Count, Is.EqualTo(2));
        Assert.That(GridPanel.GetRow(Find<Label>(root, "S")), Is.EqualTo(1));
        Assert.That(GridPanel.GetColumn(Find<Label>(root, "S")), Is.EqualTo(1));
        Assert.That(Find<Label>(root, "N").Text, Is.EqualTo("Ana"));
    }

    [Test]
    public void Forms_MapToTheMatchingControls()
    {
        var root = Build("""
            <div style="display: flex; flex-direction: column">
              <input id="T" type="text" value="hi" placeholder="Name">
              <input id="C" type="checkbox" checked>
              <input id="R" type="range" min="0" max="10" step="1" value="3">
            </div>
            """);

        Assert.That(Find<LineEdit>(root, "T").Text, Is.EqualTo("hi"));
        Assert.That(Find<LineEdit>(root, "T").PlaceholderText, Is.EqualTo("Name"));
        Assert.That(Find<CheckBox>(root, "C").Checked, Is.True);
        Assert.That(Find<HSlider>(root, "R").Value, Is.EqualTo(3f));
        Assert.That(Find<HSlider>(root, "R").MaxValue, Is.EqualTo(10f));
    }

    [Test]
    public void Lists_LowerToAColumnOfItems()
    {
        var root = Build("""<ul id="L" style="gap: 4px"><li><span id="A">one</span></li><li><span id="B">two</span></li></ul>""");

        var list = (BoxContainer)root;
        Assert.That(list.Children.Count, Is.EqualTo(2));
    }

    [Test]
    public void Scroll_UsesDataAttributesForScrollModes()
    {
        var root = Build("""<f-scroll id="S" data-vertical="Always" data-horizontal="Disabled" style="min-width: 200px; min-height: 100px"><span>x</span></f-scroll>""");

        Assert.That(Find<ScrollContainer>(root, "S").CustomMinimumSize, Is.EqualTo(new Microsoft.Xna.Framework.Vector2(200, 100)));
    }

    [Test]
    public void Formatter_IsDeterministic_Idempotent_AndKeepsCommentsAndTheConvertedMeaning()
    {
        const string messy = "<!-- keep me -->\n<style>\nbutton.a{min-width:10px;min-height:20px}\n</style>\n<div   id='Root'   style=\"padding:4px 8px;border-width:1px\">\n<button class=\"a\"   onclick=\"OnGo\">Go</button>\n</div>";

        var once = FormaHtmlFormatter.Format(messy, "v.fhtml", out var diagnostics);
        var twice = FormaHtmlFormatter.Format(once, "v.fhtml", out _);

        Assert.That(diagnostics, Is.Empty);
        Assert.That(twice, Is.EqualTo(once));
        Assert.That(once, Does.Contain("<!-- keep me -->"));
        Assert.That(once, Does.Contain("style=\"padding: 4px 8px; border-width: 1px\""));
        Assert.That(once, Does.Contain("button.a {\n    min-width: 10px;\n    min-height: 20px;\n  }"));
        Assert.That(Convert(once).Xaml, Is.EqualTo(Convert(messy.Replace("'Root'", "\"Root\"")).Xaml));
    }

    [Test]
    public void Formatter_LeavesInvalidInputAlone()
    {
        const string broken = "<div><span></div>";

        var result = FormaHtmlFormatter.Format(broken, "v.fhtml", out var diagnostics);

        Assert.That(result, Is.EqualTo(broken));
        Assert.That(diagnostics, Is.Not.Empty);
    }

    [Test]
    public void EveryCatalogEntry_ConvertsToItsFormaTypeAndCompilesAsAView()
    {
        Assert.That(FormaHtmlDialect.Catalog, Is.Not.Empty);
        foreach (var entry in FormaHtmlDialect.Catalog)
        {
            var result = Convert(entry.Html);
            Assert.That(result.Succeeded, Is.True, $"{entry.Name}: {string.Join("; ", result.Diagnostics)}");
            Assert.That(System.Xml.Linq.XDocument.Parse(result.Xaml).Root!.Name.LocalName, Is.EqualTo(entry.FormaType), entry.Name);
            Assert.DoesNotThrow(() => FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests").CompileSre(result.Xaml, "catalog.fhtml.xaml").Build(null), entry.Name);
        }
    }

    [Test]
    public void Formatter_KeepsRawXamlResourcesVerbatim()
    {
        const string source = "<div>\n<f-resources>\n      <Style x:Key=\"A\" Selector=\"Button.a &gt;&gt; Border.b\">\n        <Setter Property=\"Opacity\" Value=\"1\" />\n      </Style>\n</f-resources>\n</div>";

        var once = FormaHtmlFormatter.Format(source, "v.fhtml", out _);
        var twice = FormaHtmlFormatter.Format(once, "v.fhtml", out _);

        Assert.That(twice, Is.EqualTo(once));
        Assert.That(once, Does.Contain("Selector=\"Button.a &gt;&gt; Border.b\""));
        Assert.That(once, Does.Contain("<Setter Property=\"Opacity\" Value=\"1\" />"));
    }

    [Test]
    public void PartSelector_LowersToTheTemplateChildCombinator_AndPartMarksTheElement()
    {
        var result = Convert("<style>button.x:hover::part(chrome) { opacity: 0.5; }</style><div><span part=\"chrome\" class=\"a\">t</span></div>");

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain("Selector=\"Button.x:hover &gt;&gt; Control.part-chrome\""));
        Assert.That(result.Xaml, Does.Contain("Classes=\"part-chrome a\""));
        Assert.That(result.Xaml, Does.Contain("x:Name=\"PART_Chrome\""));
    }

    [Test]
    public void HostAndAttributeSelectors_LowerToTypedSelectors()
    {
        var result = Convert("<style>:host(.k) { opacity: 1; } input[type=checkbox].c { opacity: 0.5; } table.t { opacity: 1; } [role=tablist] { opacity: 1; } select { opacity: 1; }</style><div></div>");

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        foreach (var selector in new[] { "Selector=\".k\"", "Selector=\"CheckBox.c\"", "Selector=\"DataGrid.t\"", "Selector=\"TabContainer\"", "Selector=\"OptionButton\"" })
            Assert.That(result.Xaml, Does.Contain(selector));
    }

    [TestCase("<style>button.x >> f-border.y { opacity: 1; }</style><div></div>", FormaHtmlDiagnosticCodes.UnsupportedSelector, "::part(")]
    [TestCase("<style>button::before { opacity: 1; }</style><div></div>", FormaHtmlDiagnosticCodes.UnsupportedSelector, "Help:")]
    [TestCase("<style>[href=y] { opacity: 1; }</style><div></div>", FormaHtmlDiagnosticCodes.UnsupportedSelector, "Help:")]
    [TestCase("<style>button::part() { opacity: 1; }</style><div></div>", FormaHtmlDiagnosticCodes.UnsupportedSelector, "Help:")]
    public void PartAndSelectorRejections_CarryACodeAndAHelpLine(string html, string code, string fragment)
    {
        var result = Convert(html);

        var error = result.Diagnostics.First(d => d.Code == code);
        Assert.That(error.Message, Does.Contain(fragment));
        Assert.That(error.Location.Line, Is.EqualTo(1));
    }

    [Test]
    public void PartSelector_AppliesToTheNamedPartOfATemplate()
    {
        const string xaml = """
            <Control xmlns="https://forma.dev/xaml" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <Control.Resources><ResourceDictionary>
                <ControlTemplate x:Key="T" TargetType="Button"><Border x:Name="PART_Chrome" Classes="part-chrome" /></ControlTemplate>
              </ResourceDictionary></Control.Resources>
              <Button x:Name="B" Classes="x" Template="{StaticResource T}" />
            </Control>
            """;
        var css = Convert("<style>button.x::part(chrome) { opacity: 0.4; }</style><div></div>");
        var style = System.Xml.Linq.XDocument.Parse(css.Xaml).Descendants().First(e => e.Name.LocalName == "Style");
        var combined = xaml.Replace("</Control.Resources>", style.ToString().Replace(" xmlns=\"https://forma.dev/xaml\"", string.Empty).Replace("<Style", "<Style").Replace("Style>", "Style>") + "</Control.Resources>");
        combined = combined.Replace("</ResourceDictionary></Control.Resources>", "</ResourceDictionary></Control.Resources>");

        var root = (Control)FormaXamlCompiler.CreateSre().CompileSre(xaml.Replace("</ResourceDictionary>", style.ToString().Replace(" xmlns=\"https://forma.dev/xaml\"", string.Empty) + "</ResourceDictionary>"), "t.xaml").Build(null);
        var button = (Button)NameScope.GetNameScope(root)!.Find("B")!;
        var chrome = (Border)button.GetTemplateChild("PART_Chrome")!;

        Assert.That(chrome.Opacity, Is.EqualTo(0.4f));
    }

    private const string ButtonTemplateView = """
        <style>
          button.fancy { -f-Template: template(chrome-button); }
          button.fancy:hover::part(chrome) { opacity: 0.4; }
        </style>
        <template for="button" id="chrome-button">
          <f-border part="chrome" style="border-width: 1px; padding: 2px 14px; border-radius: 3px">
            <slot style="text-align: center"></slot>
          </f-border>
        </template>
        <div><button id="B" class="fancy">Go</button></div>
        """;

    [Test]
    public void ControlTemplate_WithSlotAndPart_BuildsAndTheHostTextFlowsThroughTheSlot()
    {
        var result = Convert(ButtonTemplateView);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain("<ControlTemplate"));
        Assert.That(result.Xaml, Does.Contain("x:Key=\"chrome-button\""));
        Assert.That(result.Xaml, Does.Contain("Text=\"{Binding Text, RelativeSource=TemplatedParent}\""));

        var root = (Control)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests").CompileSre(result.Xaml, "t.fhtml.xaml").Build(null);
        var button = (Button)NameScope.GetNameScope(root)!.Find("B")!;
        var context = new UIContext { ViewportSize = new Microsoft.Xna.Framework.Vector2(300, 200) };
        context.Add(root);
        context.Layout();

        var chrome = (Border)button.GetTemplateChild("PART_Chrome")!;
        Assert.That(chrome, Is.Not.Null);
        Assert.That(chrome.Opacity, Is.EqualTo(1f));
        Assert.That(((TextBlock)button.GetTemplateChild("PART_ButtonText")!).Text, Is.EqualTo("Go"));
    }

    [TestCase("<template for=\"gizmo\" id=\"x\"><div></div></template><div></div>", FormaHtmlDiagnosticCodes.InvalidValue)]
    [TestCase("<template for=\"button\"><div></div></template><div></div>", FormaHtmlDiagnosticCodes.Structure)]
    [TestCase("<template for=\"button\" id=\"x\"><div></div><div></div></template><div></div>", FormaHtmlDiagnosticCodes.Structure)]
    public void ControlTemplateRejections_CarryACodeAndAHelpOrExplanation(string html, string code)
    {
        var error = Convert(html).Diagnostics.First(d => d.Code == code);

        Assert.That(error.Location.Line, Is.EqualTo(1));
        Assert.That(error.Message, Is.Not.Empty);
    }

    private const string ModelNamespace = "xmlns:t=\"clr-namespace:Forma.Xaml.Compiler.Tests;assembly=Forma.Xaml.Compiler.Tests\"";

    [Test]
    public void BoundList_WithAnItemTemplateAndPanel_RealizesRowsFromTheItemsSource()
    {
        var result = Convert("""
            <meta name="f-namespace" content="t=clr-namespace:Forma.Xaml.Compiler.Tests;assembly=Forma.Xaml.Compiler.Tests">
            <div data-type="t:ListModel">
              <ul id="L" bind:items="Rows" style="display: flex; flex-direction: column; gap: 5px">
                <template data-type="t:RowModel"><div><span bind:text="Name"></span></div></template>
              </ul>
            </div>
            """);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain("<DataTemplate"));
        Assert.That(result.Xaml, Does.Contain("ItemsSource=\"{Binding Rows}\""));
        Assert.That(result.Xaml, Does.Contain("<ItemsPanelTemplate"));

        var root = (Control)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests").CompileSre(result.Xaml, "t.fhtml.xaml").Build(null);
        root.DataContext = new ListModel();
        var list = (ItemsControl)NameScope.GetNameScope(root)!.Find("L")!;
        var context = new UIContext { ViewportSize = new Microsoft.Xna.Framework.Vector2(300, 200) };
        context.Add(root);
        context.Layout();

        Assert.That(list.RealizedCount, Is.EqualTo(2));
    }

    [Test]
    public void SelectableList_IsAListBox_AndTableWithItemsIsADataGridWithTemplatedColumns()
    {
        var result = Convert("""
            <meta name="f-namespace" content="t=clr-namespace:Forma.Xaml.Compiler.Tests;assembly=Forma.Xaml.Compiler.Tests">
            <div data-type="t:ListModel">
              <ul id="L" selectable bind:items="Rows" onitemactivated="OnPick"><template data-type="t:RowModel"><div><span bind:text="Name"></span></div></template></ul>
              <table id="G" bind:items="Rows" style="min-width: 500px; min-height: 300px">
                <thead><tr><th width="2*">Name</th><th width="90">Mode</th></tr></thead>
                <tbody><template data-type="t:RowModel"><tr><td><span bind:text="Name"></span></td><td><span bind:text="Mode"></span></td></tr></template></tbody>
              </table>
            </div>
            """);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain("<ListBox"));
        Assert.That(result.Xaml, Does.Contain("SelectionMode=\"Single\""));
        Assert.That(result.Xaml, Does.Contain("ItemActivated=\"OnPick\""));

        var withHandler = result.Xaml.Replace("ItemActivated=\"OnPick\"", string.Empty);
        var root = (Control)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests").CompileSre(withHandler, "t.fhtml.xaml").Build(null);
        root.DataContext = new ListModel();
        var grid = (DataGrid)NameScope.GetNameScope(root)!.Find("G")!;
        var context = new UIContext { ViewportSize = new Microsoft.Xna.Framework.Vector2(600, 400) };
        context.Add(root);
        context.Layout();
        context.Layout();
        context.Layout();

        Assert.That(grid.Columns.Count, Is.EqualTo(2));
        Assert.That(grid.Columns[1].Header, Is.EqualTo("Mode"));
        Assert.That(grid.RealizedCount, Is.EqualTo(2));
    }

    [Test]
    public void AriaTabs_AndDialog_LowerToATabContainerAndABackdropPlusPanel()
    {
        var result = Convert("""
            <div>
              <div id="T" role="tablist"><div role="tabpanel" id="General"><span>g</span></div><div role="tabpanel" id="Sound"><span>s</span></div></div>
              <dialog id="D" backdrop="scrim" class="panel"><span>Sure?</span></dialog>
            </div>
            """);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));

        var root = (Control)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests").CompileSre(result.Xaml, "t.fhtml.xaml").Build(null);
        var tabs = (TabContainer)NameScope.GetNameScope(root)!.Find("T")!;
        Assert.That(tabs.Children.Count, Is.EqualTo(2));
        Assert.That(tabs.GetTabTitle(1), Is.EqualTo("Sound"));
        Assert.That(result.Xaml, Does.Contain("Classes=\"scrim\""));
        Assert.That(NameScope.GetNameScope(root)!.Find("D"), Is.Not.Null);
    }

    [TestCase("<table bind:items=\"Rows\"><thead><tr><th data-sort-by=\"Name\">N</th></tr></thead><tbody><template data-type=\"t:R\"><tr><td>x</td></tr></template></tbody></table>", FormaHtmlDiagnosticCodes.RejectedConstruct)]
    [TestCase("<ul bind:items=\"Rows\"><li>x</li></ul>", FormaHtmlDiagnosticCodes.Structure)]
    [TestCase("<ul bind:items=\"Rows\"></ul>", FormaHtmlDiagnosticCodes.Structure)]
    [TestCase("<ul bind:items=\"Rows\"><template><div></div></template></ul>", FormaHtmlDiagnosticCodes.Structure)]
    [TestCase("<table bind:items=\"Rows\"><tbody><tr><td>x</td></tr></tbody></table>", FormaHtmlDiagnosticCodes.Structure)]
    public void ListAndGridRejections_CarryACodeAndHelp(string html, string code)
    {
        var error = Convert(html).Diagnostics.First(d => d.Code == code);

        Assert.That(error.Message, Is.Not.Empty);
        Assert.That(error.Location.Line, Is.EqualTo(1));
    }

    [Test]
    public void ReducedMotionAndColorSchemeMedia_FollowTheContextPreference()
    {
        var result = Convert("""
            <style>
              span.a { opacity: 1; }
              @media (prefers-reduced-motion: reduce) { span.a { opacity: 0.5; } }
              @media (prefers-color-scheme: dark) { span.a { font-weight: bold; } }
            </style>
            <div><span id="L" class="a">x</span></div>
            """);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "t.fhtml.xaml").Build(null);
        var label = (Label)NameScope.GetNameScope(root)!.Find("L")!;
        using var context = new UIContext { ViewportSize = new Microsoft.Xna.Framework.Vector2(200, 100) };
        context.Add(root);
        Assert.That(label.Opacity, Is.EqualTo(1f));

        context.ReducedMotion = true;
        context.ThemeVariant = ThemeVariant.Dark;

        Assert.That(label.Opacity, Is.EqualTo(0.5f));
        Assert.That(label.FontWeight, Is.EqualTo(UIFontWeight.Bold));
        context.ReducedMotion = false;
        Assert.That(label.Opacity, Is.EqualTo(1f));
    }

    [Test]
    public void Keyframes_AndAnimationOnAnIdRule_LowerToAStoryboardThatBegins()
    {
        var result = Convert("""
            <style>
              @keyframes fade { from { opacity: 0.88; } to { opacity: 1; } }
              #L { animation: fade 140ms ease-out forwards; }
              @keyframes pulse { from { opacity: 1; } 50% { opacity: 0.5; } to { opacity: 1; } }
              #M { animation-name: pulse; animation-duration: 1s; animation-iteration-count: infinite; animation-direction: alternate; }
            </style>
            <div><span id="L">x</span><span id="M">y</span></div>
            """);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain("<Storyboard"));
        Assert.That(result.Xaml, Does.Contain("FillBehavior=\"HoldEnd\""));
        Assert.That(result.Xaml, Does.Contain("RepeatBehavior=\"Forever\""));
        Assert.That(result.Xaml, Does.Contain("AutoReverse=\"True\""));
        Assert.That(result.Xaml, Does.Contain("Easing=\"CubicOut\""));
        Assert.That(result.Xaml, Does.Contain("Time=\"00:00:00.1400000\""));

        var root = (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "t.fhtml.xaml").Build(null);
        Assert.That(root.Resources.TryFind("fade", out var fade) && fade is Storyboard, Is.True);
        Assert.DoesNotThrow(() => ((Storyboard)fade!).Begin(root));
    }

    [TestCase("<style>@keyframes a { from { opacity: 1; } }#x { animation: nope 1s; }</style><div></div>", FormaHtmlDiagnosticCodes.InvalidValue)]
    [TestCase("<style>@keyframes a { from { color: #000000; } }#x { animation: a 1s; }</style><div></div>", FormaHtmlDiagnosticCodes.RejectedProperty)]
    [TestCase("<style>@keyframes a { from { opacity: 1; } }.x { animation: a 1s; }</style><div></div>", FormaHtmlDiagnosticCodes.UnsupportedSelector)]
    [TestCase("<style>@keyframes a { from { opacity: 1; } }#x { animation: a 1s; animation-iteration-count: 3; }</style><div></div>", FormaHtmlDiagnosticCodes.InvalidValue)]
    [TestCase("<style>@font-face { font-family: x; }</style><div></div>", FormaHtmlDiagnosticCodes.RejectedConstruct)]
    public void AnimationRejections_CarryACodeAndAHelpLine(string html, string code)
    {
        var error = Convert(html).Diagnostics.First(d => d.Code == code);

        Assert.That(error.Message, Does.Contain("Help:"));
    }

    [Test]
    public void SmallControls_ProgressDetailsHrColorRectAndRegisteredElements()
    {
        var result = Convert("""
            <meta name="f-element" content="my-label=Label">
            <div>
              <progress id="P" value="3" max="10"></progress>
              <details id="D"><summary>More</summary><span>body</span></details>
              <hr id="H" style="background-color: #33CDFF; min-height: 1px">
              <div id="C" style="background-color: #FF0000; min-width: 4px; min-height: 4px"></div>
              <my-label id="M"></my-label>
            </div>
            """);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));

        var root = (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "t.fhtml.xaml").Build(null);
        var scope = NameScope.GetNameScope(root)!;
        Assert.That(((ProgressBar)scope.Find("P")!).Value, Is.EqualTo(3f));
        Assert.That(((ProgressBar)scope.Find("P")!).MaxValue, Is.EqualTo(10f));
        Assert.That(((FoldableContainer)scope.Find("D")!).Title, Is.EqualTo("More"));
        Assert.That(((ColorRect)scope.Find("H")!).Color, Is.EqualTo(new Microsoft.Xna.Framework.Color(0x33, 0xCD, 0xFF)));
        Assert.That(((ColorRect)scope.Find("C")!).Color, Is.EqualTo(new Microsoft.Xna.Framework.Color(255, 0, 0)));
        Assert.That(scope.Find("M"), Is.TypeOf<Label>());
    }

    [Test]
    public void AnUnregisteredHyphenatedElement_IsRejectedWithHelp()
    {
        var error = Convert("<div><my-thing></my-thing></div>").Diagnostics.First(d => d.Code == FormaHtmlDiagnosticCodes.UnknownElement);

        Assert.That(error.Message, Does.Contain("Help:"));
        Assert.That(error.Message, Does.Contain("f-element"));
    }

    [Test]
    public void BoxModel_PaddingOnAFlexContainerWrapsItInABorder_AndMarginIsOuter()
    {
        var result = Convert("""
            <div id="Root" style="display: flex; flex-direction: column; gap: 4px; padding: 8px; border-width: 1px; margin: 2px 3px; width: 200px">
              <span id="A" style="margin-left: 5px">a</span>
            </div>
            """);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));

        var root = (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "t.fhtml.xaml").Build(null);
        var border = (Border)root;
        var box = (VBoxContainer)border.Children[0];
        Assert.That(border.Padding, Is.EqualTo(new Thickness(8)));
        Assert.That(border.BorderThickness, Is.EqualTo(new Thickness(1)));
        Assert.That(border.Margins, Is.EqualTo(new Thickness(3, 2, 3, 2)));
        Assert.That(border.CustomMinimumSize.X, Is.EqualTo(200f));
        Assert.That(border.CustomMaximumSize.X, Is.EqualTo(200f));
        Assert.That(box.Separation, Is.EqualTo(4f));
        Assert.That(box.Margins, Is.EqualTo(Thickness.Zero));
        Assert.That(((Control)NameScope.GetNameScope(root)!.Find("A")!).Margins, Is.EqualTo(new Thickness(5, 0, 0, 0)));
    }

    [Test]
    public void FlexAlignmentWrapOverflowAndSizes_LowerToForma()
    {
        var result = Convert("""
            <div id="W" style="display: flex; flex-wrap: wrap; gap: 3px; overflow: hidden; max-width: 300px">
              <span>a</span><span>b</span>
            </div>
            <!-- second root ignored -->
            """);
        var wrapped = Convert("""<div id="R" style="display: flex; align-items: center; justify-content: flex-end"><span id="X">a</span><span id="Y" style="align-self: end">b</span></div>""");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(wrapped.Succeeded, Is.True, string.Join("\n", wrapped.Diagnostics));

        var flow = (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "w.fhtml.xaml").Build(null);
        Assert.That(flow, Is.TypeOf<HFlowContainer>());
        Assert.That(flow.ClipContents, Is.True);
        Assert.That(flow.CustomMaximumSize.X, Is.EqualTo(300f));

        var row = (Control)FormaXamlCompiler.CreateSre().CompileSre(wrapped.Xaml, "r.fhtml.xaml").Build(null);
        var scope = NameScope.GetNameScope(row)!;
        Assert.That(((HBoxContainer)row).Alignment, Is.EqualTo(BoxAlignment.End));
        Assert.That(wrapped.Xaml, Does.Contain("x:Name=\"X\"\n        Text=\"a\"\n        VerticalAlignment=\"Center\""));
        Assert.That(wrapped.Xaml, Does.Contain("VerticalAlignment=\"Bottom\""));
        Assert.That(scope.Find("Y"), Is.Not.Null);
    }

    [TestCase("""<div style="position: absolute"></div>""", FormaHtmlDiagnosticCodes.RejectedProperty)]
    [TestCase("""<div style="width: 50%"></div>""", FormaHtmlDiagnosticCodes.UnsupportedUnit)]
    [TestCase("""<div style="flex-shrink: 1"></div>""", FormaHtmlDiagnosticCodes.RejectedProperty)]
    [TestCase("""<div style="box-sizing: content-box"></div>""", FormaHtmlDiagnosticCodes.InvalidValue)]
    [TestCase("""<div style="overflow: auto"></div>""", FormaHtmlDiagnosticCodes.RejectedProperty)]
    public void LayoutRejections_CarryAHelpLineNamingTheAlternative(string html, string code)
    {
        var error = Convert(html).Diagnostics.First(d => d.Code == code);

        Assert.That(error.Message, Does.Contain("Help:"));
    }

    [Test]
    public void DataAttributes_AreStateThatSelectorsMatch_AndIsWhereAndStructuralSelectorsLower()
    {
        var result = Convert("""
            <style>
              span[data-state=open] { opacity: 0.5; }
              span:is(.a, .b):first-child { font-weight: bold; }
              span.c:nth-child(2) { opacity: 0.25; }
              button[disabled] { opacity: 0.4; }
            </style>
            <div><span id="S" class="a" data-state="open">x</span><span id="T" class="c">y</span></div>
            """);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain("DataSet=\"state=open\""));
        Assert.That(result.Xaml, Does.Contain("Selector=\"Label[data-state=open]\""));
        Assert.That(result.Xaml, Does.Contain("Label.a:first-child, Label.b:first-child"));
        Assert.That(result.Xaml, Does.Contain("Button:disabled"));

        var root = (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "t.fhtml.xaml").Build(null);
        var s1 = (Label)NameScope.GetNameScope(root)!.Find("S")!;
        var t1 = (Label)NameScope.GetNameScope(root)!.Find("T")!;
        Assert.That(s1.Opacity, Is.EqualTo(0.5f));
        Assert.That(s1.FontWeight, Is.EqualTo(UIFontWeight.Bold));
        Assert.That(t1.Opacity, Is.EqualTo(0.25f));
        s1.SetData("state", "closed");
        Assert.That(s1.Opacity, Is.EqualTo(1f));
    }

    [Test]
    public void FocusVisible_BecomesFocusUnderKeyboardAndGamepadModality()
    {
        var result = Convert("<style>button.k:focus-visible { opacity: 0.5; }</style><div><button class=\"k\">a</button></div>");

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain("InputModality=\"Keyboard\""));
        Assert.That(result.Xaml, Does.Contain("InputModality=\"Gamepad\""));
        Assert.That(result.Xaml, Does.Contain("Button.k:focus"));
    }

    [TestCase("<style>span + span { opacity: 1; }</style><div></div>")]
    [TestCase("<style>span ~ span { opacity: 1; }</style><div></div>")]
    [TestCase("<style>@media (prefers-reduced-motion: reduce) { button.k:focus-visible { opacity: 1; } }</style><div></div>")]
    public void SiblingCombinatorsAndFocusVisibleInMedia_AreRejectedWithHelp(string html)
    {
        var error = Convert(html).Diagnostics.First(d => d.Code == FormaHtmlDiagnosticCodes.UnsupportedSelector);

        Assert.That(error.Message, Does.Contain("Help:"));
    }

    [Test]
    public void Effects_ShadowGradientTransformRadiusAndText_LowerToTheRenderer()
    {
        var result = Convert("""
            <div><f-border id="B" style="box-shadow: 0 2px 4px 1px #80000000; background: linear-gradient(180deg, #000000, #FFFFFF); border-radius: 3px 4px; transform: scale(1.5)"><span id="T" style="text-shadow: 1px 1px #000000; text-transform: uppercase; white-space: nowrap; font-style: italic">x</span></f-border></div>
            """);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "t.fhtml.xaml").Build(null);
        var border = (Border)NameScope.GetNameScope(root)!.Find("B")!;
        Assert.That(border.Shadows.Count, Is.EqualTo(1));
        Assert.That(border.Shadows[0].BlurRadius, Is.EqualTo(4f));
        Assert.That(border.Background, Is.TypeOf<LinearGradientBrush>());
        Assert.That(((LinearGradientBrush)border.Background!).GradientStops.Count, Is.EqualTo(2));
        Assert.That(border.RenderTransform, Is.TypeOf<ScaleTransform>());
        Assert.That(border.CornerRadius, Is.EqualTo(new CornerRadius(3, 4, 3, 4)));
        var label = (Label)NameScope.GetNameScope(root)!.Find("T")!;
        Assert.That(label.TextShadowOffset, Is.EqualTo(new Microsoft.Xna.Framework.Vector2(1, 1)));
        Assert.That(label.FontStyle, Is.EqualTo(UIFontStyle.Italic));
    }

    [TestCase("""<div style="outline: 1px solid #000000"></div>""")]
    [TestCase("""<div style="mix-blend-mode: multiply"></div>""")]
    [TestCase("""<div style="transform: skew(4deg)"></div>""")]
    [TestCase("""<div style="background: url(a.png)"></div>""")]
    public void UnsupportedEffects_AreRejectedWithHelp(string html)
    {
        var error = Convert(html).Diagnostics.First(d => d.Code is FormaHtmlDiagnosticCodes.RejectedProperty);

        Assert.That(error.Message, Does.Contain("Help:"));
    }

    [Test]
    public void ImgWithSvgSource_IsAnImageWithAnAccessibleName()
    {
        var result = Convert("<div><img id=\"I\" src=\"icon.svg\" alt=\"Close\"></div>");

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain("<Image"));
        Assert.That(result.Xaml, Does.Contain("ScalableSource=\"icon.svg\""));
        Assert.That(result.Xaml, Does.Contain("AccessibilityLabel=\"Close\""));
    }

    [TestCase("<div><img src=\"a.png\"></div>", FormaHtmlDiagnosticCodes.RejectedConstruct)]
    [TestCase("<div><svg></svg></div>", FormaHtmlDiagnosticCodes.RejectedConstruct)]
    [TestCase("<div style=\"font-family: Arial\"></div>", FormaHtmlDiagnosticCodes.RejectedProperty)]
    public void ImageAndFontRejections_CarryAHelpLine(string html, string code)
    {
        var error = Convert(html).Diagnostics.First(d => d.Code == code);

        Assert.That(error.Message, Does.Contain("Help:"));
    }

    [Test]
    public void ItemSelectors_LiAndTr_LowerToTemplateChildren_AndAnimationListsMakeSeveralStoryboards()
    {
        var result = Convert("""
            <style>
              ul.l li:hover { opacity: 0.9; }
              table.g tr:selected { opacity: 1; }
              @keyframes a { from { opacity: 0.5; } to { opacity: 1; } }
              @keyframes b { from { opacity: 1; } to { opacity: 0.5; } }
              #R { animation: a 100ms, b 200ms alternate; }
            </style>
            <div id="R"></div>
            """);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain("ItemsControl.l &gt;&gt; ListBoxItem:hover"));
        Assert.That(result.Xaml, Does.Contain("DataGrid.g &gt;&gt; DataGridRow:selected"));
        Assert.That(result.Xaml, Does.Contain("x:Key=\"a\""));
        Assert.That(result.Xaml, Does.Contain("x:Key=\"b\""));
    }

    [Test]
    public void OnChange_OnATextInput_IsTheTextChangedEvent()
    {
        var result = Convert("<div><input type=\"text\" onchange=\"OnEdited\"></div>");

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain("TextChanged=\"OnEdited\""));
    }

    [TestCase("button.sample-button:hover", "Button.sample-button:hover")]
    [TestCase("ul.list li:selected", "ItemsControl.list >> ListBoxItem:selected")]
    [TestCase("[data-state=open]", "[data-state=open]")]
    [TestCase("input[type=checkbox]:checked", "CheckBox:checked")]
    public void TryLowerSelector_TurnsAnHtmlSelectorIntoAFormaOne(string html, string expected)
    {
        Assert.That(FormaHtmlConverter.TryLowerSelector(html, out var lowered, out var error), Is.True, error);
        Assert.That(lowered, Is.EqualTo(expected));
    }

    [Test]
    public void TryLowerSelector_RejectsSelectorsOutsideTheDialectWithHelp()
    {
        Assert.That(FormaHtmlConverter.TryLowerSelector("a + b", out _, out var error), Is.False);
        Assert.That(error, Does.Contain("Help:"));
    }

    [TestCase("<div><span>")]
    [TestCase("<div></span></div>")]
    [TestCase("text <div></div>")]
    [TestCase("<div></div><div></div>")]
    [TestCase("<div><marquee></marquee></div>")]
    [TestCase("<div bogus=\"1\"></div>")]
    [TestCase("<div style=\"colour: red\"></div>")]
    [TestCase("<div style=\"width: 3em\"></div>")]
    [TestCase("<div style=\"display: table\"></div>")]
    [TestCase("<div style=\"flex-direction: diagonal; display: flex\"></div>")]
    [TestCase("<div style=\"gap: 4px\"></div>")]
    [TestCase("<div style=\"color: red\"></div>")]
    [TestCase("<div style=\"opacity: lots\"></div>")]
    [TestCase("<div style=\"padding: 1px 2px 3px 4px 5px\"></div>")]
    [TestCase("<div><span>a<b>x</b></span></div>")]
    [TestCase("<style>div::after { opacity: 1; }</style><div></div>")]
    [TestCase("<style>div:nope { opacity: 1; }</style><div></div>")]
    [TestCase("<style>div { opacity: 1 !important; }</style><div></div>")]
    [TestCase("<style>@import url(x.css);</style><div></div>")]
    [TestCase("<style>div { opacity }</style><div></div>")]
    [TestCase("<style>div { opacity: 1;</style><div></div>")]
    [TestCase("<style>:root { color: red; }</style><div></div>")]
    [TestCase("<style>f-border { background-color: var(--nope); }</style><div></div>")]
    [TestCase("<div onclick=\"alert(1)\"></div>")]
    [TestCase("<div ondblclick=\"OnX\"></div>")]
    [TestCase("<div tabindex=\"5\"></div>")]
    [TestCase("<div dir=\"sideways\"></div>")]
    [TestCase("<f-control></f-control>")]
    [TestCase("<div bind:text=\"a b\"></div>")]
    [TestCase("<meta name=\"viewport\" content=\"x\"><div></div>")]
    [TestCase("<link rel=\"stylesheet\" href=\"x.css\"><div></div>")]
    public void EveryError_CarriesAHelpLine(string html)
    {
        var errors = Convert(html).Diagnostics.Where(d => d.Severity == FormaDiagnosticSeverity.Error).ToList();

        Assert.That(errors, Is.Not.Empty, "the snippet should be rejected: " + html);
        foreach (var error in errors) Assert.That(error.Message, Does.Contain("Help:"), error.Code + ": " + error.Message);
    }

    [TestCase("#Panel *", "#Panel *")]
    [TestCase("* > span.a", "* > Label.a")]
    [TestCase("*", "*")]
    public void TryLowerSelector_KeepsTheUniversalSelector(string html, string expected)
    {
        Assert.That(FormaHtmlConverter.TryLowerSelector(html, out var lowered, out var error), Is.True, error);
        Assert.That(lowered, Is.EqualTo(expected));
    }

    [Test]
    public void AnIdOnAnyElement_BecomesTheControlName_SoSelectorsAndQueriesFindIt()
    {
        var result = Convert("<div><f-color-rect id=\"Rule\" style=\"min-height: 1px\"></f-color-rect><hr id=\"Hr\"><progress id=\"P\"></progress></div>");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "t.fhtml.xaml").Build(null);

        Assert.That(Forma.Xaml.StyleQuery.Select(root, "#Rule").Count, Is.EqualTo(1));
        Assert.That(Forma.Xaml.StyleQuery.Select(root, "#Hr").Count, Is.EqualTo(1));
        Assert.That(Forma.Xaml.StyleQuery.Select(root, "#P").Count, Is.EqualTo(1));
    }

    [Test]
    public void Details_IsCollapsedUnlessOpen_AndAFoldedContainerHidesItsChildren()
    {
        var result = Convert("<div><details id=\"D\"><summary>More</summary><span id=\"S\">body</span></details><details id=\"O\" open><summary>Open</summary><span id=\"T\">x</span></details></div>");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "t.fhtml.xaml").Build(null);
        var scope = NameScope.GetNameScope(root)!;

        Assert.That(((FoldableContainer)scope.Find("D")!).Folded, Is.True);
        Assert.That(((Control)scope.Find("S")!).Visible, Is.False, "the child of a collapsed section is hidden");
        Assert.That(((FoldableContainer)scope.Find("O")!).Folded, Is.False);
        Assert.That(((Control)scope.Find("T")!).Visible, Is.True);
    }

    [Test]
    public void ProgressShorterThanTheMinimum_IsRejectedWithHelp()
    {
        var error = Convert("<div><progress value=\"1\" style=\"height: 8px\"></progress></div>").Diagnostics.First(d => d.Code == FormaHtmlDiagnosticCodes.InvalidValue);

        Assert.That(error.Message, Does.Contain("Help:"));
        Assert.That(error.Message, Does.Contain("20px"));
    }

    [Test]
    public void AFixedWidth_IsHonoredByTheLayoutInAColumn_ForAnyControl()
    {
        var result = Convert("<div style=\"display: flex; flex-direction: column; width: 800px\"><progress id=\"P\" value=\"1\" style=\"width: 300px; min-height: 20px; align-self: flex-start\"></progress><span id=\"L\" style=\"width: 120px\">x</span><button id=\"B\" style=\"width: 200px\">b</button></div>");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "t.fhtml.xaml").Build(null);
        var context = new UIContext { ViewportSize = new Microsoft.Xna.Framework.Vector2(1000, 400) };
        context.Add(root);
        context.Layout();
        var scope = NameScope.GetNameScope(root)!;

        Assert.That(((Control)scope.Find("P")!).Size.X, Is.EqualTo(300f));
        Assert.That(((Control)scope.Find("L")!).Size.X, Is.EqualTo(120f));
        Assert.That(((Control)scope.Find("B")!).Size.X, Is.EqualTo(200f));
    }

    [TestCase("<div><span style=\"box-shadow: 0 1px 2px #000000\">x</span></div>")]
    [TestCase("<div><button style=\"background: linear-gradient(#000000, #FFFFFF)\">x</button></div>")]
    public void BoxEffectsOnANonBox_AreRejectedWithHelp(string html)
    {
        var error = Convert(html).Diagnostics.First(d => d.Code == FormaHtmlDiagnosticCodes.RejectedProperty);

        Assert.That(error.Message, Does.Contain("Help:"));
        Assert.That(error.Message, Does.Contain("wraps it"));
    }

    [Test]
    public void AFixedWidth_HoldsInsideAScrollAreasColumnToo()
    {
        var result = Convert("<f-scroll data-vertical=\"Auto\" data-horizontal=\"Disabled\" style=\"min-width: 600px; min-height: 390px\"><div style=\"display: flex; flex-direction: column; gap: 6px; margin: 6px\" f:HorizontalSizeFlags=\"Expand\"><div style=\"display: flex; gap: 8px\"><span>Music</span></div><progress id=\"P\" value=\"1\" style=\"width: 300px; min-height: 20px; align-self: flex-start\"></progress></div></f-scroll>");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "t.fhtml.xaml").Build(null);
        var context = new UIContext { ViewportSize = new Microsoft.Xna.Framework.Vector2(1000, 500) };
        context.Add(root);
        context.Layout();
        context.Layout();

        Assert.That(((Control)NameScope.GetNameScope(root)!.Find("P")!).Size.X, Is.EqualTo(300f));
    }

    [Test]
    public void AnimationNone_IsAcceptedAndMakesNoStoryboard()
    {
        var result = Convert("<style>@keyframes f { from { opacity: 0; } to { opacity: 1; } } #a { animation: f 100ms; } @media (prefers-reduced-motion: reduce) { #a { animation: none; } }</style><div><span id=\"a\">x</span></div>");

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain("<Storyboard"));
    }
}
