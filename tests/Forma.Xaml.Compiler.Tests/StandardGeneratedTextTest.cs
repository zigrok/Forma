// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Reflection;
using System.Text.Json;
using Forma.Xaml.Compiler.Html;

namespace Forma.Xaml.Compiler.Tests;

public sealed class StandardGeneratedTextTest
{
    [Test]
    public void CompiledViewMatchesChromiumTextOrder()
    {
        var assemblyPath = typeof(StandardGeneratedTextTest).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(attribute => attribute.Key == "FormaXamlIntegrationAssembly").Value!;
        var type = Assembly.LoadFrom(assemblyPath).GetType(
            "Forma.Xaml.Build.Integration.Views.GeneratedTextView", throwOnError: true)!;
        var root = (Control)Activator.CreateInstance(type)!;
        var fixture = Path.Combine(TestContext.CurrentContext.TestDirectory, "Fixtures", "generated-text.json");
        var expected = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(fixture))!;

        foreach (var (id, text) in expected)
        {
            var label = root.FindName<Label>(id)!;
            Assert.That(label.Text, Is.EqualTo(text), id);
            Assert.That(label.Children, Is.Empty, id);
            TestContext.Out.WriteLine($"{id}: {JsonSerializer.Serialize(label.Text)}");
        }
    }

    [TestCase("p:hover::before { content: 'x'; }", FormaHtmlDiagnosticCodes.UnsupportedSelector, "p:hover::before")]
    [TestCase("p::after, p { content: 'x'; }", FormaHtmlDiagnosticCodes.UnsupportedSelector, "p::after, p")]
    [TestCase("@media (min-width: 10px) { p::after { content: 'x'; } }", FormaHtmlDiagnosticCodes.UnsupportedSelector, "p::after")]
    [TestCase("p::after { content: attr(data-label); }", FormaHtmlDiagnosticCodes.InvalidValue, "attr(data-label)")]
    [TestCase("p::after { content: var(--badge); }", FormaHtmlDiagnosticCodes.InvalidValue, "var(--badge)")]
    [TestCase("p::after { content: counter(step); }", FormaHtmlDiagnosticCodes.InvalidValue, "counter(step)")]
    [TestCase("p::after { content: 'x' 'y'; }", FormaHtmlDiagnosticCodes.InvalidValue, "'x' 'y'")]
    [TestCase("p::after { content: 'x\\3b'; }", FormaHtmlDiagnosticCodes.InvalidValue, "'x\\3b'")]
    [TestCase("p::after { content: 'x\u0001'; }", FormaHtmlDiagnosticCodes.InvalidValue, "'x\u0001'")]
    [TestCase("p::after { content:\u00a0'x'; }", FormaHtmlDiagnosticCodes.InvalidValue, "\u00a0'x'")]
    [TestCase("p::after { content: 'x'; display: block; }", FormaHtmlDiagnosticCodes.RejectedProperty, "display")]
    [TestCase("p::first-line { color: #fff; }", FormaHtmlDiagnosticCodes.UnsupportedSelector, "p::first-line")]
    public void UnsupportedCasesRetainTheAuthoredLocation(string css, string code, string at)
    {
        var html = $"<style>\n  {css}\n</style><p>body</p>";
        var result = FormaHtmlConverter.Convert(html, "generated.html");
        Assert.That(result.Succeeded, Is.False);
        var diagnostic = result.Diagnostics.Single(item => item.Code == code);
        Assert.That(diagnostic.Location.FilePath, Is.EqualTo("generated.html"));
        Assert.That(diagnostic.Location.Line, Is.EqualTo(2));
        Assert.That(diagnostic.Location.Column, Is.EqualTo(3 + css.IndexOf(at, StringComparison.Ordinal)));
        Assert.That(diagnostic.Message, Does.Contain("Help:"));
    }

    [TestCase("<button>body</button>", "button")]
    [TestCase("<p>body<strong>bold</strong></p>", "p")]
    [TestCase("<p>body<span data-forma-browser-only>browser</span></p>", "p")]
    [TestCase("<p data-bind-text='Text'>body</p>", "p")]
    [TestCase("<p style='display:flex'>body</p>", "p")]
    public void UnsupportedSubjectsAreRejectedAtTheContentDeclaration(string markup, string subject)
    {
        var result = FormaHtmlConverter.Convert($"<style>\n{subject}::after {{ content: 'x'; }}\n</style>{markup}", "generated.html");
        Assert.That(result.Succeeded, Is.False);
        var diagnostic = result.Diagnostics.Single(item => item.Code == FormaHtmlDiagnosticCodes.RejectedProperty);
        Assert.That(diagnostic.Location, Is.EqualTo(new FormaSourceLocation("generated.html", 2, subject.Length + 11, 2, subject.Length + 18)));
    }

    [Test]
    public void LegacyDialectDoesNotAcceptGeneratedText()
    {
        var result = FormaHtmlConverter.Convert("<p>body<style>p::before { content: 'x'; }</style></p>", "legacy.fhtml");
        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Diagnostics.Select(item => item.Code), Does.Contain(FormaHtmlDiagnosticCodes.UnsupportedSelector));
    }

    [Test]
    public void UnterminatedContentDoesNotSuppressLaterAuthoredDiagnostics()
    {
        const string html = "<style>p::after { content: 'unterminated; } p { bogus-property: 1; }</style><p>body</p>";
        var result = FormaHtmlConverter.Convert(html, "generated.html");
        var invalid = result.Diagnostics.Single(item => item.Code == FormaHtmlDiagnosticCodes.InvalidValue);
        var unknown = result.Diagnostics.Single(item => item.Code == FormaHtmlDiagnosticCodes.UnknownProperty);
        Assert.That(invalid.Location.Column, Is.EqualTo(html.IndexOf("'unterminated", StringComparison.Ordinal) + 1));
        Assert.That(unknown.Location.Column, Is.EqualTo(html.IndexOf("bogus-property", StringComparison.Ordinal) + 1));
    }
}
