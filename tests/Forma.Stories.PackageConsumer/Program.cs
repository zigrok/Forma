// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma;
using Forma.Stories;
using Microsoft.Xna.Framework;

using var ui = new UIContext { ViewportSize = new Vector2(1000, 640) };
var browser = new StoryBrowserView { Size = ui.ViewportSize };
var mounted = 0;
var unmounted = 0;
browser.SetStories([
    new Story("counter.ready", "Controls", "Ready", () => new StoryPreview(
        new Label { Text = "Packaged preview" },
        OnMount: () => mounted++,
        OnUnmount: () => unmounted++)),
]);
ui.Add(browser);
ui.Update(new GameTime(), default, default);
if (!AccessibilityTree.Capture(ui).ToText().Contains("Packaged preview", StringComparison.Ordinal))
    throw new InvalidOperationException("The compiled preview was not exposed in the accessibility tree.");

browser.Reset();
if (browser.SelectedStoryId != "counter.ready" || mounted != 2 || unmounted != 1)
    throw new InvalidOperationException("The packaged browser did not mount and reset its compiled preview.");

ui.Remove(browser);
if (unmounted != 2)
    throw new InvalidOperationException("Removing the packaged browser did not unmount the preview.");

Console.WriteLine("Packaged Forma Stories lifecycle passed.");
