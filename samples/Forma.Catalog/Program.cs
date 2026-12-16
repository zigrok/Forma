// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using Forma.Catalog;
using Forma;
using System.Text.Json;

if (args is ["--story-inventory"])
{
    Console.WriteLine(JsonSerializer.Serialize(
        StoryCatalog.Create(null)
            .OrderBy(story => story.Category, StringComparer.Ordinal)
            .ThenBy(story => story.DocumentationId, StringComparer.Ordinal)
            .Select(story => new
            {
                Id = story.DocumentationId,
                Group = story.Category,
                story.Name,
                story.Description,
                Source = story.XamlPath,
                Format = Path.GetExtension(story.XamlPath) switch
                {
                    ".html" => "HTML",
                    ".fhtml" => "FHTML",
                    ".xaml" => "XAML",
                    _ => "C#",
                },
                Documentation = story.ReferenceUrl,
                RequiresAfterMountSetup = story.Attached is not null,
            }),
        new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower }));
    return;
}

#if FORMA_CATALOG_FNA
Environment.SetEnvironmentVariable("FNA_GRAPHICS_ENABLE_HIGHDPI", "1");
#endif

#if THORVG
_ = SvgThorvgBackendDefaults.Verify();
#else
_ = SvgSkiaBackendDefaults.Verify();
#endif
using var game = new CatalogGame(CatalogMetricsOptions.Parse(args));
game.Run();
