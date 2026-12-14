// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.IO;
using Forma.Xaml.Compiler;
using Forma.Xaml.Compiler.Html;

namespace Forma.Tests;

internal static class RoundedOuterShadowFixture
{
    internal const int Width = 200;
    internal const int Height = 100;

    internal static Control Load()
    {
        const string fixture = "RoundedOuterShadow.html";
        var path = Path.Combine(TestContext.CurrentContext.TestDirectory, "Fixtures", fixture);
        var result = FormaHtmlConverter.Convert(File.ReadAllText(path), fixture);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        return (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, fixture + ".xaml").Build(null);
    }
}
