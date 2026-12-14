// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Forma.Xaml.Compiler;
using Forma.Xaml.Compiler.Html;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Forma.Xaml.HotReload.Tests;

public sealed class BitmapManifestHotReloadTest
{
    [Test]
    public async Task EditingDeletingAndRecreatingTheManifestReloadsOnlySuccessfulMappings()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            await RunAsync(directory.FullName);
        }
        finally { directory.Delete(recursive: true); }
    }

    private static async Task RunAsync(string root)
    {
        const string source = "Badge.html";
        const string generated = "Badge.html.xaml";
        const string html = """
            <main>
              <img id="Badge" src="badge.png" alt="Badge">
            </main>
            """;
        var manifest = Path.Combine(root, "forma-bitmap-assets.json");
        var generatedPath = Path.Combine(root, generated);
        Task MapTo(string key) => File.WriteAllTextAsync(manifest, $$"""{"badge.png":"{{key}}"}""");
        await MapTo("first");
        await File.WriteAllTextAsync(Path.Combine(root, source), html);
        var first = FormaHtmlConverter.Convert(html, source, new FormaHtmlProject(root));
        Assert.That(first.Succeeded, Is.True, string.Join("\n", first.Diagnostics));
        await File.WriteAllTextAsync(generatedPath, first.Xaml);
        await File.WriteAllTextAsync(generatedPath + ".fhtmlmap", first.Map.Serialize(source));

        using var context = new UIContext();
        var firstTexture = Texture("first");
        var secondTexture = Texture("second");
        var thirdTexture = Texture("third");
        var current = (Control)FormaXamlCompiler.CreateSre().CompileSre(first.Xaml, generatedPath).Build(null);
        context.Add(current);
        using var service = new FormaXamlHotReloadService(context, root);
        var diagnostics = new ConcurrentQueue<FormaDiagnostic>();
        service.DiagnosticsChanged += batch =>
        {
            foreach (var diagnostic in batch)
                diagnostics.Enqueue(diagnostic);
        };
        using var registration = service.Register(generated, () => current, (oldValue, replacement) =>
        {
            context.Remove(oldValue);
            context.Add(replacement);
            current = replacement;
        });

        Assert.That(CurrentTexture(), Is.SameAs(firstTexture));
        await MapTo("second");
        await UntilAsync(() => ReferenceEquals(CurrentTexture(), secondTexture), "manifest edit");
        var lastGood = await File.ReadAllTextAsync(generatedPath);

        File.Delete(manifest);
        await UntilAsync(() => diagnostics.Any(diagnostic => diagnostic.Code == FormaHtmlDiagnosticCodes.RejectedConstruct),
            "manifest deletion");
        Assert.That(CurrentTexture(), Is.SameAs(secondTexture));
        Assert.That(await File.ReadAllTextAsync(generatedPath), Is.EqualTo(lastGood));

        await MapTo("third");
        await UntilAsync(() => ReferenceEquals(CurrentTexture(), thirdTexture), "manifest recreation");

        Texture2D? CurrentTexture() => NameScope.GetNameScope(current)!.Find<Image>("Badge").Texture;

        Texture2D Texture(string key)
        {
            // Host object identity is sufficient; the test does not create a graphics device.
            var texture = (Texture2D)RuntimeHelpers.GetUninitializedObject(typeof(Texture2D));
            context.Resources[key] = texture;
            return texture;
        }

        async Task UntilAsync(Func<bool> condition, string change)
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            while (!condition() && !deadline.IsCancellationRequested)
            {
                await Task.Delay(20);
                context.Update(new GameTime(), new MouseState(), new KeyboardState());
            }
            Assert.That(condition(), Is.True, $"The watcher did not handle {change}: {string.Join("\n", diagnostics)}");
        }
    }
}
