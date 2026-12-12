# A design system in `.fcss`

A web design system such as Bootstrap is one stylesheet with tokens, components and utility classes that every page links.
Forma's dialect has the same shape: a shared `.fcss` file linked from your views. It is not Bootstrap compatible (the dialect rejects
`em`, `%`, `calc()`, `box-shadow`, gradients, `position`, floats and pseudo-elements), so a Forma design system is written in the
dialect. This page is the starting point.

The complete sheet is [`docs/examples/design-system.fcss`](examples/design-system.fcss); a test converts it and styles a component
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

Colors become a brush and a `Color`, numbers become `Single` resources. Change the token and every control styled with
`var(--accent)` updates live. Define them once in the sheet; views never repeat a color or spacing literal, and a lint rejects raw
literals in `.fhtml` views.

## Components

| Class | What it styles |
| --- | --- |
| `label.text`, `label.text-muted`, `label.title` | text colors and the title size and weight |
| `f-border.card`, `f-border.card-raised` | a bordered, padded surface |
| `button.btn`, `button.btn-primary` | minimum size, rest/hover weight, disabled opacity |
| `f-hbox.gap-1` ... `f-vbox.gap-4` | spacing utilities: `gap` on a row or column container |

```html
<link rel="stylesheet" href="design-system.fcss">
<div style="display: flex; flex-direction: column" class="gap-3">
  <f-border class="card"><span class="title">Settings</span></f-border>
  <button class="btn btn-primary" onclick="OnSave">Save</button>
</div>
```

Note the utility classes are written for the flex containers the converter produces (`f-hbox` and `f-vbox` select the generated
`HBoxContainer` and `VBoxContainer`).

## Extending it

- Add a class rule per component state (`:hover`, `:active`, `:disabled`, `:focus`, `:checked`).
- Put input-dependent rules in `@media (input-modality: pointer|keyboard|gamepad|touch)`.
- Anything the dialect cannot express (control templates, `>>` template-child selectors) stays XAML next to the sheet, reached with
  `-f-Template: {StaticResource Key}` and `resource(Key)`; Trace Arena's theme (`theme.fcss` plus the XAML kept in
  `TraceRootView.fhtml`) is a worked example.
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
