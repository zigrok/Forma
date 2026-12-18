// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Xaml.Compiler.Html;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using System.Reflection;

namespace Forma.Xaml.Compiler.Tests;

public sealed class StandardHtmlDocumentTest
{
    [Test]
    public void SvgObjectFitReportsUnsupportedValuesAndSelectorSubjects()
    {
        var value = FormaHtmlConverter.Convert(
            """<img src="local.svg" style="object-fit: none">""", "Image.html");
        var selector = FormaHtmlConverter.Convert(
            """<style>div, img { object-fit: scale-down; }</style><img src="local.svg">""", "Image.html");
        var legacy = FormaHtmlConverter.Convert(
            """<img src="local.svg" style="object-fit: scale-down" />""", "Image.fhtml");

        Assert.Multiple(() =>
        {
            Assert.That(value.Diagnostics.Select(diagnostic => diagnostic.Code), Does.Contain(FormaHtmlDiagnosticCodes.InvalidValue));
            Assert.That(selector.Diagnostics.Select(diagnostic => diagnostic.Code), Does.Contain(FormaHtmlDiagnosticCodes.UnsupportedSelector));
            Assert.That(legacy.Diagnostics.Select(diagnostic => diagnostic.Code), Does.Contain(FormaHtmlDiagnosticCodes.UnknownProperty));
        });
    }

    [Test]
    public void MetadataLinksPreserveTheRenderedTreeAndDependencies()
    {
        const string body = "<main><p>Rendered text</p></main>";
        const string metadata = """
            <link rel="author" href="mailto:author@example.test">
            <link rel=" Help " href="https://example.test/specification">
            <link rel="license" href="https://example.test/license">
            <link rel="canonical" href="https://example.test/current">
            <link rel="match" href="reference.html">
            <link rel="mismatch" href="unexpected.html">
            """;
        var document = FormaHtmlConverter.Convert($"<!doctype html>{metadata}{body}", "View.html");
        var plain = FormaHtmlConverter.Convert($"<!doctype html>{body}", "View.html");

        Assert.Multiple(() =>
        {
            Assert.That(document.Succeeded, Is.True, string.Join("\n", document.Diagnostics));
            Assert.That(document.Xaml, Is.EqualTo(plain.Xaml));
            Assert.That(document.Map.Dependencies, Is.Empty);
        });
    }

    [TestCase("View.fhtml", "author", "https://example.test/author", FormaHtmlDiagnosticCodes.RejectedConstruct)]
    [TestCase("View.html", "preload", "https://example.test/font.ttf", FormaHtmlDiagnosticCodes.RejectedConstruct)]
    [TestCase("View.html", "STYLESHEET", "https://example.test/theme.css", FormaHtmlDiagnosticCodes.LinkTarget)]
    public void MetadataLinkSupportRetainsLegacyAndAssetDiagnostics(string path, string relation, string href, string code)
    {
        var html = $"<link rel=\"{relation}\" href=\"{href}\"><main>Rendered text</main>";
        var document = FormaHtmlConverter.Convert(html, path);

        Assert.That(document.Diagnostics.Select(diagnostic => diagnostic.Code), Does.Contain(code));
    }

    [Test]
    public void FocusVisibleOutlineUsesInputModalityWithoutChangingLayout()
    {
        var result = FormaHtmlConverter.Convert("""
            <!doctype html>
            <style>
              :root { --focus: #24d4ff; }
              input[type=text].field:focus-visible { outline: 2px solid var(--focus); outline-offset: 3px; }
            </style>
            <input type="text" class="field" value="Sample">
            """, "Outline.html");

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var field = (LineEdit)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests")
            .CompileSre(result.Xaml, "Outline.xaml").Build(null);
        field.Size = new Vector2(174, 44);
        using var context = new UIContext { InputModality = InputModality.Keyboard };
        context.Add(field);
        context.Layout();
        var minimum = field.GetMinimumSize();
        var bounds = field.Bounds;

        context.SetFocus(field);
        context.Layout();
        Assert.Multiple(() =>
        {
            Assert.That(context.FocusedControl, Is.SameAs(field));
            Assert.That(field.OutlineWidth, Is.EqualTo(2));
            Assert.That(field.OutlineOffset, Is.EqualTo(3));
            Assert.That(((SolidColorBrush)field.OutlineBrush).Color, Is.EqualTo(new Color(36, 212, 255)));
            Assert.That(field.GetMinimumSize(), Is.EqualTo(minimum));
            Assert.That(field.Bounds, Is.EqualTo(bounds));
        });

        context.InputModality = InputModality.Gamepad;
        context.Layout();
        Assert.That(field.OutlineWidth, Is.EqualTo(2));
        context.InputModality = InputModality.Pointer;
        context.Layout();
        Assert.That(field.OutlineWidth, Is.Zero);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void MixedFocusVisibleSelectorsKeepOrdinaryFocusAndMediaCascade(bool useIs)
    {
        const string field = "input.example:focus::part(field)";
        const string action = "button.example:focus-visible";
        var mixed = $"{field}, {(useIs ? "button:is(.example, .other):focus-visible" : action)}";
        const string outline = "{ outline: 2px solid #24d4ff; outline-offset: 3px; }";
        var split = $"{field} {outline} {action} {outline}";

        var splitStates = Measure(split);
        Assert.That(Measure($"{mixed} {outline}"), Is.EqualTo(splitStates));
        Assert.That(splitStates, Is.EqualTo(new[]
        {
            (2f, 3f, 0f), (2f, 3f, 2f), (2f, 2f, 2f), (2f, 3f, 0f)
        }));

        static (float FieldWidth, float FieldOffset, float ButtonWidth)[] Measure(string rules)
        {
            var result = FormaHtmlConverter.Convert($$"""
                <!doctype html>
                <style>
                    input.example { -f-Template: template(chrome); }
                    {{rules}}
                    @media (input-modality: gamepad) {
                        input.example:focus::part(field) { outline-offset: 2px; }
                    }
                </style>
                <template for="input" id="chrome">
                    <f-border part="field">
                        <f-control type="LineEditPresenter" id="PART_EditorPresenter"></f-control>
                    </f-border>
                </template>
                <main>
                    <input type="text" id="Field" class="example" value="Sample">
                    <button id="Action" class="example">Continue</button>
                </main>
                """, "mixed-focus.html");
            Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
            var root = (Control)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests")
                .CompileSre(result.Xaml, "mixed-focus.xaml").Build(null);
            using var context = new UIContext { ViewportSize = new Vector2(380, 240) };
            context.Add(root);
            context.Layout();
            var field = root.FindName<LineEdit>("Field")!;
            var part = (Border)field.GetTemplateChild("PART_Field")!;
            var button = root.FindName<Button>("Action")!;
            var states = new List<(float, float, float)>();
            foreach (var mode in new[] { InputModality.Pointer, InputModality.Keyboard, InputModality.Gamepad, InputModality.Pointer })
            {
                context.InputModality = mode;
                context.SetFocus(field);
                context.Layout();
                var fieldWidth = part.OutlineWidth;
                var fieldOffset = part.OutlineOffset;
                context.SetFocus(button);
                context.Layout();
                states.Add((fieldWidth, fieldOffset, button.OutlineWidth));
            }
            return states.ToArray();
        }
    }

    [TestCase("visible", false)]
    [TestCase("hidden", true)]
    public void ExplicitBorderOverflowControlsRoundedAndRectangularClipping(string overflow, bool clip)
    {
        var result = FormaHtmlConverter.Convert($$"""
            <!doctype html>
            <style>f-border.panel { border-radius: 11px; overflow: {{overflow}}; }</style>
            <f-border class="panel"><span>Nested content</span></f-border>
            """, "Overflow.html");

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var border = (Border)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests")
            .CompileSre(result.Xaml, "Overflow.xaml").Build(null);
        using var context = new UIContext();
        context.Add(border);
        context.Layout();
        Assert.Multiple(() =>
        {
            Assert.That(border.CornerRadius, Is.EqualTo(new CornerRadius(11)));
            Assert.That(border.ClipContents, Is.EqualTo(clip));
            Assert.That(border.ClipRoundedContents, Is.EqualTo(clip));
            Assert.That(new Border().ClipRoundedContents, Is.True);
        });
    }

    [TestCase("#6b6b6b transparent", true)]
    [TestCase("var(--thumb) var(--track)", true)]
    [TestCase("auto", false)]
    public void ScrollbarColorStylesBothNativeBars(string declaration, bool custom)
    {
        var result = FormaHtmlConverter.Convert($$"""
            <!doctype html>
            <style>
              :root { --thumb: #6b6b6b; --track: transparent; }
              f-scroll.results { scrollbar-color: {{declaration}}; }
            </style>
            <f-scroll class="results"><span>Results</span></f-scroll>
            """, "Results.html");

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var scroll = (ScrollContainer)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests")
            .CompileSre(result.Xaml, "Results.xaml").Build(null);
        using var context = new UIContext();
        context.Add(scroll);
        context.Layout();
        var expected = custom ? new ScrollBarColors(new Color(107, 107, 107), Color.Transparent) : default;
        Assert.That(scroll.VerticalScrollBar.Colors, Is.EqualTo(expected));
        Assert.That(scroll.HorizontalScrollBar.Colors, Is.EqualTo(expected));
    }

    [Test]
    public void RangeInputHonorsTheStandardAccentColor()
    {
        var result = FormaHtmlConverter.Convert("""
            <!doctype html>
            <style>input[type=range].level { accent-color: #45cadd; }</style>
            <input class="level" type="range" min="0" max="100" value="72">
            """, "Level.html");

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var slider = (HSlider)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests")
            .CompileSre(result.Xaml, "Level.xaml").Build(null);
        using var context = new UIContext();
        context.Add(slider);
        context.Layout();
        Assert.That(slider.AccentColor, Is.EqualTo(new Color(69, 202, 221)));
        Assert.That(slider.Value, Is.EqualTo(72));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void StandardRangePointerUsesTheDrawnThumbTravel(bool rtl)
    {
        // Click and drag values measured in Chromium from this same fixture at a 218x36 viewport.
        var fixture = Path.Combine(AppContext.BaseDirectory, "Fixtures", "RangePointerTravel.html");
        var result = FormaHtmlConverter.Convert(File.ReadAllText(fixture), fixture);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var slider = (HSlider)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests")
            .CompileSre(result.Xaml, "RangePointerTravel.g.xaml").Build(null);
        slider.LayoutDirection = rtl ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight;
        using var context = new UIContext { ViewportSize = new Vector2(218, 36) };
        context.Add(slider);
        context.Layout();

        Point Position(int x, int y = 18) => new Point(rtl ? 218 - x : x, y);
        void Press(int x, int y = 18)
        {
            var position = Position(x, y);
            context.InjectPointerMove(position);
            context.InjectPointerPress(position);
        }

        Assert.That(slider.Bounds, Is.EqualTo(new Rectangle(0, 0, 218, 36)));
        var clickValues = new List<float>();
        foreach (var x in new[] { 8, 14, 54, 164, 204, 210 })
        {
            slider.Value = 50;
            Press(x);
            context.InjectPointerRelease(Position(x));
            clickValues.Add(slider.Value);
        }
        Assert.That(clickValues, Is.EqualTo(new[] { 0f, 3f, 23f, 77f, 97f, 100f }));

        foreach (var (start, y, xs, expected) in new[]
        {
            (54, 18, new[] { 55, 56, 60, 110, 210, 217 }, new[] { 23f, 23f, 24f, 26f, 50f, 100f, 100f }),
            (114, 18, new[] { 115, 116, 130, 166, 216 }, new[] { 50f, 53f, 53f, 60f, 78f, 100f }),
            (114, 9, Array.Empty<int>(), new[] { 52f }),
            (114, 26, Array.Empty<int>(), new[] { 52f }),
        })
        {
            slider.Value = 50;
            Press(start, y);
            var measured = new List<float> { slider.Value };
            foreach (var x in xs)
            {
                context.InjectPointerMove(Position(x, y));
                measured.Add(slider.Value);
            }
            context.InjectPointerRelease(Position(xs.LastOrDefault(start), y));
            Assert.That(measured, Is.EqualTo(expected));
        }
    }

    [Test]
    public void LegacyFhtmlAndNativeSlidersKeepFullBoundsPointerTravel()
    {
        var legacy = FormaHtmlConverter.Convert("""
            <input type="range" style="min-width: 218px; min-height: 36px" f:AccentColor="#52e6f3">
            """, "LegacyRange.fhtml");
        Assert.That(legacy.Succeeded, Is.True, string.Join("\n", legacy.Diagnostics));
        var compiled = (HSlider)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests")
            .CompileSre(legacy.Xaml, "LegacyRange.g.xaml").Build(null);
        var native = new HSlider { AccentColor = new Color(82, 230, 243) };
        foreach (var slider in new[] { compiled, native })
        {
            slider.Size = new Vector2(218, 36);
            slider.Value = 50;
            using var context = new UIContext { ViewportSize = slider.Size };
            context.Add(slider);
            context.Layout();
            var start = new Point(54, 18);
            context.InjectPointerMove(start);
            context.InjectPointerPress(start);
            Assert.That(slider.Value, Is.EqualTo(25));
            context.InjectPointerMove(new Point(164, 18));
            Assert.That(slider.Value, Is.EqualTo(75));
            context.InjectPointerRelease(new Point(164, 18));
        }
    }

    [TestCase("auto", false, "auto", ScrollBarVisibility.Auto)]
    [TestCase("stable", true, "scroll", ScrollBarVisibility.Always)]
    public void VerticalScrollbarPoliciesLowerToStyleableProperties(string gutter, bool reserve, string overflow, ScrollBarVisibility mode)
    {
        var result = FormaHtmlConverter.Convert($$"""
            <!doctype html>
            <style>f-scroll.results { overflow-y: {{overflow}}; scrollbar-gutter: {{gutter}}; }</style>
            <f-scroll class="results"><span>Results</span></f-scroll>
            """, "Results.html");

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var scroll = (ScrollContainer)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests")
            .CompileSre(result.Xaml, "Results.xaml").Build(null);
        using var context = new UIContext();
        context.Add(scroll);
        context.Layout();
        Assert.Multiple(() =>
        {
            Assert.That(scroll.ReserveVerticalGutter, Is.EqualTo(reserve));
            Assert.That(scroll.VerticalScrollMode, Is.EqualTo(mode));
        });
    }

    [Test]
    public void TwoSidedScrollbarGutterHasAnExplicitDiagnostic()
    {
        var result = FormaHtmlConverter.Convert("""<f-scroll style="scrollbar-gutter: stable both-edges"></f-scroll>""", "Results.html");
        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Diagnostics.Select(diagnostic => diagnostic.Message), Has.Some.Contains("auto and stable on the vertical axis"));
    }

    [Test]
    public void SolidBorderSidesUseTypedBrushesAndPreserveTheFallback()
    {
        const string html = """
            <!doctype html>
            <style>
              :root { --edge-accent: #38DCEC; }
              .frame { border-top-color: var(--edge-accent); border-bottom-color: transparent; }
            </style>
            <div class="frame" style="border-width: 3px 2px 1px; border-color: #334859; border-style: solid;
              border-right-color: #092A44; border-left-color: #345678; border-radius: 6px">
              <span>Instrument</span>
            </div>
            """;

        var result = FormaHtmlConverter.Convert(html, "BorderSides.html");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var border = (Border)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests")
            .CompileSre(result.Xaml, "BorderSides.xaml").Build(null);
        using var context = new UIContext();
        context.Add(border);
        context.Layout();

        Assert.Multiple(() =>
        {
            Assert.That(((SolidColorBrush)border.BorderBrush).Color, Is.EqualTo(new Color(51, 72, 89)));
            Assert.That(((SolidColorBrush)border.BorderTopBrush).Color, Is.EqualTo(new Color(56, 220, 236)));
            Assert.That(((SolidColorBrush)border.BorderRightBrush).Color, Is.EqualTo(new Color(9, 42, 68)));
            Assert.That(((SolidColorBrush)border.BorderBottomBrush).Color, Is.EqualTo(Color.Transparent));
            Assert.That(((SolidColorBrush)border.BorderLeftBrush).Color, Is.EqualTo(new Color(52, 86, 120)));
            Assert.That(border.BorderThickness, Is.EqualTo(new Thickness(2, 3, 2, 1)));
            Assert.That(border.CornerRadius, Is.EqualTo(new CornerRadius(6)));
        });
    }

    [TestCase("border-color: #FF0000 #0000FF", "individual edges")]
    [TestCase("border-style: dashed", "support solid borders")]
    public void UnsupportedBorderShorthandAndStylesHaveExplicitDiagnostics(string declaration, string help)
    {
        var result = FormaHtmlConverter.Convert($"""<f-border style="{declaration}"></f-border>""", "BorderSides.html");
        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Diagnostics.Select(diagnostic => diagnostic.Message), Has.Some.Contains(help));
    }

    [TestCase("Baseline.html", true)]
    [TestCase("Baseline.fhtml", false)]
    public void PixelBaselineRequiresStandardHtmlOptIn(string path, bool expected)
    {
        const string html = """
            <main>
                <span id="OptedIn" data-css-baseline="pixel">Caption</span>
                <span id="Default">Caption</span>
            </main>
            """;
        var result = FormaHtmlConverter.Convert(html, path);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (Control)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests")
            .CompileSre(result.Xaml, "Baseline.xaml").Build(null);

        Assert.Multiple(() =>
        {
            Assert.That(root.FindName<Label>("OptedIn")!.UsePixelAlignedCssBaseline, Is.EqualTo(expected));
            Assert.That(root.FindName<Label>("Default")!.UsePixelAlignedCssBaseline, Is.False);
        });
    }

    [TestCase("Caption.html", true)]
    [TestCase("Caption.fhtml", false)]
    public void LetterSpacingUsesTerminalAdvanceOnlyForStandardCss(string path, bool expected)
    {
        var result = FormaHtmlConverter.Convert("""
            <div>
              <span id="Tracked" style="letter-spacing: 2.2px">SPEED</span>
              <span id="Normal" style="letter-spacing: normal">SPEED</span>
            </div>
            """, path);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (Control)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests")
            .CompileSre(result.Xaml, "Caption.xaml").Build(null);
        var tracked = root.FindName<Label>("Tracked")!;
        var normal = root.FindName<Label>("Normal")!;

        Assert.Multiple(() =>
        {
            Assert.That(tracked.LetterSpacing, Is.EqualTo(2.2f));
            Assert.That(tracked.UseCssLetterSpacing, Is.EqualTo(expected));
            Assert.That(normal.LetterSpacing, Is.Zero);
        });
    }

    [TestCase("<span data-css-baseline='smooth'>Caption</span>")]
    [TestCase("<button data-css-baseline='pixel'>Action</button>")]
    public void PixelBaselineRejectsUnsupportedOptIns(string html)
    {
        var result = FormaHtmlConverter.Convert(html, "Baseline.html");

        Assert.That(result.Diagnostics.Select(diagnostic => diagnostic.Code), Does.Contain(FormaHtmlDiagnosticCodes.InvalidValue));
    }

    [Test]
    public void TextRenderingStyleSelectsRawCoverageAndClearsAtTheBreakpoint()
    {
        var result = FormaHtmlConverter.Convert("""
            <!doctype html>
            <style>
                span.precise, label.precise { text-rendering: geometricPrecision; }
                @media (max-width: 640px) {
                    span.precise { text-rendering: auto; }
                }
            </style>
            <main>
                <span id="First" class="precise" data-css-baseline="pixel">Title</span>
                <label id="Second" class="precise">Caption</label>
                <span id="Other">Normal</span>
                <h1 id="Inline" style="text-rendering: geometricprecision">Heading</h1>
            </main>
            """, "TextRendering.html");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (Control)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests")
            .CompileSre(result.Xaml, "TextRendering.xaml").Build(null);
        var first = root.FindName<Label>("First")!;
        using var context = new UIContext { ViewportSize = new Vector2(720, 480) };
        context.Add(root);
        context.Layout();

        Assert.Multiple(() =>
        {
            Assert.That(first.UseUnadjustedGlyphCoverage, Is.True);
            Assert.That(first.UsePixelAlignedCssBaseline, Is.True);
            Assert.That(root.FindName<Label>("Second")!.UseUnadjustedGlyphCoverage, Is.True);
            Assert.That(root.FindName<Label>("Other")!.UseUnadjustedGlyphCoverage, Is.False);
            Assert.That(root.FindName<Label>("Inline")!.UseUnadjustedGlyphCoverage, Is.True);
        });

        context.ViewportSize = new Vector2(640, 480);
        context.Layout();
        Assert.That(first.UseUnadjustedGlyphCoverage, Is.False);
        Assert.That(first.UsePixelAlignedCssBaseline, Is.True);
        context.ViewportSize = new Vector2(720, 480);
        context.Layout();
        Assert.That(first.UseUnadjustedGlyphCoverage, Is.True);
    }

    [TestCase("TextRendering.html", "label { text-rendering: optimizeLegibility; }", FormaHtmlDiagnosticCodes.InvalidValue)]
    [TestCase("TextRendering.html", "button, label { text-rendering: geometricPrecision; }", FormaHtmlDiagnosticCodes.UnsupportedSelector)]
    [TestCase("TextRendering.html", "div { text-rendering: geometricPrecision; }", FormaHtmlDiagnosticCodes.UnsupportedSelector)]
    [TestCase("TextRendering.fhtml", "label { text-rendering: geometricPrecision; }", FormaHtmlDiagnosticCodes.UnknownProperty)]
    public void TextRenderingMaintainsExplicitDiagnostics(string path, string styles, string expectedCode)
    {
        var result = FormaHtmlConverter.Convert($"<style>{styles}</style><label>Caption</label>", path);

        Assert.That(result.Diagnostics.Select(diagnostic => diagnostic.Code), Does.Contain(expectedCode));
    }

    [TestCase("normal")]
    [TestCase("1.2")]
    [TestCase("20px")]
    [TestCase("1.2em")]
    [TestCase("120%")]
    public void LineHeightLowersToOneTypedCssValue(string value)
    {
        var result = FormaHtmlConverter.Convert($"<span style=\"line-height: {value}\">Speed</span>", "LineHeight.html");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain($"CssLineHeight=\"{value}\""));
    }

    [TestCase("background-color: #102032", "Value=\"#FF102032\"")]
    [TestCase("background: transparent", "Value=\"#00000000\"")]
    [TestCase("background: linear-gradient(90deg, #102032, #091322)", "LinearGradientBrush")]
    public void ScrollViewportBackgroundLowersToAStyleableBrush(string declaration, string expected)
    {
        var result = FormaHtmlConverter.Convert($$"""
            <!doctype html>
            <style>f-scroll.results { {{declaration}}; }</style>
            <f-scroll class=results><span>Results</span></f-scroll>
            """, "Results.html");

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain("ScrollContainer.results"));
        Assert.That(result.Xaml, Does.Contain("Property=\"Background\""));
        Assert.That(result.Xaml, Does.Contain(expected));
    }

    [Test]
    public void HostedGridBackgroundUsesTheSameBrushAsOtherBoxes()
    {
        var result = FormaHtmlConverter.Convert("""
            <!doctype html>
            <style>table.standings { background: linear-gradient(90deg, #102032, #091322); }</style>
            <table class=standings><thead><tr><th>Name</th></tr></thead><tbody></tbody></table>
            """, "Standings.html");

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain("DataGrid.standings"));
        Assert.That(result.Xaml, Does.Contain("Property=\"Background\""));
        Assert.That(result.Xaml, Does.Contain("LinearGradientBrush"));
    }

    [TestCase(240, 60, 72)]
    [TestCase(360, 90, 117)]
    public void FixedBoundTableUsesBrowserColumnsRegardlessOfCellContent(int viewportWidth, int percentageWidth, int automaticWidth)
    {
        const string html = """
            <!doctype html>
            <meta name="f-namespace" content="t=clr-namespace:Forma.Xaml.Compiler.Tests;assembly=Forma.Xaml.Compiler.Tests">
            <style>
              table.results { width: 100vw; height: 140px; table-layout: fixed; border-spacing: 0; }
            </style>
            <table class=results data-type="t:ListModel" data-bind-items="Rows">
              <colgroup><col style="width: 25%"><col><col style="width: 36px"><col></colgroup>
              <thead><tr><th>Name</th><th>Division</th><th>Count</th><th>Region</th></tr></thead>
              <tbody><template data-type="t:RowModel"><tr>
                <td><span data-bind-text="Name">Racer</span></td>
                <td style="overflow: hidden"><div style="min-width: 480px"><span>Very long division name</span></div></td>
                <td><span>8</span></td>
                <td><span>North</span></td>
              </tr></template></tbody>
            </table>
            """;
        var result = FormaHtmlConverter.Convert(html, "FixedColumns.html");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain("Property=\"UseFixedColumnLayout\""));

        using var grid = (DataGrid)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests")
            .CompileSre(result.Xaml, "FixedColumns.xaml").Build(null);
        grid.DataContext = new ListModel();
        var viewport = new Vector2(viewportWidth, 160);
        grid.Size = viewport;
        using var context = new UIContext { ViewportSize = viewport };
        context.Add(grid);
        context.Layout();
        context.Layout();

        var widths = new[] { percentageWidth, automaticWidth, 36, automaticWidth };
        var left = 0;
        Assert.That(grid.RealizedCount, Is.GreaterThanOrEqualTo(1));
        Assert.That(grid.HorizontalScrollBar.Visible, Is.False);
        Assert.That(grid.GetCell(0, 1).ClipToBounds, Is.True);
        for (var column = 0; column < widths.Length; column++)
        {
            var header = grid.GetColumnHeader(column);
            var body = grid.GetCell(0, column);
            Assert.That(header.VisualBounds.Left, Is.EqualTo(left), $"header {column} left");
            Assert.That(body.VisualBounds.Left, Is.EqualTo(left), $"body {column} left");
            Assert.That(header.VisualBounds.Width, Is.EqualTo(widths[column]), $"header {column} width");
            Assert.That(body.VisualBounds.Width, Is.EqualTo(widths[column]), $"body {column} width");
            left += widths[column];
        }
    }

    // Chromium reference removes default browser cell padding to isolate the track widths.
    [TestCase("50px", "auto", 50, 150)]
    [TestCase("auto", "auto", 175, 25)]
    [TestCase("40px", "60px", 80, 120)]
    [TestCase("0px", "50px", 0, 200)]
    [TestCase("0px", "0px", 100, 100)]
    [TestCase("80px", "120px", 80, 120)]
    public void FixedBoundTableMatchesChromiumColumnWidths(string firstColumn, string secondColumn, int firstWidth, int secondWidth)
    {
        const string fixture = "FixedTableColumnPrecedence.html";
        var path = Path.Combine(TestContext.CurrentContext.TestDirectory, "Fixtures", "Wpt", fixture);
        var source = File.ReadAllText(path).Replace("<col style=\"width: 50px\"><col>",
            $"<col style=\"width: {firstColumn}\"><col style=\"width: {secondColumn}\">", StringComparison.Ordinal);

        var result = FormaHtmlConverter.Convert(source, fixture);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        using var grid = (DataGrid)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests")
            .CompileSre(result.Xaml, fixture + ".xaml").Build(null);
        var viewport = new Vector2(200, 160);
        grid.Size = viewport;
        grid.DataContext = new ListModel();
        using var context = new UIContext { ViewportSize = viewport };
        context.Add(grid);
        context.Layout();
        context.Layout();

        Assert.That(grid.RealizedCount, Is.GreaterThanOrEqualTo(1));
        var widths = new[] { firstWidth, secondWidth };
        var left = 0;
        for (var column = 0; column < widths.Length; column++)
        {
            var header = grid.GetColumnHeader(column).VisualBounds;
            var body = grid.GetCell(0, column).VisualBounds;
            Assert.That(header.Left, Is.EqualTo(left), $"header {column} left");
            Assert.That(body.Left, Is.EqualTo(left), $"body {column} left");
            Assert.That(header.Width, Is.EqualTo(widths[column]), $"header {column} width");
            Assert.That(body.Width, Is.EqualTo(widths[column]), $"body {column} width");
            left += widths[column];
        }
    }

    [Test]
    public void BrowserMarkupKeepsBindingsAndDecodesNamedReferences()
    {
        var result = FormaHtmlConverter.Convert("""
            <!doctype html>
            <html lang=en>
              <head><meta charset=utf-8><title>Ignored browser title</title></head>
              <body>
                <main data-class=Example.MapView data-type=Example.MapModel>
                  <div style="display: flex; flex-direction: column">
                    <p data-bind-text=Title>Map &times; 2
                    <div><button data-on-click=Open>Open</button></div>
                  </div>
                </main>
              </body>
            </html>
            """, "MapView.html");

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain("x:Class=\"Example.MapView\""));
        Assert.That(result.Xaml, Does.Contain("Text=\"{Binding Title}\""));
        Assert.That(result.Xaml, Does.Contain("Pressed=\"Open\""));
        Assert.That(result.Xaml, Does.Not.Contain("Ignored browser title"));
        var text = FormaHtmlConverter.Convert("<!doctype html><p>Map &times; 2", "MapView.html");
        Assert.That(text.Xaml, Does.Contain("Map × 2"));
    }

    [Test]
    public void StandardViewsLoadProjectStylesAndIsolateBrowserScripts()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            File.WriteAllText(Path.Combine(directory.FullName, "menu.css"), "button.action { color: #489ACA; }");
            var project = new FormaHtmlProject(directory.FullName);
            var result = FormaHtmlConverter.Convert("""
                <!doctype html>
                <link rel=stylesheet href=menu.css>
                <script data-forma-browser-only src=preview.js></script>
                <main><button class=action>Play</button></main>
                """, "menu.html", project);

            Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
            Assert.That(result.Map.Dependencies, Is.EqualTo(new[] { "menu.css" }));
            Assert.That(result.Xaml, Does.Contain(".action"));
            Assert.That(result.Xaml, Does.Not.Contain("preview.js"));

            var script = FormaHtmlConverter.Convert("<!doctype html>\n<script src=run.js></script>\n<main></main>", "menu.html", project);
            Assert.That(script.Diagnostics.Single(d => d.Code == FormaHtmlDiagnosticCodes.RejectedConstruct).Location.Line, Is.EqualTo(2));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Test]
    public void LinkedImportsKeepSourceOrderAndReportCycles()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            File.WriteAllText(Path.Combine(directory.FullName, "base.css"), "button { color: #112233; }");
            File.WriteAllText(Path.Combine(directory.FullName, "menu.css"), "@import url('base.css'); button { color: #445566; }");
            const string document = """
                <!doctype html>
                <style>button { color: #010203; }</style>
                <link rel=stylesheet href=menu.css>
                <style>button { color: #778899; }</style>
                <button>Start</button>
                """;
            var compiled = FormaHtmlConverter.Convert(document, "menu.html", new FormaHtmlProject(directory.FullName));
            Assert.That(compiled.Succeeded, Is.True, string.Join("\n", compiled.Diagnostics));
            Assert.That(compiled.Map.Dependencies, Is.EqualTo(new[] { "menu.css", "base.css" }));
            var colors = new[] { "#FF010203", "#FF112233", "#FF445566", "#FF778899" };
            var offsets = colors.Select(color => compiled.Xaml.IndexOf(color, StringComparison.Ordinal)).ToArray();
            Assert.That(offsets, Is.All.Positive);
            Assert.That(offsets, Is.Ordered.Ascending);

            File.WriteAllText(Path.Combine(directory.FullName, "base.css"), "@import 'menu.css';");
            var cycle = FormaHtmlConverter.Convert(document, "menu.html", new FormaHtmlProject(directory.FullName));
            Assert.That(cycle.Diagnostics.Single(diagnostic => diagnostic.Code == FormaHtmlDiagnosticCodes.LinkTarget).Location,
                Is.EqualTo(new FormaSourceLocation("base.css", 1, 10, 1, 18)));
        }
        finally { directory.Delete(recursive: true); }
    }

    [TestCase("\n")]
    [TestCase("\r\n")]
    [TestCase("\r")]
    public void StyleBlockDiagnosticsPointToTheDeclarationForLiteralHtml(string newLine)
    {
        const string document = """
            <!doctype html>
            <!-- <style>.target { filter: blur(9px); }</style> -->
              <style data-note=">">.target { filter: blur(2px); }</style>
              <style
                data-note='>'>.target { filter: blur(3px); }
                .target {
                filter: blur(4px);
                }
              </style>
            <main><span class=target>Sample</span></main>
            """;

        var result = FormaHtmlConverter.Convert(document.ReplaceLineEndings(newLine), "style-locations.html");
        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Diagnostics.Select(diagnostic => diagnostic.Code), Is.All.EqualTo(FormaHtmlDiagnosticCodes.RejectedProperty));
        Assert.That(result.Diagnostics.Select(diagnostic => diagnostic.Location), Is.EqualTo(new[]
        {
            new FormaSourceLocation("style-locations.html", 3, 34, 3, 40),
            new FormaSourceLocation("style-locations.html", 5, 29, 5, 35),
            new FormaSourceLocation("style-locations.html", 7, 5, 7, 11),
        }));
    }

    [TestCase("\n")]
    [TestCase("\r\n")]
    [TestCase("\r")]
    public void ImportedDeclarationsKeepTheirNameAndValueRangesThroughLowering(string newline)
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            const string html = "<link rel=stylesheet href=theme.css><main><p>Text</p></main>";
            File.WriteAllText(Path.Combine(directory.FullName, "theme.css"), "@import 'details.css';");
            var path = Path.Combine(directory.FullName, "details.css");
            File.WriteAllText(path, string.Join(newline, "p {", "  opacity  :", "    0.5  ;", "}"));

            var result = FormaHtmlConverter.Convert(html, "index.html", new FormaHtmlProject(directory.FullName));
            Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
            var xaml = result.Xaml.Split('\n');
            var propertyLine = Array.FindIndex(xaml, line => line.Contains("Property=\"Opacity\"", StringComparison.Ordinal)) + 1;
            Assert.That(propertyLine, Is.Positive);
            Assert.That(xaml[propertyLine], Does.Contain("Value=\"0.5\""));
            var (_, map) = FormaHtmlSourceMap.Parse(result.Map.Serialize("index.html"))!.Value;
            Assert.That(map.Map("index.html", propertyLine), Is.EqualTo(new FormaSourceLocation("details.css", 2, 3, 2, 10)));
            Assert.That(map.Map("index.html", propertyLine + 1), Is.EqualTo(new FormaSourceLocation("details.css", 3, 5, 3, 8)));

            File.WriteAllText(path, string.Join(newline, "p {", "  font-size :", "    12ch  ;", "}"));
            var rejected = FormaHtmlConverter.Convert(html, "index.html", new FormaHtmlProject(directory.FullName));
            Assert.That(rejected.Succeeded, Is.False);
            var diagnostic = rejected.Diagnostics.Single(d => d.Code == FormaHtmlDiagnosticCodes.UnsupportedUnit);
            Assert.That(diagnostic.Location, Is.EqualTo(new FormaSourceLocation("details.css", 3, 5, 3, 9)));
        }
        finally { directory.Delete(recursive: true); }
    }

    [Test]
    public void ImportedCssReportsWhenTextShadowExceedsTheBlurLimit()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            File.WriteAllText(Path.Combine(directory.FullName, "theme.css"), "@import 'effects.css';");
            File.WriteAllText(Path.Combine(directory.FullName, "effects.css"), """
                .glow {
                  text-shadow: 0px 2px 65px #57edff6b;
                }
                .sharp { text-shadow: 0px 2px 0px #57edff6b; }
                .plain { text-shadow: 0px 2px #57edff6b; }
                """);
            const string document = """
                <!doctype html>
                <link rel="stylesheet" href="theme.css">
                <main>
                  <span class="glow">Glow</span>
                  <span class="sharp">Sharp</span>
                  <span class="plain">Plain</span>
                </main>
                """;
            var result = FormaHtmlConverter.Convert(document, "notice.html", new FormaHtmlProject(directory.FullName));

            Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
            var warning = result.Diagnostics.Single();
            Assert.Multiple(() =>
            {
                Assert.That(warning.Code, Is.EqualTo("FHTML3002"));
                Assert.That(warning.Severity, Is.EqualTo(FormaDiagnosticSeverity.Warning));
                Assert.That(warning.Location.FilePath, Is.EqualTo("effects.css"));
                Assert.That(warning.Location.Line, Is.EqualTo(2));
                Assert.That(warning.Location.Column, Is.EqualTo(3));
                Assert.That(warning.Message, Does.Contain("blur").And.Contain("Help:"));
                Assert.That(System.Text.RegularExpressions.Regex.Matches(result.Xaml,
                    "Property=\"TextShadowOffset\"\\s+Value=\"0,2\"").Count, Is.EqualTo(3));
            });

            var legacy = FormaHtmlConverter.Convert("""
                <span style="text-shadow: 0px 2px 18px #57edff6b">Glow</span>
                """, "notice.fhtml");
            Assert.That(legacy.Diagnostics, Is.Empty);
            Assert.That(legacy.Xaml, Does.Contain("TextShadowOffset=\"0,2\""));
        }
        finally { directory.Delete(recursive: true); }
    }

    [Test]
    public void StandardZeroOffsetLabelShadowLowersRadiusAndPremultipliedColor()
    {
        var result = FormaHtmlConverter.Convert("""
            <!doctype html>
            <style>span.glow { text-shadow: 0 0 18px #57edff6b; }
            span.glow.clear { text-shadow: none; }</style>
            <main><span class="glow">38</span></main>
            """, "readout.html");
        var legacy = FormaHtmlConverter.Convert("""
            <span style="text-shadow: 0 0 18px #57edff6b">38</span>
            """, "readout.fhtml");

        Assert.Multiple(() =>
        {
            Assert.That(result.Diagnostics, Is.Empty);
            Assert.That(result.Xaml, Does.Match("Property=\"TextShadowBlurRadius\"\\s+Value=\"18\""));
            Assert.That(result.Xaml, Does.Match("Property=\"TextShadowBlurRadius\"\\s+Value=\"0\""));
            Assert.That(result.Xaml, Does.Match("Property=\"TextShadowColor\"\\s+Value=\"#6B25636B\""));
            Assert.That(legacy.Diagnostics, Is.Empty);
            Assert.That(legacy.Xaml, Does.Not.Contain("TextShadowBlurRadius"));
        });
    }

    [Test]
    public void StandardLabelShadowUsesTheSameBoundedSoftMaskWithAnOffset()
    {
        var result = FormaHtmlConverter.Convert("""
            <!doctype html>
            <style>
              span.prompt { text-shadow: 0 2px 5px #000; }
              span.prompt.shifted { text-shadow: -1.25px 2.5px 5px #8af8; }
              span.prompt.sharp { text-shadow: 0 2px #000; }
              span.prompt.reset { text-shadow: none; }
            </style>
            <main>
              <span class="prompt">Slow</span>
              <span class="prompt shifted">Turn</span>
              <span class="prompt sharp">Select</span>
              <span class="prompt reset">Back</span>
            </main>
            """, "hud-prompt-shadow.html");

        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.Multiple(() =>
        {
            Assert.That(result.Diagnostics, Is.Empty);
            Assert.That(System.Text.RegularExpressions.Regex.Matches(result.Xaml,
                "Property=\"TextShadowBlurRadius\"\\s+Value=\"5\"").Count, Is.EqualTo(2));
            Assert.That(System.Text.RegularExpressions.Regex.Matches(result.Xaml,
                "Property=\"TextShadowBlurRadius\"\\s+Value=\"0\"").Count, Is.EqualTo(2));
            Assert.That(result.Xaml, Does.Match("Property=\"TextShadowOffset\"\\s+Value=\"-1.25,2.5\""));
            Assert.That(result.Xaml, Does.Match("Property=\"TextShadowOffset\"\\s+Value=\"0,0\""));
            Assert.That(result.Xaml, Does.Match("Property=\"TextShadowColor\"\\s+Value=\"#FF000000\""));
            Assert.That(result.Xaml, Does.Match("Property=\"TextShadowColor\"\\s+Value=\"#88495B88\""));
        });
    }

    [TestCase("Infinitypx")]
    [TestCase("1e200px")]
    public void StandardLabelShadowRejectsNonfiniteOffsets(string offset)
    {
        var result = FormaHtmlConverter.Convert(
            $"<!doctype html><span style=\"text-shadow: {offset} 2px 5px #000\">Back</span>",
            "invalid-shadow.html");

        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Diagnostics, Has.Some.Matches<FormaDiagnostic>(diagnostic =>
            diagnostic.Code == FormaHtmlDiagnosticCodes.InvalidValue && diagnostic.Message.Contains("finite offsets")));
    }

    [Test]
    public void CanvasUsesTheTypedRenderingEventAndStyleableDimensions()
    {
        var result = FormaHtmlConverter.Convert("""
            <!doctype html>
            <canvas id=Dial style="min-width: 100px; min-height: 50px" data-on-render=DrawDial></canvas>
            """, "dial.html");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        Assert.That(result.Xaml, Does.Contain("<CanvasView"));
        Assert.That(result.Xaml, Does.Contain("Rendering=\"DrawDial\""));
        Assert.That(result.Xaml, Does.Contain("CssMinWidth=\"100px\"").And.Contain("CssMinHeight=\"50px\""));
    }

    [Test]
    public void SimpleNegationsContributeSpecificityAndRestyleChangedClasses()
    {
        const string fixture = "NegationSpecificity.html";
        var path = Path.Combine(TestContext.CurrentContext.TestDirectory, "Fixtures", fixture);
        var result = FormaHtmlConverter.Convert(File.ReadAllText(path), fixture);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));

        var root = (Control)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests")
            .CompileSre(result.Xaml, fixture + ".xaml").Build(null);
        using var context = new UIContext();
        context.Add(root);
        context.Layout();
        var names = NameScope.GetNameScope(root)!;
        var ranked = names.Find<Label>("Ranked");
        var excluded = names.Find<Label>("excluded");
        var readout = names.Find<Label>("Readout");

        // A matching ID negation wins against the later class negation.
        Assert.That(ranked.Opacity, Is.EqualTo(0.25f));
        Assert.That(excluded.Opacity, Is.EqualTo(0.5f));

        // Both matching negations contribute specificity even when neither argument matches.
        Assert.That(readout.Opacity, Is.EqualTo(0.75f));
        foreach (var exclusion in new[] { "heading", "detail" })
        {
            readout.Classes.Add(exclusion);
            Assert.That(readout.Opacity, Is.EqualTo(0.5f));
            readout.Classes.Remove(exclusion);
            Assert.That(readout.Opacity, Is.EqualTo(0.75f));
        }
    }

    [Test]
    public void StandardMediaKeywordCaseDoesNotAffectResponsiveStyles()
    {
        const string fixture = "MediaKeywordCase.html";
        var path = Path.Combine(TestContext.CurrentContext.TestDirectory, "Fixtures", fixture);
        var result = FormaHtmlConverter.Convert(File.ReadAllText(path), fixture);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (Control)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests")
            .CompileSre(result.Xaml, fixture + ".xaml").Build(null);
        var probe = root.FindName<Control>("Probe")!;
        var copy = root.FindName<Label>("Copy")!;
        using var context = new UIContext();
        context.Add(root);

        (int Width, bool Reduced, ThemeVariant Theme, int ExpectedWidth, float Opacity, UIFontWeight Weight)[] cases =
        [
            (401, false, ThemeVariant.Light, 240, 0.8f, UIFontWeight.Normal),
            (400, false, ThemeVariant.Light, 160, 0.8f, UIFontWeight.Normal),
            (400, true, ThemeVariant.Dark, 160, 0.4f, UIFontWeight.Bold),
            (399, false, ThemeVariant.Dark, 160, 0.8f, UIFontWeight.Bold),
            (401, false, ThemeVariant.Light, 240, 0.8f, UIFontWeight.Normal),
        ];
        foreach (var (width, reduced, theme, expectedWidth, opacity, weight) in cases)
        {
            context.ViewportSize = new Vector2(width, 400);
            context.ReducedMotion = reduced;
            context.ThemeVariant = theme;
            context.Layout();
            Assert.Multiple(() =>
            {
                Assert.That(probe.Size, Is.EqualTo(new Vector2(expectedWidth, 100)));
                Assert.That(probe.Opacity, Is.EqualTo(opacity));
                Assert.That(copy.FontWeight, Is.EqualTo(weight));
            });
        }
    }

    [Test]
    public void StandardInputSelectionUsesSeparateBackgroundAndLivePremultipliedTokens()
    {
        var result = FormaHtmlConverter.Convert("""
            <style>
              :root { --selection: #ff804080; }
              :root[data-theme="dark"] { --selection: #4080ff80; }
              #Dialog input[type=text].reviewed { color: #abcdef; }
              #Dialog input[type=text].reviewed::selection, input.alternate::selection { background-color: var(--selection); }
            </style>
            <div id="Dialog">
              <input id="Styled" type="text" value="Sample" class="reviewed">
              <input id="Default" type="text" value="Sample">
            </div>
            """, "dialog.html");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "dialog.xaml").Build(null);
        var styled = root.FindName<LineEdit>("Styled")!;
        using var context = new UIContext();
        context.Add(root);
        styled.Select(1, 4);

        Assert.That(styled.SelectionBackgroundColor, Is.EqualTo(new Color(128, 64, 32, 128)));
        Assert.That(styled.Foreground, Is.EqualTo(new Color(171, 205, 239)));
        Assert.That(styled.SelectedText, Is.EqualTo("amp"));
        Assert.That(root.FindName<LineEdit>("Default")!.SelectionBackgroundColor, Is.Null);
        Assert.That(root.Resources["selection.color"], Is.EqualTo(new Color(255, 128, 64, 128)));

        ThemeResources.Apply(root, "dark");
        Assert.That(styled.SelectionBackgroundColor, Is.EqualTo(new Color(32, 64, 128, 128)));
        styled.Classes.Remove("reviewed");
        Assert.That(styled.SelectionBackgroundColor, Is.Null);
        Assert.That(styled.SelectedText, Is.EqualTo("amp"));
    }

    [TestCase("dialog.html", "button::selection", "background-color", FormaHtmlDiagnosticCodes.UnsupportedSelector)]
    [TestCase("dialog.html", "input::selection, input", "background-color", FormaHtmlDiagnosticCodes.UnsupportedSelector)]
    [TestCase("dialog.html", "input[type=range]::selection", "background-color", FormaHtmlDiagnosticCodes.UnsupportedSelector)]
    [TestCase("dialog.html", "input ::selection", "background-color", FormaHtmlDiagnosticCodes.UnsupportedSelector)]
    [TestCase("dialog.html", "input::selection", "color", FormaHtmlDiagnosticCodes.RejectedProperty)]
    [TestCase("dialog.fhtml", "input::selection", "background-color", FormaHtmlDiagnosticCodes.UnsupportedSelector)]
    public void InputSelectionRejectsUnsupportedSelectorsAndDeclarations(string path, string selector, string property, string code)
    {
        var result = FormaHtmlConverter.Convert($$"""
            <style>
              {{selector}} { {{property}}: #335073; }
            </style>
            <input type="text">
            """, path);
        Assert.That(result.Diagnostics, Has.Some.Matches<FormaDiagnostic>(diagnostic =>
            diagnostic.Code == code && diagnostic.Location.Line == 2 && diagnostic.Location.Column > 0));
    }

    [Test]
    public void StandardInputColorUsesTheSameLiteralAndLiveTokenPaintAsLabels()
    {
        var result = FormaHtmlConverter.Convert("""
            <style>
              :root { --ink: #ff804080; }
              :root[data-theme="dark"] { --ink: #4080ff80; }
              .fields input[type=text].reviewed { color: var(--ink); }
            </style>
            <div class="fields">
              <input id="Literal" type="text" value="Sample" style="color: #ff804080">
              <input id="Token" type="text" value="Sample" class="reviewed">
              <input id="Default" type="text" value="Sample">
            </div>
            """, "dialog.html");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "dialog.xaml").Build(null);
        var literal = root.FindName<LineEdit>("Literal")!;
        var token = root.FindName<LineEdit>("Token")!;
        using var context = new UIContext();
        context.Add(root);

        Assert.That(literal.Foreground, Is.EqualTo(new Color(128, 64, 32, 128)));
        Assert.That(token.Foreground, Is.EqualTo(literal.Foreground));
        Assert.That(root.FindName<LineEdit>("Default")!.Foreground, Is.Null);
        Assert.That(root.Resources["ink.color"], Is.EqualTo(new Color(255, 128, 64, 128)));

        ThemeResources.Apply(root, "dark");
        Assert.That(token.Foreground, Is.EqualTo(new Color(32, 64, 128, 128)));
        ThemeResources.Apply(root, null);
        Assert.That(token.Foreground, Is.EqualTo(literal.Foreground));
    }

    [Test]
    public void StandardButtonColorAppliesToHoverActiveAndDisabledStates()
    {
        var result = FormaHtmlConverter.Convert("""
            <!doctype html>
            <style>
              :root { --disabled: #ff777780; }
              button.action { width: 160px; height: 48px; color: #44ccff; }
              button.action:hover:not(:disabled) { color: #88ee33; }
              button.action:active:not(:disabled) { color: #ffee44; }
              button.action:disabled { color: var(--disabled); }
            </style>
            <main style="display: flex; flex-direction: column">
              <button id="Action" class="action">Delete</button>
              <button id="Literal" disabled style="color: #ff777780">Disabled</button>
              <button id="Default">Default</button>
            </main>
            """, "ButtonColor.html");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "ButtonColor.xaml").Build(null);
        var button = root.FindName<Button>("Action")!;
        var literal = root.FindName<Button>("Literal")!;
        var defaultButton = root.FindName<Button>("Default")!;
        using var context = new UIContext { ViewportSize = new Vector2(320, 200) };
        context.Add(root);
        context.Layout();
        var bounds = button.Bounds;
        var point = bounds.Center;
        var normal = new Color(68, 204, 255);
        var hover = new Color(136, 238, 51);
        var disabled = new Color(128, 60, 60, 128);
        Assert.That(button.CssTextColor, Is.EqualTo(normal));
        Assert.That(literal.CssTextColor, Is.EqualTo(disabled));
        Assert.That(defaultButton.CssTextColor, Is.Null);

        Assert.That(context.HitTest(point), Is.SameAs(button));
        context.InjectPointerMove(point);
        Assert.That(button.CssTextColor, Is.EqualTo(hover));
        context.InjectPointerPress(point);
        Assert.That(button.CssTextColor, Is.EqualTo(new Color(255, 238, 68)));
        context.InjectPointerRelease(point);
        Assert.That(button.CssTextColor, Is.EqualTo(hover));
        context.InjectPointerMove(new Point(319, 199));
        Assert.That(button.CssTextColor, Is.EqualTo(normal));
        button.Enabled = false;
        Assert.That(button.CssTextColor, Is.EqualTo(disabled));
        button.Enabled = true;
        Assert.That(button.CssTextColor, Is.EqualTo(normal));
        Assert.That(button.Bounds, Is.EqualTo(bounds));
    }

    [Test]
    public void StandardButtonTransformsUseActivePrecedenceAndRestoreTheNativeBase()
    {
        var result = FormaHtmlConverter.Convert("""
            <style>
              button.sample { width: 160px; height: 48px; }
              button.sample:hover:not(:disabled) { transform: translateX(2px); }
              button.sample:active:not(:disabled) { transform: translateY(1px); }
            </style>
            <div style="display: flex; flex-direction: column">
              <button id="Action" class="sample">Continue</button>
            </div>
            """, "active.html");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "active.xaml").Build(null);
        var button = root.FindName<Button>("Action")!;
        var original = new TranslateTransform { Y = 3 };
        button.RenderTransform = original;
        using var context = new UIContext { ViewportSize = new Vector2(320, 200) };
        context.Add(root);
        context.Layout();
        var allocated = button.Bounds;
        var point = allocated.Center;
        Assert.That(context.HitTest(point), Is.SameAs(button), $"allocated {allocated}, visual {button.VisualBounds}");

        context.InjectPointerMove(point);
        AssertOffset(new Point(2, 0));
        context.InjectPointerPress(point);
        AssertOffset(new Point(0, 1));
        context.InjectPointerRelease(point);
        AssertOffset(new Point(2, 0));
        context.InjectPointerMove(new Point(300, 180));
        Assert.That(button.RenderTransform, Is.SameAs(original));

        button.GrabFocus();
        context.InjectKeyPress(Keys.Space);
        AssertOffset(new Point(0, 1));
        context.InjectKeyRelease(Keys.Space);
        Assert.That(button.RenderTransform, Is.SameAs(original));

        context.InjectPointerMove(point);
        context.InjectPointerPress(point);
        button.Enabled = false;
        Assert.That(button.RenderTransform, Is.SameAs(original));
        context.InjectPointerRelease(point);
        Assert.That(button.RenderTransform, Is.SameAs(original));
        button.Enabled = true;
        context.InjectPointerMove(point);
        AssertOffset(new Point(2, 0));

        void AssertOffset(Point offset)
        {
            Assert.That(button.Bounds, Is.EqualTo(allocated));
            Assert.That(button.VisualBounds.Location - allocated.Location, Is.EqualTo(offset));
        }
    }

    [Test]
    public void StandardStylesheetComposesTransformsInCssOrderAndClearsOnResize()
    {
        var result = FormaHtmlConverter.Convert("""
            <style>
              div.sample { transform-origin: 0% 0%; width: 24px; height: 20px; }
              @media (max-width: 300px) { div.sample { transform: translateX(2px) scale(2); } }
            </style>
            <main><div id="Tile" class="sample"></div></main>
            """, "transform.html");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "transform.xaml").Build(null);
        var tile = root.FindName<Control>("Tile")!;
        using var context = new UIContext { ViewportSize = new Vector2(320, 200) };
        context.Add(root);
        context.Layout();
        var allocated = tile.Bounds;
        Assert.That(tile.RenderTransform, Is.Null);

        context.ViewportSize = new Vector2(280, 200);
        context.Layout();
        Assert.That(tile.RenderTransform!.Value, Is.EqualTo(Matrix.CreateScale(2, 2, 1) * Matrix.CreateTranslation(2, 0, 0)));
        Assert.That(tile.Bounds, Is.EqualTo(allocated));
        Assert.That(tile.VisualBounds, Is.EqualTo(new Rectangle(allocated.X + 2, allocated.Y, allocated.Width * 2, allocated.Height * 2)));

        context.ViewportSize = new Vector2(320, 200);
        context.Layout();
        Assert.That(tile.RenderTransform, Is.Null);
        Assert.That(tile.VisualBounds, Is.EqualTo(allocated));
    }

    [Test]
    public void StandardInlineTransformListMatchesStylesheetPaintBounds()
    {
        const string fixture = "InlineTransformOrder.html";
        var path = Path.Combine(TestContext.CurrentContext.TestDirectory, "Fixtures", fixture);
        var result = FormaHtmlConverter.Convert(File.ReadAllText(path), fixture);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, fixture + ".xaml").Build(null);
        using var context = new UIContext { ViewportSize = new Vector2(96, 80) };
        context.Add(root);
        context.Layout();

        CheckTile("Inline", 0);
        CheckTile("Stylesheet", 36);

        void CheckTile(string id, int y)
        {
            var tile = root.FindName<Border>(id)!;
            Assert.That(tile.Background, Is.TypeOf<SolidColorBrush>());
            Assert.That(((SolidColorBrush)tile.Background!).Color, Is.EqualTo(new Color(43, 196, 122)));
            Assert.That(tile.RenderTransform!.Value, Is.EqualTo(Matrix.CreateScale(2, 2, 1) * Matrix.CreateTranslation(12, 4, 0)));
            Assert.That(tile.Bounds, Is.EqualTo(new Rectangle(0, y, 16, 12)));
            Assert.That(tile.VisualBounds, Is.EqualTo(new Rectangle(12, y + 4, 32, 24)));
            Assert.That(context.HitTest(new Point(16, y + 12)), Is.SameAs(tile));
            Assert.That(context.HitTest(new Point(48, y + 12)), Is.Not.SameAs(tile));
        }
    }

    [Test]
    public void LegacyInlineTransformListKeepsNativeCompositionOrder()
    {
        var result = FormaHtmlConverter.Convert("""
            <f-border style="transform: translate(12px, 4px) scale(2)"></f-border>
            """, "legacy.fhtml");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var border = (Border)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "legacy.xaml").Build(null);
        Assert.That(border.RenderTransform!.Value, Is.EqualTo(Matrix.CreateTranslation(12, 4, 0) * Matrix.CreateScale(2, 2, 1)));
    }

    [Test]
    public void StandardScopedFieldUsesSpecificityAcrossSharedStylesheets()
    {
        const string fixture = "CrossStylesheetSpecificity.html";
        var path = Path.Combine(TestContext.CurrentContext.TestDirectory, "Fixtures", fixture);
        // A browser loads the whole fixture. Forma compiles the app theme and the dialog as separate views.
        var parts = File.ReadAllText(path).Split("<!-- Dialog view -->");
        var compiler = FormaXamlCompiler.CreateSre();
        var theme = Build(parts[0] + "<main></main>", "theme.html");
        var view = Build("<!doctype html>" + parts[1], fixture);
        theme.AddChild(view);
        var field = view.FindName<LineEdit>("Field")!;

        AssertWinner(44, ".panel LineEdit.dialog-input");
        view.Classes.Remove("panel");
        AssertWinner(42, "LineEdit.sample-field");
        view.Classes.Add("panel");
        AssertWinner(44, ".panel LineEdit.dialog-input");

        void AssertWinner(int height, string selector)
        {
            Assert.Multiple(() =>
            {
                Assert.That(field.GetMinimumSize().Y, Is.EqualTo(height));
                var winner = StyleInspector.Inspect(field).Winners.Single(property => property.Property == "CssMinHeight");
                Assert.That(winner.Source, Does.StartWith(selector + " @ "));
            });
        }

        Control Build(string html, string file)
        {
            var document = FormaHtmlConverter.Convert(html, file);
            Assert.That(document.Succeeded, Is.True, string.Join("\n", document.Diagnostics));
            return (Control)compiler.CompileSre(document.Xaml, file + ".xaml").Build(null);
        }
    }

    [Test]
    public void StandardFocusWithinFindsTheAncestorThatSatisfiesTheChildCombinator()
    {
        const string fixture = "NestedFocusWithin.html";
        var path = Path.Combine(TestContext.CurrentContext.TestDirectory, "Fixtures", fixture);
        var result = FormaHtmlConverter.Convert(File.ReadAllText(path), fixture);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "nested-focus.xaml").Build(null);
        var inside = root.FindName<Button>("Inside")!;
        var outside = root.FindName<Button>("Outside")!;
        var indicator = root.FindName<Control>("Indicator")!;
        var unrelated = root.FindName<Control>("Unrelated")!;
        using var context = new UIContext { ViewportSize = new Vector2(320, 240) };
        context.Add(root);
        context.Layout();

        AssertOpacity(null, 0.25f);
        context.InjectKeyPress(Keys.Tab);
        context.InjectKeyRelease(Keys.Tab);
        AssertOpacity(inside, 0.75f);
        context.InjectKeyPress(Keys.Tab);
        context.InjectKeyRelease(Keys.Tab);
        AssertOpacity(outside, 0.25f);
        Click(inside);
        AssertOpacity(inside, 0.75f);
        Click(outside);
        AssertOpacity(outside, 0.25f);

        void Click(Control target)
        {
            var point = target.Bounds.Center;
            context.InjectPointerPress(point);
            context.InjectPointerRelease(point);
        }

        void AssertOpacity(Control? focused, float expected)
        {
            Assert.Multiple(() =>
            {
                Assert.That(context.FocusedControl, Is.SameAs(focused));
                Assert.That(indicator.Opacity, Is.EqualTo(expected));
                Assert.That(unrelated.Opacity, Is.EqualTo(0.25f));
            });
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ResponsiveNumericCustomPropertyRescopesDescendantsAndRestoresInheritance(bool useBuildTask)
    {
        var root = BuildFixture();
        var rescoped = root.FindName<Control>("Rescoped")!;
        var pinned = root.FindName<Control>("Pinned")!;
        var nearer = root.FindName<Control>("Nearer")!;
        var outside = root.FindName<Control>("Outside")!;
        using var context = new UIContext { ViewportSize = new Vector2(361, 240) };
        context.Add(root);

        Assert.Multiple(() =>
        {
            foreach (var (width, expectedRescoped, expectedNearer) in new[]
                { (361, 0.75f, 0.75f), (360, 0.25f, 0.375f), (361, 0.75f, 0.75f) })
            {
                context.ViewportSize = new Vector2(width, 240);
                context.Layout();
                Assert.That(rescoped.Opacity, Is.EqualTo(expectedRescoped), $"Viewport width {width}");
                Assert.That(nearer.Opacity, Is.EqualTo(expectedNearer), $"Viewport width {width}");
                Assert.That(pinned.Opacity, Is.EqualTo(0.5f));
                Assert.That(outside.Opacity, Is.EqualTo(0.75f));
            }
        });

        Control BuildFixture()
        {
            const string viewType = "Forma.Xaml.Build.Integration.Views.ScopedResponsiveTokenView";
            if (useBuildTask)
            {
                var path = typeof(StandardHtmlDocumentTest).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                    .Single(attribute => attribute.Key == "FormaXamlIntegrationAssembly").Value!;
                var assembly = Assembly.LoadFrom(path);
                return (Control)Activator.CreateInstance(assembly.GetType(viewType, throwOnError: true)!)!;
            }

            const string fixture = "ScopedResponsiveToken.html";
            var htmlPath = Path.Combine(TestContext.CurrentContext.TestDirectory, "Fixtures", fixture);
            // The preview compiler constructs a plain root from the same markup and stylesheet.
            var html = File.ReadAllText(htmlPath).Replace($" data-class=\"{viewType}\"", "", StringComparison.Ordinal);
            var result = FormaHtmlConverter.Convert(html, fixture);
            Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
            return (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, fixture + ".xaml").Build(null);
        }
    }

    [TestCase("0.75", "#ff0000", "opacity", 3)]
    [TestCase("12px", "16px", "opacity", 3)]
    [TestCase("0.75", "1.25", "opacity", 3)]
    [TestCase("0.75", "0.25", "width", 4)]
    [TestCase("0.75", "0.25", "font-size", 4)]
    public void UnsupportedScopedCustomPropertiesReportADeclaration(string rootValue, string scopedValue, string property, int line)
    {
        var result = FormaHtmlConverter.Convert($$"""
            <style>
              :root { --token: {{rootValue}}; }
              .panel { --token: {{scopedValue}}; }
              .swatch { {{property}}: var(--token); }
            </style>
            <main class="panel"><span class="swatch">Sample</span></main>
            """, "scoped-token.html");

        Assert.That(result.Diagnostics, Has.Some.Matches<FormaDiagnostic>(diagnostic =>
            diagnostic.Code == FormaHtmlDiagnosticCodes.InvalidValue &&
            diagnostic.Location.FilePath == "scoped-token.html" &&
            diagnostic.Location.Line == line));
    }

    [Test]
    public void SharedStylesKeepTheirTransformsWhenTheViewHasItsOwnTransformResources()
    {
        const string sharedHtml = """
            <style>button.shared { transform: translateY(1px); }</style>
            <main></main>
            """;
        const string viewHtml = """
            <style>button.local { transform: translateX(9px); }</style>
            <main><button id="Action" class="shared">Continue</button></main>
            """;
        var compiler = FormaXamlCompiler.CreateSre();
        var shared = Build(sharedHtml, "shared.html");
        var view = Build(viewHtml, "view.html");
        var button = view.FindName<Button>("Action")!;
        using var sharedStyles = StyleEngine.AttachFrom(view, shared);
        using var context = new UIContext();
        context.Add(view);
        context.Layout();

        Assert.That(button.RenderTransform!.Value.Translation, Is.EqualTo(new Vector3(0, 1, 0)));

        Control Build(string html, string file)
        {
            var result = FormaHtmlConverter.Convert(html, file);
            Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
            return (Control)compiler.CompileSre(result.Xaml, file + ".xaml").Build(null);
        }
    }

    [TestCase("transform.html", "translateY(1px) junk", FormaHtmlDiagnosticCodes.InvalidValue)]
    [TestCase("transform.html", "translateY(1px, 2px)", FormaHtmlDiagnosticCodes.InvalidValue)]
    [TestCase("transform.html", "translateZ(1px)", FormaHtmlDiagnosticCodes.RejectedProperty)]
    [TestCase("transform.fhtml", "translate(1px, 0)", FormaHtmlDiagnosticCodes.RejectedProperty)]
    public void RejectedStylesheetTransformHasItsDeclarationLocation(string file, string value, string code)
    {
        var result = FormaHtmlConverter.Convert($$"""
            <style>
              button:active { transform: {{value}}; }
            </style>
            <button>Continue</button>
            """, file);
        Assert.That(result.Diagnostics, Has.Some.Matches<FormaDiagnostic>(diagnostic =>
            diagnostic.Code == code && diagnostic.Location.Line == 2));
    }

    [Test]
    public void StandardNumericFontWeightCascadesAndRestoresWithItsParent()
    {
        var result = FormaHtmlConverter.Convert("""
            <style>
              div.sample { font-weight: 550; }
              span.regular { font-weight: normal; }
              @media (max-width: 300px) { div.sample { font-weight: BOLD; } }
            </style>
            <div id="Panel" class="sample">
              <span id="Inherited">Inspector</span>
              <span id="Reset" class="regular">Settings</span>
              <span id="Inline" style="font-weight: 650">Details</span>
            </div>
            """, "weight.html");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "weight.xaml").Build(null);
        var inherited = root.FindName<Label>("Inherited")!;
        var reset = root.FindName<Label>("Reset")!;
        var inline = root.FindName<Label>("Inline")!;
        using var context = new UIContext();
        context.Add(root);
        foreach (var (width, expectedWeight, expectedFace) in new[]
            { (320, 550, UIFontWeight.SemiBold), (280, 700, UIFontWeight.Bold), (320, 550, UIFontWeight.SemiBold) })
        {
            context.ViewportSize = new Vector2(width, 200);
            context.Layout();
            Assert.Multiple(() =>
            {
                Assert.That(root.CssFontWeight, Is.EqualTo(expectedWeight));
                Assert.That(inherited.FontWeight, Is.EqualTo(expectedFace));
                Assert.That(reset.CssFontWeight, Is.EqualTo(400));
                Assert.That(reset.FontWeight, Is.EqualTo(UIFontWeight.Normal));
                Assert.That(inline.CssFontWeight, Is.EqualTo(650));
            });
        }
    }

    [TestCase("weight.html", "551")]
    [TestCase("weight.html", "950")]
    [TestCase("weight.fhtml", "550")]
    public void UnsupportedNumericFontWeightReportsTheDeclaration(string file, string weight)
    {
        var result = FormaHtmlConverter.Convert($"<span style='font-weight: {weight}'>Inspector</span>", file);
        Assert.That(result.Diagnostics, Has.Some.Matches<FormaDiagnostic>(diagnostic =>
            diagnostic.Code == FormaHtmlDiagnosticCodes.InvalidValue && diagnostic.Location.Line == 1));
    }

    [TestCase("theme.css", true)]
    [TestCase("theme.fcss", false)]
    public void StandardSheetRecognizesMixedCaseThemeQueryForRootTokens(string sheet, bool supported)
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            File.WriteAllText(Path.Combine(directory.FullName, sheet), """
                :root { --bg: #112233; }
                @MeDiA ( PrEfErS-CoLoR-ScHeMe : DaRk ) { :root { --bg: #000000; } }
                f-border.card { background-color: var(--bg); }
                """);
            var result = FormaHtmlConverter.Convert(
                $"<link rel='stylesheet' href='{sheet}'><div><f-border id='Card' class='card'></f-border></div>",
                "theme.html", new FormaHtmlProject(directory.FullName));

            Assert.That(result.Succeeded, Is.EqualTo(supported), string.Join("\n", result.Diagnostics));
            if (!supported) return;

            var view = (Control)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests")
                .CompileSre(result.Xaml, "theme.xaml").Build(null);
            var border = view.FindName<Border>("Card")!;
            Assert.That(((SolidColorBrush)border.Background!).Color, Is.EqualTo(new Color(0x11, 0x22, 0x33)));
            ThemeResources.Apply(view, "dark");
            Assert.That(((SolidColorBrush)border.Background!).Color, Is.EqualTo(Color.Black));
            ThemeResources.Apply(view, null);
            Assert.That(((SolidColorBrush)border.Background!).Color, Is.EqualTo(new Color(0x11, 0x22, 0x33)));
        }
        finally { directory.Delete(recursive: true); }
    }

    [TestCase("t.fhtml", "@MEDIA (max-width: 400px)")]
    [TestCase("t.fhtml", "@media (MAX-WIDTH: 400PX)")]
    [TestCase("t.html", "@media (definitely-unknown-property: sometoken)")]
    [TestCase("t.html", "@media (prefers-color-scheme: darK)")]
    public void UnsupportedMediaSyntaxStillReportsACompilerDiagnostic(string path, string query)
    {
        var result = FormaHtmlConverter.Convert(
            $"<style>{query} {{ .sample {{ opacity: 0.4; }} }}</style><div class='sample'></div>", path);
        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Diagnostics, Has.Some.Matches<FormaDiagnostic>(diagnostic =>
            diagnostic.Severity == FormaDiagnosticSeverity.Error && diagnostic.Location.FilePath == path));
    }

    [Test]
    public void ViewportMediaConjunctionRestylesOnlyWhenAllBoundsMatch()
    {
        const string fixture = "MediaViewportConjunction.html";
        var path = Path.Combine(TestContext.CurrentContext.TestDirectory, "Fixtures", fixture);
        var result = FormaHtmlConverter.Convert(File.ReadAllText(path), fixture);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (Control)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests")
            .CompileSre(result.Xaml, fixture + ".xaml").Build(null);
        var probe = root.FindName<Control>("Probe")!;
        using var context = new UIContext();
        context.Add(root);

        (int Width, int Height, int ExpectedWidth, float ExpectedOpacity)[] cases =
        [
            (359, 399, 240, 0.8f),
            (360, 399, 160, 0.4f),
            (640, 400, 160, 0.4f),
            (641, 400, 240, 0.8f),
            (640, 401, 240, 0.8f),
            (480, 400, 160, 0.4f),
        ];
        foreach (var (width, height, expectedWidth, expectedOpacity) in cases)
        {
            context.ViewportSize = new Vector2(width, height);
            context.Layout();
            Assert.Multiple(() =>
            {
                Assert.That(probe.Size, Is.EqualTo(new Vector2(expectedWidth, 100)), $"Viewport {width} by {height}");
                Assert.That(probe.Opacity, Is.EqualTo(expectedOpacity), $"Viewport {width} by {height}");
            });
        }
    }

    [TestCase("cases.html", "(min-width: 10px) or (max-width: 20px)")]
    [TestCase("cases.html", "(min-width: 10px) and (min-width: 20px)")]
    [TestCase("cases.html", "(min-width: 10px) and (max-height: 20em)")]
    [TestCase("cases.html", "(min-width: 10.px) and (max-height: 20px)")]
    [TestCase("cases.html", "(min-width: 10px) and (color)")]
    [TestCase("cases.fhtml", "(min-width: 10px) and (max-height: 20px)")]
    public void UnsupportedConjunctionRemainsADiagnostic(string path, string condition)
    {
        var result = FormaHtmlConverter.Convert(
            $"<style>@media {condition} {{ .sample {{ opacity: 0.4; }} }}</style><div class='sample'></div>", path);

        Assert.That(result.Diagnostics, Has.Some.Matches<FormaDiagnostic>(diagnostic =>
            diagnostic.Severity == FormaDiagnosticSeverity.Error && diagnostic.Message.Contains("@media")));
    }

    [TestCase("rules.css", true)]
    [TestCase("rules.fcss", false)]
    public void LinkedViewportConjunctionRequiresStandardCss(string sheet, bool supported)
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            File.WriteAllText(Path.Combine(directory.FullName, sheet), """
                @media (min-width: 300px) and (max-height: 800px) {
                    .sample { opacity: 0.4; }
                }
                """);
            var result = FormaHtmlConverter.Convert(
                $"<link rel='stylesheet' href='{sheet}'><div class='sample'></div>",
                "rules.html", new FormaHtmlProject(directory.FullName));

            Assert.That(result.Succeeded, Is.EqualTo(supported), string.Join("\n", result.Diagnostics));
            if (supported)
            {
                Assert.That(result.Xaml, Does.Contain("MinViewportWidth=\"300\"").And.Contain("MaxViewportHeight=\"800\""));
            }
            else
            {
                Assert.That(result.Diagnostics, Has.Some.Matches<FormaDiagnostic>(diagnostic =>
                    diagnostic.Severity == FormaDiagnosticSeverity.Error && diagnostic.Location.FilePath.EndsWith(sheet, StringComparison.Ordinal)));
            }
        }
        finally { directory.Delete(recursive: true); }
    }

    [Test]
    public void StandardAspectRatioTransfersOnlyOneDefiniteAxis()
    {
        var result = FormaHtmlConverter.Convert("""
            <!doctype html>
            <main style="display: flex; flex-direction: column">
              <div id="Transfer" style="width: 96px; aspect-ratio: 2; max-height: 44px"></div>
              <div id="Auto" style="width: 96px; aspect-ratio: auto"></div>
              <div id="Both" style="width: 96px; height: 17px; aspect-ratio: 2 / 1"></div>
            </main>
            """, "Aspect.html");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (Control)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests")
            .CompileSre(result.Xaml, "Aspect.xaml").Build(null);

        Assert.Multiple(() =>
        {
            Assert.That(root.FindName<Control>("Transfer")!.GetBoundDesiredSize(), Is.EqualTo(new Vector2(96, 44)));
            Assert.That(root.FindName<Control>("Auto")!.GetBoundDesiredSize(), Is.EqualTo(new Vector2(96, 0)));
            Assert.That(root.FindName<Control>("Both")!.GetBoundDesiredSize(), Is.EqualTo(new Vector2(96, 17)));
        });
    }

    [TestCase("Aspect.html", "auto 2 / 1", FormaHtmlDiagnosticCodes.InvalidValue)]
    [TestCase("Aspect.html", "2 / 0", FormaHtmlDiagnosticCodes.InvalidValue)]
    [TestCase("Aspect.html", "calc(2 / 1)", FormaHtmlDiagnosticCodes.InvalidValue)]
    [TestCase("Aspect.fhtml", "2", FormaHtmlDiagnosticCodes.UnknownProperty)]
    public void AspectRatioReportsUnsupportedSyntax(string path, string ratio, string code)
    {
        var result = FormaHtmlConverter.Convert($"<div style=\"aspect-ratio: {ratio}\"></div>", path);
        Assert.That(result.Diagnostics, Has.Some.Matches<FormaDiagnostic>(diagnostic =>
            diagnostic.Code == code && diagnostic.Location.FilePath == path));
    }

    [Test]
    public void StandardExplicitTextInputWidthOverridesTheIntrinsicFloor()
    {
        const string html = """
            <!doctype html>
            <style>
                .row { display: flex; gap: 12px; align-items: start; }
                .field { box-sizing: border-box; width: 79px; height: 44px; }
                .clamped { min-width: 76px; max-width: 78px; }
                @media (max-width: 400px) { .clamped { width: 18vw; } }
            </style>
            <main class="row">
                <input type="text" class="field" id="First" value="128">
                <input type="text" class="field clamped" id="Second" value="96">
            </main>
            """;
        var result = FormaHtmlConverter.Convert(html, "explicit-field-width.html");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var compiler = FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests");
        var root = (Control)compiler.CompileSre(result.Xaml, "explicit-field-width.xaml").Build(null);
        var first = root.FindName<LineEdit>("First")!;
        var second = root.FindName<LineEdit>("Second")!;
        using var context = new UIContext();
        context.Add(root);

        foreach (var (viewport, width) in new[] { (480, 78), (380, 76), (480, 78) })
        {
            context.ViewportSize = new Vector2(viewport, 44);
            context.Layout();
            Assert.Multiple(() =>
            {
                Assert.That(first.Bounds, Is.EqualTo(new Rectangle(0, 0, 79, 44)));
                Assert.That(second.Bounds, Is.EqualTo(new Rectangle(91, 0, width, 44)));
                Assert.That(second.GetMinimumSize().X, Is.EqualTo(width));
            });
        }

        var legacy = FormaHtmlConverter.Convert("""
            <input type="text" style="width: 79px; min-height: 44px">
            """, "legacy-field-width.fhtml");
        Assert.That(legacy.Succeeded, Is.True, string.Join("\n", legacy.Diagnostics));
        var legacyField = (LineEdit)compiler.CompileSre(legacy.Xaml, "legacy-field-width.xaml").Build(null);
        Assert.That(legacyField.CssWidth, Is.EqualTo(default(CssExtent)));
        Assert.That(legacyField.GetMinimumSize(), Is.EqualTo(new Vector2(80, 44)));
        Assert.That(new LineEdit().GetMinimumSize().X, Is.EqualTo(80));
    }

    [Test]
    public void StandardMaximumWidthsAndHeightsCascadeIndependently()
    {
        const string document = """
            <!doctype html>
            <style>
                .layout { display: flex; flex-direction: column; align-items: start; gap: 0px; }
                .wide { max-width: 245px; max-height: 120px; }
                .narrow { max-width: 220px; max-height: 110px; }
                @media (max-width: 400px) {
                    .wide { max-width: 180px; max-height: 70px; }
                    .narrow { max-width: 155px; max-height: 85px; }
                    .compact-only { max-width: 50vw; max-height: 20vh; }
                }
            </style>
            <main class="layout">
                <div id="Wide" class="wide" style="width: 280px; height: 150px; max-width: 200px"></div>
                <div id="Narrow" class="narrow" style="width: 280px; height: 150px; max-height: 100px"></div>
                <div id="CompactOnly" class="compact-only" style="width: 280px; height: 150px"></div>
            </main>
            """;
        var result = FormaHtmlConverter.Convert(document, "max-axes.html");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (Control)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests")
            .CompileSre(result.Xaml, "max-axes.xaml").Build(null);
        var scope = NameScope.GetNameScope(root)!;
        var wide = (Control)scope.Find("Wide")!;
        var narrow = (Control)scope.Find("Narrow")!;
        var compactOnly = (Control)scope.Find("CompactOnly")!;
        using var context = new UIContext();
        context.Add(root);

        var sizes = new List<Vector2>();
        foreach (var viewport in new[]
        {
            new Vector2(480, 540), new Vector2(360, 420), new Vector2(370, 460),
            new Vector2(480, 540), new Vector2(360, 420),
        })
        {
            context.ViewportSize = viewport;
            context.Layout();
            sizes.Add(wide.Size);
            sizes.Add(narrow.Size);
            sizes.Add(compactOnly.Size);
        }

        Assert.That(sizes, Is.EqualTo(new[] {
            new Vector2(200, 120), new Vector2(220, 100), new Vector2(280, 150),
            new Vector2(200, 70), new Vector2(155, 100), new Vector2(180, 84),
            new Vector2(200, 70), new Vector2(155, 100), new Vector2(185, 92),
            new Vector2(200, 120), new Vector2(220, 100), new Vector2(280, 150),
            new Vector2(200, 70), new Vector2(155, 100), new Vector2(180, 84),
        }));
    }

    [Test]
    public void LegacyFhtmlAndXamlRetainNativeMaximumSizeVectors()
    {
        var legacy = FormaHtmlConverter.Convert("""
            <div style="width: 200px; height: 80px; max-width: 100px; max-height: 50px"></div>
            """, "legacy-maximum.fhtml");
        Assert.That(legacy.Succeeded, Is.True, string.Join("\n", legacy.Diagnostics));
        Assert.That(legacy.Xaml, Does.Not.Contain("CssMax"));
        var compiler = FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests");
        var legacyBox = (Control)compiler.CompileSre(legacy.Xaml, "legacy-maximum.xaml").Build(null);
        Assert.That(legacyBox.CustomMaximumSize, Is.EqualTo(new Vector2(200, 80)));
        Assert.That(legacyBox.GetBoundDesiredSize(), Is.EqualTo(new Vector2(200, 80)));

        var nativeBox = (Control)compiler.CompileSre("""
            <Control xmlns="https://forma.dev/xaml" CustomMaximumSize="40,-1" CustomMinimumSize="70,90" />
            """, "native-maximum.xaml").Build(null);
        Assert.That(nativeBox.CustomMaximumSize, Is.EqualTo(new Vector2(40, -1)));
        Assert.That(nativeBox.GetBoundDesiredSize(), Is.EqualTo(new Vector2(40, 90)));
        nativeBox.CustomMaximumSize = new Vector2(-1, 50);
        Assert.That(nativeBox.GetBoundDesiredSize(), Is.EqualTo(new Vector2(70, 50)));
    }

    [Test]
    public void StandardMaximumsResolveViewportUnitsAndInlineNone()
    {
        var result = FormaHtmlConverter.Convert("""
            <!doctype html>
            <style>
                .box {
                    width: 240px; height: 180px; min-width: 90px;
                    max-width: clamp(80px, 25vw, 120px); max-height: 50vh;
                }
            </style>
            <div class="box" style="max-height: none"></div>
            """, "max-viewport.html");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var box = (Control)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests")
            .CompileSre(result.Xaml, "max-viewport.xaml").Build(null);
        using var context = new UIContext { ViewportSize = new Vector2(640, 240) };
        context.Add(box);
        context.Layout();
        Assert.That(box.GetBoundDesiredSize(), Is.EqualTo(new Vector2(120, 180)));

        context.ViewportSize = new Vector2(400, 240);
        context.Layout();
        Assert.That(box.GetBoundDesiredSize(), Is.EqualTo(new Vector2(100, 180)));

        context.ViewportSize = new Vector2(320, 240);
        context.Layout();
        Assert.That(box.GetBoundDesiredSize(), Is.EqualTo(new Vector2(90, 180)));
    }

    [Test]
    public void StandardCalcAppliesViewportOffsetsAndCapsOnResize()
    {
        const string fixture = "ViewportCalc.html";
        var source = File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Fixtures", fixture));
        var result = FormaHtmlConverter.Convert(source, fixture);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var panel = (Control)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests")
            .CompileSre(result.Xaml, "viewport-calc.xaml").Build(null);
        using var context = new UIContext();
        context.Add(panel);
        foreach (var (width, height, expectedWidth, expectedHeight) in new[]
        {
            (720, 720, 633, 370),
            (1280, 720, 1137, 370),
            (1600, 900, 1260, 460),
            (10, 300, 0, 160),
            (720, 720, 633, 370),
        })
        {
            context.ViewportSize = new Vector2(width, height);
            context.Layout();
            Assert.That(panel.GetBoundDesiredSize(), Is.EqualTo(new Vector2(expectedWidth, expectedHeight)));
        }
    }

    [TestCase("calc(90vw-15px)")]
    [TestCase("calc(90vw + 15vh)")]
    [TestCase("calc(90vw / 2)")]
    public void UnsupportedViewportCalcReportsASizingDiagnostic(string width)
    {
        var result = FormaHtmlConverter.Convert($"<div style='width: {width}'></div>", "InvalidCalc.html");
        Assert.That(result.Diagnostics.Select(diagnostic => diagnostic.Code), Does.Contain(FormaHtmlDiagnosticCodes.InvalidValue));
    }

    [Test]
    public void StandardMinimumWidthsAndHeightsCascadeIndependently()
    {
        var result = FormaHtmlConverter.Convert("""
            <!doctype html>
            <style>
                input[type=range] { min-height: 38px; }
                @media (max-width: 960px) { input[type=range] { min-height: 40px; } }
            </style>
            <input type=range style="min-width: 218px">
            """, "range-sizing.html");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var slider = (HSlider)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests")
            .CompileSre(result.Xaml, "range-sizing.xaml").Build(null);
        using var context = new UIContext { ViewportSize = new Vector2(1280, 720) };
        context.Add(slider);
        context.Layout();
        Assert.That(slider.GetMinimumSize(), Is.EqualTo(new Vector2(218, 38)));

        context.ViewportSize = new Vector2(900, 720);
        context.Layout();
        Assert.That(slider.GetMinimumSize(), Is.EqualTo(new Vector2(218, 40)));
    }
}
