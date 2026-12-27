# HTML and CSS authoring

Forma compiles standard `.html` views and their linked `.css` files into the same controls as its XAML pipeline. A project
can mix XAML and HTML. Forma layout, input and rendering run in the game. The authoring subset includes native controls,
typed bindings and events, and generates build-time diagnostics for unsupported constructs.

## Using it

Reference `Forma.Html.Build.MonoGame` or `Forma.Html.Build.FNA` for the game’s runtime and declare the project's HTML views in its project file.

```xml
<ItemGroup>
  <FormaWebView Include="UI/Views/*.html" />
</ItemGroup>
```

The build preserves source locations while compiling the view and its linked stylesheets. Declare the code-behind class and view-model type on the root
element. A full HTML document can put styles and namespace declarations in the head.

```html
<meta name="f-namespace" content="local=clr-namespace:MyApp.ViewModels">
<style>
  button.primary { min-width: 320px; min-height: 46px; }
  button.primary:hover { font-weight: bold; }
</style>
<div data-class="MyApp.MenuView" data-type="local:MenuViewModel">
  <div style="border-width: 1px; padding: 16px 18px; border-radius: 3px">
    <div style="display: flex; flex-direction: column; gap: 10px">
      <button id="PlayButton" class="primary" tabindex="-1" data-bind-text="PlayText" data-on-click="OnPlayPressed"></button>
    </div>
  </div>
</div>
```

## Elements

Every row below is a catalog entry (`FormaHtmlDialect.Catalog`) that a test converts and compiles, so the table matches the converter.

| HTML | Forma |
| --- | --- |
| `div`, `section`, `nav`, `main`, `header`, `footer` | `Container`; `HBoxContainer` / `VBoxContainer` with `display: flex`; `Border` when it has padding, border or background; `GridPanel` with `display: grid` |
| `span`, `p`, `label`, `h1`-`h6` | `Label` (text content becomes `Text`) |
| `button` | `Button` |
| `input type=text`, `textarea` | `LineEdit`, `TextEdit` |
| `input type=checkbox`, `input type=range` | `CheckBox`, `HSlider` |
| `select` | `OptionButton` |
| `ul`, `ol`, `li` | `VBoxContainer` of `Container` items |
| `table`, `tr`, `td`, `th` | `GridPanel` (columns from the widest row; `colspan` supported) |
| `f-border`, `f-scroll`, `f-group-box` | `Border`, `ScrollContainer`, `GroupBox` |
| `f-control type="prefix:Type"` | any control, with `<meta name="f-namespace" content="prefix=clr-namespace:...">` |

## Attributes

`id` → `x:Name`; `class` → `Classes`; `hidden`, `disabled` → `Visible`/`Enabled`; `title` → `TooltipText`; `aria-label` →
`AccessibilityLabel`; `data-automation-id` → `AutomationId`; `tabindex` (`-1` or `0`) → `FocusMode`; `data-class`, `data-type` →
`x:Class`, `x:DataType`. Use `data-on-click`, `data-on-change`, `data-on-focus`, and `data-on-blur` with the name of a code-behind
handler. `data-bind-text="Path;mode=TwoWay"` resolves to `{Binding Path, Mode=TwoWay}`. Use `data-bind-<property-in-kebab-case>`
for other Forma properties, such as `data-bind-visible`, `data-bind-enabled`, `data-bind-font-color`, `data-bind-accessibility-label`,
`data-bind-selected-index`, and `data-bind-data-context`.
`f-scroll` takes `data-follow-focus`, `data-horizontal`, `data-vertical` and `data-step-buttons`. A bound list or table takes
`data-activate="click"`, a table `data-selection-unit`, `data-sortable` and `data-resizable`, a button or text field `data-flat`, and any control
`data-expand="horizontal|vertical|both"` (take the surplus space across a flex parent's main axis), and `data-mouse="stop|pass|ignore"`
(`pointer-events: auto` and `none` are the CSS spellings of stop and ignore; `pass` also hands the event to the parent).

`f:Property="value"` sets any Forma property verbatim; the compiler validates it. It is the last resort: most properties have an HTML or
CSS spelling (`aria-label`, `pointer-events`, `z-index`, `margin`, `min-width`, `text-align`, `align-self`, `flex-grow` and the `data-*`
attributes above). The support matrix lists them in "Replacing f: properties", and `forma-html validate` prints an `FHTML3001` hint naming the
spelling when an `f:` attribute has one. Keep `f:` for properties of an application control and for values with no HTML or CSS counterpart.

## CSS

- Selectors: type (`button`, `span`, `p`, `label`, `h1`-`h3`, `input`, `div`, `f-border`, `f-group-box`, `f-scroll`), class, id,
  descendant and child (`>`) combinators, `:hover`, `:active` (pressed), `:focus`, `:disabled`, `:checked`, `:selected`, `:not()`.
  They lower to Forma `Style` entries. Specificity and order are Forma's, not the browser's.
- Properties: `display` (`flex`, `grid`, `block`, `none`), `flex-direction`, `gap`, `flex-grow`, `align-self`, `min-width`,
  `min-height`, `padding`, `border-width`, `border-radius`, `border-color`, `background-color`, `color`, `font-size`,
  `font-weight`, `opacity`, `pointer-events` (`none` → `MouseFilter="Ignore"`), `text-align`, `vertical-align`,
  `grid-template-columns`, `grid-template-rows`, `grid-column`, `grid-row`, `transition`.
- `@media (input-modality: pointer|keyboard|gamepad|touch)`, `(min-width: Npx)` and `(max-width: Npx)` → `AdaptiveCondition`.
- `transition: opacity 150ms` → `FloatTransition`/`ColorTransition` for `opacity`, `background-color`, `border-color`, `color`, `font-size`.
- `:root { --name: value }` and `var(--name)`.
- Units: `px`, unitless, and `rem` (16 px). Colors: `#RRGGBB` and `#RRGGBBAA`.
- Inline `style` lowers to attributes on that element; rules in a `<style>` block lower to styles.

## Shared stylesheets

Link a packaged stylesheet in the document head or before the root element.

```html
<link rel="stylesheet" href="theme.css">
```

- Resolve the link relative to the view. A leading slash starts at the project root. Each linked sheet is parsed once per
  build and applied in the linking view. Local CSS `@import` can share rules across sheets.
- Put theme tokens in `:root` custom properties. `var(--accent)` supplies typed theme values to supported native
  properties. Rule origins reported by the Debug inspector point back to the stylesheet and line.
- Define native control templates with `<template for="…">`, `<slot>`, and `part`. Style named parts with `::part()`.
  Use `resource(Key)` for an external runtime resource and `-f-Property` when Forma has no CSS spelling.
- See [a design system in CSS](design-system-fcss.md) for a shared component theme.

## Migrating from FHTML and FCSS

1. Rename each `.fhtml` view to `.html`, including views referenced by `template src`. Declare the views as
   `FormaWebView` items in the project file and remove old `FormaHtml` or `FormaFcss` items.
2. Rename shared sheets to `.css` and change the links to match. Keep CSS colors in `#RRGGBBAA` order. Review
   size and spacing rules at each application scale since CSS lengths can follow different layout rules in the standard path.
3. Prefer `data-bind-*` and `data-on-*` with typed view models and named handlers. Move native resource dictionaries
   to XAML and use HTML templates for control chrome.
4. Run `forma-html validate --project-web-views <project>`, rebuild to check compiled bindings, and preview
   representative interaction states. Use the project's HTML/CSS formatter. Build and validation report `FHTML1007` for
   legacy inputs and links.

## Diagnostics

Codes `FHTML1xxx` (HTML) and `FHTML2xxx` (CSS) carry a project-relative path, line and column in the original file. Errors raised
by later stages (names, bindings, resources) are remapped through the source map to the original HTML or CSS line.

## Polygon clips

Use `clip-path` on a box to clip its paint, children and pointer hit area. The layout box keeps its original size.
Each pair of coordinates measures from the top left. Percentages follow the current width and height.
Use 3 to 256 vertices with a nonzero winding rule. Use `none` to clear a clip.

```html
<style>
  .tag { clip-path: polygon(0 0, 90% 0, 100% 50%, 90% 100%, 0 100%); }
</style>
<button class="tag">Next</button>
```

## Tooling

- Debug hot reload uses `Forma.Html.HotReload.HtmlHotReloadService` with the source directory. Register the
  HTML path, a callback that returns the current view, and the replacement callback. For typed views, supply the
  constructor factory that calls `ViewLoader.Load(this)`. Changes to linked CSS rebuild the registered views.
  Invalid edits report diagnostics and keep the current view active.
- Release and NativeAOT ship the compiled views. Reference hot reload only in Debug builds.
- Accessibility and testing: a converted view has the same tree, names and `AutomationId` values as its XAML original.

## Reference

The generated pages are authoritative and always match the converter (a test compares them with the generator):

- [Support matrix](html-css-support-matrix.md): every element, property, selector, at-rule and unit, supported or rejected with the
  alternative. [Reference](html-css-reference.md): each construct with an example and the Forma type it becomes.
  [Cookbook](html-css-cookbook.md): tested recipes.
- Beyond the basics above, the dialect has: control templates (`<template for>`, `<slot>`, `part`, `::part()`), data templates for
  lists and grids (`<ul data-bind-items>`, `<table data-bind-items>`), ARIA tabs, `<dialog>`, `@keyframes`/`animation`, `prefers-reduced-motion`
  and `prefers-color-scheme`, CSS custom properties as the resource keys, theme overrides (`:root[data-theme]`), `data-*` state
  selectors, structural pseudo-classes, `data-i18n`, `dir`, margin/padding with web box semantics, and visual effects the renderer can
  draw (shadows, gradients, transforms).
- Tools: `forma-html validate|preview|docs|inspect|new`. See the [UI design guide](ui-design-guide.md) for verification.

