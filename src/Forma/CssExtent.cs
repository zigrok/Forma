// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Xna.Framework;

namespace Forma;

/// <summary>A compiled CSS extent in logical pixels or viewport units, with optional pixel bounds or offset.</summary>
public readonly record struct CssExtent
{
    private enum Unit { Auto, Pixels, ViewportWidth, ViewportHeight }

    private const string Number = @"(?:[0-9]+(?:\.[0-9]+)?|\.[0-9]+)";
    private const string Relative = "(" + Number + @")(vw|vh)";
    private const string Pixels = "(" + Number + ")px";
    private static readonly Regex Pattern = new(
        @"\A(?:" + Relative + "|" + Pixels + @"|clamp\(\s*" + Pixels + @"\s*,\s*" + Relative + @"\s*,\s*" + Pixels + @"\s*\))\z",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
    private static readonly Regex CalcPattern = new(
        @"\Acalc\(\s*" + Relative + @"[ \t\r\n\f]+([+-])[ \t\r\n\f]+" + Pixels + @"\s*\)\z",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private readonly Unit _unit;
    private readonly float _value;
    private readonly float _minimum;
    private readonly float _maximum;
    private readonly float _offset;

    private CssExtent(Unit unit, float value, float minimum, float maximum, float offset = 0)
        => (_unit, _value, _minimum, _maximum, _offset) = (unit, value, minimum, maximum, offset);

    internal bool IsAuto => _unit == Unit.Auto;
    internal bool IsViewportRelative => _unit is Unit.ViewportWidth or Unit.ViewportHeight;

    internal float Resolve(Vector2 viewport) => _unit switch
    {
        Unit.ViewportWidth => Bound(viewport.X * _value + _offset),
        Unit.ViewportHeight => Bound(viewport.Y * _value + _offset),
        _ => _value,
    };

    // CSS clamp resolves in favor of the lower bound when it exceeds the upper bound.
    private float Bound(float value) => MathF.Max(_minimum, MathF.Min(_maximum, value));

    /// <summary>Parses auto, logical pixel lengths, viewport lengths, and the supported clamp and calc forms.</summary>
    public static bool TryParse(string text, out CssExtent extent)
    {
        extent = default;
        if (text is null) return false;
        text = text.Trim();
        if (text.Equals("auto", StringComparison.OrdinalIgnoreCase)) return true;
        if (text.StartsWith("calc(", StringComparison.OrdinalIgnoreCase))
            return TryParseCalc(text, out extent);
        var match = Pattern.Match(text);
        if (!match.Success) return false;

        if (match.Groups[3].Success)
        {
            if (!ReadNumber(match.Groups[3].Value, out var pixels)) return false;
            extent = new CssExtent(Unit.Pixels, pixels, 0, float.PositiveInfinity);
            return true;
        }

        var hasBounds = match.Groups[4].Success;
        var minimum = 0f;
        var maximum = float.PositiveInfinity;
        if (hasBounds && (!ReadNumber(match.Groups[4].Value, out minimum) || !ReadNumber(match.Groups[7].Value, out maximum)))
            return false;
        if (!ReadNumber(match.Groups[hasBounds ? 5 : 1].Value, out var percent)) return false;
        var unit = ViewportUnit(match.Groups[hasBounds ? 6 : 2].Value);
        extent = new CssExtent(unit, percent / 100, minimum, maximum);
        return true;
    }

    private static bool TryParseCalc(string text, out CssExtent extent)
    {
        extent = default;
        var match = CalcPattern.Match(text);
        if (!match.Success || !ReadNumber(match.Groups[1].Value, out var percentage) ||
            !ReadNumber(match.Groups[4].Value, out var pixels))
            return false;

        var offset = match.Groups[3].Value == "-" ? -pixels : pixels;
        extent = new CssExtent(ViewportUnit(match.Groups[2].Value), percentage / 100, 0, float.PositiveInfinity, offset);
        return true;
    }

    private static Unit ViewportUnit(string unit) => unit.Equals("vw", StringComparison.OrdinalIgnoreCase)
        ? Unit.ViewportWidth : Unit.ViewportHeight;

    private static bool ReadNumber(string value, out float number) =>
        float.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out number) && float.IsFinite(number);
}
