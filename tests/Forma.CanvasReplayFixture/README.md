# Canvas replay fixture

Run from a clean Forma checkout with the pinned .NET SDK, Node.js and npm on macOS or Linux. Linux also needs Xvfb, Mesa OpenGL/EGL and the Playwright Chromium system libraries.

```sh
bash scripts/test-canvas-replay.sh
```

The runner initializes XamlX if needed, installs Chromium using the existing HTML Fidelity lockfile, compiles the standard HTML callback for MonoGame and FNA, and compares each runtime’s screenshots against Chromium. It writes screenshots, overlays and a report to `artifacts/canvas-replay/`. Pass an output directory as the first argument to use a different location.

Both hosts read [`commands.json`](commands.json). The fixture checks identity, nonuniform scaling, reflection and a collapsed transform. Exact pixel probes cover the even-odd hole, retaining the clip across a transform change, and reaching the restored paint after a collapsed transform. The latter records the behavior of the pinned Chromium fixture. The renderer consumes typed commands and does not load the fixture JSON itself.

The `relative-transform` case links to Canvas 2D [transformations](https://html.spec.whatwg.org/multipage/canvas.html#transformations), [drawing state](https://html.spec.whatwg.org/multipage/canvas.html#the-canvas-state), and [`clip()`](https://html.spec.whatwg.org/multipage/canvas.html#dom-context-2d-clip). Red probes check transform order and a clip fixed before a subsequent scale. Green checks that a balanced save/restore restores both state components. Blue checks that resetting the local transform preserves the Canvas origin and that paint cannot cross the Canvas edge.

The `solid-stroke-joins` case checks Canvas 2D [line styles](https://html.spec.whatwg.org/multipage/canvas.html#line-styles). It checks the full miter wedge, bevel fallback below the miter limit, a reflected round join, all three cap styles on open subpaths, and the difference between closing a subpath and drawing an open subpath back to its first point.

The `path-fill-and-clip` case checks [SVG path data passed to `Path2D`](https://html.spec.whatwg.org/multipage/canvas.html#path2d-objects) and [path fill and clip semantics](https://html.spec.whatwg.org/multipage/canvas.html#drawing-paths-to-the-canvas). It checks implicit closure of an open elliptical arc, same-winding and opposite-winding contours under the default nonzero rule, and an even-odd hole. The clip probes distinguish intersection from clip replacement and verify that a later clip cannot paint into the first clip's hole.

The `angle-based-arcs` case uses [`Path2D.arc()`](https://html.spec.whatwg.org/multipage/canvas.html#dom-context-2d-arc) and [`Path2D.ellipse()`](https://html.spec.whatwg.org/multipage/canvas.html#dom-context-2d-ellipse) from the same segments used to build Forma `DrawingPath` objects. It checks a connector into a partial arc, reuse under reflection, wrapped counterclockwise angles, a rotated full ellipse, and the difference between a zero-sweep connector and a full turn. This exercises angle-based retained paths; SVG endpoint arcs remain in the separate `path-fill-and-clip` case.

The `opaque-horizontal-gradient-stops` case checks [`addColorStop()`](https://html.spec.whatwg.org/multipage/canvas.html#dom-canvasgradient-addcolorstop) ordering, duplicate offsets, opaque sRGB interpolation, endpoint padding, and reflection. It compares one `FillHorizontalGradientRect` command with a browser gradient created and filled under the same transform. This command takes a fixed list of typed opaque stops and spans the rectangle from left to right. It does not expose mutable `CanvasGradient` state, translucent stops, or general linear, radial, or conic gradients.

The `opaque-bitmap-nearest-crop` case checks [`drawImage()`](https://html.spec.whatwg.org/multipage/canvas.html#drawing-images) with a 2×2 crop of an opaque 4×4 RGBA bitmap and [image smoothing disabled](https://html.spec.whatwg.org/multipage/canvas.html#image-smoothing). It paints the crop into a 24×16 destination, then repeats it under reflection. The magenta border detects source overread; probes on either side of texel boundaries detect smoothing or incorrect scaling. Chromium creates a canvas source from the same raw pixels Forma uploads to a texture. This fixture covers positive, in-bounds rectangles and already available pixels; it does not exercise image decoding, origin restrictions, out-of-bounds crops, or compositing.

The `opaque-rectangle-hard-shadow` case checks [Canvas shadows](https://html.spec.whatwg.org/multipage/canvas.html#shadows) and the [drawing model](https://html.spec.whatwg.org/multipage/canvas.html#drawing-model). It checks that a nonuniform scale does not scale the offset, that the foreground covers an overlapping shadow, and that a source entirely outside a clip can still cast a shadow inside it. The next plain fill checks that shadow paint is local to the command. `FillOpaqueRectWithHardShadow` uses opaque colors and zero blur under the usual unmodified paint state. It does not implement persistent Canvas shadow settings or effects for other drawing primitives.

The `opaque-text-line-anchors` case checks [Canvas text drawing and measurement](https://html.spec.whatwg.org/multipage/canvas.html#drawing-text-to-the-bitmap). Chromium and Forma load the same [test face](canvas-text-face.b64); at 16 px, `AB` has an 18 px advance, 12 px font ascent, and 4 px font descent. The case measures the face and checks left/alphabetic, center/top, and translated right/alphabetic placement with exact ink and background probes. A one-pixel Chromium edge fringe remains part of the unchanged whole-frame comparison. [`generate-text-face.py`](generate-text-face.py) regenerates the face with fontTools; replay does not need Python or system fonts. Forma's DynamicText runtime requires FreeType and HarfBuzz.

`FillTextLine` uses an already shaped, opaque, single left-to-right line via `DrawingContext.DrawTextLayout`. It supports translation, canvas bounds clipping, and explicit anchors; it rejects an active path clip or inherited modified paint. This case does not exercise arbitrary text transforms, `maxWidth`, `strokeText`, or persistent Canvas text settings.

The `clear-transformed-and-clipped` case checks [`clearRect()`](https://html.spec.whatwg.org/multipage/canvas.html#dom-context-2d-clearrect). A reflected, vertically scaled rectangle with negative width erases earlier paint within a fixed even-odd clip. Probes check the preserved hole, zero-width clear, clearing after restoring state, repaint after a clear, and clipping to the Canvas edge. `CanvasCommand.ClearRect` requires the isolated backing captured by `CanvasView.Antialias`. A replay containing a clear fails before painting if that backing is unavailable (for example, when the parent render target uses `DiscardContents`). The operation does not expose general compositing modes.

The `destination-out-path` case checks [Porter–Duff destination-out](https://www.w3.org/TR/compositing-1/#porterduffcompositingoperators_dstout) with one and two one-third-alpha fills over the same destination. Other probes cover zero/full source alpha, a reflected and scaled fill under a fixed even-odd clip, and restored state and repaint. `CanvasCommand.FillPathDestinationOut` takes a path, a source alpha byte, and an optional fill rule. Nonzero source alpha requires the same isolated backing as `ClearRect`, with full drawing opacity and no opacity mask or color effect. Compositing is local to that fill.

To capture and validate just Chromium when the pinned harness dependencies and Chromium shell are already installed:

```sh
mkdir -p artifacts/canvas-browser
node tests/Forma.HtmlFidelity/harness/canvas-replay.mjs artifacts/canvas-browser --browser-only
```

The project can also consume the packages produced by the [existing macOS package gate](../../scripts/test-nativeaot-package-consumer.sh) via `-p:CanvasReplayPackageSource=<runtime-packages-directory>`, so the same fixture can be published with `-p:PublishAot=true`. The published executable takes the fixture JSON path, output directory and runtime label. The comparator accepts the output directory and those same runtime labels.
