#!/usr/bin/env bash
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
case "$(uname -s)-$(uname -m)" in
    Darwin-arm64) rid="osx-arm64"; abi_symbol='_forma_thorvg_abi_version' ;;
    Linux-x86_64) rid="linux-x64"; abi_symbol='forma_thorvg_abi_version' ;;
    *) printf 'ThorVG static managed reference host has no declared RID for %s-%s.\n' "$(uname -s)" "$(uname -m)" >&2; exit 2 ;;
esac
output="$repo_root/artifacts/nativeaot/thorvg-static/$rid"
artifacts_dir="$repo_root/artifacts/native/thorvg/$rid"
archive="$artifacts_dir/output/libforma_thorvg.a"

if [[ "$rid" == osx-arm64 ]]; then
    export MACOSX_DEPLOYMENT_TARGET="${MACOSX_DEPLOYMENT_TARGET:-12.0}"
fi
case "$#:${1:-}" in
    0:) THORVG_ARTIFACTS_DIR="$artifacts_dir" bash "$repo_root/scripts/build-thorvg-spike.sh" ;;
    1:--use-built-archive) ;;
    *) printf 'Usage: %s [--use-built-archive]\n' "$0" >&2; exit 2 ;;
esac
if [[ ! -s "$archive" ]]; then
    printf 'ThorVG static archive is missing or empty: %s\n' "$archive" >&2
    exit 1
fi
rm -rf "$output"
dotnet publish "$repo_root/tests/Forma.ThorVG.StaticHost/Forma.ThorVG.StaticHost.csproj" \
    --configuration Release --runtime "$rid" --self-contained true \
    -p:FormaRuntime=MonoGame -p:FormaThorvgStaticLink=true \
    --output "$output" --nologo

if find "$output" -type f \( -name 'libforma_thorvg.dylib' -o -name 'libforma_thorvg.so' \) -print -quit | grep -q .; then
    printf 'Static ThorVG host unexpectedly contains a dynamic Forma ThorVG library.\n' >&2
    exit 1
fi
"$output/Forma.ThorVG.StaticHost"
nm -g "$archive" > "$output/static-symbols.txt"
grep -q "$abi_symbol" "$output/static-symbols.txt"
if grep -Eq ' [TW] _?_Z(n[aw]m|d[al]Pv(m)?)$' "$output/static-symbols.txt"; then
    printf 'Static ThorVG archive defines a process-wide C++ allocation operator.\n' >&2
    exit 1
fi
if { command -v otool >/dev/null && otool -L "$output/Forma.ThorVG.StaticHost" || ldd "$output/Forma.ThorVG.StaticHost"; } | grep -q 'forma_thorvg'; then
    printf 'Static ThorVG host retained a dynamic Forma ThorVG import.\n' >&2
    exit 1
fi
