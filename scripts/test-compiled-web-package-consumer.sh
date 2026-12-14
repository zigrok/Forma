#!/usr/bin/env bash
set -euo pipefail

# Pack both peers, compare independent clean builds, then publish and run without a graphics device.
repo="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd -P)"
cd "$repo"
output="$(mktemp -d "${TMPDIR:-/tmp}/forma-compiled-web.XXXXXXXX")"
output="$(cd "$output" && pwd -P)"
printf 'Compiled web proof: %s\n' "$output"
fixture="$repo/tests/Forma.CompiledWeb.PackageConsumer"
app=Forma.CompiledWeb.PackageConsumer
version=0.0.0-compiled-web-proof

case "$(uname -s)/$(uname -m)" in
  Darwin/arm64) rid=osx-arm64 ;;
  Linux/aarch64) rid=linux-arm64 ;;
  Linux/x86_64) rid=linux-x64 ;;
  *) printf 'Unsupported proof host.\n' >&2; exit 2 ;;
esac

if [[ $# == 0 ]]; then set -- MonoGame FNA; fi
for runtime in "$@"; do
    case "$runtime" in MonoGame|FNA) ;; *) exit 2 ;; esac
    proof="$output/$runtime"
    feed="$proof/packages"
    mkdir -p "$feed"
    common=(-c Release -p:FormaHostPropsPath= -p:FormaRuntime="$runtime")
    for project in Forma Forma.Xaml.Build; do
      dotnet pack "$repo/src/$project" "${common[@]}" -p:FormaVersion="$version" -o "$feed" \
        > "$proof/pack-$project.log" 2>&1
    done
    shasum -a 256 "$feed/"*.nupkg > "$proof/packages.sha256"

    for mode in clean-a clean-b trimmed aot; do
      run="$proof/$mode"
      mkdir "$run"
      cp "$fixture/"{Program.cs,ProbeView.html,probe.css,"$app.csproj"} "$repo/"{Directory.Build.props,Directory.Build.rsp,global.json} "$run/"
      args=("${common[@]}" -p:FormaPackageSource="$feed" -p:FormaPackageVersion="$version" -p:PathMap="$run=/_/")
      cd "$run"
      if [[ "$mode" == clean-* ]]; then
        NUGET_PACKAGES="$proof/cache" dotnet build "${args[@]}" > build.log 2>&1
        assembly="bin/$runtime/Release/net10.0/$app.dll"
        dotnet run --file "$fixture/InspectEmission.cs" -- "$assembly" > emission.il 2> inspect.log
        shasum -a 256 "$assembly" > assembly.sha256
      else
        aot=false
        if [[ "$mode" == aot ]]; then aot=true; fi
        NUGET_PACKAGES="$proof/cache" dotnet publish "${args[@]}" -r "$rid" --self-contained \
          -p:PublishTrimmed=true -p:TrimMode=link -p:PublishAot="$aot" -o publish > publish.log 2>&1
        if grep -E 'warning IL[0-9]+' publish.log |
            grep -Ev '(FNA\.NET|MonoGame\.Framework)\.dll : warning IL2104:'; then
          exit 1
        fi
        find publish -type f | LC_ALL=C sort > publish-files.txt
        if grep -Ei '/([^/]+\.(html|css|xaml)|AngleSharp[^/]*|Mono\.Cecil[^/]*|XamlX[^/]*|Forma\.Xaml\.(Build|Compiler|HotReload)[^/]*)$' publish-files.txt; then
          exit 1
        fi
        file "publish/$app" > executable.txt
        "./publish/$app" > run.log 2>&1
        grep -Fx 'PASS: typed state, action, repeat insertion, localization, and Canvas callback' run.log
      fi
      cd "$repo"
    done
    cmp "$proof/clean-a/emission.il" "$proof/clean-b/emission.il"
    printf '%s: two clean builds emitted equivalent version 1 UI data.\n' "$runtime"
done
