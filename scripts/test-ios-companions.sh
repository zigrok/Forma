#!/usr/bin/env bash
# SPDX-License-Identifier: MIT
# Import the packages through a library, exactly as an app with shared controls does.
set -euo pipefail
cd "$(dirname "$0")/.."
root=$(mktemp -d)
trap 'rm -rf "$root"' EXIT
mkdir "$root/app" "$root/library" "$root/feed"
cp Artifacts/companions/*.iOS.*.nupkg "$root/feed/"
dotnet pack src/Forma/Forma.csproj -c Release -p:FormaRuntime=MonoGame -o "$root/feed"
cd "$root"
export NUGET_PACKAGES="$root/cache"
cat > NuGet.Config <<'XML'
<configuration>
  <packageSources>
    <clear />
    <add key="local" value="feed" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="local"><package pattern="Forma.*" /></packageSource>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
XML
cat > library/Controls.csproj <<'XML'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0-ios</TargetFramework>
    <SupportedOSPlatformVersion>16.0</SupportedOSPlatformVersion>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Forma.DynamicText.MonoGame.iOS" Version="[0.1.0-alpha.3]" />
    <PackageReference Include="Forma.Svg.ThorVG.MonoGame.iOS" Version="[0.1.0-alpha.3]" />
    <PackageReference Include="MonoGame.Framework.iOS" Version="[3.8.5]" />
  </ItemGroup>
  <Target Name="CheckLibraryImports" BeforeTargets="CoreCompile">
    <Error Condition="@(Compile->AnyHaveMetadataValue('Extension', '.txt'))"
           Text="Only the application may initialize the native backends." />
  </Target>
</Project>
XML
cat > library/Controls.cs <<'CS'
public static class Controls
{
    public static void Verify()
    {
        System.Console.WriteLine(Forma.DynamicTextDefaults.FontFamily);
        System.Console.WriteLine(Forma.SvgThorvgBackendDefaults.Verify());
    }
}
CS
cat > app/App.csproj <<'XML'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0-ios</TargetFramework>
    <SupportedOSPlatformVersion>16.0</SupportedOSPlatformVersion>
    <ApplicationId>org.example.Controls</ApplicationId>
  </PropertyGroup>
  <ItemGroup><ProjectReference Include="../library/Controls.csproj" /></ItemGroup>
</Project>
XML
echo 'Controls.Verify();' > app/Program.cs
cat > app/Info.plist <<'XML'
<?xml version="1.0" encoding="UTF-8"?>
<plist version="1.0">
<dict>
  <key>CFBundleShortVersionString</key><string>1.0</string>
  <key>CFBundleVersion</key><string>1</string>
  <key>UIDeviceFamily</key><array><integer>1</integer></array>
  <key>UISupportedInterfaceOrientations</key><array><string>UIInterfaceOrientationPortrait</string></array>
  <key>UIApplicationSceneManifest</key>
  <dict>
    <key>UIApplicationSupportsMultipleScenes</key><false/>
    <key>UISceneConfigurations</key><dict/>
  </dict>
</dict>
</plist>
XML
dotnet build app/App.csproj -r iossimulator-arm64 -warnaserror
test -f app/bin/Debug/net10.0-ios/iossimulator-arm64/App.app/Fonts/Forma.Inter_Regular.ttf
