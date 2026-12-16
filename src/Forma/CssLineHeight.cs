// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using System.Globalization;

namespace Forma;

/// <summary>A CSS line height measured in logical pixels or relative to the resolved font size.</summary>
public readonly record struct CssLineHeight
{
    private enum Unit { Normal, Pixels, FontSize }

    private readonly Unit _unit;
    private readonly float _value;

    private CssLineHeight(Unit unit, float value) => (_unit, _value) = (unit, value);

    internal float? Resolve(float fontSize) => _unit switch
    {
        Unit.Pixels => _value,
        Unit.FontSize => _value * fontSize,
        _ => null,
    };

    /// <summary>Parses normal, logical pixels, and positive factors relative to the resolved font size.</summary>
    public static bool TryParse(string text, out CssLineHeight height)
    {
        height = default;
        if (text == null) return false;
        var value = text.AsSpan().Trim();
        if (value.Equals("normal", StringComparison.OrdinalIgnoreCase)) return true;

        var unit = Unit.FontSize;
        var factor = 1f;
        if (value.EndsWith("px", StringComparison.OrdinalIgnoreCase))
        {
            unit = Unit.Pixels;
            value = value[..^2];
        }
        else if (value.EndsWith("em", StringComparison.OrdinalIgnoreCase))
            value = value[..^2];
        else if (value.EndsWith("%", StringComparison.Ordinal))
        {
            factor = .01f;
            value = value[..^1];
        }

        if (!float.TryParse(value, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent,
                CultureInfo.InvariantCulture, out var number) || !float.IsFinite(number) || number * factor <= 0)
            return false;

        height = new CssLineHeight(unit, number * factor);
        return true;
    }
}
