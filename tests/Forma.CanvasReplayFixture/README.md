# Canvas replay fixture

Run from a clean Forma checkout with the pinned .NET SDK, Node.js and npm on macOS or Linux. Linux also needs Xvfb, Mesa OpenGL/EGL and the Playwright Chromium system libraries.

```sh
bash scripts/test-canvas-replay.sh
```

The runner initializes XamlX if needed, installs Chromium using the existing HTML Fidelity lockfile, compiles the standard HTML callback for MonoGame and FNA, and compares each runtime’s screenshots against Chromium. It writes screenshots, overlays and a report to `artifacts/canvas-replay/`. Pass an output directory as the first argument to use a different location.

Both hosts read [`commands.json`](commands.json). The fixture checks identity, nonuniform scaling, reflection and a collapsed transform. Exact pixel probes cover the even-odd hole, retaining the clip across a transform change, and reaching the restored paint after a collapsed transform. The latter records the behavior of the pinned Chromium fixture. The renderer consumes typed commands and does not load the fixture JSON itself.

The project can also consume the packages produced by the [existing macOS package gate](../../scripts/test-nativeaot-package-consumer.sh) via `-p:CanvasReplayPackageSource=<runtime-packages-directory>`, so the same fixture can be published with `-p:PublishAot=true`. The published executable takes the fixture JSON path, output directory and runtime label. The comparator accepts the output directory and those same runtime labels.
