// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Microsoft.Xna.Framework;

namespace Forma.Stories;

/// <summary>A named, repeatable example of a Forma component.</summary>
public sealed record Story(string Id, string Group, string Name, Func<StoryPreview> Create);

/// <summary>The controls and callbacks owned by one mounted instance of a story.</summary>
public sealed record StoryPreview(
    Control View,
    Control? Controls = null,
    Action? OnMount = null,
    Action? OnUnmount = null,
    Action<GameTime>? Update = null,
    bool FillHeight = false);
