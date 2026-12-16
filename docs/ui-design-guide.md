# Designing and verifying UI

Define shared color, spacing, typography, and motion values in the theme. Use component templates for buttons, fields, and selection controls so screens share their visual states.

| Pattern | What to verify |
| --- | --- |
| Menu or settings screen | Focus reaches every action with keyboard and gamepad. The selected control stays visible and is distinguishable from hover. |
| Scrollable list | Selection stays visible while the viewport moves. Realized rows retain their names, actions, and selected state. |
| Dialog | Focus stays inside until dismissal and returns to the control that opened it. The form and actions fit at the supported UI scales. |
| Localized text | Long translations, fallback fonts, and right-to-left content still fit. Use the application's localized strings in captures. |

Run `forma-html validate --project-web-views <project>` to check HTML views and stylesheets. Use `forma-html preview <view.html> -o preview.png` for an individual view, then open it in the application to verify live input and layout. See the [HTML and CSS authoring guide](html-css-dialect.md) for the supported syntax.

Use [the style inspector](styling-and-themes.md) to check why a rule won. Inspect template parts through explicit part selectors. Resource keys, classes, control state, and input modality can all affect the final style.

Capture the changed view at its supported sizes. Include pointer, keyboard, and gamepad states when the view exposes them, plus light or dark themes where available. Compare against the last approved capture and review any intended baseline changes alongside the code.
