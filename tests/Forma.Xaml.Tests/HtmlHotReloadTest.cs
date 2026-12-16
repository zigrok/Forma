// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

#nullable enable
using Forma.Html.HotReload;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Forma.Authoring.Tests;

public sealed class PreviewCodeBehind : Container
{
    internal PreviewCodeBehind() => ViewLoader.Load(this);
    public int Clicks { get; private set; }
    private void OnClick(object? sender, EventArgs e) => Clicks++;
}

public sealed class HtmlHotReloadTest
{
    [Test]
    public async Task ReloadBuildsTypedViewAtFrameBoundaryAndKeepsLastGoodTreeForInvalidEdits()
    {
        var directory = Directory.CreateTempSubdirectory("forma-html-reload-");
        try
        {
            const string file = "View.html";
            const string sheet = "theme.css";
            var path = Path.Combine(directory.FullName, file);
            var cssPath = Path.Combine(directory.FullName, sheet);
            await File.WriteAllTextAsync(path, Html("Start", "OnClick"));
            await File.WriteAllTextAsync(cssPath, "button { opacity: 0.5; }");

            ViewLoader.RegisterPopulate<PreviewCodeBehind>((_, view) => view.Name = "Initial");
            using var context = new UIContext();
            var model = new object();
            var current = new PreviewCodeBehind { DataContext = model };
            context.Add(current);
            using var service = new HtmlHotReloadService(context, directory.FullName, watchFiles: false);
            IReadOnlyList<FormaDiagnostic> diagnostics = [];
            service.DiagnosticsChanged += batch => diagnostics = batch;
            using var registration = service.Register(file, () => current, (old, next) =>
            {
                context.Remove(old);
                context.Add(next);
                current = next;
            }, () => new PreviewCodeBehind());

            await service.RequestReloadAsync(file);
            Assert.That(current.Name, Is.EqualTo("Initial"));
            Update();
            Assert.That(diagnostics, Is.Empty);
            var start = current.FindName<Button>("Action");
            Assert.That(start?.Text, Is.EqualTo("Start"));
            Assert.That(start?.Opacity, Is.EqualTo(0.5f));
            Assert.That(current.DataContext, Is.SameAs(model));
            context.SetFocus(start);
            context.InjectKeyPress(Keys.Enter);
            context.InjectKeyRelease(Keys.Enter);
            Assert.That(current.Clicks, Is.EqualTo(1));

            await File.WriteAllTextAsync(cssPath, "button { opacity: 0.25; }");
            await service.RequestReloadAsync(sheet);
            Update();
            Assert.That(current.FindName<Button>("Action")?.Opacity, Is.EqualTo(0.25f));
            var lastGood = current;

            await File.WriteAllTextAsync(cssPath, "button {\n box-shadow: 0 0 2px #000000;\n}");
            await service.RequestReloadAsync(sheet);
            Update();
            Assert.That(current, Is.SameAs(lastGood));
            Assert.That(diagnostics.Select(diagnostic => (diagnostic.Code, diagnostic.Location.FilePath, diagnostic.Location.Line)),
                Is.EqualTo(new[] { ("FHTML2005", sheet, 2) }));

            await File.WriteAllTextAsync(cssPath, "button { opacity: 0.25; }");
            await File.WriteAllTextAsync(path, Html("Invalid event", "HandleMissing"));
            await service.RequestReloadAsync(file);
            Update();
            Assert.That(current, Is.SameAs(lastGood));
            Assert.That(diagnostics.Single().Location.FilePath, Is.EqualTo(file));
            Assert.That(new PreviewCodeBehind().Name, Is.EqualTo("Initial"), "Preview must never change the compiled registration.");
            Assert.That(directory.EnumerateFiles("*.xaml", SearchOption.AllDirectories), Is.Empty);

            void Update() => context.Update(new GameTime(), new MouseState(), new KeyboardState());
        }
        finally { directory.Delete(recursive: true); }
    }

    private static string Html(string text, string handler) =>
        $"<link rel=\"stylesheet\" href=\"theme.css\"><div id=\"Root\" data-class=\"{typeof(PreviewCodeBehind).FullName}\"><button id=\"Action\" data-on-click=\"{handler}\">{text}</button></div>";
}
