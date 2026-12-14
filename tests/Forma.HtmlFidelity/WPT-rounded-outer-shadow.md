# WPT subset: rounded outer shadow with small corners

The [fixture inventory](fixtures/wpt/rounded-outer-shadow.json) records the
[upstream reftest](https://github.com/web-platform-tests/wpt/blob/1beb4dfc5458e59185d814add60107b0a48fdee3/css/css-backgrounds/box-shadow-radius-000.html)
by Elika J. Etemad and its reference at the same revision as the square-shadow subset.
The [BSD-3-Clause license](../Forma.Xaml.Compiler.Tests/Fixtures/Wpt/LICENSE.md) applies.
Offline Chromium runs the byte-verified original with its own unchanged fuzzy bounds:
maximum channel difference 25 and at most 90 differing pixels.

[CSS Backgrounds and Borders §6.1.1](https://www.w3.org/TR/css-backgrounds-3/#shadow-shape)
adjusts the grown radius to retain sharpness when the original radius is small.
The [shared adaptation](fixtures/wpt/RoundedOuterShadow.html) preserves the original
20 px box with 5 px radius and 20 px spread and the 28 px box with 2 px radius and 16 px
spread. Both shadows have zero blur and offset and are cut out at the original border
box. The expected radii are 16.5625 px and 7.28125 px; simple addition would give 25 px
and 18 px. The cases use circular corner radii small enough that neither the border nor
the spread rectangle needs overlapping-radius normalization.

The adaptation places `f-border` boxes with a fixed flex row and margins instead of
floats and absolute positioning. It replaces the upstream colored floor/trap overlays
with ten exact paint probes in opaque, unambiguous pixels. The two interior corner
probes distinguish the adjusted radius from simple addition; the other probes check
the rounded corner exterior, straight edge, spread extent and border-box knockout.
The adaptation does not establish full antialiasing equivalence or support for
elliptical/percentage corners, overlapping radii, blur, inset, or the original layout.
The square-shadow comparison retains its exact full-image test.

## Browser and CPU

From the Forma root, populate the existing WPT cache with the two new paths at the
revision recorded in the inventory, using the same setup as the
[square-shadow fixture](WPT-sharp-outer-shadow.md):

```sh
rev=1beb4dfc5458e59185d814add60107b0a48fdee3
cache="$PWD/artifacts/wpt/upstream"
for file in LICENSE.md css/css-backgrounds/box-shadow-radius-000.html \
  css/css-backgrounds/box-shadow-radius-000-ref.html
do
  mkdir -p "$cache/$(dirname "$file")"
  test -f "$cache/$file" ||
    curl -fLS "https://raw.githubusercontent.com/web-platform-tests/wpt/$rev/$file" -o "$cache/$file"
done

node tests/Forma.HtmlFidelity/harness/wpt-rounded-outer-shadow.mjs \
  "$cache" artifacts/wpt/rounded-shadow

for peer in MonoGame FNA
do
  dotnet test tests/Forma.Tests -m:1 -c Release -p:FormaHostPropsPath= \
    -p:FormaRuntime="$peer" --filter FullyQualifiedName~CssOuterShadowGeometryTest
done
```

The CPU fixture checks retained style, actual layout, and the radius computation used
by the renderer, including all five radii in the upstream page. The browser report
records upstream metrics, adaptation bounds and style, and each exact paint sample.
Chromium 156.0.8078.4 measured a maximum channel difference of 14 over 62 pixels on
the upstream reftest and passed every adaptation check. A synthetic capture clipped
to the old additive radii failed both small-radius probes.

## Deferred native graphics

On Linux graphics runners with working peer dependencies:

```sh
out="$PWD/artifacts/wpt/rounded-shadow-native"
mkdir -p "$out"
status=0
for peer in MonoGame FNA
do
  env -u VK_ICD_FILENAMES -u VK_DRIVER_FILES FORMA_WPT_ROUNDED_SHADOW_PNG="$out/$peer.png" \
    xvfb-run -a -s '-screen 0 1440x900x24 +extension GLX' \
    dotnet test tests/Forma.RenderTests -m:1 -c Release -p:FormaHostPropsPath= \
      -p:FormaRuntime="$peer" --filter FullyQualifiedName~RoundedOuterShadowWptAdaptationPaintsSmallCorners ||
    status=1
done
node tests/Forma.HtmlFidelity/harness/wpt-rounded-outer-shadow.mjs \
  artifacts/wpt/upstream "$out/paired" "$out/MonoGame.png" "$out/FNA.png" ||
  status=1
exit "$status"
```

The native test saves its PNG before grading. The comparison retains the paired images,
full-image diagnostic overlays and the exact probe verdicts. Rounded edge deltas in the
diagnostic overlays do not affect the probe score. Broader differential paint,
applicable interaction adapters and final CI artifact publishing remain open.
