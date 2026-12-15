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

[`fixtures/wpt/inventory.json`](fixtures/wpt/inventory.json) lists seven reviewed upstream
pages, their observed Chromium assertions, and the corresponding Forma coverage or gaps.
It also pins the offline browser dependencies and the upstream BSD-3-Clause notice. The
original pages are restored byte for byte to a test-only cache; this cache is not part of the
Forma host or publish output. The bound-table adaptation keeps its upstream notice in
[`Forma.Xaml.Compiler.Tests/Fixtures/Wpt`](../Forma.Xaml.Compiler.Tests/Fixtures/Wpt).

From the Forma repository root:

```sh
# Populate a new cache, retaining the upstream paths and license.
mkdir -p artifacts/wpt
python3 tests/Forma.HtmlFidelity/harness/wpt-fixtures.py artifacts/wpt/upstream --fetch \
  > artifacts/wpt/import.json

# Verify the same cache offline, or point this at a checkout at the pinned revision.
python3 tests/Forma.HtmlFidelity/harness/wpt-fixtures.py artifacts/wpt/upstream \
  > artifacts/wpt/verify.json
```

Both commands emit a `wpt-fixture-integrity` JSON report with the upstream revision, overall
verdict, and expected/actual SHA-256 for each file. Missing or changed inputs produce a
nonzero exit status. `--fetch` downloads only missing files and does not replace modified
files. This report verifies source integrity; browser observations and adapted runtime
results must be collected separately.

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
