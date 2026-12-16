# A design system in CSS

A web design system such as Bootstrap is one stylesheet with tokens, components and utility classes that every page links.
Forma uses a shared CSS file linked from your views. The [support matrix](html-css-support-matrix.md)
lists the supported properties, units, and selectors. Use those spellings when writing reusable styles.

The complete sheet is [`docs/examples/design-system.css`](examples/design-system.css); a test converts it and styles a component
view with it, so it stays valid.

## Tokens

```css
:root {
  --surface: #14213D;
  --accent: #47E4FF;
  --text: #E0F8FF;
  --space-2: 8px;
}
```

Colors become a brush and a `Color`, and numbers become `Single` resources.
Define tokens once in the shared sheet and use the same names in your HTML
views. Changing the accent updates every control that uses `var(--accent)`.

## Components

| Class | What it styles |
| --- | --- |
| `label.text`, `label.text-muted`, `label.title` | text colors and the title size and weight |
| `f-border.card`, `f-border.card-raised` | a bordered, padded surface |
| `button.btn`, `button.btn-primary` | minimum size, rest/hover weight, disabled opacity |
| `.row.gap-1` through `.stack.gap-4` | spacing utilities for rows and vertical stacks |

```html
<link rel="stylesheet" href="design-system.css">
<div class="stack gap-3">
  <f-border class="card"><span class="title">Settings</span></f-border>
  <button class="btn btn-primary" data-on-click="OnSave">Save</button>
</div>
```

Use `stack` for a vertical flex container or `row` for a horizontal one, then choose a gap from the shared spacing tokens.

## Extending it

- Add a class rule per component state (`:hover`, `:active`, `:disabled`, `:focus`, `:checked`).
- Put input-dependent rules in `@media (input-modality: pointer|keyboard|gamepad|touch)`.
- Declare templates with `<template for="button" id="...">` and style named parts with `::part(name)`. Refer to shared
  XAML resources with `resource(Key)` where a component needs a typed resource.
- Check the result with the gallery, the style inspector and the design lints described in the
  [agent design guide](agent-design-guide.md).

## Responsive instruments and variants

The Catalog's **Responsive Instrument Panel** has generic adjustable sample data.
Resize its preview, change the level, or switch between pointer and controller
prompts. To capture a profile, run:

```sh
dotnet run --project samples/Forma.Catalog.MonoGame -- \
  --story "Responsive Instrument Panel" --story-profile controller \
  --frames 3 --screenshot instrument.png
```

The available profiles are `compact`, `wide`, and `controller`. Each sets the
sample level, preview width, and input modality.

An `f-overlay` resolves inline percentage sizes against its arranged content
rectangle after safe insets and margins. Its direct children accept plain
percentages, `min(90%, 640px)`, and `clamp(240px, 90%, 640px)`. Intrinsic minimums
and declared bounds constrain the result, and the available rectangle caps it.
Relative sizes do not add an intrinsic minimum on their own. Set `f:WideAt` to
expose the compact or wide container state as `data-width-profile`.

Use a shared button template with named parts and style its variants through
classes or `data-variant` selectors. Keep the same focus and disabled states for
each variant. Input-modality rules can replace a prompt inside a reserved slot
without moving surrounding controls.

Use `f-path`, `f-line`, or `f-ellipse` for retained vector shapes. Their Forma
properties can be set or bound from markup. For semicircular readings,
`f-radial-meter` binds its range and value. The needle rotates around a fixed
pivot and the progress arc reuses cached geometry.
