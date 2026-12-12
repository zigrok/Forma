#!/usr/bin/env bash
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"
cd "$root"
project="$root/tests/Forma.HtmlFidelity"
backend="${FORMA_FIDELITY_BACKEND:-Forma}"
case "$backend" in
  Forma) default_output="$root/artifacts/html-fidelity-forma" ;;
  ThorVG) default_output="$root/artifacts/html-fidelity-thorvg" ;;
  *) printf 'Set FORMA_FIDELITY_BACKEND to Forma or ThorVG.\n' >&2; exit 2 ;;
esac
output="${1:-$default_output}"
mkdir -p "$output"
output="$(cd "$output" && pwd)"
case "$(uname -s)-$(uname -m)" in
  Darwin-arm64) rid=osx-arm64 ;;
  Darwin-x86_64) rid=osx-x64 ;;
  Linux-x86_64) rid=linux-x64 ;;
  Linux-aarch64) rid=linux-arm64 ;;
  *) printf 'This Phase 0 runner supports macOS and Linux.\n' >&2; exit 2 ;;
esac

npm --prefix "$project/harness" ci --no-audit --no-fund
PLAYWRIGHT_SKIP_BROWSER_GC=1 "$project/harness/node_modules/.bin/playwright" install chromium --only-shell
node --test "$project/harness/compare.test.mjs"
properties=(-p:PublishAot=true -p:FormaHostPropsPath= -p:FormaRuntime=MonoGame -p:MonoGamePlatform=DesktopGL)
if [[ "$backend" == ThorVG ]]; then
  case "$rid" in osx-arm64|linux-x64) ;; *) printf 'ThorVG static linking is only enabled for macOS arm64 and Linux x64.\n' >&2; exit 2 ;; esac
  thorvg_artifacts="$root/artifacts/native/thorvg/fidelity-$rid-host-allocator"
  archive="$thorvg_artifacts/output/libforma_thorvg.a"
  if [[ ! -f "$archive" ]]; then
    if [[ "$rid" == osx-arm64 ]]; then
      MACOSX_DEPLOYMENT_TARGET=12.0 THORVG_ARTIFACTS_DIR="$thorvg_artifacts" bash "$root/scripts/build-thorvg-spike.sh"
    else
      THORVG_ARTIFACTS_DIR="$thorvg_artifacts" bash "$root/scripts/build-thorvg-spike.sh"
    fi
  fi
  properties+=(-p:FidelityBackend=ThorVG -p:FormaThorvgStaticLink=true "-p:FidelityThorvgArchive=$archive")
fi
dotnet publish "$project/Forma.HtmlFidelity.csproj" -c Release -r "$rid" --self-contained \
  "${properties[@]}" -m:1 -o "$output/native" --nologo 2>&1 | tee "$output/publish.log"
assets=$(dotnet msbuild "$project/Forma.HtmlFidelity.csproj" "${properties[@]}" -getProperty:ProjectAssetsFile)
file "$output/native/Forma.HtmlFidelity" | tee "$output/executable.txt"
node "$project/harness/run.mjs" "$output" "$output/native/Forma.HtmlFidelity" "$rid" "$assets"
