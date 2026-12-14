// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Text;
using System.Text.Json;

namespace Forma.Xaml.Compiler.Html;

/// <summary>A CSS property of the dialect: whether it is supported, an example declaration that the converter accepts (or the
/// reason it rejects), checked by a test so the generated reference cannot drift from the converter.</summary>
public sealed record FormaHtmlPropertyInfo(string Name, bool Supported, string Example, string Note);

/// <summary>An <c>f:Property</c> escape hatch that has an HTML or CSS spelling: the Forma property, the spelling to use instead, a view that
/// uses it (converted by a test) and the XAML fragment the test expects.</summary>
public sealed record FormaHtmlReplacement(string FProperty, string Spelling, string Html, string ExpectedXaml, string Note, string? OnlyForValue = null);

/// <summary>A tested recipe: a small view for a common screen shape, converted by a test on every build.</summary>
public sealed record FormaHtmlRecipe(string Name, string Description, string Html);

/// <summary>
/// The dialect reference, generated from the same catalog the converter tests use: support matrix, reference with examples, editor
/// custom data for HTML and CSS, and the cookbook. <c>forma-xaml docs --out dir</c> writes them; a test compares the committed copies.
/// </summary>
public static class FormaHtmlReference
{
    public static IReadOnlyList<FormaHtmlPropertyInfo> Properties { get; } =
    [
        new("display", true, "display: flex", "flex, grid, block or none"),
        new("flex-direction", true, "display: flex; flex-direction: column", "row or column"),
        new("flex-wrap", true, "display: flex; flex-wrap: wrap", "nowrap or wrap (flow container)"),
        new("gap", true, "display: flex; gap: 8px", "a single static flex gap; standard flex treats normal as zero; a grid media rule can change gaps alongside its tracks"),
        new("justify-content", true, "display: flex; justify-content: center", "start, center, end"),
        new("align-items", true, "display: flex; align-items: center", "start, center, end, stretch"),
        new("align-self", true, "align-self: center", "start, center, end, stretch"),
        new("flex-grow", true, "flex-grow: 1", "needs a flex parent"),
        new("flex", true, "flex: 1", "1, auto, 0, none"),
        new("vertical-align", true, "vertical-align: middle", "top, middle, bottom"),
        new("text-align", true, "text-align: center", "left, center, right"),
        new("width", true, "width: 120px", "fixed size; standard HTML/CSS supports vw, vh, pixel-bounded clamp() and viewport-plus-pixel calc(); inline % under f-overlay"),
        new("height", true, "height: 40px", "fixed size; standard HTML/CSS supports vw, vh, pixel-bounded clamp() and viewport-plus-pixel calc(); inline % under f-overlay"),
        new("min-width", true, "min-width: 120px", "px or rem"),
        new("min-height", true, "min-height: 40px", "px or rem"),
        new("max-width", true, "max-width: 300px", "px or rem"),
        new("max-height", true, "max-height: 300px", "px or rem"),
        new("margin", true, "margin: 4px 8px", "one to four lengths; margin-top/right/bottom/left too"),
        new("padding", true, "padding: 4px 8px", "on a flex or grid element it wraps the container in a Border"),
        new("border-width", true, "border-width: 1px", "one to four lengths"),
        new("border-color", true, "border-color: #33CDFF", "#RRGGBB or #RRGGBBAA"),
        new("border-radius", true, "border-radius: 3px", "one to four radii"),
        new("background-color", true, "background-color: #112233", "#RRGGBB or #RRGGBBAA; standard solid brushes and ColorRect backgrounds use premultiplied alpha"),
        new("accent-color", true, "accent-color: #47E4FF", "fill on progress bars or arc on radial meters"),
        new("fill", true, "fill: #112233", "interior color for vector elements"),
        new("stroke", true, "stroke: #47E4FF", "outline color for vector elements"),
        new("stroke-width", true, "stroke-width: 2px", "outline width for vector elements"),
        new("background", true, "background: linear-gradient(180deg, #000000, #FFFFFF)", "linear-gradient and radial-gradient"),
        new("color", true, "color: #E0F8FF", "text color; standard labels, text blocks, buttons, and single-line text inputs use premultiplied alpha"),
        new("font-size", true, "font-size: 24px", "px or rem"),
        new("font-weight", true, "font-weight: bold", "normal and bold; standard CSS also supports 25-unit steps from 100 to 900, while legacy accepts 400 and 700"),
        new("font-variant-numeric", true, "font-variant-numeric: tabular-nums", "labels request OpenType tabular figures when available"),
        new("font-style", true, "font-style: italic", "normal, italic, oblique"),
        new("opacity", true, "opacity: 0.5", "0 to 1"),
        new("overflow", true, "overflow: hidden", "hidden clips; wrap in f-scroll to scroll"),
        new("box-shadow", true, "box-shadow: 0 2px 4px #00000080", "x y [blur [spread]] color [inset]; in standard CSS, outer shadow paint excludes the rounded border box"),
        new("text-shadow", true, "text-shadow: 1px 1px #000000", "x y color (blur is not drawn)"),
        new("text-transform", true, "text-transform: uppercase", "uppercase or none"),
        new("text-overflow", true, "text-overflow: ellipsis", "ellipsis or clip"),
        new("text-rendering", true, "text-rendering: geometricPrecision", "standard HTML text elements support geometricPrecision for original glyph coverage, and auto for the theme's coverage"),
        new("white-space", true, "white-space: nowrap", "nowrap or normal"),
        new("transform", true, "transform: scale(1.1)", "translate(), scale(), rotate(); standard CSS stylesheets also support translateX() and translateY()"),
        new("transform-origin", true, "transform-origin: 50% 50%", "keywords and percentages"),
        new("pointer-events", true, "pointer-events: none", "none (ignores the mouse) or auto (stops it, as a modal backdrop does)"),
        new("z-index", true, "z-index: 10", "an integer; the higher value draws and hit-tests on top"),
        new("transition", true, "transition: opacity 150ms", "property and duration"),
        new("box-sizing", true, "box-sizing: border-box", "border-box only"),
        new("grid-template-columns", true, "display: grid; grid-template-columns: 1fr 2fr", "px and fr tracks"),
        new("position", false, "position: absolute", "no overlay mapping; use <dialog> or an OverlayPanel"),
        new("float", false, "float: left", "use display: flex"),
        new("filter", false, "filter: blur(2px)", "the renderer has no filters; use opacity"),
        new("backdrop-filter", false, "backdrop-filter: blur(2px)", "the renderer has no filters"),
        new("outline", false, "outline: 1px solid #000000", "use border-width and border-color"),
        new("mix-blend-mode", false, "mix-blend-mode: multiply", "no blending; use opacity"),
        new("clip-path", false, "clip-path: circle(50%)", "use overflow: hidden"),
        new("line-height", true, "line-height: 1.4", "labels accept a positive multiplier or length"),
        new("letter-spacing", true, "letter-spacing: 1px", "grapheme tracking on labels; bidirectional lines retain natural spacing"),
        new("text-decoration", false, "text-decoration: underline", "the text engine has no decoration"),
        new("cursor", false, "cursor: pointer", "cursors are set by the control"),
        new("font-family", false, "font-family: Arial", "faces come from the theme"),
        new("flex-shrink", false, "flex-shrink: 1", "boxes never shrink below their minimum size"),
        new("flex-basis", false, "flex-basis: 10px", "set min-width or min-height"),
        new("order", false, "order: 1", "reorder the markup"),
        new("margin-inline-start", false, "margin-inline-start: 4px", "use margin-left or margin-right"),
    ];

    /// <summary>The f: properties that have an HTML or CSS spelling. The converter's <c>FHTML3001</c> hint reads this table, the support
    /// matrix prints it, and a test converts every row.</summary>
    public static IReadOnlyList<FormaHtmlReplacement> Replacements { get; } =
    [
        new("FontColor", "bind:font-color=\"Path\"", "<span bind:font-color=\"NameColor\"></span>", "FontColor=\"{Binding NameColor}\"", "A color from the view model. A fixed color is the CSS `color` property."),
        new("AccessibilityLabel", "aria-label=\"Text\"", "<span aria-label=\"Volume\"></span>", "AccessibilityLabel=\"Volume\"", "A fixed accessible name."),
        new("AccessibilityLabel", "bind:accessibility-label=\"Path\"", "<span bind:accessibility-label=\"Label\"></span>", "AccessibilityLabel=\"{Binding Label}\"", "An accessible name from the view model."),
        new("SelectedIndex", "bind:selected-index=\"Path;mode=TwoWay\"", "<ul selectable bind:items=\"Rows\" bind:selected-index=\"Picked;mode=TwoWay\"><template data-type=\"local:RowModel\"><span bind:text=\"Name\"></span></template></ul>", "SelectedIndex=\"{Binding Picked, Mode=TwoWay}\"", "Any Forma property can be bound with bind:<property-in-kebab-case>."),
        new("DataContext", "bind:data-context=\"Path\"", "<f-control type=\"local:Panel\" bind:data-context=\"Standings\"></f-control>", "DataContext=\"{Binding Standings}\"", "Hands a child view its own view model."),
        new("MouseFilter", "data-mouse=\"pass\"", "<div data-mouse=\"pass\"></div>", "MouseFilter=\"Pass\"", "The control receives the mouse event and also hands it to its parent, as the children of a list row do. `stop` and `ignore` are also accepted; `pointer-events: auto | none` is the CSS spelling of those two.", "Pass"),
        new("MouseFilter", "pointer-events: none | auto", "<div style=\"pointer-events: auto\"></div>", "MouseFilter=\"Stop\"", "none ignores the mouse, auto stops it (a modal backdrop)."),
        new("Margins", "margin", "<span style=\"margin: 0 12px 0 0\"></span>", "Margins=\"0,0,12,0\"", "One to four lengths, or margin-left, margin-top and so on."),
        new("CustomMinimumSize", "min-width, min-height", "<span style=\"min-width: 120px; min-height: 40px\"></span>", "CustomMinimumSize=\"120,40\"", "A size from the view model stays `f:CustomMinimumSize=\"{Binding Size}\"`."),
        new("HorizontalAlignment", "text-align or align-self", "<span style=\"text-align: right\"></span>", "HorizontalAlignment=\"Right\"", "text-align aligns a label's text; align-self places a control in its parent."),
        new("HorizontalScrollMode / VerticalScrollMode / ShowVerticalStepButtons", "data-horizontal, data-vertical, data-step-buttons on f-scroll", "<f-scroll data-horizontal=\"Never\" data-vertical=\"Always\" data-step-buttons=\"False\"><span>x</span></f-scroll>", "HorizontalScrollMode=\"Never\"", "Values are the ScrollBarVisibility names."),
        new("HorizontalSizeFlags / VerticalSizeFlags (main axis)", "flex-grow: 1", "<div style=\"display: flex; flex-direction: column\"><span style=\"flex-grow: 1\"></span></div>", "VerticalSizeFlags=\"Expand\"", "Shares the surplus space of a flex parent."),
        new("HorizontalSizeFlags / VerticalSizeFlags (across the main axis)", "data-expand=\"horizontal | vertical | both\"", "<div style=\"display: flex; flex-direction: column\"><button data-expand=\"horizontal\"></button></div>", "HorizontalSizeFlags=\"Expand,Fill\"", "Takes the surplus space across the parent's main axis, as a stack of full-width buttons does."),
        new("ZIndex", "z-index", "<div style=\"z-index: 10\"></div>", "ZIndex=\"10\"", "An integer."),
        new("ActivateOnSingleClick", "data-activate=\"click | double-click\"", "<ul selectable bind:items=\"Rows\" data-activate=\"click\"><template data-type=\"local:RowModel\"><span bind:text=\"Name\"></span></template></ul>", "ActivateOnSingleClick=\"True\"", "A bound list or table activates a row on one click instead of two."),
        new("SelectionUnit", "data-selection-unit=\"row | cell\"", "<table bind:items=\"Rows\" data-selection-unit=\"row\"><thead><tr><th width=\"1*\"></th></tr></thead><tbody><template data-type=\"local:RowModel\"><tr><td><span bind:text=\"Name\"></span></td></tr></template></tbody></table>", "SelectionUnit=\"Row\"", "What a data grid selects."),
        new("CanUserSortColumns", "data-sortable=\"true | false\"", "<table bind:items=\"Rows\" data-sortable=\"false\"><thead><tr><th width=\"1*\"></th></tr></thead><tbody><template data-type=\"local:RowModel\"><tr><td><span bind:text=\"Name\"></span></td></tr></template></tbody></table>", "CanUserSortColumns=\"False\"", "Whether column headers sort."),
        new("CanUserResizeColumns", "data-resizable=\"true | false\"", "<table bind:items=\"Rows\" data-resizable=\"false\"><thead><tr><th width=\"1*\"></th></tr></thead><tbody><template data-type=\"local:RowModel\"><tr><td><span bind:text=\"Name\"></span></td></tr></template></tbody></table>", "CanUserResizeColumns=\"False\"", "Whether column edges drag."),
        new("Flat", "data-flat", "<input type=\"text\" data-flat>", "Flat=\"True\"", "Draws a button or text field without its frame."),
        new("MinValue / MaxValue / Step", "min, max, step on <input type=\"range\">", "<input type=\"range\" min=\"1\" max=\"9\" step=\"1\">", "MinValue=\"1\"", "On a custom control that declares them, such as `<f-control type=\"views:SpinBox\">`, `f:MinValue` stays the spelling."),
    ];

    public static IReadOnlyList<FormaHtmlRecipe> Cookbook { get; } =
    [
        new("Menu", "A titled panel of full-width buttons.",
            "<div class=\"panel\" style=\"border-width: 1px; padding: 16px 18px; border-radius: 3px; min-width: 320px\"><div style=\"display: flex; flex-direction: column; gap: 10px\"><span style=\"align-self: center\">Menu</span><button style=\"min-height: 46px\">Play</button><button style=\"min-height: 46px\">Quit</button></div></div>"),
        new("Settings row", "A label, a flexible gap and a control on one row.",
            "<div style=\"display: flex; gap: 8px; min-height: 50px\"><span style=\"min-width: 190px; align-self: center\">Volume</span><div style=\"flex-grow: 1; pointer-events: none\"></div><input type=\"range\" min=\"0\" max=\"100\" style=\"min-width: 300px\"></div>"),
        new("Form", "Labelled text fields with a submit button.",
            "<div style=\"display: flex; flex-direction: column; gap: 6px\"><span>Name</span><input type=\"text\" style=\"min-width: 280px\"><span>Server</span><input type=\"text\" style=\"min-width: 280px\"><input type=\"checkbox\" checked><button>Save</button></div>"),
        new("Scrolling page", "A fixed-size scroll area with a column of rows.",
            "<f-scroll data-vertical=\"Auto\" style=\"min-width: 400px; min-height: 200px\"><div style=\"display: flex; flex-direction: column; gap: 6px; margin: 6px\"><span>One</span><span>Two</span><span>Three</span></div></f-scroll>"),
        new("Tabs", "ARIA tabs: each tabpanel becomes a tab titled by its id.",
            "<div role=\"tablist\" style=\"min-width: 300px; min-height: 200px\"><div role=\"tabpanel\" id=\"General\"><span>General</span></div><div role=\"tabpanel\" id=\"Sound\"><span>Sound</span></div></div>"),
        new("Card with effects", "A bordered surface with a gradient, shadow and rounded corners.",
            "<f-border style=\"border-width: 1px; border-radius: 4px; padding: 8px; box-shadow: 0 2px 6px #00000080; background: linear-gradient(180deg, #112233, #223344)\"><span>Card</span></f-border>"),
        new("Stacked full-width buttons", "A column of buttons that all take the width of the column.",
            "<div style=\"display: flex; flex-direction: column; gap: 6px; min-width: 300px\"><button data-expand=\"horizontal\" style=\"min-height: 36px\">Save</button><button data-expand=\"horizontal\" style=\"min-height: 36px\">Discard</button><button data-expand=\"horizontal\" aria-label=\"Close the menu\" style=\"min-height: 36px\">Cancel</button></div>"),
        new("Modal backdrop", "A scrim that stops the mouse and draws above its siblings.",
            "<f-border style=\"background-color: #000000A0; pointer-events: auto; z-index: 10\"></f-border>"),
        new("Dialog buttons", "Centered action buttons under a message.",
            "<div style=\"display: flex; flex-direction: column; gap: 10px\"><span style=\"align-self: center\">Discard changes?</span><div style=\"display: flex; gap: 8px; align-self: center\"><button style=\"min-width: 150px\">Discard</button><button style=\"min-width: 150px\">Keep</button></div></div>"),
    ];

    /// <summary>The support matrix: every element, property, selector and at-rule with its status and the reason when rejected.</summary>
    public static string SupportMatrix()
    {
        var text = new StringBuilder();
        text.AppendLine("# HTML and CSS dialect support matrix").AppendLine();
        text.AppendLine("Generated by `forma-xaml docs`; do not edit. Status: supported, or rejected with the nearest supported alternative.").AppendLine();
        text.AppendLine("## Elements and constructs").AppendLine().AppendLine("| Construct | Lowers to |").AppendLine("| --- | --- |");
        foreach (var entry in FormaHtmlDialect.Catalog) text.AppendLine($"| {Escape(entry.Name)} | `{entry.FormaType}` |");
        text.AppendLine().AppendLine("## CSS properties").AppendLine().AppendLine("| Property | Status | Example or alternative |").AppendLine("| --- | --- | --- |");
        foreach (var property in Properties) text.AppendLine($"| `{property.Name}` | {(property.Supported ? "supported" : "rejected")} | `{property.Example}` — {Escape(property.Note)} |");
        text.AppendLine().AppendLine("## Replacing f: properties").AppendLine();
        text.AppendLine("`f:Property=\"value\"` sets any Forma property verbatim, but most have an HTML or CSS spelling. Use it first; `bind:<property-in-kebab-case>` binds any Forma property to a view-model path. `forma-xaml validate` prints an `FHTML3001` hint when an `f:` attribute has a spelling listed here.").AppendLine();
        text.AppendLine("| f: property | Use instead | Example | Note |").AppendLine("| --- | --- | --- | --- |");
        foreach (var replacement in Replacements) text.AppendLine($"| `f:{Escape(replacement.FProperty)}` | `{replacement.Spelling}` | `{replacement.Html.Replace("|", "\\|")}` | {Escape(replacement.Note)} |");
        text.AppendLine().AppendLine("These stay `f:` properties because they have no HTML or CSS counterpart: properties of a custom control (`f:MinValue` on an application spin box), a property bound to a color or size computed in code, and any property the dialect does not name.");
        text.AppendLine().AppendLine("## Selectors").AppendLine();
        foreach (var line in new[]
        {
            "- Type, class, id, descendant and child (`>`) combinators, `:is()`, `:where()`, `:not()`; sibling combinators are rejected.",
            "- Pseudo-classes: `:hover`, `:focus`, `:focus-visible`, `:focus-within`, `:active`, `:disabled`, `:checked`, `:selected`, `:first-child`, `:last-child`, `:only-child`, `:empty`, `:nth-child(an+b)`, `:host`.",
            "- Attributes: `[data-*]`, `[disabled]`, `[checked]`, `[type=checkbox|range|text]`, `[role=tablist]`.",
            "- Template parts: `::part(name)`. `ul.x li` and `table.x tr` select realized items. Standard HTML views also accept `input::selection` for `background-color` and static `::before`/`::after` text on text-only `p` and `span` (one unescaped `content` string, `none`, or `normal`). Other pseudo-element uses are rejected.",
        }) text.AppendLine(line);
        text.AppendLine().AppendLine("## At-rules").AppendLine();
        text.AppendLine("- `@media (input-modality: …)`, `(prefers-reduced-motion: reduce)`, `(prefers-color-scheme: light|dark)`, `(min-width|max-width|min-height|max-height: Npx)`; `@keyframes`. Standard CSS can join distinct viewport limits in pixels with `and` and matches supported media keywords and units without regard to ASCII case.");
        text.AppendLine("- `@import`, `@font-face`, `@supports`, `@container` and `!important` are rejected.");
        text.AppendLine().AppendLine("## Behaviors worth knowing").AppendLine();
        foreach (var line in new[]
        {
            "- `<details>` is collapsed unless it has `open`; `<summary>` is its title. `<progress>` is at least 20px high.",
            "- Padding, border and background on a flex or grid element wrap the container in a Border; margin is always outside.",
            "- `<img>` takes an `.svg` source only; `<svg>` inline, raster images, `url()` and icon fonts are rejected.",
            "- A class style that sets the color of an `f-color-rect` can shift sibling text by a pixel or two; set it on the element with `-f-Color: resource(token.color)`.",
        }) text.AppendLine(line);
        text.AppendLine().AppendLine("## Units").AppendLine().AppendLine("`px`, `rem`, plain numbers, `fr` in grid tracks, `ms` and `s` in animations. Percentages, `em`, `vw` and `vh` are rejected.");
        text.AppendLine().AppendLine("## Diagnostics").AppendLine().AppendLine("Every error has a stable code, a source location and a help line.").AppendLine();
        foreach (var (code, name) in DiagnosticCodes) text.AppendLine($"- `{code}` {name}");
        return text.ToString();
    }

    private static readonly (string Code, string Name)[] DiagnosticCodes =
    [
        (FormaHtmlDiagnosticCodes.Syntax, "syntax error"),
        (FormaHtmlDiagnosticCodes.UnknownElement, "unknown element"),
        (FormaHtmlDiagnosticCodes.UnknownAttribute, "unknown attribute"),
        (FormaHtmlDiagnosticCodes.RejectedConstruct, "rejected construct"),
        (FormaHtmlDiagnosticCodes.Structure, "structure error"),
        (FormaHtmlDiagnosticCodes.LinkTarget, "link target problem"),
        (FormaHtmlDiagnosticCodes.UnknownProperty, "unknown CSS property"),
        (FormaHtmlDiagnosticCodes.UnsupportedUnit, "unsupported unit"),
        (FormaHtmlDiagnosticCodes.InvalidValue, "invalid value"),
        (FormaHtmlDiagnosticCodes.UnsupportedSelector, "unsupported selector"),
        (FormaHtmlDiagnosticCodes.RejectedProperty, "rejected property"),
        (FormaHtmlDiagnosticCodes.PreferHtmlSpelling, "an f: property has an HTML or CSS spelling (hint, not an error)"),
        (FormaHtmlDiagnosticCodes.ApproximatedProperty, "a CSS property uses a rendering fallback (warning)"),
    ];

    /// <summary>The reference: each catalog entry with its example view and the Forma type it becomes.</summary>
    public static string Reference()
    {
        var text = new StringBuilder();
        text.AppendLine("# HTML and CSS dialect reference").AppendLine();
        text.AppendLine("Generated by `forma-xaml docs` from the catalog the converter tests compile; do not edit.").AppendLine();
        foreach (var entry in FormaHtmlDialect.Catalog)
        {
            text.AppendLine($"## {Escape(entry.Name)}").AppendLine().AppendLine($"Lowers to `{entry.FormaType}`.").AppendLine().AppendLine("```html").AppendLine(entry.Html).AppendLine("```").AppendLine();
        }

        text.AppendLine("## CSS properties").AppendLine();
        foreach (var property in Properties.Where(p => p.Supported)) text.AppendLine($"- `{property.Name}`: `{property.Example}` ({Escape(property.Note)})");
        return text.ToString();
    }

    /// <summary>The cookbook of tested recipes.</summary>
    public static string CookbookPage()
    {
        var text = new StringBuilder();
        text.AppendLine("# HTML and CSS cookbook").AppendLine();
        text.AppendLine("Generated by `forma-xaml docs`; each recipe is converted by a test on every build.").AppendLine();
        foreach (var recipe in Cookbook) text.AppendLine($"## {recipe.Name}").AppendLine().AppendLine(recipe.Description).AppendLine().AppendLine("```html").AppendLine(recipe.Html).AppendLine("```").AppendLine();
        return text.ToString();
    }

    /// <summary>VS Code custom data for HTML: the dialect's elements and attributes with descriptions, for completion and hover.</summary>
    public static string HtmlCustomData()
    {
        var elements = new[] { "div", "section", "nav", "main", "header", "footer", "span", "p", "label", "h1", "h2", "h3", "h4", "h5", "h6", "button", "input", "textarea", "select", "ul", "ol", "li", "table", "thead", "tbody", "tr", "td", "th", "progress", "details", "summary", "hr", "img", "dialog", "template", "slot", "f-border", "f-scroll", "f-group-box", "f-color-rect", "f-control" };
        var attributes = new (string Name, string Description)[]
        {
            ("id", "Names the control (x:Name)."), ("class", "Style classes."), ("part", "Marks a template part for ::part()."),
            ("bind:text", "Binds text to a view-model path; ';mode=TwoWay' for two-way."), ("bind:visible", "Binds visibility."), ("bind:enabled", "Binds enabled."),
            ("bind:items", "Binds an items source to a list or table."), ("onclick", "Code-behind handler for Pressed."), ("onchange", "Code-behind handler for Changed or TextChanged."),
            ("onitemactivated", "Code-behind handler for ItemActivated."), ("data-class", "The code-behind class of the root element."), ("data-type", "The view-model type (x:DataType)."),
            ("data-i18n", "Localization key applied by Localization.Apply."), ("data-automation-id", "Stable automation id."), ("tabindex", "0 focusable, -1 not focusable."),
            ("aria-label", "Accessible name."), ("role", "tablist or tabpanel for tabs."), ("dir", "ltr, rtl or auto."), ("lang", "Language tag, stored as data."),
            ("template", "Applies a <template for> control template by id."), ("selectable", "Makes a bound list a ListBox."), ("backdrop", "A dialog's scrim class."),
            ("data-activate", "click or double-click: when a bound list or table activates a row."), ("data-selection-unit", "row or cell: what a data grid selects."),
            ("data-sortable", "true or false: whether data grid headers sort."), ("data-resizable", "true or false: whether data grid columns resize."),
            ("data-flat", "Draws a button or text field without its frame."), ("data-mouse", "stop, pass or ignore: how the control handles the mouse (pass hands the event to its parent too)."), ("data-expand", "horizontal, vertical or both: takes the surplus space across a flex parent's main axis."),
        };
        var data = new
        {
            version = 1.1,
            tags = elements.Select(name => new { name, description = "Forma dialect element. See html-css-support-matrix.md." }),
            globalAttributes = attributes.Select(a => new { name = a.Name, description = a.Description }),
        };
        return JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }) + "\n";
    }

    /// <summary>VS Code custom data for CSS: supported properties with descriptions, plus the -f- escape hatch.</summary>
    public static string CssCustomData()
    {
        var properties = Properties.Where(p => p.Supported).Select(p => new { name = p.Name, description = p.Note + ". Example: " + p.Example })
            .Append(new { name = "-f-*", description = "Sets any Forma property verbatim: -f-FontFamily: resource(Key)." })
            .Append(new { name = "--*", description = "A custom property in :root is a theme token and the resource key itself." });
        var data = new
        {
            version = 1.1,
            properties,
            pseudoClasses = new[] { "hover", "focus", "focus-visible", "focus-within", "active", "disabled", "checked", "selected", "first-child", "last-child", "only-child", "empty", "nth-child()", "host", "is()", "where()", "not()" }.Select(name => new { name = ":" + name, description = "Supported pseudo-class." }),
            pseudoElements = new[] { new { name = "::part()", description = "Selects a template part marked with the part attribute." } },
        };
        return JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }) + "\n";
    }

    /// <summary>The llms.txt convention: a short index of the docs an agent should load, with one line each.</summary>
    public static string LlmsIndex() => string.Join("\n", new[]
    {
        "# Forma",
        "",
        "> Forma is a game UI framework. UI is authored as .fhtml (HTML) and .fcss (CSS), converted to XAML at build time and validated by `forma-xaml`.",
        "",
        "## Author UI",
        "- [Dialect guide](html-css-dialect.md): how a view, stylesheet, token, binding and template are written.",
        "- [Support matrix](html-css-support-matrix.md): every element, property, selector and at-rule, supported or rejected with the alternative.",
        "- [Reference](html-css-reference.md): each construct with an example and the Forma type it becomes.",
        "- [Cookbook](html-css-cookbook.md): tested recipes for menus, forms, lists, tabs and dialogs.",
        "- [Agent design guide](agent-design-guide.md): design language, known engine limits and the change-verify loop.",
        "",
        "## Tools",
        "- [Agents and tooling](agents.md): the validate, format, preview, query and inspect loop; the skill, installer and MCP server.",
        "- [Editor data](editor/html.customData.json) and [CSS data](editor/css.customData.json): completion and hover for editors.",
        "",
        "## Optional",
        "- [Everything in one file](llms-full.txt): the pages above concatenated for a single fetch.",
        "",
    });

    /// <summary>Agent-facing documentation page: the skill's authoring, tooling and troubleshooting text, as one page.</summary>
    public static string AgentsPage(string authoring, string tooling, string troubleshooting) =>
        "# Forma for AI agents\n\nGenerated by `forma-xaml docs`; the same text ships in the `forma-ui` skill (`forma-xaml agent install`).\n\n" +
        authoring.TrimEnd() + "\n\n" + tooling.TrimEnd() + "\n\n" + troubleshooting.TrimEnd() + "\n";

    /// <summary>All pages in one file for a single fetch.</summary>
    public static string LlmsFull(string agentsPage) =>
        "# Forma (full documentation for language models)\n\n" + agentsPage + "\n" + SupportMatrix() + "\n" + Reference() + "\n" + CookbookPage();

    /// <summary>The generated files by relative path. The agent texts come from the caller (the tool owns the skill content).</summary>
    public static IReadOnlyDictionary<string, string> Files(string authoring = "", string tooling = "", string troubleshooting = "")
    {
        var agents = AgentsPage(authoring, tooling, troubleshooting);
        return new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["html-css-support-matrix.md"] = SupportMatrix(),
            ["html-css-reference.md"] = Reference(),
            ["html-css-cookbook.md"] = CookbookPage(),
            ["editor/html.customData.json"] = HtmlCustomData(),
            ["editor/css.customData.json"] = CssCustomData(),
            ["llms.txt"] = LlmsIndex(),
            ["llms-full.txt"] = LlmsFull(agents),
            ["agents.md"] = agents,
        };
    }

    private static string Escape(string value) => value.Replace("|", "\\|", StringComparison.Ordinal);
}
