# Phase 0 HTML rendering proof

Run from the Forma repository root with the pinned .NET SDK, Node.js, npm, and a working
Native AOT toolchain. On Linux, install the pinned Chromium release’s system dependencies
before running the comparison.

```sh
./scripts/test-html-fidelity.sh
```

The command installs locked test dependencies and the Chromium build pinned by Playwright,
runs the harness tests, publishes the standalone Forma host with Native AOT, and runs the
comparisons. It uses Forma's vector renderer by default and writes to
`artifacts/html-fidelity-forma`. Run the static ThorVG comparison on macOS arm64 or Linux x64
with the ThorVG submodule initialized and Python and a C++ toolchain available.

```sh
FORMA_FIDELITY_BACKEND=ThorVG ./scripts/test-html-fidelity.sh
```

The ThorVG case writes to `artifacts/html-fidelity-thorvg`. Either command accepts an output
directory as its first argument. The process fails when a comparison fails, a deliberate
regression escapes detection, the shared CSS edit fails, a managed compiler or AOT diagnostic
appears, or the package graph or publish directory contains Skia. Native linker warnings are
reported separately for review.

Read `report.json` for the result, exact browser version, input hashes, size, diagnostics,
and redraw measurements. Each case contains browser and Forma screenshots, a pink difference
overlay, separate geometry and focus reports, and its comparison result. The dial cases also
contain browser and Forma captures over the same frozen race frame. The three `mutation-*`
cases deliberately fail different checks. `shared-css-edit` changes `--surface` in a copy of
the common stylesheet and renders again using the same host binary.

## Host state cascade replay

`CascadeHostState.html`, its linked `cascade-host-state.css`, and `cascade-host-state.json`
in `Forma.Xaml.Build.Integration/Views` share the authored CSS and exact expected snapshots
between Chromium and the compiled Forma integration view. The first 14 steps keep the
logical viewport at 400 × 240 and the button at 400 × 32 logical pixels while changing
DPR/display scale from 1 to 2 and back and switching between `en-US` and `pt-BR` (both LTR).
The embedded sheet's later `:root` value and equal-specificity density rule win over
the linked definitions. The earlier linked combined density/locale selector still
beats the later, less specific rules. The unscoped consumer stays at `.75`.

Chromium polls the standard Gamepad API mapping while the harness supplies virtual D-pad
button states. Forma consumes equivalent `GamePadState` snapshots and routes rising edges
through its normal directional focus dispatcher. The test does not assign focus on those
steps. The host maps gamepad modality to `data-input="gamepad"`; shared CSS uses
`[data-input="gamepad"] button:focus`. Press, hold, release, reverse, and pointer return
verify both the focus target and winning opacity, including restoration on a control
that keeps focus. The third button makes a repeated Down edge observable. A nearer
ancestor's gamepad token takes precedence over inheritance from the panel, even when the
panel's declaration has higher specificity. It restores to the inherited panel value
on pointer return. Finally, a viewport change to 401 px and back to 400 px exercises a
media rule at the panel while keeping focus, scale and locale fixed.

The fixture covers host-adapted density, locale and controller input, plus a real CSS
viewport media query. It uses standalone numeric `var()` references in `opacity`,
without testing fallback arguments, layers, paint, or physical input.

```sh
for peer in MonoGame FNA; do
  dotnet test tests/Forma.Xaml.Compiler.Tests -m:1 -p:FormaHostPropsPath= -p:FormaRuntime="$peer" \
    --filter FullyQualifiedName~CascadeHostStateTest --logger 'console;verbosity=detailed'
done
node tests/Forma.HtmlFidelity/harness/cascade-host-state.mjs
```

## Static generated text replay

`GeneratedText.html`, `generated-text.css` and `generated-text.json` under
`Forma.Xaml.Build.Integration/Views` exercise the same authored source in Chromium
and the compiled MonoGame and FNA views. Chromium compares text fragments in layout
order for this single-line LTR fixture. Forma compares the retained label text.
The oracle covers before/authored/after order, CSS whitespace at the joins, competing
rules across stylesheets, `none` suppressing a weaker rule, text that needs escaping,
a host with only generated text, and an unaffected label.

This is a compiler text slice. It does not test generated boxes, layout dimensions,
paint or accessibility. Only unconditional type, ID and class compounds (and lists
of those pseudo-element selectors) are accepted on text-only `p` or `span`. A host
cannot be a flex or grid container or supply bound, localized or overridden text.
The only declaration is `content`: one unescaped CSS string, `none` or `normal`.
Functions (`attr()`, `var()`, counters, URLs), quotes keywords, escaped and multiple
strings, other declarations, state/conditional selectors, and run-time class or ID
changes are outside this slice.

```sh
npm ci --prefix tests/Forma.HtmlFidelity/harness
node tests/Forma.HtmlFidelity/harness/generated-text.mjs
for peer in MonoGame FNA; do
  dotnet test tests/Forma.Xaml.Compiler.Tests -m:1 -p:FormaHostPropsPath= -p:FormaRuntime="$peer" \
    --filter FullyQualifiedName~StandardGeneratedTextTest --logger 'console;verbosity=detailed'
done
```

## Fixture provenance

The fixtures extract the approved Trace Arena prototype’s map picker, Circuit 08 map, and
Speed 2 dial. Both paths share the standard document, style, font, background and sample
data files. The fixture removes the surrounding review application and uses a single
instrument card to isolate the rendering behavior. It adds a wrapping map description to
measure line breaks. The browser draws the canvas reference using Canvas 2D, and the native
host draws the same geometry from typed state and drawing callbacks. A frozen frame from the
prototype race canvas supplies the shared backdrop. Exo 2 and Orbitron use their bundled OFL
licenses. Original prototype source SHA-256 values identify the extraction point.

| Original file | SHA-256 |
| --- | --- |
| `app.js` | `fcce7e374452731797ad8ee165c66ff52de36c7c8229e7d2af7ea86447afa7b8` |
| `theme.css` | `5d0142656aaef6457dd9487a71b63c79444ed49242274cf4005df011c0c8263d` |
| `hud-preview.js` | `65c3446103818cfbfa448a16017e80787e728792ba554b81bc0525cd1e01cb83` |
| `hud.css` | `fa3c00a97e3fbb0f5677b61fe03ba3920b078d6f387ccf0d0f7626b4899880ee` |

## Pinned Web Platform Tests subset

[`fixtures/wpt/inventory.json`](fixtures/wpt/inventory.json) pins seven original WPT
pages, their dependencies and the upstream BSD-3-Clause notice. Restore those files
into a test-only cache, then verify the same cache offline. The importer reports
expected and actual SHA-256 per file and fails for missing or modified inputs.
`--fetch` only downloads missing files.

```sh
mkdir -p artifacts/wpt
python3 tests/Forma.HtmlFidelity/harness/wpt-fixtures.py artifacts/wpt/upstream --fetch \
  > artifacts/wpt/import.json
python3 tests/Forma.HtmlFidelity/harness/wpt-fixtures.py artifacts/wpt/upstream \
  > artifacts/wpt/verify.json
```

### Paired viewport-media regression

`ViewportMedia.html` is an adaptation of the four immediate-update min/max
width and height assertions in `media-query-matches-in-iframe.html`. The runner
executes those assertions in the original Chromium page and reports them separately.
It then loads the adaptation unchanged in Chromium and through Forma's build-time
compiled integration host on MonoGame and FNA. Each path keeps the same view open
through `100 → 150 → 200 → 100` CSS pixels on each axis, with the other axis held
at 100. Probe heights and computed opacity must match
[`viewport-media.json`](fixtures/wpt/viewport-media.json) and each other exactly.
The compiled capture uses CPU layout only. Iframes, DOM events, `matchMedia`,
orientation and aspect-ratio behavior are outside the Forma adaptation. The
[upstream notice](../Forma.Xaml.Compiler.Tests/Fixtures/Wpt/LICENSE.md) applies.

With the pinned Playwright dependencies and Chromium installed (as in the Phase 0
command above), build the two test hosts and run the paired check from the Forma root:

```sh
project=tests/Forma.Xaml.Build.Integration
dotnet build "$project" -c Release -p:FormaRuntime=MonoGame
dotnet build "$project" -c Release -p:FormaRuntime=FNA
node tests/Forma.HtmlFidelity/harness/wpt-viewport-media.mjs \
  artifacts/wpt/upstream artifacts/wpt/viewport-media \
  "$project/bin/MonoGame/Release/net10.0/Forma.Xaml.Build.Integration.dll" \
  "$project/bin/FNA/Release/net10.0/Forma.Xaml.Build.Integration.dll"
```

The runner verifies the cache offline and intercepts Chromium requests so it can
only read the verified files and the local adaptation. It writes `report.json`
with the exact expected and observed values and exits nonzero on a mismatch.
This CPU report is separate from the Phase 0 paint and interaction comparisons.

### Paired regressions in CI

The `WPT fidelity` jobs run the viewport-media CPU lane for MonoGame and FNA on
Linux x64, macOS arm64 and Windows x64. Linux x64 also runs the
[sharp](fixtures/wpt/sharp-outer-shadow.json) and [rounded](fixtures/wpt/rounded-outer-shadow.json)
shadow smoke on both peers with Xvfb and software OpenGL. The native peers run
serially and both comparisons run even if a capture or assertion fails. Sharp
pixels compare exactly. Rounded builds use the upstream reftest's pinned
`0-25;0-90` fuzzy bounds in Chromium and ten exact paint probes away from the
antialiased edges per native peer. The jobs upload available reports, capture
pairs, overlays and logs even when a comparison fails.

To reproduce the combined Linux native lane after installing Chromium, Xvfb and
Mesa, populate the two shadow manifests in the cache and invoke the same runner:

```sh
mkdir -p artifacts/wpt
for shape in sharp rounded; do
  python3 tests/Forma.HtmlFidelity/harness/wpt-fixtures.py artifacts/wpt/upstream \
    --fetch --inventory "tests/Forma.HtmlFidelity/fixtures/wpt/$shape-outer-shadow.json"
done
bash scripts/test-wpt-fidelity.sh shadow-linux artifacts/wpt/upstream artifacts/wpt/shadows
```

The native shadow lane covers Linux software OpenGL. The native shadow test
fixture is skipped on macOS because its SDL graphics creation needs the main
thread. Windows native pairing and Linux DesktopVK are outside this lane.

## Rendering path

The build host uses parse5 and PostCSS to translate the shared files into element, selector,
style, and font data. The AOT host reads the compiled data using source-generated JSON
metadata. It resolves the cascade, viewport queries, text sizes, wrapping, and fixture grid
tracks before painting. Forma `GridPanel` arranges the resolved columns and `UIContext`
owns focus for the comparison buttons. Controller captures simulate the equivalent focus
sequence and apply the controller input mode. Forma's `Border` and `Label` paint the shell
and text in both candidates. The font backend uses FreeType and HarfBuzz. The native canvas
uses `DrawingContext` on a MonoGame render target. The alternate canvas serializes the same
typed drawing operations to bounded SVG and passes them through Forma's existing ThorVG
raster cache and upload path. The browser receives the same inputs in both experiments.

The tolerance file is the contract for this experiment. It checks element geometry,
font identity and size, line breaks, and focus separately from cropped pixel comparisons.
The glow test compares the candidate against a browser control with the glow removed.
Redraw timings are per canvas update after warm-up, with cached layout. The benchmark measures
CPU submission time and managed allocations on the drawing thread. It excludes native
allocations, GPU frame time, and game compositing performance. The map is steady state and
the dial changes value each frame. ThorVG's SVG rasterization count is reported separately.

## Original Skia reference

The macOS arm64 run used Chromium 156.0.8078.4 and .NET SDK 10.0.405. The published Forma
host passed all seven browser comparisons and emitted no build, trimming, or AOT warnings.
The tolerance file stayed fixed through the retries. The shared stylesheet edit changed
the same pixel from `#091322` to `#263754` on both paths. The test harness rejected each of
the shifted-preview, fallback-font, and missing-glow mutations for the intended reason.

| Fixture | Mean crop error (0–255) | Mean canvas redraw | Managed bytes per redraw |
| --- | ---: | ---: | ---: |
| Map picker, wide and compact | 0.80–0.93 | 0.070–0.079 ms | 192 |
| Speed 2 dial, all sampled values | 3.37–4.67 | 0.038–0.039 ms | 414 |

The native executable was 5.66 MB. The executable and published dynamic libraries totaled
27.79 MB before fixture assets and symbols. `report.json` contains the measured values for
each configuration. The first run found a 22-pixel height error from button wrapping and
an auto-height grid cell that failed to stretch. Handling white-space, applying CSS grid row
stretch, and using the font’s actual variable weight fixed the differences that crossed the
thresholds. Remaining pixel differences include text rasterization, shadows, and edges.

## Skia-free follow-up

Both candidates passed the same seven browser references and three deliberate regressions
with the original tolerances. The published macOS arm64 hosts carried no Skia package or
library. The first Forma vector run exposed two differences in the new paint path. Matching
CSS line-box leading corrected the alignment of the dial numerals and menu headings, while
premultiplying translucent paint reduced the needle halo to the expected intensity.

ThorVG uses the static ABI from Forma's existing adapter. The profile supports the fixture's
paths, gradient stops, and opacity. The needle glow uses translucent paths in both candidates,
since the SVG profile rejects blur filters. This comparison exercises the existing SVG route
and its cache, so the result measures the cost of wrapping every live dial update in fresh
SVG. A retained ThorVG drawing API would be a different experiment.

| macOS arm64 result | Forma vectors | Static ThorVG SVG canvas |
| --- | ---: | ---: |
| Mean map crop error (0–255, lower is closer) | 0.99–1.02 | 0.82–0.83 |
| Mean dial crop error (0–255, lower is closer) | 4.41–5.35 | 4.21–5.06 |
| Mean redraw for an unchanged map | 0.145–0.173 ms | 0.089–0.114 ms |
| Mean redraw while the dial changes | 0.108–0.119 ms | 2.39–2.52 ms |
| Managed bytes per dial redraw | 76 KB | 16.4–16.7 MB |
| Native executable and desktop libraries | 19.34 MB | 23.31 MB |

The changing ThorVG dial produced 59–60 SVG rasterizations in 60 measured frames. The
steady-state map was already cached and produced zero rasterizations. The static build
resolved the ThorVG ABI from the executable and shipped no ThorVG dynamic library. The
macOS linker reported duplicate C++ `operator delete` symbols from ThorVG and the .NET
Native AOT runtime shim. Resolve that allocator overlap and verify an authorized target
before choosing static ThorVG for a console build.

## Aspect ratio and responsive sizing during scroll

`AspectSizingScroll.html` locks width-to-height transfer from the stylesheet's
`clamp(72px, 40vw, 126px)`, `calc()` for the content width, and percentage grid
tracks in a definite-width grid. `AspectSizingScrollMutation.html` independently
changes the track shares, dimensions, and ratio direction: `calc(22vh + 6px)` plus
`max-height` drives the height-to-width transfer. Its height-only resize keeps
the grid width fixed. Each fixture exercises retained scroll during resize,
requested overscroll, fractional geometry, and return to the starting viewport.
`ColumnFlexWidth.html` independently checks definite widths under `stretch`,
explicit `align-self: stretch` overriding the parent's `center` for `width: auto`,
viewport-driven changes between definite and auto widths, and inline width,
alignment, and min/max constraints.
`RowFlexHeight.html` checks the corresponding row cross-axis behavior:
stylesheet and inline heights, auto and definite sizing, parent and item
alignment, min/max precedence, height-only media changes, and retained scroll.

```sh
project=tests/Forma.Xaml.Build.Integration
dotnet build "$project" -c Release -p:FormaRuntime=MonoGame
dotnet build "$project" -c Release -p:FormaRuntime=FNA
node tests/Forma.HtmlFidelity/harness/aspect-sizing-scroll.mjs artifacts/aspect-sizing-scroll \
  "$project/bin/MonoGame/Release/net10.0/Forma.Xaml.Build.Integration.dll" \
  "$project/bin/FNA/Release/net10.0/Forma.Xaml.Build.Integration.dll"
node tests/Forma.HtmlFidelity/harness/row-flex-height.mjs artifacts/row-flex-height \
  "$project/bin/MonoGame/Release/net10.0/Forma.Xaml.Build.Integration.dll" \
  "$project/bin/FNA/Release/net10.0/Forma.Xaml.Build.Integration.dll"
```

The reports compare both compiled peers, pinned Chromium, and the locked
contracts using `harness/tolerances.json`'s existing **1 CSS px** bounds limit,
and record the elapsed time of each capture phase. This is CPU geometry for
empty, undecorated flex items. Percentage coverage is limited to grid
tracks in a definite-width grid. General containing-block percentages, math on
percentages, replaced-element ratios, ratio from an indefinite axis, intrinsic
content, padding/border interactions, grid item stretching, and stylesheet
cross-axis sizing for wrapped flex outside the slice below remain open. The compiler
diagnoses combined `auto <ratio>`, ratio math functions, and degenerate ratios
outside this slice.

## Wrapped rows, explicit text breaks, and scrolling

`WrappedFlexText.html` covers a definite-width CSS row that wraps to two or
three rows as the viewport changes. It checks the used height of the wrapped
box and the following footer, fixed height under `stretch`, capped automatic
stretch, `align-self: end`, and retained and clamped scrolling. One item uses
mixed inline runs with an explicit `<br>`; each capture checks exact line
text and character line positions using the same bundled Exo 2 face.
The published 1 CSS px geometry tolerance is unchanged.

```sh
project=tests/Forma.Xaml.Build.Integration
dotnet build "$project" -c Release -p:FormaRuntime=MonoGame
dotnet build "$project" -c Release -p:FormaRuntime=FNA
node tests/Forma.HtmlFidelity/harness/wrapped-flex-text.mjs artifacts/wrapped-flex-text \
  "$project/bin/MonoGame/Release/net10.0/Forma.Xaml.Build.Integration.dll" \
  "$project/bin/FNA/Release/net10.0/Forma.Xaml.Build.Integration.dll"
```

This fixture covers fixed item widths and automatic row heights. It does not
qualify wrapped columns, automatic-width wrapped rows, soft text wrapping,
cross-axis distribution in a fixed-height wrapped box, or the broader layout
matrix.

## Percentage-positioned selection in a clipped preview

`PositionedClip.html` uses a map-preview selection that is wider and taller
than the space left after its percentage offset. The shared replay checks
the full selection bounds, the preview and footer bounds and scroll range,
and paired point hits inside and beyond the preview's right and bottom clip
edges. The same selection is measured at wide, narrow, and fractional sizes
and through retained, clamped, and restored scrolling. Hit checks are exact;
geometry keeps the published 1 CSS px limit.

```sh
project=tests/Forma.Xaml.Build.Integration
dotnet build "$project" -c Release -p:FormaRuntime=MonoGame
dotnet build "$project" -c Release -p:FormaRuntime=FNA
node tests/Forma.HtmlFidelity/harness/positioned-clip.mjs artifacts/positioned-clip \
  "$project/bin/MonoGame/Release/net10.0/Forma.Xaml.Build.Integration.dll" \
  "$project/bin/FNA/Release/net10.0/Forma.Xaml.Build.Integration.dll"
```

This exercises the existing hosted scroll and overlay controls. It covers
inline physical left/top and size percentages for direct children of a
definite-size positioned overlay, with rectangular hit clipping.

## Compiled HTML SVG object-fit fixture

After installing the locked harness dependencies and Chromium, run:

```sh
node tests/Forma.HtmlFidelity/harness/svg-object-fit.mjs
dotnet run --project tests/Forma.Xaml.Build.Integration -c Release -p:FormaRuntime=MonoGame
dotnet run --project tests/Forma.Xaml.Build.Integration -c Release -p:FormaRuntime=FNA
```

Both paths use `SvgObjectFitView.html` and its local SVG. Chromium checks the
element boxes and paint pixels at six device scales. The compiled integration
host checks the embedded source, element boxes and image destinations as the
viewport crosses the breakpoint in both directions.

### Centered SVG cover

Run `node tests/Forma.HtmlFidelity/harness/svg-object-fit-cover.mjs [screenshot.png]`
and the two compiled integration commands above. All three paths read
`SvgObjectFitCoverView.html` and the same striped local SVG. Chromium checks
three visible rectangles and 21 exact pixel probes on the static page. The compiled MonoGame
and FNA hosts check intrinsic dimensions, element bounds, and the full centered
image destination before clipping: a 32×32 box with a horizontal crop, a
64×16 box with a vertical crop, and an equally sized `contain` control for
the first box. The cover declarations exercise an uppercase stylesheet keyword
and a lowercase inline keyword.

As a negative in an isolated checkout, map `"cover"` to `"Contain"` in
`FormaHtmlConverter` and **rebuild** `Forma.Xaml.Build.Integration` (`-t:Rebuild`)
for each peer before running it. Compilation still succeeds, but `Tall` reports
the incorrect `[0, 8, 32, 16]` destination instead of `[-16, 0, 64, 32]`.

The native variant uses the same compiled `SvgObjectFitCoverView` and ThorVG
loader. It checks the element and destination bounds at a nonzero origin in a
160×56 target, the exact visible alpha rectangles, and twelve exact color
probes. Clear target pixels include the `contain` letterbox and the exterior
of each crop. The negative draws both uncut cover destinations through the
same SVG loader and requires the two previously clear exterior probes to
receive frame color, one per crop axis.

On a Linux x64 OpenGL runner with the dependencies in
`scripts/check-runtime-svg-linux.sh`, stage `libforma_thorvg.so` (ThorVG ABI 1)
in `artifacts/native/thorvg/linux-x64/output/` before building. From the Forma
root, run the lanes serially:

```sh
set -e
smoke=tests/Forma.SvgRenderSmoke
for peer in MonoGame FNA; do
  dotnet build "$smoke/Forma.SvgRenderSmoke.csproj" -c Release -m:1 \
    -p:FormaHostPropsPath= -p:FormaRuntime="$peer"
  runner="$smoke/bin/$peer/Release/net10.0/Forma.RenderSmoke.dll"
  if [ "$peer" = MonoGame ]; then
    LIBGL_ALWAYS_SOFTWARE=1 SDL_VIDEODRIVER=x11 \
      xvfb-run -a -s '-screen 0 1440x900x24 +extension GLX' \
      dotnet "$runner" --compiled-object-fit-cover
  else
    env -u VK_ICD_FILENAMES -u VK_DRIVER_FILES LIBGL_ALWAYS_SOFTWARE=1 \
      SDL_VIDEODRIVER=offscreen FNA3D_FORCE_DRIVER=OpenGL FNA3D_OPENGL_WINDOW_DEPTHSTENCILFORMAT=None \
      xvfb-run -a -s '-screen 0 1440x900x24 +extension GLX' \
      dotnet "$runner" --compiled-object-fit-cover
  fi
done
```

### Contain and scale-down SVG smoke

The SVG smoke host also runs the compiled `SvgObjectFitView` on both peers. Stage the
ThorVG ABI 1 library in `artifacts/native/thorvg/<rid>/output/`, where
`<rid>` is `osx-arm64` or `linux-x64`, then build and run the CPU model:

```sh
dotnet build tests/Forma.SvgRenderSmoke -c Release -p:FormaRuntime=MonoGame
dotnet build tests/Forma.SvgRenderSmoke -c Release -p:FormaRuntime=FNA
dotnet tests/Forma.SvgRenderSmoke/bin/MonoGame/Release/net10.0/Forma.RenderSmoke.dll --compiled-object-fit-model
dotnet tests/Forma.SvgRenderSmoke/bin/FNA/Release/net10.0/Forma.RenderSmoke.dll --compiled-object-fit-model
```

The model calls ThorVG and inspects the CPU atlas without creating a graphics
device. For native capture on an authorized graphics host, pass
`--compiled-object-fit` instead. On the Linux OpenGL runner, with the same
system dependencies as `scripts/check-runtime-svg-linux.sh`, use:

```sh
smoke=tests/Forma.SvgRenderSmoke/bin
LIBGL_ALWAYS_SOFTWARE=1 SDL_VIDEODRIVER=x11 xvfb-run -a -s '-screen 0 1440x900x24 +extension GLX' \
  dotnet "$smoke/MonoGame/Release/net10.0/Forma.RenderSmoke.dll" --compiled-object-fit
env -u VK_ICD_FILENAMES -u VK_DRIVER_FILES LIBGL_ALWAYS_SOFTWARE=1 \
  SDL_VIDEODRIVER=offscreen FNA3D_FORCE_DRIVER=OpenGL FNA3D_OPENGL_WINDOW_DEPTHSTENCILFORMAT=None \
  xvfb-run -a -s '-screen 0 1440x900x24 +extension GLX' \
  dotnet "$smoke/FNA/Release/net10.0/Forma.RenderSmoke.dll" --compiled-object-fit
```

The native fixture compares exact RGBA pixels inside and outside both placed
images, before and after tint. It checks the 18 viewport/scale combinations
and draws into a replacement target after a real graphics-device reset, then
returns to the original 1× scale.
Cache diagnostics require 14 exact-size rasters from one parse, uploads on
deferred redraw, no extra work on warm tint redraw, and reupload without
rerasterization after reset.

## Compiled HTML bitmap fixture

`BitmapAssetView.html` references a 4×2 PNG. The build maps its source through
`forma-bitmap-assets.json` to a host `Texture2D` resource. The headless compiled
integration host verifies resource arrival, replacement, and removal. The native
smoke host uses the same `Texture2D.FromStream` loader as Forma's bitmap theme
atlases, supplies the result as that resource, and requires exact RGBA for all
eight image pixels and the transparent pixels around them. It also verifies
that this draw created no SVG cache entry.

With the smoke host built as above, run the macOS peer commands serially:

```sh
for peer in MonoGame FNA; do
  dotnet "tests/Forma.SvgRenderSmoke/bin/$peer/Release/net10.0/Forma.RenderSmoke.dll" --compiled-bitmap || exit $?
done
```

## Architecture recommendation for review

Carry the build-time parsing and typed runtime boundary forward. Keep CSS grid track sizing
and selector semantics explicit and use browser comparisons to decide which native layout
operations can be reused. Early runs exposed where generic Forma placement differs from CSS
row stretching and where inherited control defaults affect line wrapping. Retaining those
differences as regression cases is safer than relying on screenshots alone.

Use Forma vectors for continuously changing drawing such as the speed needle. Reuse ThorVG
for SVG assets and infrequently changing canvas layers such as the map blueprint. This keeps
the live path on the renderer already serving the UI and lets immutable vector content use
the raster cache. A console decision still needs approved native dependencies for text and
graphics, an authorized SDK build, an on-device startup and rendering run, and input and
lifecycle verification. Bidirectional shaping, the full CSS grid algorithm, remaining CSS
modules, and an in-game GPU budget remain later-phase work.

## Mixed inline geometry

`RoundInline.html` in `Forma.Xaml.Compiler.Tests/Fixtures/` is a shared fixture for
the HUD round readout. The browser loads the bundled Exo 2 font from a data URL;
the Forma host registers the same bytes through its theme. Both lay out the same
HTML at widths 360, 280, and 360, in one session.

Run `node tests/Forma.HtmlFidelity/harness/round-inline.mjs` from the repository
root to reproduce `RoundInline.chromium.json` with the harness's locked Playwright
dependency. `StandardMixedInlineTest` checks the retained layout against it:
0.05 CSS px for row width, item height and Y; 0.125 CSS px for item X and width;
and up to 1.1 CSS px for run starts measured with integer character bounds.
The first case keeps all three runs on one line. The forced-break case checks
the two exact lines, line starts, and the widest line's intrinsic width.
This is a CPU geometry test.
