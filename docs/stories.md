# Forma Stories

Forma Stories hosts isolated previews of the controls used by your application.
Put your story definitions and fixture data in a development executable that
uses the same Forma controls, theme and fonts as the application.

Reference `Forma.Stories.MonoGame` in a MonoGame host or `Forma.Stories.FNA` in an
FNA host. Use the same version as your Forma runtime package. The development
host supplies its graphics runtime, `UIContext`, theme, text renderer and input.
The Stories package contains the compiled browser view. The host can use C#,
compiled HTML/CSS, or compiled XAML for story content.

```csharp
using Forma;
using Forma.Stories;

var browser = new StoryBrowserView();
browser.SetStories([
    new Story("button.ready", "Buttons", "Ready", () =>
    {
        var button = new Button { Text = "Ready" };
        button.Pressed += (_, _) => button.Text = "Confirmed";
        return new StoryPreview(button);
    }),
]);
ui.Add(browser);
```

Give the browser the available viewport size and route updates and drawing
through your usual UI host. Use stable, unique IDs for selection and automation.
Each factory creates fresh controls and sample state. For previews subscribed
to services outside the mounted tree, pair setup with teardown through
`StoryPreview.OnMount` and `OnUnmount`. Press **Reset story** to recreate a
preview. Register your application’s real component views and pass sample
values through their public APIs.

Forma Catalog is the built-in host. In a source checkout, use
`make catalog-monogame` or `make catalog-fna`. Both commands open the searchable
browser with the same demos, editable Properties panel and reference links.
Debug builds keep the active demo's source hot reload and show compile
diagnostics above the browser.

Existing capture commands still select a demo by its name, such as
`make catalog-fna CATALOG_ARGS='-- --story "Responsive Instrument Panel" --story-profile controller --screenshot instrument.png --frames 3'`.
Use `--story-inventory` for the stable IDs, names and source paths. The former
`--story "Forma Stories"` shortcut now selects the Canvas demo in the main
browser. Trace Arena uses the same library behind its separate
`make run-components-presentation` command.

Forma’s release workflow builds both runtime peers from
`scripts/release-packages.json` and runs the standalone packaged Stories
consumer. Keep the package reference in your development host to exclude the
browser and sample data from the shipping application.

The API reference covers <xref:Forma.Stories.Story>, <xref:Forma.Stories.StoryPreview>,
and <xref:Forma.Stories.StoryBrowserView>. The scale and language selectors call
the host by index so it can apply the same settings as the game.
