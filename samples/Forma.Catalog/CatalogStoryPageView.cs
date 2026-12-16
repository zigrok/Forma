// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using Forma.Xaml;

namespace Forma.Catalog;

internal sealed class CatalogStoryPageView : BoxContainer
{
    internal CatalogStoryPageView(ComponentStory story) : base(Orientation.Vertical)
    {
        FormaXamlLoader.Load(this);
        var scope = NameScope.GetNameScope(this);
        Preview = scope.Find<CatalogPreviewContainer>("Preview");
        Description = scope.Find<RichTextLabel>("Description");
        Description.ParseBbcode(story.Description);
        scope.Find<Label>("DocumentationId").Text = story.DocumentationId;
        var reference = scope.Find<LinkButton>("ReferenceLink");
        reference.Visible = !string.IsNullOrEmpty(story.ReferenceUrl);
        reference.Uri = story.ReferenceUrl;
        reference.UriLauncher = static (_, uri) =>
        {
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
            return true;
        };
    }

    internal CatalogPreviewContainer Preview { get; }
    internal RichTextLabel Description { get; }
}
