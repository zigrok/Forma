# Standards rendering conformance target v0.1

This target tracks the first compiled HTML and CSS path. Its reference is the
[WHATWG HTML rendering chapter](https://html.spec.whatwg.org/multipage/rendering.html)
and the module versions in the [CSS Snapshot 2025](https://www.w3.org/TR/2025/NOTE-css-2025-20250918/).
The browser reference for a visual test is the pinned build and environment
reported by that test. The snapshot identifies the standards and does not set
pixel tolerances.

| Feature | Reference | Coverage and evidence |
| --- | --- | --- |
| HTML document syntax, named references, optional closing tags | [HTML parsing](https://html.spec.whatwg.org/multipage/parsing.html) | AngleSharp parses the document on the build host. `StandardHtmlDocumentTest` exercises implied closing tags and named entities. |
| Document and text layout | [HTML rendering](https://html.spec.whatwg.org/multipage/rendering.html#rendering), [CSS Display 3](https://www.w3.org/TR/css-display-3/), [CSS Inline 3](https://www.w3.org/TR/css-inline-3/) | Partial. Containers and single-run text compile. Inline formatting, anonymous boxes, whitespace across runs, margin collapse, UA defaults and generated content are open. |
| Local styles and typed data | [Linking to stylesheets](https://html.spec.whatwg.org/multipage/links.html#link-type-stylesheet), [Custom data attributes](https://html.spec.whatwg.org/multipage/dom.html#custom-data-attribute) | `FormaWebView`, project-relative `link[rel=stylesheet]` and unconditional local `@import` compile to native types and typed dispatch. `MapWebView.Verify` exercises CSS, model attachment and a bound event. |
| Cascade and selectors | [CSS Cascade 5](https://www.w3.org/TR/css-cascade-5/), [Selectors 4](https://www.w3.org/TR/selectors-4/) | Partial. Static structural rules match HTML selectors on the build host. Retained styles handle a supported selector subset, properties and focus states at runtime. A compiled case matches Chromium for single-argument and chained class or ID negations, including style restoration after class changes. Static declarations can substitute multiple simple \`var(--token)\` references from \`:root\`. Nested fallbacks, CSS custom property inheritance, all origin layers, state-dependent display structure, `!important`, and general pseudo-elements remain open. |
| Flex and grid | [Flexbox 1](https://www.w3.org/TR/css-flexbox-1/), [Grid 2](https://www.w3.org/TR/2025/CRD-css-grid-2-20250326/) | Partial. Fixed, percentage and fractional tracks, bounded `minmax()`, row and column gaps, and a single compact column change are tested in `MapWebView.Verify`. Flex uses the existing container primitives. Full intrinsic contribution, auto-placement mixed with explicit placement, named lines, subgrid and flex sizing remain open. |
| Bound table columns | [CSS 2.2 fixed table layout](https://www.w3.org/TR/CSS22/tables.html#fixed-table-layout) | Partial. A bound table with an allocated width accepts `table-layout: fixed`, inline pixel or percentage `col` and header widths, unspanned columns, and zero border spacing. Header and body tracks ignore intrinsic cell widths and clip overflowing content. A fixture matches Chromium column bounds at two viewport sizes. Full automatic table sizing, spans, collapsing borders and redistribution when explicit columns overfill or underfill the table remain open. |
| Responsive conditions and values | [Media Queries 4](https://www.w3.org/TR/mediaqueries-4/), [Values and Units 4](https://www.w3.org/TR/css-values-4/) | Partial. `width`, `height`, `min-width`, `min-height`, `max-width` and `max-height` accept `vw`, `vh`, and `clamp()` with pixel bounds and a viewport-relative preferred value. Minimum and maximum dimensions cascade independently by axis. A maximum set inline takes precedence over stylesheet and responsive rules on the same axis. An inline maximum can use `none` to remove the CSS limit. Adaptive width and height queries can replace viewport lengths with fixed pixel lengths and change grid gaps alongside track definitions. The compiled map fixture checks viewport-only resize and restoring the wide style. A standard flex sizing fixture with definite inline width and height matches Chromium box dimensions before, during and after a breakpoint. Media expression lists, container queries, percentage and intrinsic maximum lengths, and general CSS math remain open. |
| Box geometry and paint | [CSS Box 3](https://www.w3.org/TR/css-box-3/), [Backgrounds and Borders 3](https://www.w3.org/TR/css-backgrounds-3/), [Compositing 1](https://www.w3.org/TR/compositing-1/) | Forma supplies retained borders, gradients, clips, opacity and vector drawing. Compiled CSS can paint a hosted scroll viewport with a transparent, solid or gradient background. Standard stylesheet declarations can supply linear and radial gradient brushes to supported boxes and hosted data grids. Full CSS box and stacking semantics, shorthand coverage, pseudo-elements and differential paint tests are open. |
| Vertical scroll gutters | [CSS Overflow 3](https://www.w3.org/TR/css-overflow-3/#scrollbar-gutter-property) | Standard styles on a hosted `f-scroll` accept `overflow-y: auto` or `scroll` and `scrollbar-gutter: auto` or `stable`. A stable gutter reserves the themed vertical scrollbar width before overflow. CSS-generated scroll containers, `stable both-edges`, overlay scrollbars and browser scrollbar styling remain open. |
| Scrollbar color | [CSS Scrollbars 1](https://www.w3.org/TR/css-scrollbars-1/) | A hosted `f-scroll` accepts `scrollbar-color: auto` or a thumb and track color in the standard hex or `transparent` subset. Both native bars use the authored colors, with an inset thumb and unchanged drag targets. `scrollbar-width`, CSS color inheritance, forced colors, and browser-specific scrollbar geometry remain open. |
| Range input accent | [CSS Basic UI 4](https://www.w3.org/TR/css-ui-4/#widget-accent) | A standard `input[type=range]` accepts a hexadecimal `accent-color` for its thumb and filled track. The filled segment follows the live value, including RTL direction. The unfilled track uses the Forma theme. The `auto` keyword, color inheritance and browser-specific widget chrome remain open. |
| Solid border colors by side | [CSS Backgrounds and Borders 3](https://www.w3.org/TR/css-backgrounds-3/#border-properties) | Partial. A native Border supports the four physical `border-*-color` longhands as typed brush overrides. Remaining sides use the existing single `border-color` fallback. The vector renderer clips every side to the same rounded ring. Use `border-width` for side thickness. Multiple colors in the shorthand, using the shorthand to reset side overrides, non-solid styles, logical edges and full browser inner-radius and corner antialiasing parity remain open. |
| Rounded borders and overflow | [CSS Overflow 3](https://www.w3.org/TR/css-overflow-3/) | Explicit `overflow: visible` on a standard `f-border` preserves rounded paint and leaves descendants unclipped. `overflow: hidden` clips descendants, including the rounded corners. An omitted overflow declaration keeps the existing Forma behavior. General CSS overflow propagation and the browser's implicit visible default remain open. |
| Focus outline | [CSS Basic UI 4](https://www.w3.org/TR/css-ui-4/#outline) | Standard styles accept `outline: none`, `outline: <px> solid <hex-color>` and signed pixel `outline-offset`. The outline preserves layout and hit bounds, follows the radius of a hosted `f-border`, and can use `:focus-visible` in keyboard and gamepad mode. Non-solid styles, arbitrary shorthand order, separate outline longhands and exact browser corner antialiasing remain open. |
| Text shadow | [CSS Text Decoration 3](https://www.w3.org/TR/css-text-decor-3/#text-shadow-property) | Partial. An offset and hex color paint a sharp shadow. A positive pixel blur in the offset-offset-blur-color form emits the source-located `FHTML3002` warning and uses the sharp shadow. Blur, multiple shadows and the full CSS value ordering remain open. |
| Font selection and metrics | [CSS Fonts 4](https://www.w3.org/TR/css-fonts-4/), [CSS Inline 3](https://www.w3.org/TR/css-inline-3/#line-height-property), [CSS Text 3](https://www.w3.org/TR/css-text-3/) | Forma supplies shaped text, localized fallback, glyph caching and scale handling. Compiled single-run labels and outputs support positive `line-height` values in pixels, em, percentages and unitless font-size multipliers, plus `normal`. The renderer tests measurement and successive line positions. Zero, inheritance for relative line heights, CSS font loading and matching, `@font-face`, mixed inline line boxes and the production browser line-break gate remain open. |
| HTML controls | [HTML widgets](https://html.spec.whatwg.org/multipage/rendering.html#widgets) | Partial. Supported text inputs, buttons and selection controls map to native controls. Native single-line text fields, buttons, dropdowns and checkboxes resolve explicit and inherited font settings through the same font pipeline as labels. Multiline text fields and full browser control typography are partial. The compiled example exercises focus and typed activation. A Forma `<template for="f-tab-container">` can replace tab chrome while preserving page selection. Selectable lists can opt into viewport-width rows with `f:StretchItemsHorizontally`. Form ownership, submission, labels, validation and more widget classes remain open. |
| Images and SVG | [CSS Images 3](https://www.w3.org/TR/css-images-3/) | A local `img` for SVG refers to a validated embedded asset and the selected SVG backend. Bitmap image loading from HTML and exhaustive replaced element behavior remain open. |
| Canvas | [Canvas 2D](https://html.spec.whatwg.org/multipage/canvas.html) | An HTML canvas uses the compiled `data-on-render` event and retained vector API. `f:Antialias="True"` opts into a reusable 2× render target and filtered resolve for vector edges. `StrokePathInUserSpace` applies the transform to the stroke outline. `CanvasCommandList` can replay balanced save/restore, finite absolute 2D affine transforms, clipping and solid path fills and strokes through an AOT-safe callback. It checks available drawing state depth before painting. Paths and styles use the existing drawing types. Brushes still sample in destination coordinates. Render tests check transform and clip restoration, nonuniform scaling, reflection, collapsed transforms, subpixel coverage and clipping after a resize. Complete Canvas drawing state, generic backing-store semantics, shadows and pixel operations remain open. |
| Full browser comparison | [Web Platform Tests](https://web-platform-tests.org/) | Phase 0 compares dedicated fixture hosts. The production-path Web Platform Tests import, the complete screen harness and game gallery release gate remain open. |

## Run the current evidence

```sh
bash scripts/test-canvas-replay.sh
dotnet test tests/Forma.Xaml.Compiler.Tests -m:1 -p:FormaHostPropsPath=
dotnet test tests/Forma.Tests -m:1 -p:FormaHostPropsPath= --filter 'FullyQualifiedName~GameUiAuthoringTest'
NATIVEAOT_PROFILE=web bash scripts/test-nativeaot-package-consumer.sh
```

The last command targets macOS arm64 and publishes and runs both MonoGame and FNA in
trimmed and Native AOT configurations. It uses a test-only browser-independent fixture.
Use [the Phase 0 proof](../tests/Forma.HtmlFidelity/README.md) for the comparative
screenshots and reports. The compiled renderer currently has no console validation.

### Desktop consumer measurements

The fixture contains a responsive CSS grid, two-way input routing through a button, an
antialiased canvas inside a rounded border, shaped text and a cached embedded SVG through ThorVG.
It checks fractional edge coverage and interior pixels. These
measurements cover CPU submission for 60 redraws after warm-up, without GPU readback.
Executable bytes count the launcher or Native AOT binary, excluding adjacent assets.

| Graphics peer and publish mode | Executable bytes | CPU ms per redraw | Managed bytes per redraw |
| --- | ---: | ---: | ---: |
| MonoGame trimmed | 124,712 | 0.523 | 71,646 |
| MonoGame Native AOT | 12,579,080 | 0.196 | 71,694 |
| FNA trimmed | 124,712 | 0.364 | 71,120 |
| FNA Native AOT | 11,849,384 | 0.166 | 71,200 |

Each publish reported the existing peer assembly summary `IL2104`. The Forma-owned
assemblies produced no trim or AOT diagnostics in this profile.
