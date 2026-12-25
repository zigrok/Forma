#!/usr/bin/env bash
set -euo pipefail

repo="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd -P)"
scratch="$(mktemp -d "${TMPDIR:-/tmp}/forma-authoring-consumers.XXXXXX")"
trap 'result=$?; if [[ "$result" == 0 ]]; then rm -rf "$scratch"; else printf "Authoring test artifacts: %s\n" "$scratch" >&2; fi' EXIT
# Isolated consumers are outside the checkout. Keep the same SDK selection
# even on images with multiple major SDK versions installed.
cp "$repo/global.json" "$scratch/global.json"
feed="${1:-$scratch/feed}"
version="$(sed -nE 's/.*<FormaVersion>([^<]+)<\/FormaVersion>.*/\1/p' "$repo/Directory.Build.props")"
native="${FORMA_AUTHORING_AOT:-false}"

if [[ "$native" == true && ("$(uname -s)" != Darwin || "$(uname -m)" != arm64) ]]; then
    printf 'The standalone authoring NativeAOT matrix runs on macOS arm64.\n' >&2
    exit 2
fi

pack() {
    local runtime="$1" path="$2"
    dotnet pack "$repo/$path" -m:1 --configuration Release --nologo \
        -p:FormaRuntime="$runtime" -p:FormaHostPropsPath= -o "$feed/$runtime"
}

for runtime in MonoGame FNA; do
    if [[ $# == 0 ]]; then
        pack "$runtime" src/Forma/Forma.csproj
        for format in Html Xaml; do
            pack "$runtime" "src/Forma.$format.Build/Forma.$format.Build.csproj"
        done
    fi
    for format in Html Xaml; do
        pack "$runtime" "src/Forma.$format.HotReload/Forma.$format.HotReload.csproj"
    done
done

write_view() {
    local format="$1" project="$2" suffix="$3"
    if [[ "$format" == Html ]]; then
        cat >"$project/$suffix.html" <<VIEW
<meta name="f-namespace" content="local=clr-namespace:Smoke">
<link rel="stylesheet" href="$suffix.css">
<div data-class="Smoke.${suffix}View" data-type="local:Model">
  <button id="Action" class="action" data-bind-text="Message" data-on-click="OnClick"></button>
</div>
VIEW
        printf '.action { opacity: 0.75; }\n' >"$project/$suffix.css"
    else
        cat >"$project/$suffix.xaml" <<VIEW
<Container xmlns="https://forma.dev/xaml" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
           xmlns:local="clr-namespace:Smoke" x:Class="Smoke.${suffix}View" x:DataType="local:Model">
  <Button x:Name="Action" Text="{Binding Message}" Opacity="0.75" Pressed="OnClick" />
</Container>
VIEW
    fi
    cat >"$project/${suffix}View.cs" <<CODE
using Forma;
namespace Smoke;
public sealed class ${suffix}View : Container
{
    public ${suffix}View() { DataContext = new Model(); ViewLoader.Load(this); }
    private void OnClick(object? sender, EventArgs args) => ((Model)DataContext!).Message = "clicked";
}
CODE
}

inspect_archives() {
    local runtime="$1" format opposite archive
    for format in Html Xaml; do
        opposite=Html
        [[ "$format" == Html ]] && opposite=Xaml
        for archive in "$feed/$runtime/Forma.$format.Build.$runtime.$version.nupkg" \
                       "$feed/$runtime/Forma.$format.HotReload.$runtime.$version.nupkg"; do
            local entries
            entries="$(unzip -Z1 "$archive")"
            if printf '%s\n' "$entries" | grep -E "Forma\.$opposite\.|XamlX(\.IL\.Cecil)?\.dll"; then
                printf 'Foreign frontend in %s\n' "$archive" >&2
                return 1
            fi
            if [[ "$format" == Xaml ]] && printf '%s\n' "$entries" | grep -qi anglesharp; then
                printf 'HTML parser in %s\n' "$archive" >&2
                return 1
            fi
        done
    done
}

run_cell() {
    local runtime="$1" mode="$2" name="$1-$2"
    local project="$scratch/$name" packages="$scratch/cache/$name"
    local peer_package="MonoGame.Framework.DesktopGL" peer_version="3.8.5"
    if [[ "$runtime" == FNA ]]; then
        peer_package="FNA.NET"
        peer_version="2.2.11.2602"
    fi
    mkdir -p "$project"
    local imports="" checks="" reload_args="" reload_source=""
    if [[ "$mode" == Html || "$mode" == Mixed ]]; then
        imports+="<PackageReference Include=\"Forma.Html.Build.$runtime\" Version=\"$version\" PrivateAssets=\"All\" />"
        if [[ "$mode" == Html ]]; then
            imports+="<PackageReference Include=\"Forma.Html.HotReload.$runtime\" Version=\"$version\" Condition=\"'\$(Configuration)' == 'Debug'\" />"
            reload_args='using ReloadService = Forma.Html.HotReload.HtmlHotReloadService;'
            reload_source=Reload.html
            printf '%s\n' '<div><button id="Reloaded">New</button></div>' > "$project/$reload_source.txt"
            printf '%s\n' '<link rel="stylesheet" href="missing.css"><div></div>' > "$project/InvalidReload.txt"
        fi
        imports+='<FormaWebView Include="Html.html" />'
        checks+='Check(new HtmlView());'
        write_view Html "$project" Html
    fi
    if [[ "$mode" == Xaml || "$mode" == Mixed ]]; then
        imports+="<PackageReference Include=\"Forma.Xaml.Build.$runtime\" Version=\"$version\" PrivateAssets=\"All\" />"
        if [[ "$mode" == Xaml ]]; then
            imports+="<PackageReference Include=\"Forma.Xaml.HotReload.$runtime\" Version=\"$version\" Condition=\"'\$(Configuration)' == 'Debug'\" />"
            reload_args='using ReloadService = Forma.Xaml.HotReload.FormaXamlHotReloadService;'
            reload_source=Reload.xaml
            printf '%s\n' '<Container xmlns="https://forma.dev/xaml"><Button Name="Reloaded" Text="New" /></Container>' > "$project/$reload_source.txt"
            printf '%s\n' '<Container xmlns="https://forma.dev/xaml">' > "$project/InvalidReload.txt"
        fi
        checks+='Check(new XamlView());'
        write_view Xaml "$project" Xaml
    fi
    if [[ -n "$reload_args" ]]; then
        reload_args="#if DEBUG"$'\n'"$reload_args"$'\n'"#endif"
    fi

    cat >"$project/Smoke.csproj" <<PROJECT
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RestoreSources>$feed/$runtime;https://api.nuget.org/v3/index.json</RestoreSources>
    <DefineConstants Condition="'\$(Configuration)' == 'Debug' and '$mode' != 'Mixed'">\$(DefineConstants);ISOLATED_RELOAD</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Forma.$runtime" Version="$version" />
    <PackageReference Include="$peer_package" Version="$peer_version" />
    $imports
  </ItemGroup>
</Project>
PROJECT
    cat >"$project/Program.cs" <<CODE
using System.ComponentModel;
using Forma;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Smoke;
$reload_args
$checks
#if ISOLATED_RELOAD
using (var context = new UIContext())
using (var reload = new ReloadService(context, Directory.GetCurrentDirectory(), watchFiles: false))
{
    const string reloadSource = "$reload_source";
    File.Copy(reloadSource + ".txt", reloadSource, overwrite: true);
    Control current = new Forma.Container();
    context.Add(current);
    using var registration = reload.Register(reloadSource, () => current, (oldView, replacement) =>
    {
        context.Remove(oldView);
        context.Add(replacement);
        current = replacement;
    });
    await reload.RequestReloadAsync(reloadSource);
    if (current.FindName<Button>("Reloaded") != null) throw new Exception("View was swapped before the frame boundary.");
    context.Update(new GameTime(), new MouseState(), new KeyboardState());
    if (current.FindName<Button>("Reloaded")?.Text != "New") throw new Exception("Packaged reload did not rebuild the view.");

    var lastGood = current;
    File.Copy("InvalidReload.txt", reloadSource, overwrite: true);
    await reload.RequestReloadAsync(reloadSource);
    context.Update(new GameTime(), new MouseState(), new KeyboardState());
    if (!ReferenceEquals(lastGood, current)) throw new Exception("An invalid reload replaced the last valid view.");
    File.Delete(reloadSource);
    Console.WriteLine("packaged reload passed");
}
#endif
Console.WriteLine("compiled views passed");
static void Check(Control root)
{
    using var context = new UIContext();
    context.Add(root);
    var button = root.FindName<Button>("Action") ?? throw new Exception("Named control was not found.");
    if (button.Text != "ready" || button.Opacity != 0.75f) throw new Exception("Initial binding or style failed.");
    context.SetFocus(button);
    context.InjectKeyPress(Keys.Enter);
    context.InjectKeyRelease(Keys.Enter);
    if (button.Text != "clicked") throw new Exception("Compiled handler or binding update failed.");
}
namespace Smoke
{
    public sealed class Model : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        private string _message = "ready";
        public string Message
        {
            get => _message;
            set { _message = value; PropertyChanged?.Invoke(this, new(nameof(Message))); }
        }
    }
}
CODE
    (
        cd "$project"
        export NUGET_PACKAGES="$packages"
        # Ephemeral runners discard the scratch directory after a failed step.
        report_failure() {
            local result=$? log
            if (( result != 0 )); then
                for log in debug.log release.log native.log; do
                    if [[ -f "$log" ]]; then tail -n 60 "$log" >&2; fi
                done
            fi
            exit "$result"
        }
        trap report_failure EXIT
        export SDL_VIDEODRIVER=offscreen
        dotnet run -m:1 --configuration Debug >debug.log 2>&1
        grep -q 'compiled views passed' debug.log
        if [[ "$mode" != Mixed ]]; then
            grep -q 'packaged reload passed' debug.log
            local opposite=Html
            [[ "$mode" == Html ]] && opposite=Xaml
            if grep -Eqi "Forma\.$opposite\.|XamlX(\.IL\.Cecil)?\.dll" obj/project.assets.json ||
                { [[ "$mode" == Xaml ]] && grep -qi 'AngleSharp' obj/project.assets.json; }; then
                printf 'Foreign frontend in isolated %s consumer\n' "$name" >&2
                exit 1
            fi
        fi
        dotnet publish -m:1 --configuration Release -o release >release.log 2>&1
        if [[ -n "$(find release -type f \( -iname '*HotReload*' -o -iname 'Forma.*.Compiler*' -o -iname 'Forma.ViewCompiler*' -o -iname 'Forma.*.Build*' -o -iname 'Forma.ViewEmitter*' -o -iname '*.formaview' -o -iname '*.xaml' -o -iname '*.html' -o -iname '*.css' \) -print)" ]]; then
            printf 'Authoring assets leaked into %s release\n' "$name" >&2
            exit 1
        fi
        dotnet release/Smoke.dll | grep -q 'compiled views passed'
        if [[ "$native" == true && "$mode" != Mixed ]]; then
            dotnet publish -m:1 --configuration Release -r osx-arm64 -p:PublishAot=true -o native >native.log 2>&1
            ./native/Smoke | grep -q 'compiled views passed'
        fi
    )
    printf '%s: package build and release passed%s.\n' "$name" "$([[ "$native" == true && "$mode" != Mixed ]] && printf ', including NativeAOT' || true)"
}

for runtime in MonoGame FNA; do
    inspect_archives "$runtime"
    for mode in Html Xaml Mixed; do run_cell "$runtime" "$mode"; done
done
