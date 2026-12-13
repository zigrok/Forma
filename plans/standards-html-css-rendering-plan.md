# Standards-based HTML and CSS rendering in Forma

## Outcome

Author a game screen in standard `.html` and `.css`, preview those same files in a browser,
and ship them through Forma in an AOT build. Porting a prototype should consist of packaging
its assets, connecting typed game state and actions, and supplying any live drawing callbacks.
The production path uses the same markup and styles as the approved prototype.

The goal is full HTML and CSS **rendering** against a published standards target. It includes
HTML document and control semantics, responsive layout, and paint. JavaScript execution,
navigation, browser networking, and browser storage are separate features. Canvas 2D behavior
is available through an AOT-compatible drawing API. The Trace Arena prototype is the first
delivery gate, and the conformance matrix tracks the broader rendering commitment.

Forma owns the renderer, drawing API, compiled bindings, input integration, tooling, and a
standalone Catalog example. Trace Arena owns its visual assets, copy and localization,
gameplay data, controller mappings, and screen composition.

## Rendering architecture

- **HTML and CSS paint.** Compile standard `.html` and `.css` on the build host. Resolve
  styles and layout at runtime in Forma. Use Forma’s existing controls, C# vector renderer,
  and text pipeline for the resulting boxes, text, borders, gradients, shadows, and clips.
- **Live Canvas 2D.** Map typed Canvas commands to Forma’s `DrawingContext`. Draw the Speed 2
  dial directly as telemetry changes. Cache reusable geometry and redraw only what changes.
- **SVG assets.** Keep ThorVG behind Forma’s existing SVG loader and raster cache. Use it
  for SVG icons, artwork, and map blueprints supplied as SVG. Refresh generated map SVGs when
  their content changes and let the cache handle reuse at the required size and scale.
- **Target dependencies.** Keep the browser and authoring tools on the build host and exclude
  Skia from the production package graph. The planned SVG backend uses ThorVG. Replacing it
  with a managed C# SVG loader and renderer is deferred to [Forma #37](https://github.com/zigrok/Forma/issues/37).

## Phase 0 — Browser fidelity and AOT proof

Both Skia-free candidates passed the same seven browser comparisons in the macOS arm64 Native
AOT host. The live dial took about 0.11 ms per redraw with Forma vectors and 2.39–2.52 ms through
the existing ThorVG SVG path. ThorVG was faster for the cached map preview. Those results support
the split above. Static ThorVG linked and ran on macOS with duplicate C++ allocator symbol
warnings. Production static linking and console validation remain Phase 4 work.
[Phase 0 proof and measurements](../tests/Forma.HtmlFidelity/README.md)

- [x] Freeze the approved prototype revision. Extract two fixtures from it for the first
  experiment. Use the map picker’s two-column layout and compact breakpoint to test grid
  sizing, fonts, focus, and preview proportions. Use the Speed 2 dial at fixed low, middle,
  and high speeds to test the gradient arc, active ticks, glowing needle, and readout.
- [x] Render the fixtures from the same standard `.html`, `.css`, fonts, and images in a pinned
  reference browser and in a minimal standalone Forma host. Keep the rendering experiment in
  Forma. The host supplies sample state and Canvas 2D commands through typed callbacks. Change
  a shared CSS rule and confirm the same edit affects both outputs without editing the host.
- [x] Build the comparison harness in this phase. Provide one command that opens the browser
  fixtures, starts the published Forma host, and produces paired PNGs, a difference overlay,
  and a machine-readable report. Keep the browser and capture tooling on the test host.
- [x] Capture matching viewport sizes, logical pixel scale, font files, locale, input mode,
  sample data, animation time, and color space. Cover wide and compact layouts and matching
  pointer and controller focus states. Compare the transparent HUD and its composition over
  the same fixed race frame.
- [x] Compare computed values, element bounds, line breaks, and focus independently of pixel
  differences. Then compare screenshots. Review the browser references and agree on tolerances
  before evaluating Forma. Allow measured rasterization variance and require matching layout,
  typography, and visible effects. Prove the harness fails on a shifted preview, a fallback
  font, and a missing dial glow.
- [x] Publish and run the same Forma fixture host with `PublishAot=true` on a supported desktop
  target. Use its output for the fidelity comparison. Verify the artifact contents and record
  trim and AOT diagnostics, redraw cost, allocations, and binary size. Track authorized console
  verification separately.
- [x] Compare Forma vectors and static ThorVG for the map and live dial. Record the selected
  backend for each role, the test evidence, and the remaining portability checks.

**Exit gate.** Begin renderer implementation only after the published AOT executable passes
the browser comparison for both fixtures and the results have been reviewed. If an approach
fails, identify whether layout, paint, performance, or deployment caused the failure. Revise
the approach and rerun the same fixtures before selecting it.

## Phase 1 — Add a standard HTML and CSS build path

- [x] Use the Phase 0 evidence to define the full rendering target by WHATWG HTML rendering
  sections and versioned CSS modules. Publish a feature matrix with conformance tests,
  implementation status, and host platform requirements. Track uncovered requirements as open
  work. See [the v0.1 conformance target](../docs/standards-html-css-conformance-v0.1.md).
- [x] Add opt-in `.html` and `.css` inputs to Forma’s build tooling. Import the reference
  screen with standard markup, linked stylesheets, and local assets. Keep FHTML and FCSS
  applications building while the new renderer and migration tools mature.
- [ ] Parse standard HTML into an element tree and CSS into rule and value data with source
  locations. Pre-resolve packaged imports and assets. Preserve document order, text nodes,
  and semantic elements needed for layout, styling, and focus.
- [ ] Emit deterministic, versioned runtime UI data and generated typed bindings. Supply a C#
  adapter for state, commands, repeated items, localization, and canvas callbacks. Use stable
  element IDs or standard `data-*` hooks so the same documents still open in a browser.
- [ ] Implement cascade, inheritance, specificity, custom properties, pseudo-classes,
  pseudo-elements, and conditional styles. Recompute affected state with viewport, scale,
  locale, pointer, keyboard, or controller changes.
- [ ] Add validator, preview, computed-style and box-tree inspection, and accessibility-tree
  inspection. During development, show a source diagnostic when valid HTML or CSS uses a
  rendering feature that remains open in the matrix.

## Phase 2 — Implement and verify rendering semantics

- [~] Implement the reference screens’ layout requirements first. Cover block and inline flow,
  flex, grid including `minmax()`, intrinsic sizing, percentages and viewport units, sizing
  functions, positioning, aspect ratio, overflow, clipping, and scrolling.
  Current work covers the zero default gap for standard CSS flex layout, with a shared
  Chromium and Forma fixture for explicit and responsive gaps.
- [~] Match paint and typography using Forma vectors and its text pipeline. Cover border and
  corner geometry, stacking and paint order, backgrounds, gradients, shadows, transforms and
  animation, bundled `@font-face` assets, OpenType features, and localized text metrics and fallback.
  Current work measures the race countdown text glow and first-use costs, and aligns the
  countdown card and heading in Trace Arena.
- [ ] Route SVG assets through the existing ThorVG cache. Verify bounds, aspect ratio, tint,
  and rendering at supported scales. Use the regular asset pipeline for bitmap images.
- [ ] Map standard controls and document structure to Forma text input, focus, pointer hit
  testing, and accessibility. Add reusable controller focus scopes and navigation hooks.
  Preserve text entry and IME, keyboard traversal, selection, scroll position, and modal
  focus restoration when the caller changes screens or input mode.
- [ ] Expand beyond the Trace Arena requirements using the matrix. Cover the remaining HTML
  rendering categories and CSS modules in order of dependency, including tables and replaced
  elements, advanced text and writing modes, containment and query behavior, and compositing
  and effects. Record coverage per feature and require passing evidence for conformance claims.
- [ ] Import applicable [Web Platform Tests](https://web-platform-tests.org/) and extend the
  Phase 0 comparison harness for computed styles, element bounds, paint, and interaction
  semantics. Run its regression fixtures in CI across supported graphics peers. Publish the
  paired captures, overlays, and report for mismatches.

## Phase 3 — Provide Canvas 2D drawing in Forma

- [x] Implement a standard `<canvas>` element with an AOT-safe typed drawing callback and an
  optional reusable drawing-command representation backed by Forma vectors. A browser replay
  adapter should allow a prototype and Forma to share test fixtures or drawing data where practical.
  The [standalone replay fixture](../tests/Forma.CanvasReplayFixture/README.md) shares commands
  with Chromium and uses the same typed Canvas callback on both graphics peers.
- [ ] Implement Canvas 2D equivalents for state save and restore, transforms, paths and arcs,
  fills, strokes, clipping, gradient stops, line caps and joins, compositing, text and images,
  shadows, and clear operations. Use the [Canvas 2D specification](https://html.spec.whatwg.org/multipage/canvas.html).
- [ ] Specify backing resolution, clipping, lifetime, and invalidation. Confirm telemetry can
  redraw the dial without reflowing the surrounding document or creating SVG documents per
  frame. Verify that resize and device reset recreate drawing resources correctly.
- [x] Add a standalone Forma Catalog example built from standard HTML and CSS, with a dial
  and blueprint using generic sample data. Test visual output, resize, keyboard and controller
  interaction, and drawing commands with no Trace Arena dependency.
  The [Catalog story](../samples/Forma.Catalog/CanvasStoryView.html) and its
  [interaction tests](../tests/Forma.Tests/GameUiAuthoringTest.cs) cover pointer, keyboard and
  controller input at wide and compact sizes. The
  [Catalog graphics smoke test](../scripts/check-catalog-smoke.sh) exercises the compiled story
  on MonoGame and FNA.

## Phase 4 — Verify AOT, packaging, and the runner matrix

The rebuilt macOS arm64 ThorVG archive has no defined global C++ allocator symbols.
The static host and Phase 0 arm64 Native AOT comparison pass with that archive.
The report's linker diagnostics are empty. Additional linking modes and target ABI
checks remain tracked below.

The packaged `web` consumer runs a common HTML and CSS fixture on MonoGame and FNA.
Both peers passed trimmed and Native AOT publication on macOS arm64, including a CSS
breakpoint, typed control activation, vector callback drawing, DynamicText and cached ThorVG
pixels. The web artifact check excludes authoring sources, build-host parsers and Skia.
`NATIVEAOT_PROFILE=web bash scripts/test-nativeaot-package-consumer.sh` writes logs and
native manifests under `Artifacts/nativeaot`. The package consumers exercise dynamic ThorVG.
The Phase 0 macOS proof separately exercises the rebuilt static archive.

The web consumer also resizes the backbuffer and requires a reset event from the existing
graphics device. It redraws the antialiased canvas and cached SVG, verifies that SVG and
DynamicText atlas uploads resume, and checks that keyboard focus survives. The trimmed
and Native AOT publications passed this check on macOS arm64 with MonoGame and FNA.

- [x] Publish trimmed and Native AOT package consumers for MonoGame and FNA. Treat renderer
  trim and AOT warnings as failures. Verify production artifacts exclude build-host parsers,
  compiler, hot-reload tooling, and Skia. Use generated binding dispatch and explicit asset
  and native dependency registration. Exercise vector drawing and ThorVG asset loading in
  the same published consumer. The [macOS arm64 package job](https://github.com/zigrok/Forma/actions/runs/49074108109/job/150954080548)
  passed all four publications and the device-reset probe. A separate Linux x64 replay passed
  all four publications. Both desktop peers still emit their known upstream trim summaries.
- [ ] Resolve the ThorVG C++ allocator overlap before adopting the static build for production.
  Validate the required ThorVG ABI and linking mode for each target that uses SVG.
- [ ] Start the published consumers and exercise styled layout, fonts, Canvas 2D, interaction,
  and resource cleanup. Measure cold start, update time, allocations, and drawing memory
  against the agreed budgets. Follow the [Forma console readiness plan](nativeaot-console-readiness-plan.md)
  and [Native AOT deployment requirements](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/).
- [ ] Validate console-target build, input, rendering, suspend and resume, and device recovery
  with the authorized SDK and runner when available. Record platform evidence and any blocked
  target separately from public Native AOT results.
The previous integrated checkpoint, Forma `7200d2c` and Trace Arena `53cf880`, passed
[Forma self-hosted CI](https://github.com/zigrok/Forma/actions/runs/49089999524) (13 jobs,
including the macOS arm64 Native AOT and resource recovery probes for both graphics peers)
and [Trace Arena self-hosted CI](https://github.com/zigrok/TraceArena/actions/runs/49090546942)
(3 Windows and Linux jobs). macOS game comparisons were run locally. This checkpoint
establishes desktop evidence. Authorized console testing and the final-revision checks
remain open.

## Phase 5 — Ship the renderer in Trace Arena

The map picker, create form, editor, three Settings pages and race instruments have compiled
HTML entry points. The rollout uses Forma host controls for native text input, map/editor
composition and focus. Trace keeps game data, localized labels, the existing glyph pack and
input mappings. The live dial uses a typed vector callback. The full approved-prototype
browser gate and the remaining CSS conformance work are still required for visual acceptance.

At that checkpoint, the matched English browser comparison passed 6 of 32 reviewed cases
and 20 of 60 draft cases. All 51 gallery frames differed from the existing baseline. The
comparison and gallery remain release gates. The approved editor workspace uses the full
viewport. The Settings choice control and localized layout experiments remain review
candidates.

- [ ] Pin the tested Forma revision. Check in the shared `.html` and `.css` assets and the
  prototype’s licensed fonts. Replace the FHTML and FCSS views for the reviewed screens
  with the new HTML path. Update the game’s UI authoring rules and build tooling for both
  formats during migration.
- [~] Port the map picker, new-map form, full editor workspace, Settings, and live race HUD.
  Wire localized text, map data and camera, current settings, native input actions, and live
  telemetry. Keep the original input glyph pack. Use ThorVG for SVG artwork and cache SVG
  map previews. Render the live dial through Canvas 2D on Forma’s vector backend. Keep the
  real editor viewport and gameplay rendering.
  Current work aligns the New Map preview and focus ring and verifies the reviewed editor tool strip.
- [~] Automate mouse and keyboard and controller flows, including input switching, settings
  changes and rebinding, map creation and save and reopen, and live HUD updates. Cover compact,
  wide, enlarged, localized, and split-screen layouts where applicable.
  Current work validates New Map controller input and focus paint through real navigation.
  Settings General and Sound passed both sizes and input modes at the integrated checkpoint.
- [~] Expand the Phase 0 harness to the reviewed screens and run it against the browser
  prototype and the running game. Attach the comparison report and side-by-side captures
  to the review. Diagnose each material mismatch, fix it in Forma or Trace Arena according
  to ownership, and get user approval for any intentional departure before accepting the
  new game baselines.
  Current work rechecks wide and compact New Map and the editor on one integrated revision.
  The Settings Controls chooser decision is pending.
- [~] Extend comparisons to the full player flow. Review designs for Game Start, the Play mode
  selector, Local Game setup, Round Settings, Pause, standings and results, online matchmaking
  and server browsers, and game-owned dialogs. Cover race phases and connection states with
  deterministic samples. Keep design drafts visible in the report and record approval before
  using them as release baselines. See the [Trace Arena screen inventory](https://github.com/zigrok/TraceArena/blob/codex/standards-html-css/tools/ui-prototype/README.md#screen-coverage).
  Current work aligns Round Settings layout and scrollbar paint against the shared game CSS.
- [ ] Complete the local release checks. Run Forma’s compiler, runtime, and published-consumer
  tests for the supported graphics peers. Run Trace Arena’s build, automated and headless
  flows, browser comparisons, and gallery. Review visual differences at the agreed thresholds.

### Final CI verification

Use local tests and comparison artifacts during implementation and visual review. Start
this closing stage after the local release checks pass and the changes are ready for final
verification.

- [ ] Run self-hosted Forma CI at the exact revision Trace Arena pins. Record the run link,
  platform outcomes, and any omitted or blocked checks.
- [ ] Run self-hosted Trace Arena CI at the exact revision that pins the verified Forma build.
  Record the run link, platform outcomes, and any omitted or blocked checks.
- [ ] Reproduce and fix any CI failure locally where possible, then verify the corrected final
  revision. Report local evidence, exact CI results, and authorized console validation separately.

## Phase 6 — Consolidate the Trace Arena CSS theme

Start after the browser compatibility and visual review gates in Phase 5 pass. Use the
[conformance matrix](../docs/standards-html-css-conformance-v0.1.md) to confirm that shared
and screen styles resolve the same tokens, cascade, component states, and responsive rules
in Chromium and Forma. Keep the theme in Trace Arena. Add reusable CSS behavior to Forma
when the theme exposes a conformance gap.

- [ ] Extend the existing shared Trace theme into a standard `.css` entry point that each
  migrated HTML page can link or import. Define the game’s typography, color, spacing,
  borders, radii, focus indicators, and timing as CSS custom properties. Use a predictable
  order for theme defaults, component rules, and screen overrides. Use cascade layers only
  once Forma and the pinned browser both pass the same layer-order fixtures.
- [ ] Create shared component classes and states for buttons, fields, selection controls,
  tabs, lists, panels, prompts, and status indicators. Cover hover, keyboard focus, controller
  focus, pressed, selected, and disabled states. Keep the existing input glyph pack. Use
  explicit state hooks for modality-specific content so toggling inputs preserves useful
  layout and a clear focus target.
- [ ] Move repeated inline declarations and duplicated values out of the map picker, create
  form, editor, Settings, and HUD markup. Keep each screen’s layout and deliberate variants
  in its stylesheet. Use a binding or a scoped custom property for values driven by the
  game at runtime. Audit remaining inline declarations and document the exceptions.
- [ ] Preview shared components and migrated screens in both Chromium and the running game.
  Exercise wide and compact viewports, UI scaling, localized text, and both input modes.
  Verify with a fixture that changing one shared token updates multiple pages in both hosts
  without changing their markup or C# code.
- [ ] Apply the same theme and component variants across launch, match setup, pause, results,
  online screens and dialogs. Keep navigation, localization, prompt glyph mappings, screen
  composition and gameplay state in Trace Arena. Run the extended screen comparison before
  approving baselines for the additional screens.
- [ ] Add targeted checks for shared component states, theme load order, and duplicate
  reusable styles in migrated markup. Re-run the browser comparison and game gallery.
  Review and approve intentional visual changes before replacing any baselines. Apply the
  theme to additional screens as their designs are reviewed.
