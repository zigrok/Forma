# WPT subset: sharp rectangular outer shadows

[Inventory](fixtures/wpt/sharp-outer-shadow.json) pins the [upstream test](https://github.com/web-platform-tests/wpt/blob/1beb4dfc5458e59185d814add60107b0a48fdee3/css/css-backgrounds/box-shadow-outset-without-border-radius-001.html)
and reference by Zhang Xiaochong and Gérard Talbot at the same revision as the original
WPT intake. The original files and the [BSD-3-Clause license](../Forma.Xaml.Compiler.Tests/Fixtures/Wpt/LICENSE.md)
are fetched separately from the test run. Chromium runs the original reftest offline
with JavaScript disabled. The [shared adaptation](fixtures/wpt/SharpOuterShadow.html)
preserves the transparent 80 px border boxes, no blur, all four signed offset pairs,
and the zero and 15 px spreads. It uses `f-border`, static flex layout and supported
declaration spellings. Forma's standard path at this revision rejects the `border`
shorthand and cannot reproduce the upstream inline-block arrangement. The adaptation
does not claim coverage for those features or for rounded, inset, or blurred shadows.

From the Forma root, populate the cache from a checkout at the pinned revision or use
the following one-time setup:

```sh
rev=1beb4dfc5458e59185d814add60107b0a48fdee3
cache="$PWD/artifacts/wpt/upstream"
for file in LICENSE.md \
  css/css-backgrounds/box-shadow-outset-without-border-radius-001.html \
  css/css-backgrounds/reference/box-shadow-outset-without-border-radius-001-ref.html
do
  mkdir -p "$cache/$(dirname "$file")"
  test -f "$cache/$file" ||
    curl -fLS "https://raw.githubusercontent.com/web-platform-tests/wpt/$rev/$file" -o "$cache/$file"
done
(cd tests/Forma.HtmlFidelity/harness && npm ci && npx playwright install chromium)
```

The grading command hashes the cached files before launching Chromium. It uses the
Phase 0 pixel comparison without changing its tolerances. This integer-geometry subset
requires exact bounds, exact expected shadow style, and zero changed pixels. It writes
the test and reference captures, the adaptation and geometric mask, difference overlays,
and `report.json`:

```sh
node tests/Forma.HtmlFidelity/harness/wpt-sharp-outer-shadow.mjs \
  artifacts/wpt/upstream artifacts/wpt/sharp-shadow

for peer in MonoGame FNA
do
  dotnet test tests/Forma.Xaml.Compiler.Tests -m:1 -c Release \
    -p:FormaHostPropsPath= -p:FormaRuntime="$peer" \
    --filter FullyQualifiedName~SharpOuterShadowWptAdaptationPreservesStyleAndBorderBox
done
```

The CPU test lowers the shared HTML with the standard front end and runs the SRE build
of the emitted XAML on each peer. It measures the retained shadow parameters, knockout
mode and laid-out border boxes. The compiler runs only in the test process.

On macOS arm64, Chromium 156.0.8078.4 matched the upstream reference exactly and
passed all eight adaptation style and geometry checks with zero pixel differences from
the geometric mask. The MonoGame and FNA CPU tests passed. A synthetic single-pixel
change failed the paired-image comparison and generated a difference overlay.

### Deferred native capture

Run the following on the Linux graphics runners after installing their normal graphics
dependencies. The native render test reads back the exact painted mask and saves each
peer PNG before asserting. Run the comparison even when a pixel assertion fails so the
artifact contains both captures and the overlay:

```sh
out="$PWD/artifacts/wpt/sharp-shadow-native"
mkdir -p "$out"
status=0
for peer in MonoGame FNA
do
  env -u VK_ICD_FILENAMES -u VK_DRIVER_FILES FORMA_WPT_SHADOW_PNG="$out/$peer.png" \
    xvfb-run -a -s '-screen 0 1440x900x24 +extension GLX' \
    dotnet test tests/Forma.RenderTests -m:1 -c Release \
      -p:FormaHostPropsPath= -p:FormaRuntime="$peer" \
      --filter FullyQualifiedName~SharpOuterShadowWptAdaptationPaintsOnlyOutsideTheBorderBox ||
    status=1
done
node tests/Forma.HtmlFidelity/harness/wpt-sharp-outer-shadow.mjs \
  artifacts/wpt/upstream "$out/paired" "$out/MonoGame.png" "$out/FNA.png" ||
  status=1
exit "$status"
```

The browser-only report lists both native peers as deferred. Final P2.6 evidence still
needs native pixels for this adaptation, broader applicable WPT adapters and interaction
regressions, and a final CI matrix run that publishes paired captures, overlays and
reports on failures.
