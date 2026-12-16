// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;

[assembly: Forma.Xaml.XmlnsDefinition(Forma.Xaml.XamlNamespaces.Forma, "Forma")]
[assembly: Forma.Xaml.XmlnsDefinition(Forma.Xaml.XamlNamespaces.Forma, "Forma.Xaml")]
[assembly: Forma.Xaml.XmlnsPrefix(Forma.Xaml.XamlNamespaces.Forma, "forma")]

namespace Forma.Xaml
{
    public static class XamlNamespaces
    {
        public const string Forma = "https://forma.dev/xaml";
        public const string Xaml2006 = "http://schemas.microsoft.com/winfx/2006/xaml";
    }

    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
    public sealed class XmlnsDefinitionAttribute : Attribute
    {
        public XmlnsDefinitionAttribute(string xmlNamespace, string clrNamespace)
        {
            XmlNamespace = xmlNamespace ?? throw new ArgumentNullException(nameof(xmlNamespace));
            ClrNamespace = clrNamespace ?? throw new ArgumentNullException(nameof(clrNamespace));
        }

        public string XmlNamespace { get; }
        public string ClrNamespace { get; }
    }

    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
    public sealed class XmlnsPrefixAttribute : Attribute
    {
        public XmlnsPrefixAttribute(string xmlNamespace, string prefix)
        {
            XmlNamespace = xmlNamespace ?? throw new ArgumentNullException(nameof(xmlNamespace));
            Prefix = prefix ?? throw new ArgumentNullException(nameof(prefix));
        }

        public string XmlNamespace { get; }
        public string Prefix { get; }
    }

    [AttributeUsage(AttributeTargets.Class, Inherited = true)]
    public sealed class ContentAttribute : Attribute
    {
        public ContentAttribute(string propertyName) => PropertyName = propertyName;
        public string PropertyName { get; }
    }

    public interface IAddChild
    {
        void AddChild(object child);
    }

    public interface IAddChild<in T> : IAddChild
    {
        void AddChild(T child);
    }

    public interface IValueConverter
    {
        object Convert(object value, Type targetType, object parameter, CultureInfo culture);
        object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture);
    }

    public static class XamlValueConverter
    {
        private static readonly Dictionary<string, Color> NamedColors = new Dictionary<string, Color>(StringComparer.OrdinalIgnoreCase)
        {
            ["Transparent"] = new Color(0, 0, 0, 0),
            ["Black"] = new Color(0, 0, 0),
            ["White"] = new Color(255, 255, 255),
            ["Red"] = new Color(255, 0, 0),
            ["Green"] = new Color(0, 128, 0),
            ["Blue"] = new Color(0, 0, 255),
            ["Yellow"] = new Color(255, 255, 0),
            ["Gray"] = new Color(128, 128, 128),
            ["Grey"] = new Color(128, 128, 128),
            ["LightGray"] = new Color(211, 211, 211),
            ["DarkGray"] = new Color(169, 169, 169),
            ["CornflowerBlue"] = new Color(100, 149, 237),
            ["Orange"] = new Color(255, 165, 0),
            ["Purple"] = new Color(128, 0, 128),
            ["Pink"] = new Color(255, 192, 203),
            ["Cyan"] = new Color(0, 255, 255),
            ["Magenta"] = new Color(255, 0, 255),
            ["Lime"] = new Color(0, 255, 0),
            ["Brown"] = new Color(165, 42, 42),
            ["Gold"] = new Color(255, 215, 0),
            ["Silver"] = new Color(192, 192, 192),
            ["Navy"] = new Color(0, 0, 128),
            ["Teal"] = new Color(0, 128, 128),
            ["Olive"] = new Color(128, 128, 0),
            ["Maroon"] = new Color(128, 0, 0),
        };

        public static object Convert(string text, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields)] Type targetType)
        {
            if (targetType == null) throw new ArgumentNullException(nameof(targetType));
            if (targetType == typeof(string)) return text;

            var nullableType = Nullable.GetUnderlyingType(targetType);
            if (nullableType != null)
            {
                if (string.IsNullOrWhiteSpace(text)) return null;
                targetType = nullableType;
            }

            if (targetType.IsEnum) return Enum.Parse(targetType, text, true);
            if (targetType == typeof(Color)) return ParseColor(text);
            if (targetType == typeof(Vector2))
            {
                var components = ParseComponents(text, 2);
                return new Vector2(components[0], components[1]);
            }
            if (targetType == typeof(Thickness)) return ParseThickness(text);
            if (targetType == typeof(CornerRadius)) return ParseCornerRadius(text);
            if (targetType == typeof(CssExtent)) return ParseCssExtent(text);
            if (targetType == typeof(CssLineHeight)) return ParseCssLineHeight(text);
            if (targetType == typeof(ScrollBarColors)) return ParseScrollBarColors(text);
            if (targetType == typeof(GridTrackSize)) return ParseGridTrackSize(text);
            if (targetType == typeof(Brush)) return ParseBrush(text);
            if (targetType == typeof(Geometry)) return ParseGeometry(text);
            if (targetType == typeof(TimeSpan)) return TimeSpan.Parse(text, CultureInfo.InvariantCulture);
            if (targetType == typeof(char))
            {
                if (text?.Length == 1) return text[0];
                throw new FormatException("A character value must contain exactly one character.");
            }

            return System.Convert.ChangeType(text, targetType, CultureInfo.InvariantCulture);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        [RequiresDynamicCode("Calling-assembly inference is not supported by NativeAOT. Use the explicit assembly overload.")]
        public static SvgImageSource ParseSvgAsset(string logicalName) =>
            ParseSvgAsset(logicalName, Assembly.GetCallingAssembly());

        public static SvgImageSource ParseSvgAsset(string logicalName, Assembly assembly) =>
            SvgImageSource.FromManifestResource(assembly, logicalName);

        public static SvgImageSource ParseSvgFile(string path) => SvgImageSource.FromFile(path);

        public static bool TryConvert(string text, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields)] Type targetType, out object value)
        {
            try
            {
                value = Convert(text, targetType);
                return true;
            }
            catch (Exception exception) when (exception is ArgumentException or FormatException or InvalidCastException or OverflowException)
            {
                value = null;
                return false;
            }
        }

        public static Color ParseColor(string text)
        {
            if (text != null && NamedColors.TryGetValue(text.Trim(), out var named)) return named;
            if (string.IsNullOrWhiteSpace(text) || text[0] != '#')
                throw new FormatException($"'{text}' is not a named or hexadecimal color.");

            var hex = text.Substring(1);
            if (hex.Length == 3)
                return new Color(ExpandNibble(hex[0]), ExpandNibble(hex[1]), ExpandNibble(hex[2]));
            if (hex.Length == 4)
                return new Color(ExpandNibble(hex[1]), ExpandNibble(hex[2]), ExpandNibble(hex[3]), ExpandNibble(hex[0]));
            if (hex.Length == 6)
                return new Color(ParseByte(hex, 0), ParseByte(hex, 2), ParseByte(hex, 4));
            if (hex.Length == 8)
                return new Color(ParseByte(hex, 2), ParseByte(hex, 4), ParseByte(hex, 6), ParseByte(hex, 0));
            throw new FormatException($"'{text}' must use #RGB, #ARGB, #RRGGBB, or #AARRGGBB.");
        }

        public static Vector2 ParseVector2(string text)
        {
            var components = ParseComponents(text, 2);
            return new Vector2(components[0], components[1]);
        }

        public static GridTrackSize ParseGridTrackSize(string text)
        {
            var value = text?.Trim() ?? throw new ArgumentNullException(nameof(text));
            if (value.StartsWith("minmax(", StringComparison.Ordinal) && value.EndsWith(')'))
            {
                var bounds = value[7..^1].Split(',', StringSplitOptions.TrimEntries);
                if (bounds.Length != 2) throw new FormatException("minmax needs two track sizes.");
                return GridTrackSize.MinMax(ParseTrackLength(bounds[0]), ParseTrackLength(bounds[1]));
            }

            if (value.StartsWith("fit-content(", StringComparison.Ordinal) && value.EndsWith(')'))
                return GridTrackSize.FitContent(float.Parse(value[12..^1], NumberStyles.Float, CultureInfo.InvariantCulture));

            if (value.Equals("Auto", StringComparison.OrdinalIgnoreCase)) return GridTrackSize.Auto;
            if (value.EndsWith("*", StringComparison.Ordinal))
            {
                var weight = value.Length == 1
                    ? 1
                    : float.Parse(value.Substring(0, value.Length - 1), NumberStyles.Float, CultureInfo.InvariantCulture);
                return GridTrackSize.Star(weight);
            }
            if (value.EndsWith("%", StringComparison.Ordinal))
                return GridTrackSize.Percent(float.Parse(value.Substring(0, value.Length - 1), NumberStyles.Float, CultureInfo.InvariantCulture) / 100f);
            return GridTrackSize.Pixels(float.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture));
        }

        private static LayoutLength ParseTrackLength(string value)
        {
            if (value.Equals("auto", StringComparison.OrdinalIgnoreCase)) return LayoutLength.Auto;
            var track = ParseGridTrackSize(value);
            return track.Unit switch
            {
                GridTrackUnit.Pixel => LayoutLength.Pixels(track.Value),
                GridTrackUnit.Percent => LayoutLength.Percent(track.Value),
                GridTrackUnit.Star => LayoutLength.Star(track.Value),
                _ => throw new FormatException("Grid track bounds require auto, pixels, percentages, or a flexible maximum."),
            };
        }

        /// <summary>Converts a supported CSS extent to the layout value used by a compiled view.</summary>
        public static CssExtent ParseCssExtent(string text) => CssExtent.TryParse(text, out var value)
            ? value : throw new FormatException($"Invalid CSS extent '{text}'.");

        /// <summary>Converts a supported CSS line height to the value used by a compiled view.</summary>
        public static CssLineHeight ParseCssLineHeight(string text) => CssLineHeight.TryParse(text, out var value)
            ? value : throw new FormatException($"Invalid CSS line height '{text}'.");

        /// <summary>Parses auto for theme colors or a thumb color followed by a track color.</summary>
        public static ScrollBarColors ParseScrollBarColors(string text)
        {
            if (text == "auto") return default;
            var colors = text?.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (colors?.Length != 2) throw new FormatException("ScrollBarColors requires auto or two colors.");
            return new ScrollBarColors(ParseColor(colors[0]), ParseColor(colors[1]));
        }

        public static Thickness ParseThickness(string text)
        {
            var parts = text?.Split(',') ?? Array.Empty<string>();
            var values = new float[parts.Length];
            for (var index = 0; index < parts.Length; index++)
                values[index] = float.Parse(parts[index].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture);
            return values.Length switch
            {
                1 => new Thickness(values[0]),
                2 => new Thickness(values[0], values[1], values[0], values[1]),
                4 => new Thickness(values[0], values[1], values[2], values[3]),
                _ => throw new FormatException("Thickness requires one, two, or four comma-separated values."),
            };
        }

        public static CornerRadius ParseCornerRadius(string text)
        {
            var parts = ParseVariableComponents(text);
            return parts.Length switch
            {
                1 => new CornerRadius(parts[0]),
                4 => new CornerRadius(parts[0], parts[1], parts[2], parts[3]),
                _ => throw new FormatException("CornerRadius requires one or four comma-separated values."),
            };
        }

        /// <summary>Converts a straight CSS color resource for use as a premultiplied paint.</summary>
        public static Color PremultiplyCssResourceColor(object value)
        {
            var color = (Color)value;
            var alpha = color.A;
            if (alpha == 255) return color;
            return new Color((color.R * alpha + 127) / 255, (color.G * alpha + 127) / 255,
                (color.B * alpha + 127) / 255, (int)alpha);
        }

        /// <summary>Converts a straight CSS color resource for an optional premultiplied paint property.</summary>
        public static Color? PremultiplyCssNullableResourceColor(object value) => PremultiplyCssResourceColor(value);

        public static Brush ParseBrush(string text) => new SolidColorBrush(ParseColor(text));

        public static Geometry ParseGeometry(string text) => new PathGeometry(DrawingPath.Parse(text));

        private static float[] ParseComponents(string text, int count)
        {
            var parts = text?.Split(',') ?? Array.Empty<string>();
            if (parts.Length != count) throw new FormatException($"Expected {count} comma-separated values.");
            var values = new float[count];
            for (var index = 0; index < count; index++)
                values[index] = float.Parse(parts[index].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture);
            return values;
        }

        private static float[] ParseVariableComponents(string text)
        {
            var parts = text?.Split(',') ?? Array.Empty<string>();
            var values = new float[parts.Length];
            for (var index = 0; index < parts.Length; index++)
                values[index] = float.Parse(parts[index].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture);
            return values;
        }

        private static byte ExpandNibble(char value)
        {
            var nibble = byte.Parse(value.ToString(), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return (byte)(nibble * 17);
        }

        private static byte ParseByte(string value, int index) =>
            byte.Parse(value.Substring(index, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
    }

    /// <summary>Loads views through the shared registry using the original XAML entry points.</summary>
    public static class FormaXamlLoader
    {
        /// <inheritdoc cref="ViewLoader.Register{T}"/>
        public static void Register<T>(Func<IServiceProvider, T> build, Action<IServiceProvider, T> populate) where T : class
            => ViewLoader.Register(build, populate);

        /// <inheritdoc cref="ViewLoader.RegisterPopulate{T}"/>
        public static void RegisterPopulate<T>(Action<IServiceProvider, T> populate) where T : class
            => ViewLoader.RegisterPopulate(populate);

        /// <inheritdoc cref="ViewLoader.Load{T}(IServiceProvider)"/>
        public static T Load<T>(IServiceProvider serviceProvider = null) where T : class
            => ViewLoader.Load<T>(serviceProvider);

        /// <inheritdoc cref="ViewLoader.Load(Type,IServiceProvider)"/>
        public static object Load(Type type, IServiceProvider serviceProvider = null)
            => ViewLoader.Load(type, serviceProvider);

        /// <inheritdoc cref="ViewLoader.Load{T}(T,IServiceProvider)"/>
        public static void Load<T>(T instance, IServiceProvider serviceProvider = null) where T : class
            => ViewLoader.Load(instance, serviceProvider);
    }
}
