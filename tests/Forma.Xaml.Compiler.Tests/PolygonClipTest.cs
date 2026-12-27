// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Html.Compiler;
using Forma.Xaml.Compiler;
using Microsoft.Xna.Framework;
using NUnit.Framework;

namespace Forma.Xaml.Compiler.Tests;

public sealed class PolygonClipTest
{
    [TestCase("<button style='clip-path: polygon(0 0, 100% 0, 0 100%)'>Open</button>")]
    [TestCase("<style>.cut { clip-path: polygon(0 0, 100% 0, 0 100%) }</style><button class='cut'>Open</button>")]
    public void ClipTracksResizing(string source)
    {
        var result = FormaHtmlConverter.Convert(source, "shape.html");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var button = (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "shape.xaml").Build(null);
        using var ui = new UIContext();
        var behind = new Control { Size = new Vector2(200, 100) };
        ui.Add(behind);
        ui.Add(button);
        button.Size = new Vector2(100, 100);
        ui.Layout();
        Assert.That(button.Clip, Is.Not.Null);
        Assert.That(ui.HitTest(new Point(10, 10)), Is.SameAs(button));
        Assert.That(ui.HitTest(new Point(70, 60)), Is.SameAs(behind));
        button.Size = new Vector2(200, 100);
        Assert.That(ui.HitTest(new Point(70, 60)), Is.SameAs(button));
    }

    [Test]
    public void CustomPropertyAndNoneWorkInSharedRules()
    {
        const string html = """
            <style>
              :root { --edge: polygon(0 0, 100% 0, 80% 100%, 0 100%); }
              .tile { clip-path: var(--edge); }
              .plain { clip-path: none; }
            </style>
            <div><button class="tile">A</button><button class="plain">B</button></div>
            """;
        var result = FormaHtmlConverter.Convert(html, "shape.html");
        Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Diagnostics));
        var root = (Control)FormaXamlCompiler.CreateSre().CompileSre(result.Xaml, "shape.xaml").Build(null);
        using var ui = new UIContext();
        ui.Add(root);
        ui.Layout();
        Assert.That(root.Children[0].Clip, Is.Not.Null);
        Assert.That(root.Children[1].Clip, Is.Null);
    }

    [TestCase("polygon(0 0, 2px 1px)")]
    [TestCase("polygon(0 0, 100% 0, 50% 40)")]
    [TestCase("polygon(0 0, 100% 0, NaN% 40px)")]
    [TestCase("polygon(0 0, 100% 0, 1e37% 40px)")]
    [TestCase("circle(50%)")]
    public void InvalidShapeHasSourceDiagnostic(string value)
    {
        var result = FormaHtmlConverter.Convert($"<button style='clip-path:{value}'>Open</button>", "shape.html");
        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Diagnostics.Any(d => d.Message.Contains("clip-path")), Is.True);
    }
}
