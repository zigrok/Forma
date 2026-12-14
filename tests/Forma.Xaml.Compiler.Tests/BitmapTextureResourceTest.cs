// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework.Graphics;

namespace Forma.Xaml.Compiler.Tests;

public sealed class BitmapTextureResourceTest
{
    [Test]
    public void CompiledImagesUseTheHostTextureInstanceFromContextResources()
    {
        // This is the XAML contract a bitmap src would lower to. It does not require HTML or a build manifest.
        const string key = "forma.bitmap:Fixture:assets/badge.png";
        var compiled = FormaXamlCompiler.CreateSre("Forma.Xaml.Compiler.Tests").CompileSre($$"""
            <Container xmlns="https://forma.dev/xaml" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <Image x:Name="First" Texture="{DynamicResource {{key}}}" />
              <Image x:Name="Second" Texture="{DynamicResource {{key}}}" />
            </Container>
            """, "BitmapTextureResource.xaml");
        var root = (Control)compiled.Build(null);
        var names = NameScope.GetNameScope(root)!;
        var first = names.Find<Image>("First");
        var second = names.Find<Image>("Second");
        Assert.That(first.Texture, Is.Null);
        Assert.That(second.Texture, Is.Null);

        // The test only transfers object identity. It never draws, reads, or disposes the texture.
        var hostTexture = (Texture2D)RuntimeHelpers.GetUninitializedObject(typeof(Texture2D));
        using var context = new UIContext();
        context.Resources[key] = hostTexture;
        context.Add(root);

        Assert.Multiple(() =>
        {
            Assert.That(first.Texture, Is.SameAs(hostTexture));
            Assert.That(second.Texture, Is.SameAs(hostTexture));
            Assert.That(first.ScalableSource, Is.Null);
            Assert.That(second.ScalableSource, Is.Null);
        });

        context.Resources.Remove(key);
        Assert.That(first.Texture, Is.Null);
        Assert.That(second.Texture, Is.Null);
    }
}
