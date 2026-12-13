# Standards-based HTML and CSS rendering in Forma

## Current focus

- **Milestone** — P5.13, live race instruments and Speed 2 dial.
- **Started** — December 13, 2026 at 13:46 São Paulo time (UTC−03).
- **Status** — HUD v10 passes all 234 required crops and all four
  wide/compact keyboard/controller profiles. The scoreboard swatches
  score 0.917–1.033 mean error and 0% changed pixels against 3.0 and 6%.
  The candidate passes 28/28 idle signed glow probes. The preceding
  candidate passed 140/140 across all states and 20/20 live temporal regions.
  The standalone macOS arm64 Native AOT glyph
  mask proof passed 12/12 Chromium crops with each MonoGame and FNA host,
  including held-out captions. Both hosts exercised the outline fallback
  and produced identical screenshots after graphics-device recovery.
  The paint-only Metal cold probe still measures a median CPU increase
  of 14.084 ms wide and 13.194 ms compact on the first Countdown frame.
- **Next** — Check that the optional precomputed swatch coverage leaves
  the visuals identical. Rerun all signed and temporal checks, then
  measure matched cold and warm timing and resource budgets.

Update this section when the active milestone or next action changes. Record the
start when the next milestone becomes active.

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

## Milestone sequence

Use stable phase-based IDs when referring to checklist items, such as `P6.1`.
Count across subsections within each phase. Give new items the next unused ID in
their phase and keep existing IDs when items move.

Keep one checklist item marked `[~]` across the plan. It identifies the current
acceptance decision, including when implementation is paused. Update its `Status:` and
`Next:` when the gate changes. Record a confirmed renderer dependency on the screen's
`Forma:` line with its reproduction, fix, or outstanding check. Leave queued work
unchecked. Every task has a `Pass:` criterion. Mark it `[x]` when the criterion is met
and the evidence is recorded, then move the marker to the next milestone.

`make ui-progress` counts completed checklist items equally and reports each phase and
the overall total. Visual case passes appear separately for the current milestone.
Use `make ui-progress-details` to inspect all criteria and comparison evidence.

Phase 0 qualifies the rendering approach. The authoring, layout, and Canvas features
needed by an individual screen from Phases 1–3 are prerequisites for that screen's
local review. Use a same-markup Chromium/Forma fixture to resolve a toolkit gap before
closing the affected screen milestone. Keep the remaining conformance target and
desktop AOT and console verification as tracked work. A screen review uses a clean
integration checkpoint. Local release acceptance reruns the required checks at the
final revisions before final CI starts.

## Numerical acceptance methodology

For each milestone, record the required cases, metric, unit, pass limit and source of evidence
before evaluating a candidate. Use a versioned machine-readable policy for numerical limits and
crop or probe definitions. Include its version, capture inputs, and exact browser, Forma and
Trace Arena revisions in the report. The release gate requires **100% of required cases
evaluated and zero failures**. Report incomplete checks separately from failures, with case
counts per profile.

### Browser comparisons and gallery

Match viewport, scale, fonts, locale, input state, sample data and animation frame. Check
geometry and semantics before paint. Score each named region and critical control independently
so small controls contribute their own evidence.

| Check | Current limit or rule |
| --- | --- |
| Browser geometry and semantics | At most 1 CSS px on each tracked bounds coordinate and 0.06 CSS px on font size. Zero mismatches in required visibility, font family, line breaks, or focus. |
| Browser mean paint error | At most 3.0 for map/editor crops. The HUD's primary crop uses 6.0 and its dial crop uses 5.0. The score is the mean absolute channel error over the crop using premultiplied sRGB and alpha on a 0–255 scale. |
| Browser changed-pixel share | A pixel counts when any channel differs by at least 22. The editor enforces 6.0% per workspace region and 3.4–6.0% per control alongside the mean limit of 3.0. Other screens still need per-crop limits under P5.4. |
| Critical state probes | Zero mismatches in colors and states specified as exact. The editor's sampled buttons must move 0 CSS px on hover and 1 CSS px while held, each within 0.1 CSS px. |
| Game gallery | Each frame may have at most 0.05% of pixels with a maximum RGB channel difference greater than 6 from the saved game baseline. Dimensions must match exactly. |

The [browser tolerance policy](../tests/Forma.HtmlFidelity/harness/tolerances.json) and
Trace Arena's `tools/gallery/manifest.json` define the current limits. The editor report at
Trace Arena `c855eaf` / Forma `7562552` passed eight cases under the existing policy. An
offline replay of the same PNGs measured the selected inspector at **1.72 wide and 1.88
compact**. The **Duplicate** button crop measured **3.54 mean error and 4.07% changed
pixels** at both sizes. That diagnostic crop shows why a region pass needs independent
component evidence.

1. Name the required regions and critical controls before measuring a candidate. Record their
   selectors, resolved bounds and compared pixel counts. Require each crop to cover the expected
   area. Check position using original bounds even when comparing locally aligned paint crops.
2. Calibrate with at least **five repeat captures per representative control profile** and
   reviewed browser/game control pairs. Measure repeat noise and acceptable renderer differences
   separately. Include defects such as a 2 CSS px shift, a fallback font, a missing glow and a
   changed fill or border confined to one control. Require **100% of positive controls to pass
   and 100% of deliberate defects to fail** the relevant check. If results overlap, refine the
   crop or probe before selecting a limit.
3. Lock the crop definitions, mean limits and changed-pixel limits before candidate evaluation.
   Report the actual value, limit, margin and pass/fail for each check. Review threshold changes
   as policy revisions and replay the controls before applying them. Use overlays to locate
   failures and record approved design departures against the reference.

### Other measurable gates

For input and functional workflows, declare the required scenario count and exact expected state
at each checkpoint. Require zero state mismatches and report scenarios passed out of scenarios
required. For performance, declare the target, graphics peer, workload and numeric budgets first.
Record median and p95 redraw time in ms, managed bytes per redraw, cold-start ms, binary bytes and
peak drawing memory where relevant. Use at least **five cold launches and 300 measured redraws
after warm-up** per tested profile. Compare each gated statistic with its own budget. A budget
awaiting agreement remains an open check.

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

- [x] P0.1 — Freeze the approved prototype revision. Extract two fixtures from it for the first
  experiment. Use the map picker’s two-column layout and compact breakpoint to test grid
  sizing, fonts, focus, and preview proportions. Use the Speed 2 dial at fixed low, middle,
  and high speeds to test the gradient arc, active ticks, glowing needle, and readout.
  Pass: Record the prototype revision and check in the two fixture sources with wide and compact
  picker samples and three fixed dial speeds.
- [x] P0.2 — Render the fixtures from the same standard `.html`, `.css`, fonts, and images in a pinned
  reference browser and in a minimal standalone Forma host. Keep the rendering experiment in
  Forma. The host supplies sample state and Canvas 2D commands through typed callbacks. Change
  a shared CSS rule and confirm the same edit affects both outputs without editing the host.
  Pass: Both hosts consume the shared sources and assets and reproduce the result of one CSS-only
  change. The Forma host uses typed data and draw callbacks.
- [x] P0.3 — Build the comparison harness in this phase. Provide one command that opens the browser
  fixtures, starts the published Forma host, and produces paired PNGs, a difference overlay,
  and a machine-readable report. Keep the browser and capture tooling on the test host.
  Pass: One documented command runs the pinned browser and published host and produces paired PNGs,
  overlays, and a JSON report.
- [x] P0.4 — Capture matching viewport sizes, logical pixel scale, font files, locale, input mode,
  sample data, animation time, and color space. Cover wide and compact layouts and matching
  pointer and controller focus states. Compare the transparent HUD and its composition over
  the same fixed race frame.
  Pass: The report records the matched capture inputs and includes picker focus states and both
  transparent and composited dial captures.
- [x] P0.5 — Compare computed values, element bounds, line breaks, and focus independently of pixel
  differences. Then compare screenshots. Review the browser references and agree on tolerances
  before evaluating Forma. Allow measured rasterization variance and require matching layout,
  typography, and visible effects. Prove the harness fails on a shifted preview, a fallback
  font, and a missing dial glow.
  Pass: The baseline passes preset tolerances. Mutations for a shifted preview, fallback font, and
  missing glow each fail the corresponding check.
- [x] P0.6 — Publish and run the same Forma fixture host with `PublishAot=true` on a supported desktop
  target. Use its output for the fidelity comparison. Verify the artifact contents and record
  trim and AOT diagnostics, redraw cost, allocations, and binary size. Track authorized console
  verification separately.
  Pass: The desktop Native AOT executable runs the fixture suite, with artifact contents, size,
  build diagnostics, redraw timing, and allocations recorded.
- [x] P0.7 — Compare Forma vectors and static ThorVG for the map and live dial. Record the selected
  backend for each role, the test evidence, and the remaining portability checks.
  Pass: The same-fixture results record fidelity and draw costs for both backends and justify the
  renderer choice for each role.

**Exit gate.** Begin renderer implementation only after the published AOT executable passes
the browser comparison for both fixtures and the results have been reviewed. If an approach
fails, identify whether layout, paint, performance, or deployment caused the failure. Revise
the approach and rerun the same fixtures before selecting it.

## Phase 1 — Add a standard HTML and CSS build path

- [x] P1.1 — Use the Phase 0 evidence to define the full rendering target by WHATWG HTML rendering
  sections and versioned CSS modules. Publish a feature matrix with conformance tests,
  implementation status, and host platform requirements. Track uncovered requirements as open
  work. See [the v0.1 conformance target](../docs/standards-html-css-conformance-v0.1.md).
  Pass: The versioned matrix lists the normative targets, feature status, evidence and platform
  requirements, with uncovered entries marked open.
- [x] P1.2 — Add opt-in `.html` and `.css` inputs to Forma’s build tooling. Import the reference
  screen with standard markup, linked stylesheets, and local assets. Keep FHTML and FCSS
  applications building while the new renderer and migration tools mature.
  Pass: A compiled standard HTML view resolves its linked styles and assets, and both existing FHTML
  and FCSS build fixtures still pass.
- [ ] P1.3 — Parse standard HTML into an element tree and CSS into rule and value data with source
  locations. Pre-resolve packaged imports and assets. Preserve document order, text nodes,
  and semantic elements needed for layout, styling, and focus.
  Pass: Tests verify source ranges, import and asset resolution, document order, text nodes and
  semantic elements, including diagnostics for unresolved inputs.
- [ ] P1.4 — Emit deterministic, versioned runtime UI data and generated typed bindings. Supply a C#
  adapter for state, commands, repeated items, localization, and canvas callbacks. Use stable
  element IDs or standard `data-*` hooks so the same documents still open in a browser.
  Pass: Two clean builds emit equivalent versioned data. A trimmed and Native AOT fixture exercises
  typed state, actions, repeats, localization and Canvas without reflection fallback.
- [ ] P1.5 — Implement cascade, inheritance, specificity, custom properties, pseudo-classes,
  pseudo-elements, and conditional styles. Recompute affected state with viewport, scale,
  locale, pointer, keyboard, or controller changes.
  Pass: The matching matrix fixtures pass in Chromium and Forma for cascade outcomes and their
  updates after viewport, scale, locale and input changes.
- [ ] P1.6 — Add validator, preview, computed-style and box-tree inspection, and accessibility-tree
  inspection. During development, show a source diagnostic when valid HTML or CSS uses a
  rendering feature that remains open in the matrix.
  Pass: A CLI test inspects computed style, bounds and accessibility for a compiled fixture and
  confirms unsupported standard syntax reports the originating file and location.

## Phase 2 — Implement and verify rendering semantics

- [ ] P2.1 — Implement the reference screens’ layout requirements first. Cover block and inline flow,
  flex, grid including `minmax()`, intrinsic sizing, percentages and viewport units, sizing
  functions, positioning, aspect ratio, overflow, clipping, and scrolling.
  The current renderer candidate covers the zero default gap for standard CSS flex layout, with a shared
  Chromium and Forma fixture for explicit and responsive gaps.
  Pass: Each listed layout feature has a same-source fixture with matching bounds and line breaks
  within the published tolerances, including after resize and scroll.
- [ ] P2.2 — Match paint and typography using Forma vectors and its text pipeline. Cover border and
  corner geometry, stacking and paint order, backgrounds, gradients, shadows, transforms and
  animation, bundled `@font-face` assets, OpenType features, and localized text metrics and fallback.
  The current renderer candidate measures the race countdown text glow and first-use costs, and aligns the
  countdown card and heading in Trace Arena.
  Pass: Matched fixture pixel and text checks pass for the listed features, including bundled fonts,
  localized fallback and animation at fixed sample times.
- [ ] P2.3 — Route SVG assets through the existing ThorVG cache. Verify bounds, aspect ratio, tint,
  and rendering at supported scales. Use the regular asset pipeline for bitmap images.
  Pass: Tests verify ThorVG cache reuse, sizing, aspect ratio and tint at supported scales and
  confirm bitmap assets render through the regular loader.
- [ ] P2.4 — Map standard controls and document structure to Forma text input, focus, pointer hit
  testing, and accessibility. Add reusable controller focus scopes and navigation hooks.
  Preserve text entry and IME, keyboard traversal, selection, scroll position, and modal
  focus restoration when the caller changes screens or input mode.
  Pass: Pointer, keyboard, controller and applicable IME scenarios pass for hit testing, focus,
  selection and modal return, with accessibility tree and scroll preservation verified.
- [ ] P2.5 — Expand beyond the Trace Arena requirements using the matrix. Cover the remaining HTML
  rendering categories and CSS modules in order of dependency, including tables and replaced
  elements, advanced text and writing modes, containment and query behavior, and compositing
  and effects. Record coverage per feature and require passing evidence for conformance claims.
  Pass: Each remaining in-scope row of the versioned matrix has a passing applicable suite on
  supported peers and linked evidence for any claimed support.
- [ ] P2.6 — Import applicable [Web Platform Tests](https://web-platform-tests.org/) and extend the
  Phase 0 comparison harness for computed styles, element bounds, paint, and interaction
  semantics. Run its regression fixtures in CI across supported graphics peers. Publish the
  paired captures, overlays, and report for mismatches.
  Pass: The harness runs the documented applicable WPT subset and the computed style, geometry,
  paint and input regressions on supported peers in final CI. Mismatches produce paired artifacts.

## Phase 3 — Provide Canvas 2D drawing in Forma

- [x] P3.1 — Implement a standard `<canvas>` element with an AOT-safe typed drawing callback and an
  optional reusable drawing-command representation backed by Forma vectors. A browser replay
  adapter should allow a prototype and Forma to share test fixtures or drawing data where practical.
  The [standalone replay fixture](../tests/Forma.CanvasReplayFixture/README.md) shares commands
  with Chromium and uses the same typed Canvas callback on both graphics peers.
  Pass: The same command sample replays in Chromium and through the typed Canvas callback in
  compiled MonoGame and FNA consumers.
- [ ] P3.2 — Implement Canvas 2D equivalents for state save and restore, transforms, paths and arcs,
  fills, strokes, clipping, gradient stops, line caps and joins, compositing, text and images,
  shadows, and clear operations. Use the [Canvas 2D specification](https://html.spec.whatwg.org/multipage/canvas.html).
  Pass: Every listed operation has a spec-referenced test for output or state semantics and the
  supported Canvas matrix links the passing evidence.
- [ ] P3.3 — Specify backing resolution, clipping, lifetime, and invalidation. Confirm telemetry can
  redraw the dial without reflowing the surrounding document or creating SVG documents per
  frame. Verify that resize and device reset recreate drawing resources correctly.
  Pass: Measurements show telemetry redraws with zero document reflows and zero SVG document
  creations per frame. Resize and reset tests restore the surface at the specified backing
  resolution.
- [x] P3.4 — Add a standalone Forma Catalog example built from standard HTML and CSS, with a dial
  and blueprint using generic sample data. Test visual output, resize, keyboard and controller
  interaction, and drawing commands with no Trace Arena dependency.
  The [Catalog story](../samples/Forma.Catalog/CanvasStoryView.html) and its
  [interaction tests](../tests/Forma.Tests/GameUiAuthoringTest.cs) cover pointer, keyboard and
  controller input at wide and compact sizes. The
  [Catalog graphics smoke test](../scripts/check-catalog-smoke.sh) exercises the compiled story
  on MonoGame and FNA.
  Pass: The Catalog independently builds and runs on both peers. Its generic dial and blueprint pass
  drawing, resize and input tests without Trace Arena dependencies.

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

- [x] P4.1 — Publish trimmed and Native AOT package consumers for MonoGame and FNA. Treat renderer
  trim and AOT warnings as failures. Verify production artifacts exclude build-host parsers,
  compiler, hot-reload tooling, and Skia. Use generated binding dispatch and explicit asset
  and native dependency registration. Exercise vector drawing and ThorVG asset loading in
  the same published consumer. The [macOS arm64 package job](https://github.com/zigrok/Forma/actions/runs/49074108109/job/150954080548)
  passed all four publications and the device-reset probe. A separate Linux x64 replay passed
  all four publications. Both desktop peers still emit their known upstream trim summaries.
  Pass: Trimmed and Native AOT builds on both peers pass the web smoke tests on the documented
  desktop targets. Manifest checks pass and diagnostics contain no renderer trim or AOT warnings.
- [ ] P4.2 — Resolve the ThorVG C++ allocator overlap before adopting the static build for production.
  Validate the required ThorVG ABI and linking mode for each target that uses SVG.
  Pass: Each production static target has a validated ABI and successful link and SVG smoke run
  without duplicate allocator symbols. Record each target's supported link mode.
- [ ] P4.3 — Start the published consumers and exercise styled layout, fonts, Canvas 2D, interaction,
  and resource cleanup. Measure cold start, update time, allocations, and drawing memory
  against the agreed budgets. Follow the [Forma console readiness plan](nativeaot-console-readiness-plan.md)
  and [Native AOT deployment requirements](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/).
  Pass: Both peers pass the published-consumer workflows and meet recorded numeric budgets for cold
  start, update time, allocations and draw memory.
- [ ] P4.4 — Validate console-target build, input, rendering, suspend and resume, and device recovery
  with the authorized SDK and runner when available. Record platform evidence and any blocked
  target separately from public Native AOT results.
  Pass: The authorized platform matrix records results for build, input, rendering, suspend and
  resume, and recovery. Targets without access stay open with their specific blockers.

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

- [ ] P5.1 — Pin the tested Forma revision. Check in the shared `.html` and `.css` assets and the
  prototype’s licensed fonts. Replace the FHTML and FCSS views for the reviewed screens
  with the new HTML path. Update the game’s UI authoring rules and build tooling for both
  formats during migration.
  Pass: A clean checkout builds against the tested gitlink with local licensed assets and shared
  source files. CI build rules cover both authoring formats during migration.
- [ ] P5.2 — Port the map picker, new-map form, full editor workspace, Settings, and live race HUD.
  Wire localized text, map data and camera, current settings, native input actions, and live
  telemetry. Keep the original input glyph pack. Use ThorVG for SVG artwork and cache SVG
  map previews. Render the live dial through Canvas 2D on Forma’s vector backend. Keep the
  real editor viewport and gameplay rendering.
  Pass: All named screens use the standard HTML path with game-owned bindings and existing glyphs.
  The live vector dial updates from real telemetry, and editor and game behavior tests pass.
- [ ] P5.3 — Automate mouse and keyboard and controller flows, including input switching, settings
  changes and rebinding, map creation and save and reopen, and live HUD updates. Cover compact,
  wide, enlarged, localized, and split-screen layouts where applicable.
  Pass: Automated flows cover both input modes and switching, persistent settings, rebinding, map
  save and reopen, and live HUD changes, with results for each applicable layout profile.
- [ ] P5.4 — Expand the Phase 0 harness to the reviewed screens and run it against the browser
  prototype and the running game. Attach the comparison report and side-by-side captures
  to the review. Diagnose each material mismatch, fix it in Forma or Trace Arena according
  to ownership, and get user approval for any intentional departure before accepting the
  new game baselines.
  Pass: The versioned numerical policy passes every positive and negative control as expected.
  A clean integration checkpoint reports zero missing or failed required geometry, text, focus,
  paint or state checks, with actual values and limits per required crop. Intentional departures
  have recorded approval.
  Evidence: The editor pilot scores four workspace regions and 16 controls across eight cases.
  Chromium repeat and synthetic controls, archived Move and Delete pairs, and separately
  held-out paint mutations validate the first editor policy. Extend the policy to other screens
  under this item.
- [ ] P5.5 — Extend comparisons to the full player flow. Review designs for Game Start, the Play mode
  selector, Local Game setup, Round Settings, Pause, standings and results, online matchmaking
  and server browsers, and game-owned dialogs. Cover race phases and connection states with
  deterministic samples. Keep design drafts visible in the report and record approval before
  using them as release baselines. See the [Trace Arena screen inventory](https://github.com/zigrok/TraceArena/blob/codex/standards-html-css/tools/ui-prototype/README.md#screen-coverage).
  Pass: The screen inventory maps each named flow, race phase and connection state to a
  deterministic scenario, a passing comparison, and any required design approval.
- [ ] P5.6 — Complete the local release checks. Run Forma’s compiler, runtime, and published-consumer
  tests for the supported graphics peers. Run Trace Arena’s build, automated and headless
  flows, browser comparisons, and gallery. Review visual differences at the agreed thresholds.
  Pass: The checklist links passing compiler, runtime, consumer, game, headless, browser and gallery
  results at the same candidate revisions.
  Evidence: The standard letter-spacing checkpoint reran 40 map, editor and Settings captures
  without failures, including all 460 Controls paint crops. The eight English game gallery frames
  still differ from their checked-in baselines. Those overlays and the gallery report are under
  `artifacts/hud-paint-calibration/css-terminal-letter-spacing/gallery-smoke/`.

### Screen-by-screen visual review

Trace Arena's `make ui-progress` reads the cases listed on each task's `Visual:` line.
Each scenario expands to wide and compact captures in desktop and controller modes.
The summary uses the newest result for each case. Detailed output links its paired screenshots.
For each screen, the report must match the clean integration checkpoint and have zero
failures for its named cases under the existing bounds, line-break, focus, and paint
policy. Record reviewer approval for draft designs and intentional visual departures.
Repeat the reviewed cases and gallery on the final revisions at local release acceptance.

- [ ] P5.7 — Review the grouped map picker and alternate map selection.
  Visual: maps maps-alternate
  Pass: All eight reviewed captures pass and the selected map, preview, and focus agree.
  Next: Rerun both selections against the final Trace Arena checkout and its Forma pin.
- [x] P5.8 — Review the New Map form, preview, and controller focus.
  Visual: create
  Pass: All four reviewed captures pass for form and preview geometry, focus, text, and paint on one clean integration checkpoint. Automated pointer and controller cases cover validation, editor entry, and save and reopen.
  Forma: Viewport calc() and adaptive style reentrancy fixes are integrated. A matched scroll fixture passes on both toolkit peers. Both compact game captures scroll the whole preview into view.
  Next: Rerun during local release acceptance. Clean Trace Arena `b737ed1` and Forma `aa8b033` passed four black-backdrop comparisons and 21 Headless checks, including controller scroll, validation, save, and reopening.
- [x] P5.9 — Review the full-width map editor workspace.
  Visual: edit edit-selected-wall
  Status: Verified on clean Trace Arena `635d607` and Forma `0fc8c4f`. The user
  approved the selected-wall inspector on December 13, 2026 at 10:40 São Paulo time.
  Pass: All eight clean captures pass the regional and per-control policy, navigation and
  1px press feedback match, and any intentional design departure is approved.
  Next: Rerun the approved cases during local release acceptance.
  Forma: CSS weight 550 and typed stylesheet transforms are verified on MonoGame and FNA. The Exo2
  heading match is within 0.05 CSS px, and the transform fixture matches Chromium bounds and hit
  targets in eight input states. The Mac literal HTML and Canvas fixtures reproduce the
  toolbar mask difference at the same font weight and shaped advance. Forma raw Auto
  hinting matches the game mask. Hinting by itself does not close the coverage gap.
  A portable replay using unhinted FreeType, quarter-pixel glyph positions and one coverage
  curve passes the seven remaining controls offline. The opt-in is implemented in
  Forma with the portable FreeType path. For the repeat fixture, require no misses, uploads or
  additional managed allocations after warm-up, at most four horizontal variants per
  otherwise identical key, and identical pixels after cache rebuild and device reset.
  Both MonoGame and FNA met the warm-cache and recovery checks with unchanged
  11,600 managed bytes per four-caption warm draw.
  Evidence: Trace Arena `c855eaf` and Forma `7562552` passed 42 focused Headless checks and the
  earlier regional comparison. The numerical replay evaluated all 126 required crops and passed
  76, including all 32 workspace regions. See Trace Arena's
  `artifacts/editor-paint-calibration/scored-editor/review.html`. The game caption patch
  passes 80 of 126 crops under the same policy at clean Trace Arena `32df4ef` and Forma
  `1449acb`. See `artifacts/editor-paint-calibration/caption-checkpoint/review.html` and
  `artifacts/editor-paint-calibration/portable-glyph-replay/README.md`.
  The clean approved run passed 8/8 cases, 126/126 crops, and 16 pointer-state color and
  movement samples using the locked policy. See
  `artifacts/editor-paint-calibration/approved-editor/review.html`. The game build passed
  with zero warnings and errors. The solution passed 1,261 tests with one expected skip,
  and 43 focused Headless checks passed.
- [x] P5.10 — Review the editor Settings dialog and the map rename and delete dialogs.
  Visual: edit-settings maps-rename maps-delete
  Status: All 12 cases and 68 required crops passed on clean Trace Arena
  `12cb8d2` and Forma `6f0594c`. Policy v3 preserves the v2 thresholds and requires
  a fresh Chromium render to match the original calibration fingerprint.
  Pass: All 12 captures pass the locked panel and per-control paint and geometry limits.
  Both input modes pass initial and restored focus, cancel and commit checks. Record
  approval for intentional design departures.
  Next: Rerun the cases during local release acceptance.
  Decision: On December 13 the user approved returning to Canvas after
  Apply, allowing the controller D-pad to reach the Map Settings actions,
  clamping objects when shrinking a map, and rejecting duplicate rename
  targets while preserving both files.
  Forma: A same-source Chromium and Forma fixture reproduced an authoring error for
  CSS `color` on text inputs. The candidate resolves the entered-text foreground without
  changing the default placeholder or caret colors. Matched Chromium, MonoGame
  and FNA runs also verified CSS `input::selection` background. A matched
  79px input fixture reproduced the 80px intrinsic floor and verified that
  explicitly authored width now wins. Both dimensions now pass in the game.
  A same-source compiler control also proved that an ordinary `:focus`
  branch retains pointer paint when grouped with `:focus-visible`.
  Evidence: `artifacts/map-dialog-paint/baseline/review.html` records the pre-fix state.
  `artifacts/map-dialog-paint/parked-browser-controls/calibration-report.json` records the
  font-ready calibration, 408 browser controls, 36 reviewed browser/game controls,
  108 calibration mutations and 108 held-out mutations. The versioned policy is
  Trace Arena's `tools/gallery/map-dialog-browser-paint.json`.
  `artifacts/map-dialog-paint/verified-12cb8d2/review.html` records 12/12
  cases and 68/68 crops. One Chromium capture was retried and retained
  separately. The exact-checkpoint 66-test Headless suite includes
  the 16-case input matrix. The browser behavior suite passed all 12 cases.
- [x] P5.11 — Review Settings General and Sound.
  Visual: settings-general settings-sound
  Status: The clean locked-v3 replay passed 8/8 General and Sound cases
  and 164/164 required crops. The General end-of-scroll capture scores
  UI Scale and Language.
  Pass: All eight wide and compact, desktop and controller cases evaluate
  100% of required crops under one versioned policy. Every crop passes mean
  error and changed-pixel limits. Bounds, text, focus, navigation, and saving
  and reopening settings pass separately in both input modes on the same
  clean Trace Arena checkpoint and Forma pin.
  Forma: Matched 218 × 36 range inputs reproduce an inset pointer mismatch
  on both peers. Chromium reaches the extremes at the displayed thumb
  centers. Before the fix, Forma calculated pointer values over the full
  range bounds. A common fixture verifies the fix, and Trace retains its
  vertical navigation. Matched-font captures show a residual
  glyph coverage gap after aligning the title baseline. The standalone
  fixture isolates the platform’s default font smoothing after the title
  baseline aligns. Centered outline weight and filtered LCD coverage
  did not meet the locked limits. The unchanged Forma grayscale fixture
  passes both sizes against Chromium’s geometricPrecision control with
  matching bounds, advances, and font. The shared Settings title style now
  requests that mode. Forma standard label rendering uses unadjusted
  glyph coverage for that mode, preserving the layout and font metrics.
  Evidence: `artifacts/settings-general-sound/entry-baseline/review.html`
  passed the earlier aggregate gate in all eight cases.
  `artifacts/settings-general-sound/browser-controls/calibration-report.json`
  records 984 passing repeat and rounding controls, 20 accepted prior
  browser/game pairs, and 228 rejected calibration and 228 rejected
  held-out mutations. `held-out-browser/report.json` in the same
  artifact directory records 28 rejected separately rendered defects.
  `artifacts/settings-general-sound/scored-baseline/review.html` records
  the first scored result under policy v1.
  `artifacts/settings-general-sound/sound-paint-integrated/review.html`
  records 79/164 passing crops. Both sliders and the initial focus outline
  pass at each viewport and input mode.
  `artifacts/settings-general-sound/fixed-shell-review/review.html` records
  exact browser and game panel bounds in all twelve General, Sound and
  Controls comparisons and no bounds changes between tabs.
  `artifacts/settings-general-sound/fixed-shell-held-out/report.json`
  confirms all 28 independently rendered defects were rejected by v2.
  `artifacts/settings-general-sound/fixed-shell-scored/review.html`
  records 104/164 required crop passes. The tab caption candidate at
  `artifacts/settings-general-sound/tab-captions/review.html` records all 24
  tab crops passing and 126/164 overall.
  `artifacts/settings-general-sound/general-text-candidate/review.html`
  records full coverage and 148/164 passes after scoped General fixes. All
  four Controls scroll and rebind comparisons pass the aggregate gate.
  `artifacts/settings-general-sound/tabular-values/review.html` records the
  156/164 result and all twelve exact outer panel bounds.
  `artifacts/settings-general-sound/grayscale-reference-proof` records
  the approved title-only raster change with v3’s unchanged 42 limits,
  36 rejected held-out checks, and exact browser replay of each accepted
  editor and map-dialog case. The integrated running-game comparison at
  `artifacts/settings-general-sound/grayscale-integrated/review.html`
  passed all 164 required crops and all four Controls aggregate cases.
  The clean replay at Trace Arena `3a9cffe` and Forma `b9caa04` is in
  `artifacts/settings-general-sound/verified-3a9cffe/review.html`. The
  same checkpoint passed all 62 Release Headless Settings tests. The
  desktop solution suite passed 1,263 tests with one expected skip.
  The Release Headless replay at
  `artifacts/settings-general-sound/accepted-general-sound-headless` passed
  all 40 cases across layout, Settings workflows, and Sound readout layout,
  including actual keyboard/controller tab cycles at 630 px.
  The Settings-only game gallery at
  `artifacts/settings-general-sound/settings-gallery` flagged all 15
  frames against the existing game baselines. Those baselines still await
  the P5.19 gallery review.
  Decision: On December 13 the user asked for one Settings size across all
  tabs, using the available viewport above the prompts. They also asked
  the prototype to follow the game's existing arrow stepper presentation.
  The user also approved the geometricPrecision sample for the Settings
  title’s edge rendering after reviewing the matched-font comparison.
- [x] P5.12 — Review Settings Controls.
  Visual: settings-controls
  Status: Locked v2 passed 460/460 resting crops and 8/8 stock and custom
  cases. Both paired Rebind pointer cases passed on the same clean revision.
  Pass: All four wide and compact, desktop and controller profiles pass
  the locked paint and geometry policy for both built-in and saved custom
  layouts. Scroll through the entire binding list. Every binding row and
  the Save Layout, Reset, and Delete Layout actions appear fully inside
  the scroll viewport in at least one paired capture for every required
  case. Missing rows and clipped targets fail the case.
  The visible glyph matches the actual keyboard key or controller input
  assigned to each action. Rebinding updates the glyph, and saving and
  reopening preserves it. The game and prototype use the existing input
  icon pack. A readable key name remains available to accessibility tools
  and as a fallback for unmapped inputs. Device switching, save, delete,
  and reset pass independently of paint, including preserving active
  bindings after deleting a saved layout. The two desktop pointer cases also
  match rest, hover, and held RGB samples exactly. The held action and both
  visible border edges move down 1 px, and releasing outside preserves the
  binding. Repeat calibration and held-out defects are recorded separately.
  Evidence: Verified on clean Trace Arena `dfcc6972d1e40a4a3e7b9baa724acbeecb851aa4`
  pinning Forma `aeeda4de9bb67701328ef771869340a2fc2d4cf1`. See
  `artifacts/settings-controls/verified-dfcc697/settings/review.html`
  and `artifacts/settings-controls/verified-dfcc697/rebind-pointer/rebind-pointer-states.json`.
  Forma: The user’s capture exactly matches the raw MCP PNG. Exo 2’s T
  cap and stem share an outline edge. FreeType doubles fractional
  coverage there without the overlap flag, making a darker or brighter
  ridge depending on ink and background. Chromium’s matched edge is
  flat. The new probe checks local edge coverage independently of the
  full title mean and changed-pixel thresholds. Forma now normalizes
  rectangular contour overlaps on the opted-in glyph raster path. Across
  twelve live Settings cases, the former 104/29 red-level deltas dropped
  to 0/2 at wide and compact sizes. The full title and existing General
  and Sound paint checks still pass.
  Evidence: `artifacts/settings-controls/assigned-glyph-rebind/review.html`
  reaches every binding row and layout action on both sides in all four
  profiles. The game shows the assigned glyphs and updates the final
  binding after actual Z or Xbox B input, preserving the other bindings.
  The fixed-shell comparison adds matching prototype steppers and glyphs.
  `artifacts/settings-controls/native-custom-layout-controls/review.html`
  records paired stock waypoints and an enabled game Delete Layout after
  real keyboard/controller rebind and Save in each profile. The locked
  Controls policy still needs dedicated action crops. The separate
  `artifacts/settings-controls/browser-custom-candidate-verified/review.html`
  records matching custom preset names and glyphs across all four cases.
  The user approved matching the prototype to the game’s layout actions.
  The approved reference replay is
  `artifacts/settings-controls/approved-roundtrip-paired/review.html`.
  The unaffected earlier Settings and editor references each replayed
  48/48. Map dialogs retained exact historical captures in all 12 cases
  (71/72 fresh rasters). See `approved-behavior-reference-proof`.
  The pinned Chromium calibration resolved all 460 crops with 2,760
  positive checks and 1,312 synthetic negatives. All 24 independently
  rendered held-out checks passed. See `browser-calibration`,
  `independent-held-out-final`, and the `locked-v1-baseline` report.
  `binding-dimensions-candidate/controls-paint-review.html` records
  the first 345/460 binding geometry and paint improvement.
  `assignment-ink-and-alignment/controls-paint-review.html` records the
  374/460 result. `settings-title-edge-diagnostic/review.html` shows the
  raw MCP edge and browser reference at the same magnification. The
  corrected active game and one-shot capture agree in
  `artifacts/settings-controls/title-crossbar-fixed-game/review.html`.
  `artifacts/settings-controls/footer-light-paired/controls-paint-review.html`
  records the 394/460 result with both limit margins.
  `artifacts/settings-controls/binding-label-baseline-paired/review.html`
  links the final v1 result of 432/460, with both stock controller cases passing
  in full. Policy v2 keeps all 64 target limits and the changed-pixel cutoff
  and updates the hash for the scoped browser Rebind caption. Fresh Chromium
  repeats passed 2,760 positives. The calibration rejected 1,312 synthetic
  defects and all 24 separately rendered defects. Records are in
  `artifacts/settings-controls/rebind-geometric-browser-calibration` and
  `artifacts/settings-controls/rebind-geometric-held-outs`. The full-frame
  browser replay in `rebind-geometric-reference-proof/controls-proof.json`
  found changes only inside the visible Rebind captions in 264 captures.
  All 144 controller captures were byte-identical. In the v1 run,
  enabled Delete Layout changed by 4.68–4.79% against 3.8% allowed. It now
  passes in all four v2 captures at 3.56–3.67% and 1.11–1.14 mean error.
  The `artifacts/settings-controls/controls-v2-caption-paired/review.html`
  report contains every crop and both margins. Rebind improved from
  5.62 to 3.77 mean error and from 16.80% to 7.59% changed pixels. The
  locked Rebind limits remain 3.0 and 6.0%. Aligning the native caption
  origin to the browser’s glyph phase then passed all 24 Rebind crops and
  the full resting matrix in
  `artifacts/settings-controls/controls-v2-phase-aligned/review.html`.
  After widening the Rebind hit surface and matching its states,
  `controls-v2-action-states/review.html` again passed 8/8 and 460/460.
  A wide real-pointer game capture in `gallery-state-updated/samples.json`
  shows the expected RGB values and a held action that matches the hover
  pixels exactly after translating 1 px vertically. The keyboard and
  controller focus follow-up uses the browser’s 2 px outer accent outline
  with a 3 px keyboard offset and 2 px controller offset. The integrated
  macOS Release Headless Settings suite passed all 60 cases. The final
  integrated Settings capture passed all 460 Controls crops, all 164 General
  and Sound crops, and every Settings title probe. See
  `artifacts/settings-controls/settings-v2-focus-integrated/review.html`.
  Both pointer profiles repeat six times on pinned Chromium. All 12 repeats
  matched exact colors and expected movement. Independently rendered hover
  paint and held movement/opacity defects failed on all 12 pages each.
  See `artifacts/settings-controls/rebind-pointer-browser-calibration`.
  The paired wide and compact game pointer cases pass every rest, hover
  and held RGB sample, geometry and edge movement check. Releasing outside
  preserves the assignment. See
  `artifacts/settings-controls/rebind-pointer-paired-final/rebind-pointer-states.json`.
  The exact combined Forma patch passed Linux on both rendering peers.
  Per peer, 443 compiler tests, 1,380 managed tests and 45 render tests
  passed, with four existing skips. See
  `artifacts/settings-controls/forma-combined-local/README.md`.
  The standalone settled-rebind check passed both native Headless scenarios
  and all four browser cancel and commit states, including the actual
  steppers and focus back on Player. Its report is under
  `artifacts/settings-controls/settled-rebind-steppers`. Six running-game
  Headless cases fix and verify keyboard and controller focus during an
  actual Device switch, with persisted bindings and separate menu input.
  Direct pointer captures in `artifacts/settings-controls/gallery-state-diagnostic`
  show that the native Rebind press dims its caption while the browser moves
  the whole action down 1 px with unchanged opacity. The targeted game
  gallery recorded nine differences against its saved frames, which remain
  unchanged for the P5.19 local release gallery review.
  Decision: On December 13 the user delegated the Rebind caption rendering
  choice. Use geometricPrecision only for that caption, based on the clearer
  edges at the same font, weight, size, and color in the paired fixture.
  The browser comparison uses the same numeric limits.
  Decision: On December 13 the user requested full scrolled binding
  comparisons and assigned-input glyphs in place of the plain key names.
- [~] P5.13 — Review the live race instruments and Speed 2 dial.
  Visual: hud
  Pass: All four wide/compact and mouse/keyboard/controller profiles pass
  the locked mean RGBA error and changed-pixel-share limits for every
  required HUD region and critical control. Every crop is evaluated.
  Bounds, readouts, telemetry and frame changes pass independent checks.
  The dial and reserves respond to matched telemetry during the live race.
  Each visible scoreboard swatch keeps its player-colored outward glow.
  Speed 2 and the filled Brake, Shield, and Heat indicators use restrained
  glows tied to their displayed colors. Disabled or unfilled reserves emit
  no glow. Glow checks measure each halo independently from foreground
  paint, reject muted and missing glows, and verify that glow stays within
  its intended region and preserves readable labels across all profiles.
  Glow paint uses matched on/off captures at the same tick. Each required
  halo has a minimum signal and a browser-derived maximum label and
  outside-region spill. Use at least 95% stable RGB backdrop coverage for
  the measured region. Exercise idle, partial, full, disabled and
  positive-to-zero meters, plus a fresh empty meter.
  Desktop glow budget per backend and profile: at most 0.15 ms incremental
  median CPU and 0.30 ms incremental p95 CPU, with at least 300 warm redraws.
  Allow zero extra warm managed bytes and no post-warm GPU resource growth.
  Limit first-visible incremental CPU to 1.0 ms across five cold launches.
  Compare matched glow-disabled and glow-enabled frames at stable and
  changing telemetry. Report cold and warm timings separately.
  Status: The HUD v10 swatch candidate passes 4/4 profiles and
  234/234 crops. All 12 swatches score at most 1.033 mean error and
  0% changed, preserving geometry. Idle passes 28/28 signed probes.
  See `artifacts/hud-paint-calibration/integrated-masks/swatch-v10/review.html`.
  The HUD v9 candidate passed 222/234 crops. Each
  profile has only three remaining failures, one per scoreboard swatch.
  See `artifacts/hud-paint-calibration/integrated-masks/local-checkpoint-v9/review.html`.
  All 18
  prompt captions pass with high-precision intrinsic text widths.
  Score overflow passes in all four profiles with the pixel-aligned
  CSS baseline. HUD v9 measures the second score name over shared
  physical pixels, preserving the original Chromium pixel budget,
  reference and limits. Calibration accepted 24 repeat comparisons and
  rejected 16 one-pixel shifts and 16 invalid extents. See
  `artifacts/hud-paint-calibration/score-name-crop-v9/browser-calibration.json`
  and `artifacts/hud-paint-calibration/integrated-masks/intrinsic-v9/review.html`.
  A compact replay with seven reproducible game pack assets scores the
  truncated name at 2.372 mean and 3.377% changed in both input modes
  (limits 3.0 and 6%). Both profiles pass every crop except the swatches.
  The preceding combined mask and SVG candidate passes 202/234 HUD v8
  crops (51/57 wide keyboard, 53/60 wide controller, 47/57 compact
  keyboard, and 51/60 compact controller). All crops were evaluated.
  See `artifacts/hud-paint-calibration/integrated-masks/visual/review.html`.
  The reserve readout trial passes 134/234 HUD v8 crops. The pinned
  replay at Trace `9c628f7` and Forma `569e67b` passes all 20 live temporal
  regions and all 140 signed glow probes. All 12 scoreboard point crops
  and all four large speed numeral crops pass. The HUD v5 run at Trace
  `2832d47` and Forma `0098e46` passes 79 crops, all 94 text checks, and all
  140 signed glow probes across the four profiles and five reserve states.
  The unpinned text-shadow trial passes 81/234 crops. Wide numeral mean
  RGBA error and changed-pixel share improve from 15.05 and 21.21% to
  11.18 and 9.62%. Compact improves from 19.44 and 21.21% to 16.64 and
  16.71%. The numeral limit is 3.0 and 6% at both widths. The subsequent
  opt-in baseline and subpixel phase trial passes 83/234 crops. The locked
  crop still measures 4.65 and 6.54% wide, 15.87 and 15.94% compact.
  In compact, raw layout top is 644.5 px in both renders, and the bright
  glyph ink occupies the same absolute rows. The current scorer uses
  different physical rows for the two crops at that midpoint. The candidate
  compiles on both runtimes and passes four Linux renderer cases per runtime,
  including resource recovery at 2×.
  HUD v6 is locked at Trace `600bb01`. It uses the original Chromium pixel
  budget and common physical extent for only the Speed 2 numeral. Calibration
  checks passed all 24 archived Chromium captures and rejected all 4 fallback
  fonts, 16 one-pixel shifts, and 16 invalid extents. The approved reference
  and both numeric limits are identical to v5. Evidence is in
  `artifacts/hud-paint-calibration/dial-readout-policy-v6/chromium-calibration.json`.
  The newest live v6 candidate evaluates all 234 required crops. With the
  localized coverage profile, wide numeral paint improves from 4.663 mean
  error and 6.54% changed to 3.749 and 5.62%. Compact improves from 4.948 and
  9.52% to 3.188 and 6.28%. Both retain their previous crop status under the
  locked 3.0 and 6% requirements. The report and overlays are in
  `artifacts/hud-paint-calibration/speed-readout-shadow-candidate/game-v6-coverage/`.
  Matched idle and braking capture checks pass all 20 temporal regions
  in Chromium and all 20 in the running game. The same candidate passes
  all 140 signed glow probes across five reserve states. The exact pinned
  repeat of idle and braking is in `speed-readout-shadow-candidate/exact-e84f17b/`.
  A same-markup native and Chromium scoreboard fixture matches measured
  numeral bounds within 0.016 CSS px. All 42 native paint comparisons using
  existing raster profiles still fail. A portable offline stroked outline
  and coverage filter passes all six archived browser crops, with Forma
  integration pending. See `score-numeral-isolation/`.
  Trace `ba5dba8` carries the fractional position of the scoreboard through
  the view. Its live numeral bounds agree within 0.03 CSS px at both widths.
  Both wide local row and local name crops now pass in both input modes,
  leaving all previous passes intact. See `fractional-grid-live/review.html`
  and `fractional-grid-glow-report.json` in `score-numeral-isolation/`.
  The readout trial uses Light hinting, a 0.30 coverage exponent and an
  upward 0.125 physical-pixel raster offset. It preserves logical positions,
  text, the approved browser image and both limits. The four readout crops
  pass at 2.049 mean error and 3.094% wide, and 2.519 and 3.768% compact.
  See `vertical-speed-raster-trial/live-v6/review.html`, `temporal-report.json`
  and `glow-idle-report.json`.
  The integrated scoreboard filter passes all four first-row points crops
  and both compact second-row points crops. Both compact local rows also pass.
  Wide row 2 still measures 23.986 and 30.0% with separately rounded crops.
  Both renderers report raw row 2 top of 82.5 px. The browser quantizes it
  to 83 and Forma reports integer bounds at 82. A shared-crop diagnostic
  measures 2.994 and 5.0% on the same images. The third-row point crops
  remain outside tolerance. See `score-numeral-isolation/filtered-live-v6/`.
  HUD v7 is locked in Trace `90f1544`. It adds shared physical extents
  for only scoreboard points and retains the approved reference and both
  limits. The calibration matched 72 repeated Chromium crops, rejected
  4 hidden-point defects and 48 one-pixel shifts, and rejected 48 invalid
  extents. In the integrated prompt run, the bound score color brings all
  12 point crops within 2.413–2.831 mean error and 0.926–3.704% changed.
  The retained gameplay prompt row uses the existing glyph pack and typed
  data, with standard CSS for the caption and its offset shadow. It adds
  11 prompt passes. Compact Boost still needs paint and crop analysis.
  See `prompt-offset-text-shadow/live-v7/review.html` and
  `score-points-v7/browser-calibration-before-filtered-candidate.json`.
  The offset-shadow compiler and renderer suites pass 113 and 2 tests per
  runtime on Linux software OpenGL. The pinned game replay is under
  `prompt-offset-text-shadow/exact-9c628f7/`. Trace `2870302` reads visible
  prompt caption lines, fonts, and raw bounds directly from the retained
  labels. Its local replay still evaluates all 234 required crops and
  passes 116. See `prompt-offset-text-shadow/observed-captions/stock/`.
  The detailed Metal probe ran 16 captures. The previous sustained warm
  spikes did not recur in that cohort. The largest cold elapsed miss was
  +22.253 ms, including +22.094 ms on the render thread. The cold gate stays
  open. See `hud-perf-instrumentation/desktop-metal-detail-600bb01/RESULTS.md`.
  Trace `c849ea2` locks HUD v8. It adds one shared physical crop for the Boost
  caption in each profile, using the original Chromium pixel budget. All
  24 repeat captures matched, and all 16 one-pixel shifts and 16 invalid
  extents were rejected. Compact Boost still fails at 6.908 mean and 13.793%
  changed after removing the crop-origin error. See `boost-crop-v8/`.
  Trace `0211f1c` draws the existing prompt SVGs in one layer, matching the
  browser composition. Seven more glyph groups pass, from 2/18 to 9/18,
  and the compact controller Pause crop also passes. The resulting HUD
  passes 124/234 crops. See `prompt-single-icon-layer/single-layer/`.
  The reserve trial uses the Exo 2 10px space advance and applies the small
  text coverage profile to the reserve values. Shield and Heat readouts
  now pass in all four profiles, and both compact Shield rows pass.
  All prior passes remain. See `reserve-leading-space-trial/stock/`.
  The production-like cold probe ran 20 Metal launches through menu,
  Countdown and Playing. First Countdown added median render-thread CPU of
  14.679 ms wide and 21.553 ms compact. Nine of ten pairs exceed 1 ms.
  Both modes created the same native pipelines and recorded zero shadow
  readbacks. See `hud-perf-instrumentation/desktop-metal-cold-route-4f3682e/RESULTS.md`.
  The pinned Metal probe on the earlier `2832d47` / `0098e46` baseline
  measured up to 1.453 ms additional warm median render-thread CPU in
  one pair, with a CPU burst in the opposite mode in another pair. These
  diagnostics do not satisfy the locked performance gate.
  Forma: Check the exact-match precomputed centered mask, equivalent
  fallback paint, and cold shadow cost independently of normal HUD
  construction.
  Next: Run the final local visual and effect checks with the seed, then
  verify first-visible timing, warm redraws and resources.
  Decision: On December 13 the user requested that Trace Arena retain the
  scoreboard’s vertical player-color glow and extend the treatment to
  Speed 2, Brake, Shield, and Heat in both the prototype and the game.
  Prefer standard CSS shadow declarations for static chrome and gauges
  and matching Canvas drawing for live dial artwork.
  Decision: On December 13 the user approved `text-rendering: geometricPrecision`
  for the small Speed 2 caption in the prototype and game. The same label,
  font, weight, spacing and position remain part of the comparison. The
  approval is scoped to this caption. See `artifacts/hud-caption-raster-alternatives/review.html`.
  Policy: HUD v5 retains every numerical paint and geometry limit from v4.
  It scores each of the 48 reserve text apertures on the same full device
  rectangle in the browser and game at 1×. Additional edge pixels still
  count against the original Chromium budget. The scorer reports both the
  actual crop fractions and the acceptance values using that budget. The
  independent replay covers 240 Chromium repeats and four captured hidden
  value defects, with additional synthetic shift, clip and missing-extent
  controls. See `artifacts/hud-paint-calibration/reserve-policy-v5/prereg-replay.json`.
  The approved CSS source hash is recorded in `tools/gallery/hud-browser-paint-v5.json`.
  Evidence: Trace `c1f0bbf` and Forma `24a9ddc` evaluated all 234 crops in the
  first approved v5 game capture. The Speed 2 caption measured 6.366 wide and
  7.618 compact at the unchanged 3.0 limit. Chromium A/B held layout constant
  and changed zero pixels outside the caption guard or in Speed 1. See
  `artifacts/hud-caption-raster-alternatives/approved/`.
  Evidence: Unhinted quarter-pixel placement with the caption's opt-in
  1/64-pixel origin normalization brings the live Speed caption to 1.411 mean
  and 1.25% changed wide, and 1.818 mean and 3.75% changed compact. All four
  pass the unchanged 3.0 and 6% limits. See
  `artifacts/hud-caption-raster-alternatives/approved/fixed-point/game-v5/review.html`.
  A separate scoreboard numeral trial combined synthesized bold and fractional
  layout. It improved some wide numerals but worsened the compact comparison
  and was removed. See `artifacts/hud-paint-calibration/score-numeral-candidate/game-v5/report.json`.
  Evidence: Unhinted quarter-pixel placement and the existing Settings
  coverage profile now apply to reserve labels and limits. Pixel-aligned CSS
  baselines apply only to the labels. All 234 crops are evaluated and 79 pass,
  up from 51 with no prior passing crop lost. All four Speed captions still
  pass. See `artifacts/hud-paint-calibration/reserve-text-profile-candidate/game-v5/review.html`.
  Forma: In the matched neutral border fixture, mixed-width rounded
  border sides leave uncovered pixels in the corner while Chromium
  assigns them to the accent. Reproduce and test the side partition
  fix across MonoGame and FNA. Resolve CSS `box-shadow` `currentColor`
  against the painted element after data binding and inheritance. Test
  recoloring, clipping and recovery on both backends.
  The Speed numeral reference uses an 18 px CSS `text-shadow`. Compare
  a bounded reusable glyph-mask blur with the same Orbitron run in
  Chromium. Verify stable and changing telemetry costs before using it
  in the live HUD.
  Evidence: The matched centered CSS swatch fixture improved from 4.816 to
  0.456 mean error against Chromium on MonoGame and FNA, below 3.0. Changed
  share remains 0%. Both peers pass the separate shape, tint, clipping and
  outside-spill controls. GPU tests cover clipped versus cached output at
  integer, fractional and 2× coordinates, as well as recovery after reset
  and graphics-device replacement. See `artifacts/hud-local-halo-toolkit/README.md`.
  The CPU paint path removes render-target readback on centered zero-spread
  standard shadows within the compositor budget. Fresh-process Metal cost
  and the integrated visual comparison are separate gates.
  Evidence: The integrated game at Trace `1998c45` and Forma `24a9ddc` records
  0.456 mean error and 0% changed share in the local highlight across all four
  profiles. The previous 4.816 missed the limit of 3.0. Total passing crops
  improved from 43/234 to 47/234. All 140 signed glow probes pass after the
  change. See `artifacts/hud-local-halo-toolkit/integrated/stock/review.html`.
  Evidence: At Trace `1998c45` and Forma `24a9ddc`, the DesktopMetal shadow
  candidate passed 9/20 cold, 19/20 warm median, 17/20 warm p95 and all
  managed allocation checks. Several late steady runs still exceeded the
  CPU budget. Identical submission counts during steady bursts prevent
  attribution to extra drawing work from those counters alone. See
  `artifacts/hud-paint-calibration/hud-perf-instrumentation/desktop-metal-css-centered-candidate/RESULTS.md`.
  The original-renderer DesktopMetal one-effect isolation verified all 50
  cold-only state witnesses. Compact median incremental Draw is 14.13 ms for
  the swatch, −0.17 ms for the dial and −0.69 ms for the meter group. Wide
  swatch Draw has a positive 10.29 ms median but is more variable. See
  `artifacts/hud-paint-calibration/hud-perf-instrumentation/one-hot-cold/metal-balanced-5-summary.json`.
  Evidence: Seeded temporal v2 reproduced exact pre-brake race state
  across all four profiles and advanced exactly 12 held-brake ticks.
  Chromium passes 20/20 checks. Trace Arena passes 16/20, with the
  speed numeral the only failed region in each profile. Its visible changes
  cover 0.92–0.94% of the crop against the locked 1.76% minimum. See
  `artifacts/hud-paint-calibration/seeded-temporal-v2/temporal-report.json`.
  Evidence: Choosing the regular Exo 2 face for gameplay prompts
  resolves the 14 glyph position failures. Reserve and scoreboard
  Grid tracks expose their authored text heights. The resulting
  `reserve-grid-fractional/stock/review.html` passes 44 crops and
  measures 212, up from 38 and 132 in `primary-hud-v4`. Fractional
  positioning in the reserve readout grids fixes overflow at 70% UI
  scale, with all 45 scoped layout matrix combinations passing.
  Remaining prompt, reserve and scoreboard paint stays under the
  locked gate.
  Signed glow replay after the geometry changes passes 56/56 under
  `score-and-caption-grid-glow`.
  Evidence: Signed on/off reports in `artifacts/hud-paint-calibration/`
  under `score-anchor-glow-idle` and `score-anchor-glow-boost`
  each pass 28/28 checks. Boost at 30 ticks produces 0.5 of 3 Heat, compared with zero
  at idle. Chromium's independent v1 glow calibration accepted 340
  repeated positives, rejected 476 deliberate defects, and passed 24
  zero-state controls. See `glow-browser-integrated-audit`.
  Evidence: `disabled-shield-heat-snapped/glow-report.json` passes all 28
  checks, including runtime tree and DOM absence for Shield and Heat in
  all four profiles. Snapping the Brake halo to the Chromium half-pixel
  anchor fixed the one-pixel compact displacement.
  The held-out `disabled-shield-heat-visible-negative/glow-report.json`
  rejects exactly the injected compact-controller Shield visibility fault.
  Evidence: `reserve-sequence/full-drawn/glow-report.json` and
  `reserve-sequence/depleted-drawn/glow-report.json` each pass all 28
  probes. All full captures are at tick 98 with Brake 3/3, Shield 1.5/1.5,
  and Heat 3/3. Twelve held-brake ticks depleted both Brake and Heat before
  capture, with no resource cache reset between the two states. The live
  fixture waits for a rendered frame before it reads HUD-bound values.
  Reproduce each fixture with `TRACE_HUD_PAINT_INVENTORY=1`,
  `TRACE_HUD_GLOW_INVENTORY=1`, and `TRACE_HUD_RESERVE_SEQUENCE=full` or
  `depleted` using `tools/test-ui-fidelity.sh`, then score the resulting
  inventory using `node tools/check-hud-glow.mjs` and the existing policy
  `tools/gallery/hud-glow-browser.json`.
  Evidence: Standard CSS tracking now counts the terminal grapheme advance
  for supported left-to-right text. The FNA fixture measures the caption at
  40.34375 px against Chromium's 40.359375 px. Text layout and standard
  compiler tests pass on both graphics peers. The live result in
  `css-terminal-letter-spacing/stock/review.html` scores 216 crops and passes
  45. The dial caption paint still fails in all four profiles.
  Evidence: `score-visible-ellipsis/stock/review.html` compares compact
  scoreboard names using Chromium's visible grapheme and ellipsis, while
  retaining their full DOM values in the report. The pinned browser test
  checks the compact results against pixel-exact literal witnesses. The
  fresh game capture passes all 94 text checks and 46/234 paint checks.
  Evidence: The approved caption font and unrounded positions agree within
  0.02 px in the standalone text fixture. The Chromium capture's default
  mask coverage changes with ink color. Portable supersampling did not
  close that difference. See `artifacts/hud-caption-paint-probe/cap-mechanisms.json`.
  A separate Headless proof measures the full combined-effect toggle on
  300 warm frames and a matched first frame. It verifies unchanged telemetry,
  text and geometry, and reports 74 vs 70 draws for glow on vs off. See
  `hud-perf-instrumentation/combined-headless-proof.json`. The separate
  Headless moving and steady schedules each match all 300 paired warm
  frames at 1280×720 and 720×720. Metal moving tests pass both warm CPU
  limits and have zero extra managed bytes in 3,000 matched frames across
  ten pairs. First-visible cost passes one of ten pairs. Median added cost
  is 17.35 ms wide and 18.30 ms compact against a 1.0 ms limit. See
  `hud-perf-instrumentation/desktop-metal-moving-repeats/summary.json`.
  The matching steady Metal runs also pass both warm CPU limits and have zero
  extra managed bytes in 3,000 matched frames across ten pairs. First-visible
  cost passes two of ten. Median added cost is 32.95 ms wide and 13.25 ms
  compact. See `hud-perf-instrumentation/desktop-metal-steady/summary.json`.
  Cold-cost attribution and GPU growth remain open.
  The Draw stage is slower in all ten cold moving pairs and accounts for a
  median increase of 13.07 ms wide and 12.39 ms compact. The source confirms
  that a first-use shadow mask can require internal render-target readback.
  The timed stage includes that synchronization. The current measurements
  do not isolate it from other first-use work.
  The hardware command and exact matching checks are in
  `hud-perf-instrumentation/DESKTOP-METAL.md`.
  Evidence: The fixed-seed native text-color comparison in
  `native-text-colors/seeded-comparison.json` improved the dial caption to
  9.69 wide and 10.38 compact from 12.35 and 12.88 against the limit of 3.
  Scoreboard heading paint improved. The same 43 crops pass before and after
  the change. The palette-driven local highlight measures 4.816 in all
  four profiles both before and after. Earlier unseeded results mixed different
  swatch colors across runs. The halo audit finds zero error in the highlight
  crop with the local swatch shadow disabled in both renderers.
  Evidence: An archived geometry audit found that rounding absolute crop
  edges would make 16 currently unequal crops the same size and would
  produce 40 new unequal crops. Keep the global crop policy. Any scoped
  reserve raster sensor needs independent validation against fixed geometry
  and clipped, shifted and missing-control defects before scoring the game.
  The native capture retains fractional layout bounds separately from the
  physical paint bounds as a diagnostic.
  The scratch Forma.Testing glyph-quad probe passes five CPU tests and
  three pixel-containment checks on each graphics peer. It supplies a
  separate diagnostic and leaves the crop policy untouched.
  Evidence: Full v4 gate and overlays in
  `artifacts/hud-paint-calibration/primary-hud-v4/review.html`. Its backing
  pixel origin check keeps geometry independent and rejects a one-pixel
  shift in all four Chromium profiles. Independent v4 calibration accepted
  1,404 positives and rejected 56 deliberate defects. The aperture keeps its
  mean limit of 5 and tightens changed share from .040 to .035. Other
  paint limits and reference inputs are identical to v3. See
  `artifacts/hud-dial-aperture-origin/browser-v4/calibration-report.json`.
  The v3 gate remains in `score-anchor-confirmation-v3`.
  The earlier typography pass and initial optimized gate are archived under
  `regional-style-plus-prompts-v3` and `optimized-glow-paint-v3`.
  The small solid shadow cache is pixel-exact against the prior paint on
  both Linux graphics peers. The prepared Speed 2 halo uses one draw
  and adds zero warm managed allocations in the isolated Linux MonoGame
  test. Its isolated FNA run reached compilation; graphics-device setup
  blocked runtime measurement. The combined game budget remains open.
  Evidence: Chromium HUD v3 locks 234 required crops across four profiles
  with 1,404 positive controls and 52 independent held-out defects. Its
  calibration is in
  `artifacts/hud-paint-calibration/browser-policy-glow-v3/calibration-report.json`.
  Evidence: Locked HUD v2 covers 234 required profile crops and 60 target
  definitions. Pinned Chromium repeats and color controls passed 1,404
  positives, rejected 234 training defects and 52 separate browser defects.
  The independent needle-glow response requires at least 0.30.
  The browser adapter preserves native world RGB and makes its alpha opaque,
  as in the game's final blit. The repeated calibration preserved every v1
  limit and rejected every held-out defect. See
  `artifacts/hud-paint-calibration/browser-policy-opaque/calibration-report.json`.
  Evidence: `artifacts/hud-paint-calibration/idle-inventory/review.html`
  and `artifacts/hud-paint-calibration/braking-inventory/review.html`
  contain the matched HUD and race world captures and bounds.
- [ ] P5.14 — Review the opening countdown.
  Visual: hud-countdown
  Pass: All four captures pass with matching layout, paint, and timing. The glow stays within the agreed frame budget and the opening design is approved.
  Forma: Evaluate rounded-border rasterization and the typed text-shadow candidate against matched Chromium fixtures. Adopt a glow only after it meets the draw budget and reset checks.
  Next: Compare fractional rounded borders with Chromium and measure the text glow before adopting it.
  Evidence: All four layouts pass the current geometry and font checks.
  Paint is 6.34–6.35 mean RGBA error at wide and 10.53–10.55 at compact
  against the limit of 6. See
  `artifacts/hud-paint-calibration/css-terminal-letter-spacing/previous-screens/review.html`.
- [ ] P5.15 — Review Game Start, Play, and Local Match Setup.
  Visual: menu play local
  Pass: All 12 captures pass, the first action is reachable in both input modes, and the draft designs are approved.
  Next: Compare the shared theme and first-action focus, then record design approval for the draft screens.
- [ ] P5.16 — Review Round Settings.
  Visual: round
  Pass: All four captures pass, both input modes can reach and edit the last option, and the draft design is approved.
  Next: Align checkbox paint after the layout and scrollbar fix, then rerun all four draft captures.
- [ ] P5.17 — Review Pause, standings, and match results.
  Visual: pause scoreboard results
  Pass: All 12 captures pass with matching race samples and working focus and return actions. The draft designs are approved.
  Next: Review the overlays against the matching race sample and verify their focus and return actions.
- [ ] P5.18 — Review Quick Match and the Community and LAN browser flows.
  Visual: quick-match-finding quick-match-empty community community-dialog lan lan-dialog
  Pass: All 24 captures pass with deterministic connection states. Both input modes can open and cancel the dialogs, and the draft designs are approved.
  Next: Recheck connection states and dialogs with deterministic samples and review the draft screens.

### Local release acceptance

- [ ] P5.19 — Accept the local release candidate at the intended Trace Arena revision and Forma pin.
  Pass: 100% of required browser and gallery cases are evaluated and zero fail the published
  policy. Required builds, automated tests and desktop consumer checks pass on both peers at
  the exact candidate revisions. Record console-only evidence and blocked checks separately.
  Next: Record exact revisions and local results before starting final CI.
  Evidence: Three selected-wall gallery frames still need baseline review. The
  `artifacts/editor-paint-calibration/approved-editor-gallery/` report records
  68.942% to 74.690% changed against the saved gallery at the 0.05% limit.

### Final CI verification

Use local tests and comparison artifacts during implementation and visual review. Start
this closing stage after local release acceptance is checked off.

- [ ] P5.20 — Run self-hosted Forma CI at the exact revision Trace Arena pins. Record the run link,
  platform outcomes, and any omitted or blocked checks.
  Pass: The planned platforms are verified at the pinned Forma revision and the run link and outcomes are recorded.
- [ ] P5.21 — Run self-hosted Trace Arena CI at the exact revision that pins the verified Forma build.
  Record the run link, platform outcomes, and any omitted or blocked checks.
  Pass: The planned platforms are verified at the final Trace Arena revision and the run link and outcomes are recorded.
- [ ] P5.22 — Reproduce and fix any CI failure locally where possible, then verify the corrected final
  revision. Report local evidence, exact CI results, and authorized console validation separately.
  Pass: Final revisions, workflow run links, and the outcomes of required checks are reported for both repositories.

## Phase 6 — Consolidate the Trace Arena CSS theme

Start after the browser compatibility and visual review gates in Phase 5 pass. Use the
[conformance matrix](../docs/standards-html-css-conformance-v0.1.md) to confirm that shared
and screen styles resolve the same tokens, cascade, component states, and responsive rules
in Chromium and Forma. Keep the theme in Trace Arena. Add reusable CSS behavior to Forma
when the theme exposes a conformance gap.

- [ ] P6.1 — Extend the existing shared Trace theme into a standard `.css` entry point that each
  migrated HTML page can link or import. Define the game’s typography, color, spacing,
  borders, radii, focus indicators, and timing as CSS custom properties. Use a predictable
  order for theme defaults, component rules, and screen overrides. Use cascade layers only
  once Forma and the pinned browser both pass the same layer-order fixtures.
  Pass: Each migrated page consumes the shared CSS entry point. Both hosts agree on resolved theme
  tokens and declared component and screen override order.
- [ ] P6.2 — Create shared component classes and states for buttons, fields, selection controls,
  tabs, lists, panels, prompts, and status indicators. Cover hover, keyboard focus, controller
  focus, pressed, selected, and disabled states. Keep the existing input glyph pack. Use
  explicit state hooks for modality-specific content so toggling inputs preserves useful
  layout and a clear focus target.
  Pass: A component fixture covers every listed state in both hosts, including input-mode
  transitions without lost focus or replaced game glyphs.
- [ ] P6.3 — Move repeated inline declarations and duplicated values out of the map picker, create
  form, editor, Settings, and HUD markup. Keep each screen’s layout and deliberate variants
  in its stylesheet. Use a binding or a scoped custom property for values driven by the
  game at runtime. Audit remaining inline declarations and document the exceptions.
  Pass: The migrated markup audit finds no duplicated reusable declarations and records any
  remaining per-element values and why they are local or runtime-driven.
- [ ] P6.4 — Preview shared components and migrated screens in both Chromium and the running game.
  Exercise wide and compact viewports, UI scaling, localized text, and both input modes.
  Verify with a fixture that changing one shared token updates multiple pages in both hosts
  without changing their markup or C# code.
  Pass: The viewport, scale, locale and device matrix passes. Changing one token updates at least
  two pages in both hosts using the same markup and C# sources.
- [ ] P6.5 — Apply the same theme and component variants across launch, match setup, pause, results,
  online screens and dialogs. Keep navigation, localization, prompt glyph mappings, screen
  composition and gameplay state in Trace Arena. Run the extended screen comparison before
  approving baselines for the additional screens.
  Pass: Every additional named screen consumes the theme, passes its extended comparison, and keeps
  navigation, glyph and gameplay behavior working.
- [ ] P6.6 — Add targeted checks for shared component states, theme load order, and duplicate
  reusable styles in migrated markup. Re-run the browser comparison and game gallery.
  Review and approve intentional visual changes before replacing any baselines. Apply the
  theme to additional screens as their designs are reviewed.
  Pass: State, load-order and duplicate-style checks pass. Browser and gallery gates are clean with
  recorded approval for each intentional baseline change.
