---
title: Run a compiled HTML and CSS view
description: Run a native Forma view with linked CSS, typed bindings, and controller-aware layout.
---

# Run a compiled HTML and CSS view

The **Responsive Instrument Panel** in Forma Catalog demonstrates a native view with sliders,
a meter, and a readout. Move either slider to see model values update the view. Use the
width and input profile controls to see the layout and hints change.

```sh
make catalog-monogame CATALOG_ARGS='-- --story "Responsive Instrument Panel"'
make catalog-fna CATALOG_ARGS='-- --story "Responsive Instrument Panel"'
```

## Use the same setup in a game

1. Use the build package for the game's runtime, `Forma.Html.Build.MonoGame` or
   `Forma.Html.Build.FNA`. Keep its version aligned with the core package. The Catalog source
   uses the same build targets through a project reference.
2. Declare each HTML view as a `FormaWebView`. Put linked stylesheets inside the project.
3. Give the root a `data-class` for its C# view and a `data-type` for typed binding expressions.
   Set the view's `DataContext` and call `ViewLoader.Load(this)` in its constructor.
4. Attach that view to the game's `UIContext`. Forward viewport, input, update, and draw through
   the same host used for a [C# view](csharp-first-ui.md).

```xml
<ItemGroup>
  <PackageReference Include="Forma.MonoGame" Version="$(FormaVersion)" />
  <PackageReference Include="Forma.Html.Build.MonoGame" Version="$(FormaVersion)" PrivateAssets="All" />
  <FormaWebView Include="UI/Views/*.html" />
</ItemGroup>
```

The [Catalog view](https://github.com/zigrok/Forma/blob/main/samples/Forma.Catalog/InstrumentPanelStoryView.html)
uses `data-bind-value="Level;mode=TwoWay"` on a slider and a one-way `data-bind-text` binding on
the readout. The [code-behind](https://github.com/zigrok/Forma/blob/main/samples/Forma.Catalog/InstrumentPanelStoryView.cs)
sets the data context, raises change notifications, and handles named button events. The
[stylesheet](https://github.com/zigrok/Forma/blob/main/samples/Forma.Catalog/instrument-panel.css)
defines the pointer and gamepad styles.

## Validate the source

Install the HTML and CSS tool in your .NET tool manifest:

```sh
dotnet tool install Forma.Html.Tool --version 0.1.0-alpha.2
dotnet tool run forma-html validate --project-web-views MyGame.csproj
```

From a Forma source checkout, validate the Catalog's evaluated `FormaWebView` items and local
stylesheet links. Then build the project to check typed bindings and event handlers.

```sh
dotnet run --project tools/Forma.Html.Tool -- validate --project-web-views samples/Forma.Catalog/Forma.Catalog.csproj
```

For FNA, use the matching `Forma.FNA` and `Forma.Html.Build.FNA` packages.
The compiler processes HTML and linked CSS at build time. Forma lays out and renders the controls in the
game. Check the [supported subset](../html-css-support-matrix.md) before using a browser feature,
and see [HTML and CSS authoring](../html-css-dialect.md) for templates, styles, and Debug hot reload.
