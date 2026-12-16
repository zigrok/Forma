---
title: Migrate to separate authoring packages
description: Update an existing Forma project to the HTML and CSS or XAML toolchain.
---

# Migrate to separate authoring packages

Choose the column that matches your authored views, with the same version and runtime suffix
as your existing core package.

| Project setting | HTML and CSS | XAML |
| --- | --- | --- |
| Build reference with `PrivateAssets="All"` | `Forma.Html.Build.MonoGame` or `Forma.Html.Build.FNA` | `Forma.Xaml.Build.MonoGame` or `Forma.Xaml.Build.FNA` |
| Sources | `FormaWebView` items with linked stylesheets | Implicit `.xaml` files or explicit `FormaXaml` items |
| Debug hot reload | `Forma.Html.HotReload.MonoGame` or `Forma.Html.HotReload.FNA` | `Forma.Xaml.HotReload.MonoGame` or `Forma.Xaml.HotReload.FNA` |
| Validation and previews | `forma-html validate` and `forma-html preview` | `forma-xaml validate` and `forma-xaml preview` |

## Update code-behind

Rebuild your existing compiled views against the new runtime. Change constructors to call
`ViewLoader.Load(this)` from `Forma`, and use `FindName<T>(name)` on a view to retrieve a named
control. Namespace references for `NameScope`, `ResourceDictionary`, `ThemeResources`,
`Localization`, `StyleQuery`, and `StyleInspector` now resolve from `Forma`. The shared binding,
style, animation, resource, and template types also live in `Forma`. Replace
`XamlAttachment` and `IXamlUpdateParticipant` with `ViewAttachment` and
`IViewUpdateParticipant`. Use `ViewProperty<T>` and `ViewValues` in place of
`XamlProperty<T>` and `XamlValues`. The original loader still forwards to the shared registry.

HTML projects that enabled `FormaXamlHotReload` can use `FormaHtmlHotReload` for the Debug
source copy. Register your authored HTML path with `HtmlHotReloadService`. A code-behind
view supplies its factory as the last argument to `Register`.

## Build projects that use both formats

Add both private build references for the same runtime. Give each compiled root a distinct
code-behind type. The build injects compiled views from both formats in a single pass.

Rebuild in Release after migration to verify typed bindings and handler signatures. For a
source-only check, run `forma-html validate --project-web-views MyGame.csproj` or
`forma-xaml validate UI/`.

## Continue with an example

- [Build a view with HTML and CSS](html-first-ui.md)
- [Build a view with XAML](xaml-first-ui.md)
