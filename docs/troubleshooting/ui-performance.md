# Investigate UI frame spikes

Reproduce the hitch in the normal game window with its background and input
active. Record the backend, window size, UI scale, and target frame rate.
Capture the first visit, repeated visits, and the whole way back to gameplay.
Try both keyboard or controller navigation and mouse interaction.

## Measure the frame first

Start with your game’s frame timer or platform profiler. Record elapsed time
between rendered frames, host update time, and host draw time. If you own the
calls into Forma, time its update and draw separately as well. Label each
transition or input step so you can line it up with the frame samples. At 60 FPS,
one frame has about 16.7 ms. Look at the longest frame and how often the replay
exceeds the budget.

| Pattern | Where to look |
| --- | --- |
| First open is slow | Look at view construction, control attachment, first layout, and assets loaded on demand. |
| Back or Resume is slow | Look at control removal, synchronous settings writes, and work deferred until leaving the screen. |
| Focus or scrolling is slow | Check whether navigation replaces the item source or repeatedly invalidates style and layout. |
| Draw time rises when opening a panel | In a profiler or graphics capture, check for extra render passes from nested rounded clips. Keep clipping wherever children can reach the edge. |
| A corner looks jagged | Compare the live control at different UI scales. Use a component story to isolate the same theme and state. |

An update or draw timer measures CPU work in the timed section. Use the GPU
profiler for your backend to investigate GPU execution. Keep the reproduction
and tool settings the same when comparing runs.

## Record Forma work alongside the host frame

Enable `FrameDiagnosticsEnabled` on the context under investigation. Call
`TakeFrameDiagnostics()` after each rendered frame and store the value with
the host’s timing sample. Reading resets that context’s counters. Multiple
updates and draws since the last sample accumulate. Work such as attaching a
dialog between update and draw belongs to the same interval. For multiple
contexts, take one snapshot per context at the same host boundary.

Timings are inclusive. Layout and path clips can occur inside Draw, and an
attachment callback can start another attachment or style evaluation. Use
counts and timings to identify the largest changes at an event. Adding the
columns together would count some work twice. Path-clip timings include
capturing and submitting the clipped subtree on the CPU.

For custom vector drawing, compare `PathFillTessellations` and
`PathStrokeTessellations` between the first and later frames. Call
`DrawingPath.Freeze()` when the path commands are finished and reuse that
path. Forma can retain small meshes for repeated transforms and stroke
styles. Brush and clip changes use the current paint state. Keep paths
mutable when their commands need to change between draws.

When a canvas paints many adjacent solid shapes, use
`DrawingContext.BatchVectorDraws()` around that drawing code. It combines
solid triangle submissions and preserves the drawing order through fills,
text, and images. Compare `SolidTriangleSubmissions` and the rendered pixels
before and after batching.

Run an example and open and close its dialog a few times.

```sh
dotnet run --project samples/Forma.QuickStart.FNA -- --dialog-workflow --frame-diagnostics
```

Use `samples/Forma.QuickStart.MonoGame` for the MonoGame host. Add
`--frames 4` for a bounded startup capture. The sample prints the first
frame and frames that arrange, attach or detach controls. Compare the first
dialog open with a repeated open. A spike with many attachments points to
tree construction or mounting. A layout spike with stable attachment counts
points to rearrangement of retained controls. A draw spike with stable
layout counts is a reason to inspect path clips and GPU work. Disable
instrumentation when the recording ends.

Use a [virtualizing panel](../reference/controls/collections.md) inside a scroll
viewport when a list can contain many rows. It realizes the visible item
templates plus a configurable buffer. Measure first open and fast scrolling
with representative item templates, since rendering and layout cost still
depend on what each item contains.

## Verify the full interaction

If the screen retains a control tree between visits, verify that the hidden view
no longer receives input, that focus returns to the right place, and that the
final departure from the menu stays responsive. Replay the same sequence after
the change. Component stories can confirm that hover, focus, disabled states,
and rounded edges still render the same way.

For agent-assisted UI work, install the upstream `forma-ui` skill with
`forma-xaml agent install` and use the
[agent design guide](../agent-design-guide.md) for visual verification.
