# File dialog in HTML and CSS

Use `<f-file-dialog>` for file selection in a Forma HTML view. The control provides
open and save modes, the directory list, file filtering, and a draggable scrollbar.
On narrow surfaces, the path field moves to its own row and the shortcuts sidebar
collapses to leave room for the file list.

```html
<f-file-dialog id="OpenProject" class="project-file-picker" hidden></f-file-dialog>
```

```css
f-file-dialog.project-file-picker {
  font-size: 16px;
  -f-TitleFontSize: 22;
  -f-DialogInset: 16;
  -f-ControlGap: 8;
  -f-ControlHeight: 36;
  -f-ButtonHeight: 38;
  -f-PanelCornerRadius: 12;
  -f-ControlCornerRadius: 7;
  -f-BackgroundColor: resource(picker-panel.color);
  -f-BorderColor: resource(picker-line.color);
  -f-ControlBackgroundColor: resource(picker-field.color);
  -f-ControlBorderColor: resource(picker-line.color);
  -f-ControlActiveColor: resource(picker-hover.color);
  -f-EntriesBackgroundColor: resource(picker-field.color);
  -f-EntriesBorderColor: resource(picker-line.color);
  -f-EntrySelectionColor: resource(picker-selection.color);
  -f-EntryFocusColor: resource(picker-focus.color);
}
```

Define the referenced colors in the app theme. `SidebarWidth` controls the width
of Favorites and Recent when there is space for both the sidebar and the file list.

Set `FileMode`, filters, and an optional `FileSystem` in the host. Attach the
control before calling `PopupAt` so Forma can own modal input and restore focus
when the dialog closes. Handle `FileSelected` to read or write the chosen file.
