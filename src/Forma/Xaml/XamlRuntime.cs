// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using System.Globalization;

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
