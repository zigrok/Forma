# Touch input

Use one `TouchPointer` per UI context on its update thread. In native touch
callbacks pass a stable numeric finger ID to `Begin`, `Move` and `End`.
Call `Move` with the final coordinates immediately before `End`. Pass
`Cancel(id)` for an interrupted contact. Call `Cancel()` on focus loss,
rotation or a scene change to clear pending taps before the next frame.

```csharp
var pixels = TouchPointer.ToPixels(localPoint, surfaceSize, drawableSize);
pointer.Begin(contactId, pixels);
// On every game update, including frames without input
context.Update(gameTime, pointer.Sample(context), keyboard);
```

Use the local input surface size in the same units as the contact position.
The drawable size is the physical back buffer in pixels. For a full-screen
surface include safe areas in both dimensions. For an inset viewport, map
into that viewport and add its pixel origin once. UIContext applies its own
DisplayScale. Do not supply a synthesized mouse for the same tap.

The first finger owns the pointer through release. Native buttons can handle
other fingers independently. Press and release are queued even between
updates. Motion is coalesced. Set MovementThreshold in drawable pixels for
finger jitter. A scrolling ancestor cancels button activation when its
drag threshold is crossed. Sliders, scroll bars and text edits retain their drag.
