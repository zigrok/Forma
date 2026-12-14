// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Xaml.Compiler.Html;
using Microsoft.Xna.Framework;

namespace Forma.Xaml.Compiler.Tests;

internal static class SharpOuterShadowFixture
{
    internal const int Width = 528;
    internal const int Height = 264;

    internal static readonly (string Name, int X, int Y, int Spread)[] Cases =
    [
        ("DownRight", 10, 10, 0),
        ("DownRightSpread", 10, 10, 15),
        ("UpRight", 10, -10, 0),
        ("UpRightSpread", 10, -10, 15),
        ("DownLeft", -10, 10, 0),
        ("DownLeftSpread", -10, 10, 15),
        ("UpLeft", -10, -10, 0),
        ("UpLeftSpread", -10, -10, 15),
    ];

    internal static Control Load()
    {
        const string fixture = "SharpOuterShadow.html";
        var path = Path.Combine(TestContext.CurrentContext.TestDirectory, "Fixtures", fixture);
        var result = FormaHtmlConverter.Convert(File.ReadAllText(path), fixture);
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        return (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, fixture + ".xaml").Build(null);
    }

    internal static Rectangle Bounds(int index) =>
        new(26 + 132 * (index % 4), 26 + 132 * (index / 4), 80, 80);
}
