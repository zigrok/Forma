// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Reflection.PortableExecutable;
using Forma;
using Forma.Stories;
using Microsoft.Xna.Framework;

using (var image = new PEReader(File.OpenRead(typeof(StoryBrowserView).Assembly.Location)))
{
    var entry = image.ReadDebugDirectory().Single(item => item.Type == DebugDirectoryEntryType.CodeView);
    if (image.ReadCodeViewDebugDirectoryData(entry).Path != "Forma.Stories.pdb")
        throw new InvalidOperationException("The packaged browser must reference its PDB by file name only.");
}

using var ui = new UIContext { ViewportSize = new Vector2(1000, 640), FrameDiagnosticsEnabled = true };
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

var work = ui.TakeFrameDiagnostics();
if (work.Update.Count != 1 || work.Layout.Count == 0 || work.Attachment.Count == 0 || work.Detachment.Count == 0)
    throw new InvalidOperationException($"The packaged Forma diagnostics did not record the hosted preview. {work}");

Console.WriteLine("Packaged Forma Stories lifecycle and UI diagnostics passed.");
