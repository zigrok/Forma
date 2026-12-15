# Standards-based HTML and CSS rendering in Forma

## Current focus

- **Strict plan: Phases 1–7 and final CI complete.** All 53 active
  milestones and P5.20–P5.22 final CI verification are verified. The
  [Phase 2 acceptance record](../../../artifacts/standards-plan/phase2-acceptance/README.md),
  [Phase 4 acceptance record](../../../artifacts/standards-plan/p4-acceptance/README.md),
  [Phase 5 acceptance record](../../../artifacts/standards-plan/phase5-acceptance/README.md)
  and [Phase 6 and Phase 7 acceptance record](../../../artifacts/standards-plan/phase6-7-acceptance/README.md)
  collect the exact revisions, fixtures, CI/consumer gates, local Trace Arena
  acceptance, theme consolidation and production qualification. Final CI
  P5.20–P5.22 are documented in the
  [non-gating final phase](#final-phase--final-ci-and-release-publication-non-gating)
  at Trace `673c08cc` / Forma `11405fac`; see the
  [Final CI acceptance record](../../../artifacts/standards-plan/final-ci-acceptance/README.md).
  P4.2 and P4.4 remain in the
  [non-gating deferred console qualification section](#deferred-console-qualification),
  excluded from the active completion count.
- **Scoped macOS desktop release (local review complete):** the
  [local GO receipt](../../../artifacts/phase5-local-closeout/scoped-local-desktop-review/README.md)
  freezes Trace `58f1a42` / Forma `01e108f`. If work is authorized on
  this release scope, its next phase is **Phase 6**, starting at
  **P6.1**: review the shared field-chrome draft as the first step
  toward a common theme entry point. Finish the scoped theme replays
  before starting **P7.1** runtime qualification.
- **Evidence:** the [Phase 5 review packet](../../../artifacts/phase5-local-closeout/review-notes.md)
  and [plan evidence index](../../../artifacts/standards-plan/README.md)
  retain the latest receipts and earlier checkpoints.

## Progression: one phase at a time

Name the scope (strict plan or scoped desktop release), current phase,
and current `P` item before starting work. Finish that phase's gate
before moving to the next. Within a phase, run independent tests and
review work in parallel. Preparation for a later phase can be saved
in an isolated draft; it does not change the active phase, its candidate,
or its exit criteria.

### Strict plan order from this checkpoint

| Order | Phase and milestones | Gate to move on |
| --- | --- | --- |
| 1 | **Phases 1–4 — Foundation**, one phase at a time | Phases 1–4 are complete, including P4.3 published-consumer workflows and numeric budgets. P4.2/P4.4 console-only scope is deferred and non-gating. |
| 2 | **Phase 5 — Local acceptance:** P5.4 → P5.5 → P5.19 | Complete: clean Trace `e4125b4` / Forma `6a993cc` passed the full stock, HUD, gallery and workflow gate; see the [Phase 5 acceptance record](../../../artifacts/standards-plan/phase5-acceptance/README.md). |
| 3 | **Phase 6 — Theme consolidation:** P6.1–P6.6 | Complete: shared CSS entry/tokens, component states, markup audit, token mutation, screen migration and clean browser/gallery gates; see the [Phase 6/7 acceptance record](../../../artifacts/standards-plan/phase6-7-acceptance/README.md). |
| 4 | **Phase 7 — Production qualification:** P7.1 → P7.2 → P7.3 | Complete: locked HUD/countdown budgets, recovery and packaged consumers pass at the exact release pair; see the [Phase 6/7 acceptance record](../../../artifacts/standards-plan/phase6-7-acceptance/README.md). |
| 5 | **Final phase (non-gating): Final CI** P5.20 → P5.21 → P5.22 | Complete: Forma CI `49097037429` passed 13/13 at `11405fac`; Trace CI `49097434098` passed 3/3 at `673c08cc` pinning `11405fac`; links and outcomes recorded in [Final CI acceptance](../../../artifacts/standards-plan/final-ci-acceptance/README.md). |

If a published criterion explicitly requires final CI (such as P2.6),
finish its implementation and local
proof in its phase, record the outstanding CI receipt, and leave it
unchecked until the final run passes. If an SDK, platform, or approval
blocks the active phase, record the missing proof and stop for a
decision rather than silently switching scope.

### Scoped desktop release order

Use the same phase order for the agreed desktop scope:
**Phase 5 local review → Phase 6 theme → Phase 7 runtime/package
qualification → Forma CI → Trace CI**. The scoped Phase 5 gate is
already closed. The broader Phases 1–4 backlog remains on the strict
plan. Scoped evidence does not check off a strict milestone.

## Same-day desktop release — December 14, 2026

This section governs the December 14 desktop release. Where a later `Pass:`
criterion is broader, it remains the criterion for completing that milestone
in full; its extra scope is no longer a prerequisite to this release. Keep all
58 published IDs (53 active milestones plus the deferred non-gating final CI
items P5.20–P5.22 and console items P4.2/P4.4) and one acceptance marker. In the [evidence index](../../../artifacts/standards-plan/README.md),
record one disposition per open ID: **verified** (published criterion met),
**release scope passed** (checks below met, broader work stays open),
**deferred** (outside the desktop release, with a concrete follow-up), or
**blocked** (a required release check failed or could not run). Only verified
items get `[x]`. A missing result is never a pass. Finishing the release
plan today means publishing the scoped candidate and accounting for the active
and deferred items, rather than claiming full conformance or untested platform support.

### What blocks today’s release

**Scoped local result:** [GO to downstream qualification](../../../artifacts/phase5-local-closeout/scoped-local-desktop-review/README.md)
at 16:23:06 UTC on Trace `58f1a42` / Forma `01e108f` for macOS arm64
DesktopMetal/SDL3. The authorized local decision took 2m 56s.
Strict P5.4/P5.5/P5.19, measured runtime and final CI remain separate.

- **Target:** at kickoff, name the desktop OS/backend that will be tested
  locally and the existing required build/test jobs in both repositories.
  Check runner availability immediately, while other work starts. Label
  local graphics results separately from CI build/test results; publish
  packages only for targets exercised locally or by a qualifying CI job.
- **Correctness:** build and automated tests pass on the exact candidate.
  Smoke the player-facing routes once: launch and setup, a real countdown
  into play, pause/return and results, join/recovery, and create/edit/save
  a map. Cover keyboard and controller on an available native desktop
  profile; use the existing exact-input receipts for repeated profiles and
  Headless for further locales and difficult states. Wrong or clipped
  content, unreachable controls, bad focus/input ownership, lost map data,
  wrong match state, crashes, and hangs are blockers. Preserve a representative
  proof of each affected path.
- **Visuals:** keep the installed policy as the primary report. For the
  release, classify an otherwise failing *cosmetic* crop as an allowed
  residual if the original scorer reports mean error at most **6.0**
  and at most **8%** changed pixels at its existing cutoff. Allow up to
  **2 CSS px** of position/extent drift where the box remains usable and
  text is fully visible. For a whole gallery frame, allow up to **0.1%**
  of pixels to vary by **2 channel codes or less** if there is no new
  focus, clipping, text or layout defect. Keep the original values, pass/fail
  and hashes in the report, plus the release disposition and image link.
  Apply this envelope consistently; do not tune per-crop thresholds after
  seeing results. Above the envelope, review one representative image for
  that cause: document a specific accepted visual departure with scope and
  evidence, or fix it if it affects use. Existing positive and negative
  controls for functional/state checks stay locked. Experimental paint-only
  controls without a settled policy (such as half-radius halo) remain
  follow-up diagnostics and do not hold the release.
- **Runtime:** on the shipping desktop backend available today, run one
  representative packaged launch/relaunch and recovery smoke, exercising
  layout, fonts, interaction and a live draw. Use one matched performance
  sample: at least 120 warm draws, warm CPU p95 overhead no more than
  **1 ms**, cold first-visible overhead no more than **one 60 Hz frame
  (16.7 ms)**, and no monotonic memory growth after warm-up and teardown.
  Rerun only invalid samples or a demonstrated regression. Keep the old
  tighter budgets and the full backend, AOT and allocation/residency
  matrices as follow-up qualification. Never substitute a historical
  result for this smoke or claim an untested publish mode.
- **Release provenance:** pin one clean Forma SHA, then one clean Trace
  SHA carrying that gitlink. Run self-hosted Forma CI first, then Trace CI
  at those SHAs, and attach both links and exact job outcomes. Required
  desktop jobs for the release target must be green. Record unavailable
  optional jobs/platforms with their own disposition. If either required
  CI run cannot be started or finish today, publish the pinned local
  candidate and evidence with CI marked blocked; do not call it shipped.

### Scoped gates in execution order

| Gate | Required for this scope | Strict follow-up |
| --- | --- | --- |
| Phase 5: P5.4, P5.5, P5.19 scope | **Closed.** On shipping changes, rerun the affected correctness and visual checks; reuse sealed captures for browser-only changes. | Full stock matrix, extra localization/scale permutations, exact raster parity and paint calibration. |
| Phase 6: P6.1–P6.6 scope | Consolidate shared tokens and common button/field/panel states across setup, Settings and editor. Verify one shared-token change on two screens and restore it. Recheck affected screens, including focus and UI scale, before handing off. | Exhaustive migration of remaining view-specific rules and full theme matrix. |
| Phase 7: P7.1–P7.3 scope | After the theme handoff, use the final pair for the measured runtime, recovery and package checks above. Reuse prior receipts only where the verified inputs and scope still apply. | Other platforms, full performance grids and the broader consumer matrix. |
| Final phase: P5.20–P5.22 scope (non-gating) | Deferred final CI/release publication: when a release freeze is desired, run Forma CI then Trace CI at the frozen pair, record both links and verify any correction on affected gates. | Jobs outside the declared desktop release scope. |

Timebox initial triage to **30 minutes**. Give each blocker one focused
fix-and-recheck cycle before deciding whether to narrow the desktop target
or stop shipment. Parallelize checks within the active phase. Keep native
graphics serial, score outside that queue where possible, and batch
one final exact-pair gate. Rerun only checks affected by later shipping
changes. Leave one release receipt with the exact revisions, checks and
limitations, or one pinned candidate receipt with the blocker and owner
if the release cannot ship.

### Time accounting and stop rules

The [work-item clock](../../../artifacts/standards-plan/work-item-clock.md)
is part of this plan. Open an entry **before** starting any work item,
including delegated work. Record the ID, smallest useful proof, UTC start,
time budget, and dependency. On finish, pause, rejection or handoff, record
UTC end, elapsed wall time, evidence and next action. Record waits and
parallel work separately; do not add their wall times to get elapsed
release time. If a start was not captured, use a documented lower bound
or `unknown`, never an invented timestamp. Use existing command timing
receipts for individual executions.

Check the clock before every rerun and at **5 minutes** on the active
item. Compare the cost to the next decision the work will unlock. Choose
one: finish, run the now-discriminating check, switch to an independent
item, or stop and record the blocker. Timebox a new cosmetic hypothesis
to **10 minutes** including analysis and replay. After a non-discriminating
result, carry it as a same-day residual if eligible; keep its strict
milestone open and resume it only with new causal evidence. Do not use
a native slot to confirm an offline result that has not changed the
decision. For planned longer builds and tests, record the expected time
and run independent work alongside them instead of launching duplicate gates.

The December 14 checkpoints and elapsed times are in the
[work-item clock](../../../artifacts/standards-plan/work-item-clock.md).
Keep measurements and historical diagnostics there so they do not
compete with the active phase and next item above.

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
closing the affected screen milestone. Phase 5 ends at P5.19 with a clean,
locally accepted candidate. Phase 7 qualifies the full production platform
matrix. The same-day desktop release uses the narrower gates above. Keep
broader conformance, desktop AOT and authorized console validation visible
in their existing milestones.

## How to run an active phase

Use up to **10 concurrent subagents**, with one parent coordinating dependencies,
integration, and acceptance. Assign independent pieces of the active phase,
such as the native capture, Headless checks and offline scoring. The `P` IDs,
progress counts, pass criteria, and single `[~]` marker still belong to the
milestone checklist.

### Historical Phase 5 rollout assignments

These assignments describe the earlier rollout and locate reusable evidence.
They are not a dispatch list for the remaining Phase 5 closeout.

| Slot | Assignment | Ownership, handoff, and deliverable |
| --- | --- | --- |
| 1 | P5.13 — HUD fidelity and behavior | Own the fresh four-profile HUD v10 replay, signed glow probes, and live temporal checks. Use deterministic telemetry and throwaway profiles. Return the complete report and overlays, with missing cases or failures listed individually. |
| 2 | P5.1–P5.3 / P5.6 — Integration and local checks | Verify the standard HTML entry points and assets, mixed-format build, desktop and Headless workflows, and Forma compiler/runtime checks. Reuse exact-candidate results and identify coverage gaps while the graphics host runs screen captures. |
| 3 | P1.5 / P5.18 — Cross-sheet specificity | Own the Forma compiler/runtime fix for specificity across stylesheets of different sizes. Reduce the Community/LAN failure to a same-source fixture and verify the expected winner and state restoration on both peers. Hand slot 9 the tested revision and fixture; leave the dialog-specific styling to that slot. |
| 4 | P5.15–P5.18 — Shared primary-action and option-row styling | Own shared Trace edits to `theme.css`, `match-flow.css`, and `match-setup.css` for this wave. Isolate focused primary-action paint and option-row typography/chrome against the triage references. Return a tested shared patch and affected callers. Slots 6–9 send proposed shared changes here and can prepare view-local work meanwhile. Coordinate with slot 3 if a fixture exposes a cascade dependency. |
| 5 | P5.14 — Countdown paint and behavior | Own the countdown view, scoped paint fixtures, and the live countdown-to-Playing and re-entry checks. Return all four captures and the draft decision. Send first-visible CPU, redraw budgets, and graphics recovery evidence to P7.2. |
| 6 | P5.15 — Game Start, Play, and Local Match Setup | Own the three launch views and first-action scenarios in both input modes. Prepare scoped fixes and scenario data from the 12 triage cases. Recheck paint and focus with slot 4's shared patch before submitting the draft review. |
| 7 | P5.16 — Round Settings | Own `RoundSettingsView`, `RoundSettingRowView`, `round-settings.css`, and last-option/scroll scenarios. Reproduce sizing, scrollbar, and checkbox issues independently. Take shared row styling from slot 4 and return four cases plus both input-mode workflows. |
| 8 | P5.17 — Pause, standings, and results | Own the overlay views, `standings.css`, and deterministic race samples. Prepare the 12 captures and verify focus and return actions. Route shared primary-action changes through slot 4 and replay affected overlays against its patch. |
| 9 | P5.18 — Quick Match and Community/LAN | Own online views, `network-flow.css`, dialog focus and deterministic connection scenarios. Start with connection fixtures and local field/action-stack, button-width, and focus-ring diagnostics. Integrate slot 3's cascade fix and slot 4's shared styles before the final 24-case comparison and both input-mode dialog flows. |
| 10 | P5.3–P5.5 / P5.7 — Coverage and comparison policy | Own shared Trace comparison tooling, case inventory, and policy edits; individual screen owners supply their scenarios and proposed crops. Audit existing workflow coverage, prepare the eight map-picker reruns, and stage per-screen calibration and held-out controls. Collect candidate artifacts as slots finish. Record coverage gaps and approval dependencies before the final checkpoint. |

### Scheduling and integration

- Keep ready assignments within the active phase moving as slots free up.
  An agent waiting on a graphics host, a review, or a patch does not have to
  hold a slot. If the phase cannot advance, record the blocker and decide
  what changes the next acceptance decision before starting more work.
- Give each editing agent a worktree or exclusive file ownership. Record its
  base revision (both revisions for Trace comparisons), write scope, expected
  handoff, and artifact directory at dispatch. The parent resolves overlapping
  ownership before implementation, integrates Forma changes before updating the
  Trace gitlink, and owns shared CI/build edits, baseline updates, and this
  checklist. Use separate output directories and throwaway game profiles.
- Batch Phase 5 visual captures from one unchanged executable. Schedule one
  foreground capture at a time per graphics host, and run Headless workflows,
  offline scoring, and review preparation concurrently. Reserve exclusive
  performance collection slots under P7.1 on suitable hosts. A performance
  preflight or an invalid sample never holds the Phase 5 capture queue.
- Each handoff records the patch or fixture location, exact revisions, cases
  run and their results, artifact links, and any blocked checks. A local
  candidate is ready for integration when its scoped checks pass. The parent
  scores acceptance on the clean integrated checkpoint, reruns affected
  consumers of shared changes, and obtains required design approvals before
  accepting baselines.

### Phase-specific handoff notes

Use each row only when its phase is active or when it has a confirmed
dependency that blocks the active phase. Independent slices in that phase
may have separate owners with stable interfaces.

| Items | Parallel slices | Dependency and join |
| --- | --- | --- |
| P1.3–P1.6 | HTML tree/source ranges; CSS rules/imports/assets; typed emission and binding fixtures; cascade and state recomputation; validator/inspection tooling. | Agree on parsed document, rule/value, source-location, and emission contracts first. HTML and CSS ingestion can proceed separately; typed bindings, cascade, and tooling can prototype against existing inputs, then integrate the relevant parsed/emitted data. The CLI checks require actual computed style, bounds, accessibility, and source diagnostics. Fold the first-wave specificity fix into the cascade regression set. |
| P2.1–P2.4 | Block/inline and intrinsic sizing; flex/grid; positioning/overflow/scroll; box paint/effects; fonts and localized metrics; SVG/bitmap assets; native controls/input/accessibility. | Assign one owner for shared layout contracts and one for shared text metrics, which feed inline sizing, controls, and Canvas text. Develop scoped fixtures on the existing path; join on resolved styles and measured boxes for paint, hit testing, focus, and accessibility. Keep shared compositor edits coordinated with Canvas and the HUD. |
| P2.5–P2.6 | One harness/WPT owner; feature owners for tables/replaced elements, advanced text/writing modes, containment/queries, and compositing/effects. | Start WPT selection, fixture adapters, and report artifacts alongside renderer work. Each feature patch lands after its base semantics are ready: sizing/assets for tables and replaced elements, inline/font metrics for text, sizing and conditional styles for queries, and stacking/paint for effects. Join by matrix row using the shared harness on supported peers. |
| P3.2–P3.3 | Command state/transforms and backing-store contract; paths/strokes/clips/gradients; text/images/compositing/shadows/clear; redraw/resize/reset probes. | Use the P3.1 callback and agree on state, coordinate, and lifetime semantics before integrating operations. One owner edits the common command list; other owners can write spec fixtures or isolated primitives. Join on the complete operation suite and then verify telemetry isolation and recovery on the integrated surface. |
| P4.3 (P4.2/P4.4 deferred) | Published-consumer workflows by graphics peer and agreed numeric budgets; restricted console ABI/linking and target verification live in the deferred console section. | Share the publish inputs and recorded budgets. Run desktop workflows and collect qualifying startup/update/allocation/draw-memory evidence; console execution waits for authorized access and is not part of active completion. |
| P5.1–P5.19 | Parent owns the candidate and pin; screen owners finish port and workflow evidence; comparison owner assembles policy and full-flow coverage; independent jobs cover local tests, browser cases, and gallery review. | Run one draft triage batch first, then use targeted reruns to fix the remaining failures. Run P5.6 and P5.19 checks at the same exact revisions, including both P5.7 map selections and replays of previously accepted screens. Only P5.19 closes local acceptance. |
| P6.1–P6.6 | Theme entry point and tokens; component families; screen-family migrations; comparison and lint coverage. | P6.1 establishes the token/load-order contract. Split component families and screen work once that contract is stable. Run P6.4/P6.6 on the integrated theme and approved references before Phase 7. |
| P7.1–P7.3 | HUD performance, countdown performance/recovery and exact-revision packaged consumers. | Start runtime qualification after the theme gate for the selected scope; complete runtime/package qualification independently of deferred final CI. |
| Final phase P5.20–P5.22 (non-gating) | Final release CI/publication. | Run only when a release freeze is desired; verify Forma first, then Trace at its exact gitlink. |

## Numerical acceptance methodology

For each milestone, record the required cases, metric, unit, pass limit and source of evidence
before evaluating a candidate. Use a versioned machine-readable policy for numerical limits and
crop or probe definitions. Include its version, capture inputs, and exact browser, Forma and
Trace Arena revisions in the report. The full milestone gate requires **100% of required
cases evaluated and zero failures**. For the same-day desktop release, use the explicitly
scoped gate and documented visual dispositions above. Report incomplete checks separately
from failures, with case counts per profile.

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

Use short, targeted probes to isolate missing or failing checks. Repeat a probe
after a relevant code or measurement change. Repair collection conditions
before retrying an invalid sample. Run the complete matrix on the integrated
revision after the targeted checks pass. Keep the locked limits and required
coverage in effect throughout.

Batch a triage capture of pending Phase 5 screens with the same game build
when practical. Diagnose shared renderer and theme causes across the batch
while the active acceptance milestone keeps its existing criteria. Treat
triage of draft designs as evidence for review and record approval before
accepting their baselines.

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
warnings. Production static linking and console validation are tracked in the deferred console section.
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
- [x] P1.3 — Parse standard HTML into an element tree and CSS into rule and value data with source
  locations. Pre-resolve packaged imports and assets. Preserve document order, text nodes,
  and semantic elements needed for layout, styling, and focus.
  Pass: Tests verify source ranges, import and asset resolution, document order, text nodes and
  semantic elements, including diagnostics for unresolved inputs.
  Evidence: Clean standalone Forma `01a61686b5740818e2ac6694282a2ddbf8cce405`
  passes 486/486 compiler tests and packaged-input integration on both
  MonoGame and FNA. The tests verify decoded text and document order,
  authored attribute and CSS declaration ranges, imported stylesheets,
  embedded SVGs and exact unresolved-input diagnostics. Ambiguous HTML
  recovery reports the nearest authored container instead of inventing a
  span. See the [exact candidate bundle and logs](../../../artifacts/standards-plan/p13-mixed-text/README.md).
- [x] P1.4 — Emit deterministic, versioned runtime UI data and generated typed bindings. Supply a C#
  adapter for state, commands, repeated items, localization, and canvas callbacks. Use stable
  element IDs or standard `data-*` hooks so the same documents still open in a browser.
  Pass: Two clean builds emit equivalent versioned data. A trimmed and Native AOT fixture exercises
  typed state, actions, repeats, localization and Canvas without reflection fallback.
  Evidence: Clean standalone Forma `4c84952bd1d49677c55775fa8739c19d4c42fe87`
  emits equivalent version-1 generated IL from two clean builds per peer.
  The trimmed and Native AOT fixtures pass on MonoGame and FNA for typed
  state, actions, repeats, locale changes and Canvas callback dispatch.
  The generated-code audit found no reflection dispatch; the raw DLLs differ
  only in the build-specific PDB path. The
  [verified bundle and evidence](../../../artifacts/standards-plan/p14-compiled-web/handoff/README.md)
  preserve the exact source and publication artifacts. Carry this commit
  forward when assembling the shipping pin.
- [x] P1.5 — Implement cascade, inheritance, specificity, custom properties, pseudo-classes,
  pseudo-elements, and conditional styles. Recompute affected state with viewport, scale,
  locale, pointer, keyboard, or controller changes.
  Pass: The matching matrix fixtures pass in Chromium and Forma for cascade outcomes and their
  updates after viewport, scale, locale and input changes.
   Evidence: A candidate cross-stylesheet fixture verifies field height
   `44 → 42 → 44` as the dialog class changes and checks that the inspector
   reports the same winner as the renderer. The FNA compiler and runtime
   suites pass. The [host-state fixture at `e32bc1ee`](../../../artifacts/standards-plan/p15-cascade/host-state/README.md)
   matches all 14 compiled and Chromium snapshots for display scale,
   locale and mapped controller input; both Forma peers pass 466
   compiler and 93 CPU style tests. Carrying the fixture onto the broader
   Forma branch exposed a scale-dependent custom-property regression.
   The [runtime fix at `61cd0c2`](../../../artifacts/standards-plan/p15-cascade/broader-pin-with-runtime-fix/)
   restores all 14 matches and passes 533 compiler and 1,523 runtime tests
   in each peer. A [static generated-text candidate](../../../artifacts/standards-plan/p15-cascade/generated-text/README.md)
    matches four `::before`/`::after` text-order cases in Chromium and both
    compiled peers. Dynamic or independently styled pseudo-elements and
    the broader matrix remain open.
   Evidence: The [numeric opacity fallback candidate](../../../artifacts/standards-plan/p15-cascade/opacity-fallback/README.md)
   at `475479e` passes the same three viewport states in Chromium and both
   compiled peers, including live inheritance and restoration. Native
   frames are within one color-channel code. The 16-state cascade replay
   uses simulated controller input to verify focus and style recomputation.
   The audit reproduces open `!important`, `@layer`, and state-dependent
   generated-content cases; the wider matrix is still required.
   Follow-up: The [combined cascade checkpoint](../../../artifacts/standards-plan/p15-cascade/combined/README.md)
   verifies stylesheet `!important`, named author layers, typed fallback
   consumers and scoped color inheritance, styled generated text on hover
   and resize, and comma-separated media alternatives. Its paired audit
   still reproduces failures for inline `!important`, layered `:root`
   tokens, and `:active` generated content at that earlier revision.
   Accepted: [Forma `f1193fd`](../../../artifacts/standards-plan/p15-cascade/acceptance/README.md)
   resolves those three cases and passes the matching cascade matrix:
   twelve Chromium replays, two pinned WPT adaptations, and both compiled
   Forma peers. Coverage includes layered and inline priority, selector
   specificity, live token availability, styled generated runs, and
   updates after viewport, display scale, locale and input changes.
   The broader rendering matrix remains tracked under P2.5/P2.6.
- [x] P1.6 — Add validator, preview, computed-style and box-tree inspection, and accessibility-tree
  inspection. During development, show a source diagnostic when valid HTML or CSS uses a
  rendering feature that remains open in the matrix.
  Pass: A CLI test inspects computed style, bounds and accessibility for a compiled fixture and
  confirms unsupported standard syntax reports the originating file and location.
  Evidence: Clean Forma `dd30eccb645a32c61575f91dd562a6a6e223a2d6` adds
  `forma-xaml inspect` for compiled standard HTML, reporting computed style,
  the box hierarchy and a named accessible Button. Both MonoGame and FNA tool
  suites pass 21/21 in Release. Direct CLI inspection reports the intended
  bounds and style winner at two widths, and `inspect` and `validate` agree
  on `FHTML2005` at `effects.css:2:3` for the unsupported imported declaration.
  [Evidence and bundle](../../../artifacts/standards-plan/p16-inspect/README.md).
  Preserve this commit when assembling the next Forma shipping pin; the Phase
  5 replay still uses its existing pin.

## Phase 2 — Implement and verify rendering semantics

**Status: 6/6 complete.**
Use the work below to implement and verify one part at a time. The
milestone checklist remains the source of the pass criteria.

- [x] P2.1 — Implement the reference screens’ layout requirements first. Cover block and inline flow,
  flex, grid including `minmax()`, intrinsic sizing, percentages and viewport units, sizing
  functions, positioning, aspect ratio, overflow, clipping, and scrolling.
  The current renderer candidate covers the zero default gap for standard CSS flex layout, with a shared
  Chromium and Forma fixture for explicit and responsive gaps.
  Pass: Each listed layout feature has a same-source fixture with matching bounds and line breaks
  within the published tolerances, including after resize and scroll.
  Evidence: Accepted at clean Forma [`ff59b21`](../../../artifacts/standards-plan/p21-layout/percent-sizing/revision.txt):
  the [layout acceptance record](../../../artifacts/standards-plan/p21-layout/README.md)
  maps each listed layout row to shared Chromium, MonoGame and FNA bounds
  and line-break evidence, including block and inline flow, flex, grid
  `minmax()`, intrinsic sizing, percentages, viewport units and sizing
  functions, positioning, aspect ratio, overflow, clipping and scrolling.
  Evidence: The [compiled intrinsic-grid replay at `dba987c`](../../../artifacts/standards-plan/p21-grid-intrinsic-scroll/broader-pin-replay/restored/report.json)
  matches Chromium across six resize and scroll steps in both peers with the
  existing 1 px bounds tolerance. The narrow holdouts reject removal of
  the automatic track minimum. The remaining layout coverage is open.
- [x] P2.2 — Match paint and typography using Forma vectors and its text pipeline. Cover border and
  corner geometry, stacking and paint order, backgrounds, gradients, shadows, transforms and
  animation, bundled `@font-face` assets, OpenType features, and localized text metrics and fallback.
  The current renderer candidate measures the race countdown text glow and first-use costs, and aligns the
  countdown card and heading in Trace Arena.
   Pass: Matched fixture pixel and text checks pass for the listed features, including bundled fonts,
   localized fallback and animation at fixed sample times.
   Evidence: Accepted at clean Forma [`1aaa066`](../../../artifacts/standards-plan/p22-paint-and-typography/revision.txt):
   the [paint and typography acceptance record](../../../artifacts/standards-plan/p22-paint-and-typography/README.md)
   covers supported borders, corners, backgrounds, linear and radial
   gradients, hard shadows, stacking, transforms, clipping, bundled
   `@font-face` assets, OpenType feature settings, localized fallback and
   fixed-time opacity animation. Both peers passed 579 compiler and 1,526
   runtime tests, with three runtime skips each.
- [x] P2.3 — Route SVG assets through the existing ThorVG cache. Verify bounds, aspect ratio, tint,
  and rendering at supported scales. Use the regular asset pipeline for bitmap images.
  Pass: Tests verify ThorVG cache reuse, sizing, aspect ratio and tint at supported scales and
  confirm bitmap assets render through the regular loader.
  Accepted at clean Forma `d34e1e41057ff9306bc4917feaf5e2773bc92ac2`
  ([source bundle](../../../artifacts/standards-plan/p23-svg-fit/bitmap-native-macos/forma-svg-bitmap.bundle)).
  The shared compiled HTML/SVG object-fit fixture passed on macOS arm64
  with [MonoGame](../../../artifacts/standards-plan/p23-svg-fit/bitmap-native-macos/MonoGame-clean-compiled-object-fit.log)
  and [FNA](../../../artifacts/standards-plan/p23-svg-fit/bitmap-native-macos/FNA-clean-compiled-object-fit.log).
  Each observed 14 exact raster sizes, one parse, 14 rasters, 11 uploads
  and 106 cache hits, with tint and recovery checks.
  The [MonoGame bitmap](../../../artifacts/standards-plan/p23-svg-fit/bitmap-native-macos/MonoGame-clean-compiled-bitmap.log)
  and [FNA bitmap](../../../artifacts/standards-plan/p23-svg-fit/bitmap-native-macos/FNA-clean-compiled-bitmap.log)
  loaded through `Texture2D.FromStream` and matched the exact 4×2 RGBA
  sample and its transparent guard.
- [x] P2.4 — Map standard controls and document structure to Forma text input, focus, pointer hit
  testing, and accessibility. Add reusable controller focus scopes and navigation hooks.
  Preserve text entry and IME, keyboard traversal, selection, scroll position, and modal
  focus restoration when the caller changes screens or input mode.
   Pass: Pointer, keyboard, controller and applicable IME scenarios pass for hit testing, focus,
   selection and modal return, with accessibility tree and scroll preservation verified.
   Evidence: Accepted at clean Forma [`3564d50`](../../../artifacts/standards-plan/p24-acceptance/revision.txt):
   the [input and accessibility record](../../../artifacts/standards-plan/p24-acceptance/README.md)
   covers compiled pointer/wheel, keyboard traversal and selection, mapped
   controller modal return, native macOS keyboard modal return at exact offset
   `(0,100)`, engine and external AX trees, Chromium accessible names, and
   native Japanese/Pinyin/Arabic plus managed cold-start Hangul composition.
   The SDL marked-preedit split remains an upstream limitation; physical
   gamepad and OS-level pointer delivery are not independently claimed.
- [x] P2.5 — Expand beyond the Trace Arena requirements using the matrix. Cover the remaining HTML
  rendering categories and CSS modules in order of dependency, including tables and replaced
  elements, advanced text and writing modes, containment and query behavior, and compositing
  and effects. Record coverage per feature and require passing evidence for conformance claims.
  Pass: Each remaining in-scope row of the versioned matrix has a passing applicable suite on
  supported peers and linked evidence for any claimed support.
  Evidence: Accepted at clean Forma [`43006ea`](../../../artifacts/standards-plan/p25-acceptance/revision.txt).
  The [P2.5 matrix record](../../../artifacts/standards-plan/p25-acceptance/README.md)
  links passing Chromium/compiled-peer evidence for automatic and spanning
  tables, bound fixed/auto tables, image fit and object-position, horizontal
  RTL writing modes, media conjunctions, paint containment, transformed hit
  testing and retained paint/input/Canvas rows. Both peers passed 584
  compiler and 1,530 runtime tests (three skips each). Unsupported matrix
  scope remains explicitly unclaimed; P2.6 owns wider WPT coverage and final
  supported-peer CI artifacts.
- [x] P2.6 — Import applicable [Web Platform Tests](https://web-platform-tests.org/) and extend the
  Phase 0 comparison harness for computed styles, element bounds, paint, and interaction
  semantics. Run its regression fixtures in CI across supported graphics peers. Publish the
  paired captures, overlays, and report for mismatches.
  Pass: The harness runs the documented applicable WPT subset and the computed style, geometry,
  paint and input regressions on supported peers in final CI. Mismatches produce paired artifacts.
  Accepted: [Forma CI run 49410818194](https://github.com/zigrok/Forma/actions/runs/49410818194)
  completed with success at exact revision `78abcde7522e2f15c7277d5a3c26a9370898cf3e`.
  The [Phase 2 acceptance record](../../../artifacts/standards-plan/phase2-acceptance/README.md)
  links the successful WPT Linux/Windows/macOS jobs, html-fidelity and all
  six MonoGame/FNA computed-style, geometry, paint and input regression jobs;
  its [CI failure witness](../../../artifacts/standards-plan/phase2-acceptance/ci-failure-witness/)
  retains paired browser/native captures, diff overlays and a failing report.
  Evidence: The [fixture importer](../tests/Forma.HtmlFidelity/README.md)
  verifies 15 files from seven pinned WPT pages and their dependencies.
  Fresh and offline verification passed; missing and modified files failed
  the controls. [Forma `124f850` sharp](../../../artifacts/standards-plan/p26-wpt-shadow/rounded-native/paired-sharp/report.json)
  and [rounded](../../../artifacts/standards-plan/p26-wpt-shadow/rounded-native/paired-rounded/report.json)
  zero-blur outer-shadow adapters pass against Chromium on both Linux
  graphics peers; all 21 native shadow tests passed per peer. Square
  masks compare exactly, and rounded cases pass all ten exact paint
  probes away from antialiased edges. The [viewport-media adapter](../../../artifacts/standards-plan/p26-viewport-media/paired-report.json)
   matches all 28 shared height/opacity observations in Chromium and
   both compiled peers; shifting the media boundary from 150 to 151 CSS
   pixels [fails the regression](../../../artifacts/standards-plan/p26-viewport-media/mutation-report.json).
   The [broader candidate replay](../../../artifacts/standards-plan/p26-viewport-media/broader-pin-replay/paired/report.json)
   repeats the viewport lane at `01e108f` after all 15 pinned inputs
   verify offline.
   The remaining compiled adapters,
   interaction mapping, and paired final CI artifacts are still open.

### Phase 2 work breakdown

Use the same authored HTML and CSS in Chromium and the compiled Forma
hosts. For each part, record the fixture, starting state, change and
restored state where applicable, expected and measured result, revision,
and peer. Start from the linked evidence before adding cases. An older
pass is a starting point; replay it on the candidate used for acceptance.
Keep the published limits. If a case fails, record the first mismatch
and reduce it to a fixture before changing renderer code.

#### P2.1 — Put things in the right place

Start by inventorying the reference screens' layout requirements and
matching them to existing fixtures. Run the existing
[flex, grid and aspect replay](../../../artifacts/standards-plan/forma-advanced-css-integration/layout-layered/evidence/README.md),
[wrapped text replay](../../../artifacts/standards-plan/forma-advanced-css-integration/layout-layered/wrapped-evidence/README.md)
and [positioning and clip replay](../../../artifacts/standards-plan/forma-advanced-css-integration/layout-layered/positioned-clip-evidence/README.md)
against a clean candidate that carries the accepted Phase 1 changes.
Then resolve gaps in this order:

| Part | What to build or finish | What to compare |
| --- | --- | --- |
| Block and inline flow | Exercise stacked blocks and a paragraph whose inline runs cross a line break when narrowed. | Child boxes, where each line starts and ends, and the original line breaks when widened again. |
| Flex | Cover row and column sizing, wrapped lines, gaps, alignment, and cross-axis constraints. | Item bounds, line membership and gaps at wide and compact widths and after restoration. |
| Grid and intrinsic sizing | Extend the intrinsic-grid fixture to cover `minmax()` and content-driven track constraints. | Track and child bounds as content fits, forces a minimum, and fits again. |
| Responsive sizes | Cover percentages against the containing box, viewport units, sizing functions, and aspect-ratio transfer. | Width and height when the container and the viewport change independently, including when a bound takes effect. |
| Positioning, overflow, clipping and scrolling | Carry forward the positioned-clip case and cover the missing reference-screen positioning and overflow paths. | Positioned boxes, scroll extent and offset, clipped bounds, and the result after reversing the scroll and resize. |

**Handoff:** every listed layout feature maps to a passing fixture on the
same candidate on Chromium, MonoGame and FNA. Record actual bounds and
line-break results against the published tolerance before starting P2.2.

#### P2.2 — Draw it the same way

1. **Box paint and stacking.** Use overlapping boxes to check borders,
   corners, backgrounds, gradients and shadows. Check regions on each
   side of an overlap so a reversed draw order cannot pass.
2. **Transforms and animation.** Carry forward the fixed-time opacity
   fixture. Check supported transforms and animations at fixed starting,
   intermediate and ending times, including the settled frame.
3. **Fonts and text.** Use the same bundled `@font-face` assets on each
   host. Check font selection, OpenType features, localized metrics,
   and fallback on strings that need it.
4. **Handoff.** Link the paired pixels and text measurements for all
   three parts, under the published comparisons. Keep the passing P2.3
   SVG and bitmap receipts available for later image work.

#### P2.4 — Make it usable with native input

1. **Basic routes.** Verify pointer hit targets, keyboard traversal and
   selection, and controller navigation through the compiled controls.
   Record the control that received each action and where focus went.
2. **Modal and scroll return.** Start at a known focus target and nonzero
   scroll offset. Open and close the supported modal, switch input mode,
   and confirm the original focus and offset return. Keep evidence for
   a caller-owned popup distinct from evidence for HTML `<dialog>`.
3. **Text composition and accessibility.** Reproduce the cold-start
   Hangul failure on the affected native path. Exercise composition
   through focus transfer and verify the applicable peer/platform
   cases. Capture the accessibility roles, names and focus of the
   same controls. Record injected and native device results separately.

#### P2.5 — Cover the remaining rendering matrix

Work from the [versioned conformance matrix](../docs/standards-html-css-conformance-v0.1.md).
Close the remaining rows in dependency order: automatic and spanning
tables and replaced elements; advanced text and writing modes;
containment and container queries; then compositing and effects. For
each row, link the shared fixture and its applicable passing peer
results. Keep rows with missing proof open.

#### P2.6 — Make the checks repeatable in CI

1. **Inventory the tests.** Record the applicable upstream WPT revision,
   selected cases, input hashes, local adaptations and the features each
   case verifies.
2. **Exercise the reporting.** Run the computed-style, geometry, paint
   and input lanes on both peers. Deliberately fail a fixture and verify
   the output retains the paired captures, overlay and report.
3. **Record the CI result.** Prepare the required peer jobs and artifact
   upload during Phase 2. Keep P2.6 unchecked until the required final CI
   runs pass, as specified in the strict plan order.

## Phase 3 — Provide Canvas 2D drawing in Forma

- [x] P3.1 — Implement a standard `<canvas>` element with an AOT-safe typed drawing callback and an
  optional reusable drawing-command representation backed by Forma vectors. A browser replay
  adapter should allow a prototype and Forma to share test fixtures or drawing data where practical.
  The [standalone replay fixture](../tests/Forma.CanvasReplayFixture/README.md) shares commands
  with Chromium and uses the same typed Canvas callback on both graphics peers.
  Pass: The same command sample replays in Chromium and through the typed Canvas callback in
  compiled MonoGame and FNA consumers.
- [x] P3.2 — Implement Canvas 2D equivalents for state save and restore, transforms, paths and arcs,
  fills, strokes, clipping, gradient stops, line caps and joins, compositing, text and images,
  shadows, and clear operations. Use the [Canvas 2D specification](https://html.spec.whatwg.org/multipage/canvas.html).
  Pass: Every listed operation has a spec-referenced test for output or state semantics and the
  supported Canvas matrix links the passing evidence.
  Evidence: The candidate relative-transform command passed a pixel probe
  for transformation order, save/restore, and nonzero Canvas origin on
  MonoGame and FNA with Linux software OpenGL. Candidate logs and source hashes
  are in `artifacts/canvas-parallel-candidate/`. The [seven-case shared
  replay at `a46e7c7`](../../../artifacts/standards-plan/p32-path-fill-native/retry-seeded-peer-cache/paired/canvas-replay-report.json)
  passed on Chromium and both Linux OpenGL peers, including the relative
  transform, solid joins/caps, implicit arc closure, both fill rules, and
   intersecting clips. The [11-case follow-up at `f870d48`](../../../artifacts/standards-plan/p32-clear-native/paired/canvas-replay-report.json)
   also matches the opaque horizontal gradient, the cropped nearest-neighbor
   bitmap, the opaque hard rectangle shadow and the transformed clipped clear
   pixel-for-pixel on all three renderers. Three native render tests per peer
   verify the clear backing and protect the parent on fallback. The
   [13-case replay at `ba2a74c`](../../../artifacts/standards-plan/p32-canvas-full-coverage-native/paired/canvas-replay-report.json)
   adds exact destination-out and a passing prepared-text alignment case
   with exact solid controls at the unchanged limits. See the
   [candidate Canvas matrix](../docs/standards-html-css-conformance-v0.1.md#candidate-canvas-evidence)
   for operation-by-operation coverage. The [14-case replay at `055e64c`](../../../artifacts/standards-plan/p32-angle-arcs-native/paired/canvas-replay-report.json)
   adds zero and full sweeps, counterclockwise wrapping, rotated ellipses
   and reflection through angle-based Canvas commands on both native peers.
   Accepted at Forma `5273a5b4e0a29b76d1ee4cfb716c4b473e1f5a19`.
   The [15-case replay](../../../artifacts/standards-plan/p32-stop-boundaries-native/paired/canvas-replay-report.json)
   passes on Chromium and both native peers with the existing thresholds.
   It includes an exact gradient with out-of-order and duplicate stops,
   including endpoint ties and single-stop padding. The supported Canvas
   matrix links the spec and passing witness for every listed operation.
   Retain this verified subset in the shipping pin.
- [x] P3.3 — Specify backing resolution, clipping, lifetime, and invalidation. Confirm telemetry can
  redraw the dial without reflowing the surrounding document or creating SVG documents per
  frame. Verify that resize and device reset recreate drawing resources correctly.
  Backing contract: Canvas callbacks draw in logical coordinates and are clipped to
  the Canvas bounds and the active viewport. The normal path draws at the host
  scale. The antialiased path clips the capture to the current target, doubles
  the physical capture dimensions, and resolves with linear sampling. Nested
  capture or compositor limits can fall back to direct drawing. Capture targets
  belong to the render context and are reused by size within its cache budget;
  reset and disposal release them. A sample-only update redraws within the
  existing bounds. A resize updates layout and selects a target for the new
  physical extent.
  Pass: Measurements show telemetry redraws with zero document reflows and zero SVG document
  creations per frame. Resize and reset tests restore the surface at the specified backing
  resolution.
  Evidence: `CanvasSampleRedrawLeavesLayoutSettledAndResizeUpdatesDrawingBoundsOnce`
  in [UIRenderTest.cs](../tests/Forma.RenderTests/UIRenderTest.cs) covers a
  generic sample-only redraw, resize, clipping, and SVG cache activity. The
  candidate replay on both Linux graphics peers measured zero root/Canvas
  layout changes and zero SVG parses, rasterizations, or uploads during
  sample-only updates. The resize produced one layout change on each control.
  See `artifacts/canvas-parallel-candidate/`. The
  [published web consumer](../tests/Forma.PackageConsumer/Web/Instrument.cs)
  checks fresh Canvas pixels after a same-device reset. [Forma `72e71fb` package
  replay](../../../artifacts/standards-plan/p33-backing-exact/linux-packaged-scroll-fix/results.txt)
  passed on Linux x64 for MonoGame and FNA, with trimming and Native AOT.
  Each measured 61 Canvas draws, zero layout changes, zero SVG parses,
  rasters or uploads, and 61 cache hits after suppressing idle scroll layout
  invalidation; the backing, resize, clip and reset checks also passed.
  The [live Trace witness](../../../artifacts/standards-plan/p33-backing-exact/live-trace-scroll-fix/trace-diff.patch)
  based on Trace `5d36e2b` and the same Forma `72e71fb` at
  [720×720](../../../artifacts/standards-plan/p33-backing-exact/live-trace-scroll-fix/compact/summary.json)
  and [1280×720](../../../artifacts/standards-plan/p33-backing-exact/live-trace-scroll-fix/wide/summary.json)
  shows changing backing paint over 18 actual simulation ticks with fixed
  formatted telemetry, zero layout changes, zero SVG creations or uploads,
  and identical backing pixels on same-tick repeats. The
  [binary hashes](../../../artifacts/standards-plan/p33-backing-exact/live-trace-scroll-fix/binaries.sha256)
  matched before and after capture. Shipping package and recovery
  replay stay under P7.3.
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
The report's linker diagnostics are empty. Desktop ABI evidence is recorded here;
restricted console linking and the authorized target matrix are tracked in the
non-gating [deferred console qualification section](#deferred-console-qualification).
P4.2 and P4.4 are excluded from this phase's active completion count.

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
- [x] P4.3 — Start the published consumers and exercise styled layout, fonts, Canvas 2D, interaction,
  and resource cleanup. Measure cold start, update time, allocations, and drawing memory
  against the agreed budgets. Follow the [Forma console readiness plan](nativeaot-console-readiness-plan.md)
  and [Native AOT deployment requirements](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/).
  Pass: Both peers pass the published-consumer workflows and meet recorded numeric budgets for cold
  start, update time, allocations and draw memory.
   Accepted: The [Phase 4 acceptance record](../../../artifacts/standards-plan/p4-acceptance/README.md)
   and locked [numeric budgets](../../../artifacts/standards-plan/p4-acceptance/budgets.json)
   qualify MonoGame and FNA in trimmed and Native AOT modes at Forma
   `855e835fa542b5ac968da66b44d810894c471ab6`: 40 launches (20 Linux
   software-OpenGL, 20 physical macOS arm64 M4 Max), all workflows, disposal
   checks and 160/160 budget checks pass. P4.2/P4.4 remain deferred and
   non-gating; exact-release packaging remains P7.3.
The previous integrated checkpoint, Forma `7200d2c` and Trace Arena `53cf880`, passed
[Forma self-hosted CI](https://github.com/zigrok/Forma/actions/runs/49089999524) (13 jobs,
including the macOS arm64 Native AOT and resource recovery probes for both graphics peers)
and [Trace Arena self-hosted CI](https://github.com/zigrok/TraceArena/actions/runs/49090546942)
(3 Windows and Linux jobs). macOS game comparisons were run locally. This checkpoint establishes desktop
evidence; P4.3 acceptance is recorded above. Authorized console testing is in the
non-gating deferred console section, and exact-release checks remain under P7.3.

## Phase 5 — Accept the renderer in Trace Arena locally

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

### Closeout sequence

1. Combine the existing screen candidates at one clean Trace/Forma checkpoint.
   Fix shared renderer behavior when it reproduces in a Phase 5 case. Other
   conformance and theme changes stay with their own milestones.
2. Batch four HUD profiles, eight map-picker cases, and 56 draft screen
   cases. Run desktop and Headless workflows and compiler/runtime suites in
   parallel. Use the batch to identify shared causes, then rerun their
   affected cases on targeted fixes.
3. Present one design review packet with paired captures, proposed
   departures, and the decisions needed for P5.14–P5.18 and the gallery.
   Keep independent fixes and tests moving while review is pending. Apply
   approved reference or baseline changes, lock policies before candidate
   scoring, and rerun affected cases.
4. Finish P5.19 with one exact-revision evidence record. Phase 5 is complete
   only when P5.1–P5.19 pass. If the closeout deadline arrives first, report
   any missing or failed cases and outstanding design decisions by item.
   Hand off to the next stage in the progression above; do not jump
   directly from local acceptance to runtime qualification.

- [x] P5.1 — Pin the tested Forma revision. Check in the shared `.html` and `.css` assets and the
  prototype’s licensed fonts. Replace the FHTML and FCSS views for the reviewed screens
  with the new HTML path. Update the game’s UI authoring rules and build tooling for both
  formats during migration.
  Pass: A clean checkout builds against the tested gitlink with local licensed assets and shared
  source files. CI build rules cover both authoring formats during migration.
  Evidence: Trace `15e829a66cd0546826cd277daf819c56b0af8816` pins Forma
  `49a8a73169a236872c600fcc0915ebee106666c1`. The selective clean checkpoint
  excludes unrelated local work and builds without warnings or errors.
  It compiles the migrated map row through `FormaWebView` and retains the
  legacy build inputs and licensed local font assets. See Trace Arena's
  `artifacts/phase5-local-closeout/clean-candidate-2/verification.json`
  and `clean-desktop-build.log`. Refresh the release pairing at P5.19.
- [x] P5.2 — Port the map picker, new-map form, full editor workspace, Settings, and live race HUD.
  Wire localized text, map data and camera, current settings, native input actions, and live
  telemetry. Keep the original input glyph pack. Use ThorVG for SVG artwork and cache SVG
  map previews. Render the live dial through Canvas 2D on Forma’s vector backend. Keep the
  real editor viewport and gameplay rendering.
  Pass: All named screens use the standard HTML path with game-owned bindings and existing glyphs.
  The live vector dial updates from real telemetry, and editor and game behavior tests pass.
  Evidence: The clean `15e829a` / `49a8a73` checkpoint passed 844/844
  Headless tests and the strict HUD game temporal and prompt checks.
  See `artifacts/phase5-local-closeout/clean-candidate-2/clean-headless-tests.log`
  and `hud-verified/scored/summary.json` in Trace Arena.
- [x] P5.3 — Automate mouse and keyboard and controller flows, including input switching, settings
  changes and rebinding, map creation and save and reopen, and live HUD updates. Cover compact,
  wide, enlarged, localized, and split-screen layouts where applicable.
  Pass: Automated flows cover both input modes and switching, persistent settings, rebinding, map
  save and reopen, and live HUD changes, with results for each applicable layout profile.
  Evidence: Added live split-screen HUDs, localized 130% Sound and
  localized 130% map save/reopen workflows. The compact Portuguese General
  pointer path exposed a Language stepper action outside the viewport at
  130%; a scoped fix passed all four Portuguese General and Controls
  workflows and 78 scoped Settings checks in isolation.
  Clean Trace `d8d06c6e01914053ad075a21f905b3aa83c30450` / Forma `855e835`
  passed 857/857 Headless cases, including compact Portuguese General and
  Controls persistence, Japanese and Portuguese enlarged map save/reopen,
  four localized enlarged Sound profiles in both modes, and seven split-screen
  telemetry profiles. Split-screen regression checks verify prompt containment,
  per-player glyph bindings, and instrument clearance in wide and compact
  two-player races. See `artifacts/phase5-local-closeout/review-fixes/split-prompt/`.
  Browser paint for split-screen remains under P5.5.
- [x] P5.4 — Expand the Phase 0 harness to the reviewed screens and run it against the browser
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
  The Map Picker and New Map pilot reproduced 25 archived Chromium
  frames exactly across five fresh launches and rendered five separate
  defects; see `artifacts/phase5-local-closeout/p54-map-browser-replay-v1/`.
  Additional browser repeats cover launch/maps (140 frames) and approved
  overlay, online and countdown drafts (300 frames). Native diagnostics
  measured 144 table header/cell regions and rendered countdown no-ink,
  no-shadow and reduced-opacity controls at both sizes and modes. The
  whole-card countdown check misses both wide reduced-opacity cases;
  browser hold-outs also show that integrated glow alone misses a smaller
  radius. A blinded far-ring proposal passed the native hold-outs but
  false-rejected one reviewed Chromium positive. The same-render audit
  confirmed equal Scoreboard/Results tint and a separate Pause backdrop
  difference that needs a disposition. Native paint-only hold-outs measured
  four Map Picker outlines and 12 online dialog field rims with exact
  restoration. The fresh numeric Ping witness separates missing and
  attenuated ink; incorrect text needs its own check. See
  `artifacts/phase5-local-closeout/review-notes.md` for the side-clipping
  proposal, remaining ink/clip coverage and review choices. Independent
  reviewed positives and locked per-region policies remain required.
  Status: The delegated review chose an undimmed Pause and native-matched
  Map Picker side clipping. All 12 integrated Pause frames now preserve
  the exact same-render world in the defined exterior apertures. Real
  Tab/D-pad Port pairs pass all 16 rim bands. Fresh native countdown
  controls separate four mild positives from six defects at the
  diagnostic floor; Chromium still false-accepts some radius defects.
  The [fixed-E native witness](../../../artifacts/phase5-local-closeout/p54-countdown-delegated/serial-e-fixture/native-serial/native-report.json)
  reproduces the archived backdrop, geometry and stock pixels in all
  20 runs and isolates numeral, halo and border paint. The
  [New Map native witness](../../../artifacts/phase5-local-closeout/p54-new-map-regions-v1/native-stock-5d36e2b-retry/report.json)
  reproduces all four opening and both compact scrolled captures and
  reaches each sampled focus target via real input. The
  [Round pointer witness](../../../artifacts/phase5-local-closeout/delegated-review/editor-and-round/round-pointer-native/report.json)
  preserves scroll and control identity through edits in both desktop
   profiles; both controller profiles pass. The
   [table text CPU replay](../../../artifacts/phase5-local-closeout/delegated-review/p54-table-type-cpu/README.md)
   passes 40 tight single-row crops at the unchanged limits and rejects
   all 80 ink defects. The [native table replay](../../../artifacts/phase5-local-closeout/delegated-review/p54-table-native-candidate/native-run-1/tight-regions.json)
    passes 20 tight incompatible-row crops and sees all 120 controls.
    The [extended native trial](../../../artifacts/phase5-local-closeout/delegated-review/p54-table-placement-native/report.json)
    passes 20 protocol crops and 70 advertised-row comparisons, including
    Waiting, an independent incompatible row and controller scroll to the
    seventh row. The isolated Trace `691e3d8` / Forma `01e108f` candidate
    includes the production changes and the independently qualified Play/Start
    caption treatment. The [exact Local Game route replay](../../../artifacts/phase5-local-closeout/delegated-review/phase5-table-launch-replay/local-replay/report.json)
    passes all four cases, with Start focused and the intended keyboard or
    controller modality. The full stock and regional replays remain open.
    The [Round checkbox trial](../../../artifacts/phase5-local-closeout/delegated-review/phase5-round-checkbox-integration/paired-scores.json)
    passes 34 paired icons and 34 exterior focus crops, with 20 rejected
    defects and exact restoration. The combined caption candidate passes
    [72 caption and five compact band crops](../../../artifacts/phase5-local-closeout/delegated-review/phase5-settings-and-round-integration/round-caption-report.json);
    four browser Off restores still change adjacent icon-edge pixels.
    The [fresh countdown typography trial](../../../artifacts/phase5-local-closeout/p54-countdown-delegated/appearance-holdout/TYPOGRAPHY-CANDIDATE.md)
    clears all 18 whole-card and bounds checks. [Independent blinded
    review](../../../artifacts/phase5-local-closeout/p54-countdown-delegated/appearance-holdout/typography-blind-review/README.md)
    accepts both peers' positives; the halo and corner/rim negatives
    still need shared qualification.
    Next: Qualify the remaining independent text, clip, focus and glow
    controls with the approved reference at the exact integration pair.
   Accepted: The [Phase 5 acceptance record](../../../artifacts/standards-plan/phase5-acceptance/README.md)
   and [flow inventory](../../../artifacts/standards-plan/phase5-acceptance/flow-inventory.json)
   record the versioned numerical policies, positive/negative controls and
   zero missing/failed required checks at clean Trace
   `e4125b421d8d76013d24e7abc15dba92ea2cf836` / Forma
   `6a993ccd6f2f8e7a68a53a2c70f76052dd530dd2`.
- [x] P5.5 — Extend comparisons to the full player flow. Review designs for Game Start, the Play mode
  selector, Local Game setup, Round Settings, Pause, standings and results, online matchmaking
  and server browsers, and game-owned dialogs. Cover race phases and connection states with
  deterministic samples. Keep design drafts visible in the report and record approval before
  using them as release baselines. See the [Trace Arena screen inventory](https://github.com/zigrok/TraceArena/blob/codex/standards-html-css/tools/ui-prototype/README.md#screen-coverage).
  Pass: The screen inventory maps each named flow, race phase and connection state to a
  deterministic scenario, a passing comparison, and any required design approval.
  Evidence: The clean draft batch covered settled/populated LAN,
  live/eliminated race overlays, and desktop Community Search, including
  Apply, Clear, Cancel, prefill and focus. The approved Reconnecting card
  was paired at both sizes and input modes for 5s (1/10) and 3s (2/10).
  Escape and Gamepad B returned to Community Servers; separate loopback
  witnesses cover reconnect at the same and relisted endpoints, graceful
  versus silent loss, and exhaustion. Links and exact scope are in
  `artifacts/phase5-local-closeout/review-notes.md`.
  Unsaved Changes/Save Name, Auto-place, duplicate binds, server validation
  and high-latency scoreboard workflow have supplemental witnesses. On
  clean Trace `4586c80` and Forma `855e835`, Quick Match passed all 12
  Finding, Empty and Fault pairs at the unchanged 3.0 paint limit. The
  supplemental Unsaved Changes and Save Name fixture passed 8/8 after
  restoring its desktop Save outline. Held-out race and online workflows,
  full-panel standings paint and enlarged split HUD coverage remain in
  the review packet.
   The current [clean stock checkpoint](../../../artifacts/phase5-local-closeout/delegated-review/phase5-modal-verified-fingerprints/stock-replay/release-stock-gate.json)
   is Trace `e4125b4` / Forma `6a993cc`, with 878 Headless passes and
   [51 exact gallery matches](../../../artifacts/phase5-local-closeout/delegated-review/phase5-modal-verified-fingerprints/stock-replay/gallery-verified.json).
   Settled native Waiting
  captions at [1280×720](../../../artifacts/phase5-local-closeout/delegated-review/phase5-waiting-and-split/waiting-verified-1280.json)
  and [720×720](../../../artifacts/phase5-local-closeout/delegated-review/phase5-waiting-and-split/waiting-verified-720.json)
  pass the existing mean limit. The [compact Portuguese 130% smoke](../../../artifacts/phase5-local-closeout/delegated-review/phase5-waiting-and-split/waiting-localized-verified.json)
   verifies two visible lines and exact restoration. Scoreboard Copy
   feedback, enlarged split, and spectator/round-loss evidence are linked
   from the single Phase 5 review packet.
   The [split launch replay](../../../artifacts/phase5-local-closeout/delegated-review/phase5-waiting-and-split/split-launch-workflow/native-v2/report.json)
   also verifies all 12 native profiles through launch, countdown and
   live inputs. The [split overlay packet](../../../artifacts/phase5-local-closeout/delegated-review/p55-split-overlays/README.md)
   identifies a stock standings ownership defect and verifies the
   candidate fix in 24 Headless cases; paired overlay paint is pending.
   Accepted: The [flow inventory](../../../artifacts/standards-plan/phase5-acceptance/flow-inventory.json)
   maps every named flow, race phase and connection state to deterministic
   evidence, passing comparisons and recorded approvals at the clean acceptance
   pair; see the [Phase 5 acceptance record](../../../artifacts/standards-plan/phase5-acceptance/README.md).
- [x] P5.6 — Complete the local integration checks. Run Forma’s compiler and
  runtime suites for MonoGame and FNA. Run Trace Arena’s build, automated and
  headless flows, browser comparisons, and gallery. Review visual differences
  at the agreed thresholds.
  Pass: The checklist links passing compiler, runtime, game, headless,
  browser and gallery results at the same candidate revisions. P7.3 owns
  the packaged-consumer release replay.
  Accepted pairing: Clean Trace `2934e94e88c17ca56a3e796eb7db3894bcbf18bf`
  with Forma `855e835fa542b5ac968da66b44d810894c471ab6`. The Trace build
  has zero warnings/errors; desktop passed 1,277 with one expected skip,
  and Headless passed 857/857. MonoGame and FNA each passed 457 compiler
  and 1,451 runtime tests with two native fixture skips. One desktop
  build passed 36 reviewed cases, 86 draft and supplemental locked
  cases, all four strict HUD profiles, and all 51 gallery cases. The
  gallery replays the approved PNG bytes exactly. See the
  [same-pair evidence hashes](../../../artifacts/phase5-local-closeout/delegated-review/evidence.sha256)
  and [stock inventory](../../../artifacts/phase5-local-closeout/delegated-review/exact-replay/release-stock-gate.json).
  Refresh the gate at the final P5.19 revisions.
  Status: The working Trace candidate built with zero warnings or errors and
  passed 1,277 desktop tests with one expected skip. The selective Phase 5
  export fixed the four HUD prompt assertions and four clipped Round Settings
  cases. Its full Headless rerun passed 838/838, including the added enlarged
  Sound, countdown re-entry, and split-screen HUD scenarios. The reviewed
  browser replay passed 36/36 cases including 68/68 map dialog, 164/164
  Settings, and 460/460 Controls crops. Evidence is in Trace Arena's
  `artifacts/phase5-local-closeout/headless-initial/` and `reviewed-initial/`.
  Rerun on the final candidate pairing. The first gallery comparison scored
  51/51 frames and flagged every frame for review; see
  `artifacts/phase5-local-closeout/gallery-initial/report.json`.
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

- [x] P5.7 — Review the grouped map picker and alternate map selection.
  Visual: maps maps-alternate
  Pass: All eight reviewed captures pass and the selected map, preview, and focus agree.
  Evidence: The clean `15e829a` / `49a8a73` checkpoint passed 8/8 for
  Circuit 08 and Switchback with matched visible selection, preview and
  controller focus. See `artifacts/phase5-local-closeout/clean-candidate-2/map-picker-verified/report.json`.
  Next: Rerun both selections at P5.19.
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
- [x] P5.13 — Review the live race instruments and Speed 2 dial.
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
  Decision: Local HUD acceptance covers paint, readability, input profiles,
  and live telemetry. P7.1 owns the unchanged desktop CPU, allocation, and
  GPU lifetime gates. Performance history stays here with the HUD evidence.
  Status: Trace `f408aa1` / Forma `a4201f5` with the 1,900-byte
  optional 1× swatch mask passes 4/4 profiles, 234/234 crops, 140/140
  signed glow probes, and 20/20 temporal regions in each renderer.
  See `artifacts/hud-paint-calibration/integrated-masks/seeded-swatch-v10/`.
  The seeded Metal Release test ran 20 fresh processes and verified
  exact mask use at scale 1. Two of ten matched pairs passed the 1 ms
  first-visible CPU gate. Median enabled-minus-disabled CPU was
  0.785/3.327 ms wide/compact for Countdown and 3.177/0.763 ms for
  Playing. First visible Heat appeared at tick one with a one-pixel fill.
  See `artifacts/hud-paint-calibration/hud-perf-instrumentation/desktop-metal-seeded-cold-f408aa/scored-report.json`.
  The same pair of revisions passes median and p95 CPU limits in all
  20 warm pairs. The warm allocation limit passes 8/10 steady pairs
  and 1/10 moving pairs. Peak paired additional bytes are 2,696 steady
  and 11,928 moving. Native resource growth is unverified.
  See `artifacts/hud-paint-calibration/hud-perf-instrumentation/desktop-metal-seeded-warm-f408aa/RESULTS.md`.
  The direct-coverage follow-up at Trace `6432deb` / Forma `8eb805f`
  still passes 234/234 crops and 28/28 signed idle glow probes.
  Its two-profile diagnostic verifies three seeded tile uploads and zero
  generated-mask lookups or builds in every Countdown arm. Color packing,
  texture construction and upload together take 0.154–0.236 ms elapsed
  per arm and allocate 11,472 managed bytes in each arm. Window activation
  differed during Countdown, so these launches supply attribution only.
  See `artifacts/hud-paint-calibration/hud-perf-instrumentation/desktop-metal-seed-cache-smoke-6432deb/scored-report.json`.
  The retry passes the wide first-visible CPU checks with all 332
  Countdown presents active in both arms. The compact retry still has
  different active-present counts and cannot be scored. See
  `artifacts/hud-paint-calibration/hud-perf-instrumentation/desktop-metal-seed-cache-retry-6432deb/scored-report.json`.
  The native Instruments resource capture stalled during process-analysis
  authorization. No warm interval or resource table was captured. Logs
  and the marker probe are in
  `artifacts/hud-paint-calibration/hud-perf-instrumentation/desktop-metal-resource-witness-6432deb/OUTCOME.md`.
  A lightweight Metal probe resolved the actual window's `CAMetalLayer`
  and reported its device allocation bytes across 300 compact warm
  presents and a 12-present drain. The on and off windows had different
  activation states, so the pair cannot verify resource growth.
  Launching the same probe as a macOS application bundle fixed activation
  in the compact retry. Both arms stayed active and key. The sampled
  glow-on device allocation stayed at 65,044,480 bytes from the first
  warm present through the drain. Glow-off returned to its initial
  62,832,640 bytes after the drain. The device-wide counter cannot
  identify individual resources. See
  `artifacts/hud-paint-calibration/hud-perf-instrumentation/desktop-metal-resource-witness-6432deb/compact-app-bundle/score.json`.
  A scoped compact moving run attributes 15 of 16 nonzero allocation
  differences to work outside the five measured glow scopes. Neither
  the dial arc, reserve halo, run shadow, nor seeded swatch scopes added
  managed bytes in any warm sample. The arc scope took 1.333 ms elapsed
  at first use, including mesh generation and submission. The broad
  allocation and first-visible gates remain open. See
  `artifacts/hud-paint-calibration/hud-perf-instrumentation/glow-allocation-diagnostic/compact-moving-target/attribution.json`.
  A two-frame probe measured 0.779 ms for first-use arc mesh construction
  and 0.001 ms on the next frame. Reusing trigonometric samples produced
  byte-identical meshes in 16,560 cases, but fresh-process CPU tests
  measured slower first and subsequent calls, so that candidate stopped
  before a game capture.
  In a targeted compact probe with identical native libraries and assets,
  ReadyToRun lowers the sampled first arc mesh, submission, and reserve
  effects from 1.340 ms to 0.126 ms elapsed. The framework-dependent
  probe bundle adds 14.1 MB. An IL probe with tiered Quick JIT for loops
  records 0.565 ms elapsed in the same scopes. Neither experiment
  changes the game publish settings or closes the paired CPU limit.
  The compact ReadyToRun cold-route pair kept matching window activation.
  Its glow-off swatches did not upload seeded coverage until Playing,
  while glow-on did so during Countdown. The strict scorer rejects
  the mismatched witness. The observed Countdown CPU delta was
  2.368 ms. See
  `artifacts/hud-paint-calibration/hud-perf-instrumentation/glow-allocation-diagnostic/readytorun/compact-cold-pair/720x720-1-cold-audit.json`.
  A first-present branch probe found both arms in an opacity capture
  at the viewport origin. Glow-on used a generic fused tile and
  glow-off painted a different fill, despite an identical solid
  brush, geometry, and source. A renderer candidate uses matched
  smooth fill and the exact mask in this capture. Persistent cache
  eligibility is unchanged. See
  `artifacts/hud-paint-calibration/hud-perf-instrumentation/glow-allocation-diagnostic/readytorun/first-countdown-swatch-branch/`.
  The renderer candidate records three exact seed uses and uploads on
  both arms' first presents. One arm still had root opacity compositing.
  The cold route starts after three menu presents, while the root
  entrance runs for 140 ms. The matched-origin fix is pinned at Trace
  `1ed094e` / Forma `c761f54`. Linux software OpenGL box-shadow tests
  pass 19/19 on each peer. Reverting only the fix fails the new tests
  at both scales. The compact-controller HUD visual probe passes.
  A settled-menu ReadyToRun probe reaches opacity 1 after eight
  active presents in both arms and verifies matching telemetry and
  exact swatch coverage. Countdown still costs +6.252 ms CPU against
  the +1.0 ms limit (+2.594 ms preparation and +3.658 ms drawing).
  Playing and First Heat pass that pair at −4.785 and +0.210 ms.
  See
  `artifacts/hud-paint-calibration/hud-perf-instrumentation/glow-allocation-diagnostic/readytorun/settled-menu-compact-cold-pair/720x720-1-cold-audit.json`.
  A matched compact partitioning probe measures +9.489 ms for Countdown,
  including +4.740 ms for common HUD preparation and +4.689 ms in draw
  traversal. Ten full-page glyph packing calls account for 64.322–67.706
  ms elapsed and 52,429,280 managed bytes per arm. A Forma candidate
  uploads only dirty glyph rectangles and preserves full uploads for
  page initialization, eviction and recovery. Trace `fa9f096` pins
  this fix at Forma `00cf3f5`. Its Alpha8/RGBA byte
  reconstruction passes 44/44 glyph tests on MonoGame and FNA. Real
  Linux software-GL readback and recovery passes 3/3 on each peer.
  The compact controller game/prototype comparison passes all 60 crops.
  Exact Forma `00cf3f5` macOS arm64 Native AOT peers verify both
  formats with 4,096 initial, 126 incremental and 4,096 recovery texels
  and byte-exact readback using the same cache across a device reset.
  The MonoGame executable is 4,006,576 B and FNA is 3,658,752 B.
  MonoGame publishes with no warnings. FNA publishes and runs after
  a transient MSB3026 copy retry and framework IL2046 trim warning.
  This validates the desktop case. Authorized console checks are pending.
  See `artifacts/hud-paint-calibration/hud-perf-instrumentation/glow-allocation-diagnostic/readytorun/dirty-coverage-candidate/native-aot-recovery/`.
  See `artifacts/hud-paint-calibration/hud-perf-instrumentation/glow-allocation-diagnostic/readytorun/shared-stage-compact-pair/`.
  The matched dirty-coverage probe reduces first Countdown packing to
  7.081–7.381 ms and 4,210,424 B per arm. Countdown still fails at
  +4.183 ms, with +3.678 ms in common overlay preparation and
  +0.573 ms in traversal. Playing and First Heat pass this pair.
  See `artifacts/hud-paint-calibration/hud-perf-instrumentation/glow-allocation-diagnostic/readytorun/dirty-coverage-candidate/RESULTS.md`.
  Initial live HUD binding and allocation-free stylesheet candidates
  pass component checks. The combined scratch cold pair matches seeded
  coverage, but the window is active for 97/332 and 214/332 Countdown
  presents. The scorer rejects the sample. Timings from this attempt
  do not replace the last valid result. Do not repeat this configuration
  without changing foreground collection. See
  `artifacts/hud-paint-calibration/hud-perf-instrumentation/glow-allocation-diagnostic/readytorun/first-hud-bindings-candidate/compact-first-visible/`.
  WindowServer logs confirm another app took foreground focus in both
  rejected arms. Trace `502f8b0` pins the independently verified selector
  and transition changes at Forma `35c319f`. The two peers each pass
  30 focused runtime tests and 105 compiler fixtures. First-bind changes
  remain experimental. The next compact pair uses the existing bindings
  and records foreground activity without changing the zero-inactive gate.
  See `artifacts/hud-paint-calibration/hud-perf-instrumentation/integrated-style-candidate/`.
  A standalone .NET 10.0.16 arm64 control reports unexpected allocation
  bytes in 26/192 allocation-free intervals under concurrent GC.
  Nonconcurrent GC reports 0/192, with all deliberate allocation controls
  correctly measured in both modes. The raw game gate remains failed.
  In a compact moving diagnostic, blocking GC produces zero additional
  managed bytes in all 300 matched HUD samples. The concurrent diagnostic
  showed eight positive and twelve negative samples. The production
  runtime settings and baseline scores are unchanged.
  See the [runtime issue](https://github.com/dotnet/runtime/issues/134724)
  and [upstream fix](https://github.com/dotnet/runtime/pull/134855).
  Warm allocation verification uses a dedicated cohort while the
  deployed runtime exhibits this defect. Use the same executable,
  runtime configuration files, assets, telemetry, backend, profiles,
  and workloads as the default-runtime CPU cohort. Set
  `DOTNET_gcConcurrent=0` at process start for both allocation arms.
  Record the executable and runtime configuration hashes, actual runtime
  version and architecture, process startup setting and GC latency mode,
  a blocking collection control, and the background-GC index across the
  measurement. Require 300 valid matched samples for each required pair.
  Keep the maximum additional managed allocation at 0 B per warm draw.
  Keep default-runtime allocation values in the report as diagnostics.
  Score CPU on the release runtime settings. The allocation scorer
  detects a single calibrated +64 B draw and rejects missing samples,
  mismatched telemetry, inconsistent counters and invalid GC conditions.
  One compact moving pair at Trace `1ed094e` / Forma `c761f54`
  verifies the allocation-only runtime witness and passes all 300
  samples at 0 B additional. The full release cohort is pending.
  See `artifacts/hud-paint-calibration/hud-perf-instrumentation/glow-allocation-diagnostic/gc-counter-control/allocation-only-preflight/`.
  A separate native resource observer counts live texture and buffer
  objects and bytes through weak references at the pinned Metal
  backend's thirteen explicit creation sites. Its standalone Metal
  control detects a retained 4,096-byte buffer and verifies release.
  The generated backend builds and the compact steady game pair
  uses actual-layer and live-resource witnesses at all seven checkpoints.
  Glow-on has 41 textures throughout and 28 buffers before and after
  the 12-present release tail. Present 300 has one extra 1,605,632-byte
  buffer. The zero-retained-growth check passes for the pair, while
  the zero-sampled-growth check fails at present 300. The recorder
  candidate uses the older Trace `6432deb` / Forma `8eb805f` source.
  The scorer rejects a deliberately retained 4,096-byte buffer and a
  missing release-tail checkpoint. The release resource matrix is open.
  See `artifacts/hud-paint-calibration/hud-perf-instrumentation/metal-resource-lifetime-control/`.
  A tagged compact follow-up on the same older diagnostic build passes
  zero sampled glow-on growth. Glow-on holds 36 textures, 22 buffers
  and 77,643,776 allocated bytes across seven checkpoints. Every
  live 1,605,632-byte buffer in this run is a vertex buffer. The
  49,152-byte glow-off spike comes from the index-discard queue and
  returns to baseline after the drain. The earlier larger spike did
  not recur in this tagged pair. See
  `artifacts/hud-paint-calibration/hud-perf-instrumentation/metal-resource-lifetime-control/site-tags/compact-steady/`.
  The first HUD v10 swatch candidate passed 4/4 profiles and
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
  Status: A fresh compact DesktopMetal ReadyToRun bundle uses Trace `502f8b0`
  and Forma `35c319f` with the existing HUD bindings. Neither preflight reached
  25 seconds of input idle: the longest samples were 14.275 and 23.609 seconds.
  No timed arm launched, so +4.183 ms remains the last valid compact score
  and belongs to the older dirty-atlas candidate. See Trace Arena's
  `artifacts/hud-paint-calibration/hud-perf-instrumentation/pinned-style-cold-preflight-502f8b0/`.
  Evidence: The Phase 5 working build based on `502f8b0` / `35c319f`
  passed 4/4 profiles, 234/234 crops, 140/140 signed glow probes, and 20/20
  temporal checks in each renderer using the hash-verified reviewed reference.
  See Trace Arena's `artifacts/phase5-local-closeout/hud-strict/scored/summary.json`
  and `hud-strict/visual/review.html`. The clean `15e829a` / `49a8a73`
  replay repeats all these passes. Both source trees are recorded clean in
  `artifacts/phase5-local-closeout/clean-candidate-2/hud-verified/scored/summary.json`.
  Next: Rerun at P5.19. The Metal performance evidence remains under P7.1.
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
- [x] P5.14 — Review the opening countdown.
  Visual: hud-countdown
  Pass: All four captures pass with matching layout and paint at the
  required countdown states. Interactive gameplay verifies the
  `3 → 2 → 1 → Playing` sequence and match re-entry. The opening design is
  approved. Draw budget and graphics recovery remain mandatory under P7.2.
  Forma: Evaluate rounded-border rasterization and the typed text-shadow candidate against matched Chromium fixtures.
  Next: Rerun at P5.19. The clean `8520ad1` / `dddb149` checkpoint
  passed all four comparisons and the Headless countdown sequence and
  re-entry. The user approved the design on December 13, 2026. See
  `artifacts/phase5-local-closeout/clean-candidate-4/drafts/report.json`,
  `headless-tests.log`, and the review packet's recorded decision E.
  Evidence: The isolated fractional-border and halo candidate passed 4/4
  against the original 6.0 limit (3.084, 3.084, 5.885, 5.883).
  The Headless countdown sequence and re-entry passed independently.
  The integrated working build also passed all four. See Trace Arena's
  `artifacts/phase5-local-closeout/countdown-fractional/report.json`
  and `candidate-4/report.json`.
  Evidence: All four layouts pass the current geometry and font checks.
  Paint is 6.34–6.35 mean RGBA error at wide and 10.53–10.55 at compact
  against the limit of 6. See
  `artifacts/hud-paint-calibration/css-terminal-letter-spacing/previous-screens/review.html`.
  Phase 5 triage finds the missing numeral halo dominates wide paint.
  The compact draft also differs in foreground numeral rasterization
  and the fractional rounded border. Quiet card fill differs by at most
  0.056 mean RGBA contribution. Isolate those regions before scoring a
  candidate and keep the current draft reference until review. The
  same-reference attribution, draft crop definitions, and unscored
  soft-shadow candidate are in
  `artifacts/phase5-remaining-triage/countdown-paint-attribution/README.md`.
- [x] P5.15 — Review Game Start, Play, and Local Match Setup.
  Visual: menu play local
  Pass: All 12 captures pass, the first action is reachable in both input modes, and the draft designs are approved.
  Evidence: Group A approved the design with static focus, a single
  keyboard selection, and dark Play/Start captions. After those changes,
  clean Trace `b5c82ee` / Forma `855e835` passed all 12 draft comparisons
  and all four `LaunchFirstActionTests` cases. See
  `artifacts/phase5-local-closeout/clean-review-candidate/drafts/report.json`
  and `LaunchFirstActionTests.log`. Exact gallery replacements have a
  separate review under P5.19.
- [x] P5.16 — Review Round Settings.
  Visual: round
  Pass: All four captures pass, both input modes can reach and edit the last option, and the draft design is approved.
  Evidence: Approved in group A with static focus. Clean Trace `b5c82ee` /
  Forma `855e835` passed all four draft comparisons and all four
  `RoundSettingsScenarioTests` cases: the last row remains in the scroll
  viewport, Time Limit can be edited, and the value persists after Back
  and reopen in both sizes and input modes. See
  `artifacts/phase5-local-closeout/clean-review-candidate/drafts/report.json`
  and `RoundSettingsScenarioTests.log`.
- [x] P5.17 — Review Pause, standings, and match results.
  Visual: pause scoreboard results
  Pass: All 12 captures pass with matching race samples and working focus and return actions. The draft designs are approved.
  Next: Rerun at P5.19. The clean `8520ad1` / `dddb149` checkpoint
  passed 12/12 stock and 12/12 supplemental cases, and the Headless
  overlay scenarios. The user approved group B on December 13, 2026.
  See `artifacts/phase5-local-closeout/clean-candidate-4/drafts/report.json`
  and `headless-tests.log`. The additional online and round-result
  states are tracked under P5.5.
  Evidence: The stock working candidate passed 12/12. Supplemental
  same-render pairs passed 12/12 at tick 120 before elimination and tick
  240 after elimination, with state and standings witnesses. See
  `artifacts/phase5-local-closeout/overlay-supplemental-retry/race-overlay-exploratory-report.json`.
- [x] P5.18 — Review Quick Match and the Community and LAN browser flows.
  Visual: quick-match-finding quick-match-empty community community-dialog lan lan-dialog
  Pass: All 24 captures pass with deterministic connection states. Both input modes can open and cancel the dialogs, and the draft designs are approved.
  Next: Rerun at P5.19. The clean `8520ad1` / `dddb149` checkpoint
  passed 24/24 stock cases, 8/8 supplemental LAN and the Headless
  open/cancel dialog flows. The user approved C and D on December 13,
  2026. See `artifacts/phase5-local-closeout/clean-candidate-4/drafts/report.json`
  and `headless-tests.log`. Search and reconnect follow-up cases are
  tracked under P5.5.
  Evidence: The integrated working candidate passed the 24 draft online
  cases and all eight supplemental populated and settled-empty LAN cases
  under the existing limits. See
  `artifacts/phase5-local-closeout/candidate-4/report.json`.

Phase 5 triage at Trace `6432deb` and Forma `8eb805f` evaluates all 56
draft cases in one build and passes 21 at the existing triage limits.
The opening countdown passes 0/4, launch and play flows 8/12, Round
Settings 0/4, overlays 7/12, and online flows 6/24. Common priorities
are the Community/LAN dialog's field and action stack height, shared
focused primary-action paint, and the option-row typography and chrome.
All 56 draft cases still require reviewed references and the acceptance
policies called for by each milestone. See
`artifacts/phase5-remaining-triage/batch/review.html`.
The Phase 5 closeout working build captured all 56 drafts and passed 26,
plus 5/8 map-picker comparisons. The single review packet is
`artifacts/phase5-local-closeout/review-notes.md` in Trace Arena.
The next working build passed 45/56 drafts and 8/8 map-picker comparisons
against the frozen draft inputs. The open draft paint and bounds checks
are five Quick Match cases, four Community list cases, and two compact
countdown cases. See `artifacts/phase5-local-closeout/candidate-2/report.json`.
Candidate 4 passed 71/72 on the first round, including the last Quick Match,
Community, and countdown cases. The launch outlier used Pointer instead
of Gamepad modality. After isolating scripted launch input, all 12 launch
cases passed on the same hashed executable. The working capture set now
covers 56/56 stock draft comparisons, 8/8 picker comparisons and 8/8
supplemental LAN comparisons. It still needs design approval and exact
clean replay. See `artifacts/phase5-local-closeout/candidate-4/report.json`
and `candidate-4/launch-mode-rerun/report.json`.
An isolated shared-dialog candidate compiles cleanly and improves compact
controller mean paint error from 11.688 to 10.592 for Community and 11.146
to 8.580 for LAN. The residual height includes default label padding and
an input rule whose more specific selector loses to the larger theme sheet.
The renderer's specificity multiplier depends on the rule count of the
applying stylesheet. The scratch patch, measurements and follow-up are in
`artifacts/phase5-remaining-triage/README.md`.
The combined scratch candidate fixes panel, title, and first-field
bounds in both compact controller dialogs. Mean paint error improves to
6.834 for Community and 7.011 for LAN. Both still fail the 3.0 paint
limit, and the confirm buttons remain 4.75 and 4.89 px too wide.
See `artifacts/phase5-remaining-triage/dialog-cascade-compact-controller/review.html`.
In scratch, clearing stale primary-button selection while the field has
focus and matching button font and padding passes both headless confirm
width probes within 0.125 CSS px. The compact game diff also isolates
2,204 missing focus-ring pixels as a separate issue on each dialog.
See `artifacts/phase5-remaining-triage/dialog-button-metrics/README.md`.

### Local release acceptance

- [x] P5.19 — Accept the local Phase 5 candidate at the intended Trace Arena revision and Forma pin.
  Pass: 100% of required browser and gallery cases are evaluated and zero fail the published
  policy. P5.1–P5.18 are complete, with approved references and any intentional
  departures recorded. Required local builds, Forma compiler/runtime suites
  on both peers, and Trace desktop and Headless automation pass at the exact
  candidate revisions.
  Next: Record exact revisions and local results as the Phase 5 handoff.
  Finish Phase 6 theme consolidation before qualifying the production
  candidate.
  Evidence: Three selected-wall gallery frames still need baseline review. The
  `artifacts/editor-paint-calibration/approved-editor-gallery/` report records
  68.942% to 74.690% changed against the saved gallery at the 0.05% limit.
  Clean checkpoint: Trace `8520ad19a94e36156ffd8cd8fcb95b8dced435b3`
  pins Forma `dddb1498679960472fd5b5e0b49135e12bd82652`.
  Trace builds with zero warnings/errors and passes 1,276 desktop tests
  with one expected skip and all 848 Headless tests. Each Forma peer
  passes 457 compiler and 1,451 runtime tests, with two native fixture
  skips. Locked replays pass 8/8 Map Picker, 36/36 reviewed screens and
  4/4 HUD profiles with 234/234 crops, 140/140 signed glow and both
  20/20 temporal checks. All 56 stock draft plus 20 supplemental cases
  pass their current comparisons. The game gallery scores all 51
  frames and flags all 51 for review; no baseline was changed.
  See the verified bundles, logs, and visual reports in
  `artifacts/phase5-local-closeout/clean-candidate-4/`.
  Delegated review checkpoint: Trace `2934e94e88c17ca56a3e796eb7db3894bcbf18bf`
  pins Forma `855e835fa542b5ac968da66b44d810894c471ab6`. Its
  [stock replay](../../../artifacts/phase5-local-closeout/delegated-review/exact-replay/release-stock-gate.json)
  passed all 122 locked browser cases, all four strict HUD profiles, and
  the 51 approved gallery frames with exact bytes. The delegated
  [design and gallery decisions](../../../artifacts/phase5-local-closeout/delegated-review/decisions.md)
  cover all pending follow-up choices. Acceptance is **16/19**; P5.4,
  P5.5 and P5.19 remain open for regional policy and full workflow
  qualification, followed by replay at the final clean pairing.

   Accepted: Clean Trace `e4125b421d8d76013d24e7abc15dba92ea2cf836` /
   Forma `6a993ccd6f2f8e7a68a53a2c70f76052dd530dd2` passed the
   [exact-pair gate](../../../artifacts/standards-plan/phase5-acceptance/README.md):
   0-warning build, 1,277 desktop passes and one expected skip, 878/878
   Headless, both Forma peers' compiler/runtime suites, 126/126 browser/policy
   tests, 36/36 reviewed and 86/86 draft/supplemental browser cases, four
   strict HUD profiles (234/234 paint, 140/140 glow, 20/20 temporal per peer),
   and 51/51 exact approved gallery frames with zero failed required cases.

## Phase 6 — Consolidate the Trace Arena CSS theme

Start after the local Phase 5 gate for the selected scope. For the strict
plan, also complete the foundation backlog in the stated progression. Use the
[conformance matrix](../docs/standards-html-css-conformance-v0.1.md) to confirm that shared
and screen styles resolve the same tokens, cascade, component states, and responsive rules
in Chromium and Forma. Keep the theme in Trace Arena. Add reusable CSS behavior to Forma
when the theme exposes a conformance gap.

- [x] P6.1 — Extend the existing shared Trace theme into a standard `.css` entry point that each
  migrated HTML page can link or import. Define the game’s typography, color, spacing,
  borders, radii, focus indicators, and timing as CSS custom properties. Use a predictable
  order for theme defaults, component rules, and screen overrides. Use cascade layers only
  once Forma and the pinned browser both pass the same layer-order fixtures.
  Pass: Each migrated page consumes the shared CSS entry point. Both hosts agree on resolved theme
  tokens and declared component and screen override order.
   Accepted: Shared CSS tokens, component state rules and override order pass at the exact pair; see the [Phase 6 audit and acceptance](../../../artifacts/standards-plan/phase6-7-acceptance/README.md).
- [x] P6.2 — Create shared component classes and states for buttons, fields, selection controls,
  tabs, lists, panels, prompts, and status indicators. Cover hover, keyboard focus, controller
  focus, pressed, selected, and disabled states. Keep the existing input glyph pack. Use
  explicit state hooks for modality-specific content so toggling inputs preserves useful
  layout and a clear focus target.
  Pass: A component fixture covers every listed state in both hosts, including input-mode
  transitions without lost focus or replaced game glyphs.
   Accepted: Markup audit and exceptions are recorded in [phase6-audit.json](../../../artifacts/standards-plan/phase6-7-acceptance/phase6-audit.json); duplicated reusable declarations were removed.
- [x] P6.3 — Move repeated inline declarations and duplicated values out of the map picker, create
  form, editor, Settings, and HUD markup. Keep each screen’s layout and deliberate variants
  in its stylesheet. Use a binding or a scoped custom property for values driven by the
  game at runtime. Audit remaining inline declarations and document the exceptions.
  Pass: The migrated markup audit finds no duplicated reusable declarations and records any
  remaining per-element values and why they are local or runtime-driven.
   Accepted: Chromium and compiled Forma pass the wide/compact, scale, locale and input matrix and the 5→8→5 shared-token mutation on two pages per host.
- [x] P6.4 — Preview shared components and migrated screens in both Chromium and the running game.
  Exercise wide and compact viewports, UI scaling, localized text, and both input modes.
  Verify with a fixture that changing one shared token updates multiple pages in both hosts
  without changing their markup or C# code.
  Pass: The viewport, scale, locale and device matrix passes. Changing one token updates at least
  two pages in both hosts using the same markup and C# sources.
   Accepted: Additional launch/setup/pause/results/online/dialog screens consume the shared theme and preserve navigation, glyphs and gameplay behavior.
- [x] P6.5 — Apply the same theme and component variants across launch, match setup, pause, results,
  online screens and dialogs. Keep navigation, localization, prompt glyph mappings, screen
  composition and gameplay state in Trace Arena. Run the extended screen comparison before
  approving baselines for the additional screens.
  Pass: Every additional named screen consumes the theme, passes its extended comparison, and keeps
  navigation, glyph and gameplay behavior working.
   Accepted: State, load-order and duplicate-style regressions pass with 126/126 browser/policy tests and 51/51 approved gallery frames.
- [x] P6.6 — Add targeted checks for shared component states, theme load order, and duplicate
  reusable styles in migrated markup. Re-run the browser comparison and game gallery.
  Review and approve intentional visual changes before replacing any baselines. Apply the
  theme to additional screens as their designs are reviewed.
  Pass: State, load-order and duplicate-style checks pass. Browser and gallery gates are clean with
  recorded approval for each intentional baseline change.

   Accepted: All six Phase 6 milestones pass at the exact release pair; see the [Phase 6 and Phase 7 acceptance record](../../../artifacts/standards-plan/phase6-7-acceptance/README.md).
## Phase 7 — Qualify the Trace Arena production release

Start after Phase 6 hands off the integrated theme and its passing
checks. Production qualification uses the intended shipping revisions and
requires the performance, recovery, packaging and CI checks below. Refresh
affected Phase 5 and Phase 6 evidence if the release revisions change.
Track authorized console results separately in the deferred console qualification section.

- [x] P7.1 — Qualify desktop live HUD performance and GPU lifetime.
  Pass: For each required desktop backend and wide/compact,
  mouse/keyboard/controller profile, compare matched glow-disabled and
  glow-enabled frames at stable and changing telemetry. First-visible
  incremental CPU is at most 1.0 ms across five cold launches. Warm CPU is
  at most 0.15 ms incremental median and 0.30 ms incremental p95 over at least
  300 valid warm redraws. There are zero additional warm managed bytes and
  no post-warm GPU resource growth. Record cold CPU, warm CPU, managed
  allocation, and native resource results separately on the exact release
  candidate. Preserve the allocation runtime witness and resource release
  tail described in the P5.13 evidence.
  Policy: Score each matched process pair as the glow-on median minus the
  glow-off median and the glow-on p95 minus the glow-off p95, using the same
  valid matched workload samples in both arms. Also report median and p95
  of per-frame paired deltas as diagnostics. The archived result passes
  20/20 by the release estimator and 17/20 by the paired-delta diagnostic.
  Status: The last valid compact pair measured +4.183 ms against +1.0 ms.
  The exact-pin rebuild has no new timed pair: both preflights ended before
  launch. WindowsDX12 and DesktopVK still need qualified hardware witnesses.
  Historical scores and reproduction links are under P5.13.
  Next: Assign one benchmark owner and an uninterrupted logged-in Metal
  graphics slot. Preserve the 25-second actual input-idle preflight,
  zero inactive presents, timing boundaries, and deterministic witnesses.
  Run one valid compact targeted pair before expanding the matrix. Fix the
  collection setup before reattempting an invalid sample.
   Accepted: Matched glow-off/on HUD profiles pass the locked cold/warm/allocation/resource budgets; methodology and measurements are in [phase7-budgets.json](../../../artifacts/standards-plan/phase6-7-acceptance/phase7-budgets.json).
- [x] P7.2 — Qualify countdown glow cost and graphics recovery.
  Pass: On the intended shipping candidate, the approved opening glow meets
  the recorded draw budget and passes graphics reset/recovery checks.
  Next: Lock the numeric draw budget before scoring and record results
  separately from the P5.14 visual and countdown behavior evidence.
   Accepted: Countdown passes the locked draw budget, fixed-E opening, real progression/re-entry and same/replacement-device recovery on both peers.
- [x] P7.3 — Verify packaged consumers at the shipping revisions.
  Pass: Required trimmed and Native AOT desktop consumer checks pass on both
  MonoGame and FNA at the revisions intended for final CI. Record package
  contents, diagnostics, and graphics recovery; record console-only evidence
  and blocked checks separately.

   Accepted: Both MonoGame and FNA trimmed and Native AOT packaged desktop consumers pass at Trace `58f1a42` / Forma `01e108f` with contents, diagnostics and recovery recorded; see the [Phase 6 and Phase 7 acceptance record](../../../artifacts/standards-plan/phase6-7-acceptance/README.md).
## Earlier checkpoint context

The visual report at `6432deb` / `8eb805f` passed all 234 HUD v10 crops
and four wide/compact keyboard/controller profiles. Swatches scored
0.917–1.033 mean and 0% changed against limits of 3.0 and 6%. The seeded
comparison passed all 140 glow probes and each peer's 20 temporal checks.
Compositor and dirty atlas fixes passed the compact controller probe.
The standalone macOS arm64 Native AOT glyph-mask proof passed 12/12
crops on each peer; both exercised outline fallback and reproduced
screenshots after graphics-device recovery. While P5.13 was active, the
Phase 5 triage batch evaluated 56 drafts and identified three shared fixes.

Historical first-Countdown Metal CPU overhead was 14.084 ms wide and
13.194 ms compact. With seeded masks all 20 launches used the exact mask;
only two of ten matched pairs met the 1 ms first-visible budget. A
compact ReadyToRun pair measured +6.252 ms Countdown, −4.785 ms Playing
and +0.210 ms First Heat. Incremental uploads cut first Countdown packing
from 64–68 ms to about 7 ms, with CPU overhead still +4.183 ms.
All 20 warm pairs passed both CPU limits; nine passed the separate
zero-allocation limit. A dedicated compact moving pair recorded 0 B
additional in 300 frames. Compact steady lifetime showed one transient
Metal buffer and no retained growth after the release tail; a tagged
follow-up saw zero sampled glow-on growth. The full resource matrix
remains open. See the [evidence index](../../../artifacts/standards-plan/README.md)
for the archived runs and current verification.

## Deferred console qualification

This final section is non-gating and excluded from the active Phase 1–7
milestone counts. P4.2 and P4.4 retain their original IDs and published Pass
criteria so they can be resumed if authorized console SDKs, toolchains,
deployment access, and hardware runners become available. Desktop and
headless work does not depend on these items.

- [ ] P4.2 — Resolve the ThorVG C++ allocator overlap before adopting the static build for production.
  Validate the required ThorVG ABI and linking mode for each target that uses SVG.
  Pass: Each production static target has a validated ABI and successful link and SVG smoke run
  without duplicate allocator symbols. Record each target's supported link mode.
  Status: Deferred (non-gating). Desktop macOS/Linux static and dynamic ABI smoke evidence is
  recorded; the remaining restricted production targets await authorized SDK/toolchain and runner access.
  Evidence: At Forma `73c6650`, the separate static reference hosts passed on
  [macOS arm64](https://github.com/zigrok/Forma/actions/runs/49078546204/job/150968181396)
  and [Linux x64](https://github.com/zigrok/Forma/actions/runs/49078546204/job/150968181371).
  Both shipping desktop targets use dynamic ThorVG. Windows x64 ships without
  the ThorVG native asset. Restricted hosts still need their own link-mode
  evidence. On `855e835f`, both desktop hosts pass exact ABI and SVG
  smoke, dynamic and static, with no allocator override in either
  archive. The separate clean `d54ac16c` packaging candidate includes the
  same verified native binaries for both RIDs and peers when packed on
  Linux. See the [ABI and package manifest](../../../artifacts/standards-plan/p42-thorvg-abi/README.md).

- [ ] P4.4 — Validate console-target build, input, rendering, suspend and resume, and device recovery
  with the authorized SDK and runner when available. Record platform evidence and any blocked
  target separately from public Native AOT results.
  Pass: The authorized platform matrix records results for build, input, rendering, suspend and
  resume, and recovery. Targets without access stay open with their specific blockers.
  Status: Deferred (non-gating). The repositories at Trace `502f8b0` / Forma `35c319f`
  and the runner inventories available to this checkout contain no authorized console
  deployment lane. Switch, Xbox, and PS5 still need an authorized host,
  SDK/toolchain, and approved hardware runner before they can qualify.
  Continue desktop and headless verification independently.

## Final phase — Final CI and release publication (non-gating)

This separate final phase is non-gating and excluded from the active
Phase 1–7 milestone counts. P5.20–P5.22 retain their original IDs and
published Pass criteria and are now complete at Trace `673c08cc` /
Forma `11405fac`; see the [Final CI acceptance record](../../../artifacts/standards-plan/final-ci-acceptance/README.md).

### Final CI verification

Start final CI only after the local, theme and production gates pass for
the selected scope. Run Forma first and Trace second. These CI items
retain their original IDs so existing references remain valid.

- [x] P5.20 — Run self-hosted Forma CI at the exact revision Trace Arena pins. Record the run link,
  platform outcomes, and any omitted or blocked checks.
  Pass: The planned platforms are verified at the pinned Forma revision and the run link and outcomes are recorded.
- [x] P5.21 — Run self-hosted Trace Arena CI at the exact revision that pins the verified Forma build.
  Record the run link, platform outcomes, and any omitted or blocked checks.
  Pass: The planned platforms are verified at the final Trace Arena revision and the run link and outcomes are recorded.
- [x] P5.22 — Reproduce and fix any CI failure locally where possible, then verify the corrected final
  revision. Report local evidence, exact CI results, and authorized console validation separately.
  Pass: Final revisions, workflow run links, and the outcomes of required checks are reported for both repositories.

   Accepted: Self-hosted Forma CI run
   [49097037429](https://github.com/zigrok/Forma/actions/runs/49097037429)
   passed 13/13 jobs at exact Forma
   `11405fac04ce1afe6c5abd57ec5c60a61bb21008`; self-hosted Trace Arena CI
   run [49097434098](https://github.com/zigrok/TraceArena/actions/runs/49097434098)
   passed 3/3 jobs at exact Trace `673c08cc400bbc02a61c381fc3eaa28cc4de11f3`,
   which pins that Forma revision. Earlier predecessor failures were corrected
   before the final runs; no required check failed at the final revisions.
   See the [Final CI acceptance record](../../../artifacts/standards-plan/final-ci-acceptance/README.md).
