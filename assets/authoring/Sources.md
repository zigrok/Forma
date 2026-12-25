# Forma authoring dependencies

These notices cover the components bundled in the release tools and build tasks.
Only the matching frontend and framework are included in each package.
The tools delegate rendering to the preview host. They carry no SDL or OpenAL native libraries.
The notice file from the MonoGame repository also documents components outside this distribution.

| Component | Source of the accompanying notice |
| --- | --- |
| Mono.Cecil 0.11.6, including Rocks and the tool symbol readers. Copyright © 2008 - 2018 Jb Evain | [Cecil.txt](https://github.com/jbevain/cecil/blob/5de7d8cbc91f6fd98dcc24b26b8c398db497809c/LICENSE.txt) |
| AngleSharp 1.11.1 (HTML only) | [AngleSharp.txt](https://github.com/AngleSharp/AngleSharp/blob/268dc077bf8a2aa435c2373a40b452c446e24109/LICENSE) |
| MonoGame.Framework.DesktopGL 3.8.5 | [MonoGame.txt](https://github.com/MonoGame/MonoGame/blob/4f9e37276977996547de01510249279ddcc67eb7/LICENSE.txt) and [MonoGame.Notices.txt](https://github.com/MonoGame/MonoGame/blob/4f9e37276977996547de01510249279ddcc67eb7/THIRD-PARTY-NOTICES.txt) |
| FNA.NET 2.2.11.2602 (FNA tasks) | FNA/LICENSE from LICENSE in the FNA.NET NuGet package. Copyright 2026 FNA-NET |
| Default icons in Forma.dll | licenses/theme-icons/LICENSE.Godot.txt from the Forma theme assets |
| NVorbis 0.10.4 (tools) | NVorbis/LICENSE from LICENSE in NVorbis. Copyright © Andrew Ward 2021 |
| Clipper2 2.0.0 (tools). Copyright © 2010-2025 | licenses/geometry/Clipper2.LICENSE.txt from License.txt in Clipper2 |

## Additional XAML tool dependencies

The published tool includes the Roslyn MSBuild hosts for .NET and .NET Framework,
their localized resources and their managed dependencies. The tool and host
dependency manifests record the resolved versions. The Microsoft assemblies
carry the following attributions. Copyright © Microsoft Corporation. All rights reserved.
Copyright (c) .NET Foundation and Contributors.

| Component | Source of the accompanying notice |
| --- | --- |
| Humanizer.Core 2.14.1 | [Humanizer.txt](https://github.com/Humanizr/Humanizer/blob/3ebc38de585fc641a04b0e78ed69468453b0f8a1/LICENSE) |
| Newtonsoft.Json 13.0.3. Copyright © James Newton-King 2008 | Newtonsoft.Json.md from LICENSE.md in Newtonsoft.Json |
| Microsoft.CodeAnalysis 4.14.0, including Workspaces, Razor compiler access and both build hosts | [Roslyn.txt](https://github.com/dotnet/roslyn/blob/8edf7bcd4f1594c3d68a6a567469f41dbd33dd1b/License.txt) and ThirdPartyNotices.rtf from Microsoft.CodeAnalysis.Common |
| Microsoft.Build.Locator 1.10.2 and bundled host copies | [BuildLocator.txt](https://github.com/microsoft/MSBuildLocator/blob/694ff392b2dcf6ac58fe865afd1c982eb9449014/LICENSE) |
| Microsoft.Build and Microsoft.NET.StringTools 17.14.28 | [MSBuild.txt](https://github.com/dotnet/msbuild/blob/09c1be8483dad070189c3a0c660e7acacf478402/LICENSE) and notices/THIRDPARTYNOTICES.txt from Microsoft.NET.StringTools |
| Microsoft.Extensions and System libraries 9.0.0, including Windows runtime assets | DotNet.txt and DotNet9.Notices.txt from LICENSE.TXT and THIRD-PARTY-NOTICES.TXT in Microsoft.Extensions.Logging |
| System.Security.Cryptography.Xml and Pkcs 10.0.16 | MIT license in DotNet.txt and DotNet10.Notices.txt from THIRD-PARTY-NOTICES.TXT in System.Security.Cryptography.Xml |
| Host dependencies including Microsoft.IO.Redist, System.CommandLine, System.Memory and System.Buffers | MIT license in DotNet.txt |

The upstream source texts use normalized whitespace. Notices from NuGet packages
are copied directly from the restored packages. Retain the root notices and
the licenses directory when redistributing.
