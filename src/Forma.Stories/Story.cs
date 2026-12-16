// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Microsoft.Xna.Framework;

namespace Forma.Stories;

/// <summary>A named, repeatable example of a Forma component.</summary>
/// <param name="Id">A stable ID that is unique in the browser.</param>
/// <param name="Group">The heading under which the browser lists this story.</param>
/// <param name="Name">The story name displayed in navigation and search.</param>
/// <param name="Create">Creates fresh controls and fixture state for each mount or reset.</param>
public sealed record Story(string Id, string Group, string Name, Func<StoryPreview> Create);

/// <summary>The controls and callbacks owned by one mounted instance of a story.</summary>
/// <param name="View">The root control of the story preview.</param>
/// <param name="Controls">Optional controls shown in the separate properties panel.</param>
/// <param name="OnMount">Optional setup called once the preview is attached.</param>
/// <param name="OnUnmount">Optional teardown for a mounted preview, such as unsubscribing from host services.</param>
/// <param name="Update">Optional per-update callback while the browser presents the preview.</param>
/// <param name="FillHeight">Whether the preview should stretch to fill the available height.</param>
public sealed record StoryPreview(
    Control View,
    Control? Controls = null,
    Action? OnMount = null,
    Action? OnUnmount = null,
    Action<GameTime>? Update = null,
    bool FillHeight = false);
