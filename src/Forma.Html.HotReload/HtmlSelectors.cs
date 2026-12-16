// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Diagnostics.CodeAnalysis;
using Forma.Html.Compiler;

namespace Forma.Html;

/// <summary>Translates authoring selectors for use with runtime style inspection.</summary>
public static class HtmlSelectors
{
    /// <summary>Converts a supported CSS selector into the selector used by runtime style inspection.</summary>
    public static bool TryLower(string selector, [NotNullWhen(true)] out string? lowered, out string? error) =>
        FormaHtmlConverter.TryLowerSelector(selector, out lowered, out error);
}
