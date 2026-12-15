// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Xaml.Compiler.Html;
using Microsoft.Xna.Framework;

namespace Forma.Xaml.Compiler.Tests;

public sealed class StandardHtmlSvgImageTest
{
    [Test]
    public void LocalSvgLoadsWithIntrinsicDimensionsAndFitsTheStyledImageBox()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var assetDirectory = directory.CreateSubdirectory("assets");
            File.WriteAllText(Path.Combine(assetDirectory.FullName, "badge.svg"), """
                <svg xmlns="http://www.w3.org/2000/svg" width="20" height="8">
                  <rect width="20" height="8" fill="#fff"/>
                </svg>
                """);
            var path = Path.Combine(directory.FullName, "ImageView.html");
            var result = FormaHtmlConverter.Convert("""
                <!doctype html>
                <style>img { width: 24px; height: 24px; -f-Tint: #30b9a4; }</style>
                <div style="display: flex; flex-direction: column">
                  <img id="Badge" src="assets/badge.svg" alt="Race badge">
                </div>
                """, path);
            Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));

            var root = (Control)FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests")
                .CompileSre(result.Xaml, Path.ChangeExtension(path, ".xaml")).Build(null);
            using var context = new UIContext { ViewportSize = new Vector2(24, 100) };
            context.Add(root);
            context.Layout();
            var image = NameScope.GetNameScope(root)!.Find<Image>("Badge");
            Assert.That(image.ScalableSource, Is.TypeOf<SvgImageSource>());
            var intrinsicSize = image.ScalableSource.IntrinsicSize;

            Assert.Multiple(() =>
            {
                Assert.That(intrinsicSize, Is.EqualTo(new Vector2(20, 8)));
                Assert.That(new Point(image.Bounds.Width, image.Bounds.Height), Is.EqualTo(new Point(24, 24)));
                Assert.That(image.GetImageLayout(intrinsicSize).Destination,
                    Is.EqualTo(new Rectangle(image.Bounds.X, image.Bounds.Y + 7, 24, 10)));
                Assert.That(image.Tint, Is.EqualTo(new Color(48, 185, 164)));
                Assert.That(image.AccessibilityLabel, Is.EqualTo("Race badge"));
            });
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
