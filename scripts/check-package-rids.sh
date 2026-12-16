#!/usr/bin/env bash
set -euo pipefail

# Validate each package flavor with an empty, isolated restore and the normal publish pipeline.
# Usage: check-package-rids.sh <package-feed-root> [concurrent-jobs]
repository_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
package_root="$(cd "${1:?Package feed root is required.}" && pwd)"
jobs="${2:-1}"
consumer_project="$repository_root/tests/Forma.PackageConsumer/Forma.PackageConsumer.csproj"
if [[ ! "$jobs" =~ ^[1-9][0-9]*$ ]]; then
  printf 'Concurrent jobs must be a positive integer.\n' >&2
  exit 2
fi

work_dir="$(mktemp -d "$package_root/.rid-check.XXXXXX")"
# Each RID still resolves into an empty global-packages folder. Reuse HTTP
# responses only within this invocation to avoid downloading the same packages.
export NUGET_HTTP_CACHE_PATH="$work_dir/http-cache"
pids=()
logs=()
failed=0
# shellcheck disable=SC2329
cleanup() {
  local pid
  for pid in ${pids[@]+"${pids[@]}"}; do
    kill "$pid" 2>/dev/null || true
  done
  wait || true
  rm -rf "$work_dir"
}
trap cleanup EXIT

restore_and_publish() {
  local runtime="$1" rid="$2" consumer_cache="$3" publish_dir="$4"
  shift 4
  local workspace="${publish_dir%/*}"
  local project_options=(
    -p:FormaRuntime="$runtime"
    -p:IncludeFormaMedia=false
    -p:FormaPackageSource="$package_root/$runtime"
    -p:BaseIntermediateOutputPath="$workspace/obj/"
    -p:BaseOutputPath="$workspace/bin/"
    "$@"
  )

  NUGET_PACKAGES="$consumer_cache" dotnet restore "$consumer_project" \
    -r "$rid" --nologo "${project_options[@]}"
  NUGET_PACKAGES="$consumer_cache" dotnet publish "$consumer_project" \
    --configuration Release -r "$rid" --self-contained false --no-restore --nologo \
    -p:PublishDir="$publish_dir/" "${project_options[@]}"
}

validate_core_rid() {
  local runtime="$1"
  local rid="$2"
  local consumer_cache="$work_dir/core/$runtime/$rid/packages"
  local publish_dir="$work_dir/core/$runtime/$rid/publish"

  restore_and_publish "$runtime" "$rid" "$consumer_cache" "$publish_dir"
  for forbidden_package in freetypesharp harfbuzzsharp harfbuzzsharp.nativeassets.linux svg.skia skiasharp skiasharp.nativeassets.linux.nodependencies shimskiasharp; do
    if [[ -d "$consumer_cache/$forbidden_package" ]]; then
      printf 'Core-only %s/%s consumer unexpectedly resolved %s.\n' "$runtime" "$rid" "$forbidden_package" >&2
      exit 1
    fi
  done
  if find "$publish_dir" -type f \( -iname '*freetype*' -o -iname '*harfbuzz*' -o -iname '*skia*' -o -iname 'Forma.Svg*' \) -print -quit | grep -q .; then
    printf 'Core-only %s/%s consumer unexpectedly copied optional native assets.\n' "$runtime" "$rid" >&2
    exit 1
  fi
  bash "$repository_root/scripts/inspect-native-imports.sh" "$publish_dir"
}

validate_dynamic_rid() {
  local runtime="$1"
  local rid="$2"
  local consumer_cache="$work_dir/dynamic/$runtime/$rid/packages"
  local publish_dir="$work_dir/dynamic/$runtime/$rid/publish"
  local freetype_asset
  local harfbuzz_asset

  case "$rid" in
    win-*) freetype_asset='freetype.dll'; harfbuzz_asset='libHarfBuzzSharp.dll' ;;
    linux-*) freetype_asset='libfreetype.so'; harfbuzz_asset='libHarfBuzzSharp.so' ;;
    osx-*) freetype_asset='libfreetype.dylib'; harfbuzz_asset='libHarfBuzzSharp.dylib' ;;
    *) printf 'No dynamic-text asset mapping for %s.\n' "$rid" >&2; exit 2 ;;
  esac

  restore_and_publish "$runtime" "$rid" "$consumer_cache" "$publish_dir" \
    -p:IncludeDynamicText=true
  for native_asset in "$freetype_asset" "$harfbuzz_asset"; do
    if [[ ! -f "$publish_dir/$native_asset" ]]; then
      printf 'Dynamic-text %s/%s consumer did not publish %s.\n' "$runtime" "$rid" "$native_asset" >&2
      exit 1
    fi
  done
}

validate_svg_rid() {
  local runtime="$1"
  local rid="$2"
  local consumer_cache="$work_dir/svg/$runtime/$rid/packages"
  local publish_dir="$work_dir/svg/$runtime/$rid/publish"
  local skia_asset

  case "$rid" in
    win-*) skia_asset='libSkiaSharp.dll' ;;
    linux-*) skia_asset='libSkiaSharp.so' ;;
    osx-*) skia_asset='libSkiaSharp.dylib' ;;
    *) printf 'No SVG native asset mapping for %s.\n' "$rid" >&2; exit 2 ;;
  esac

  restore_and_publish "$runtime" "$rid" "$consumer_cache" "$publish_dir" \
    -p:IncludeFormaSvg=true
  if [[ ! -f "$publish_dir/$skia_asset" ]]; then
    printf 'SVG %s/%s consumer did not publish %s.\n' "$runtime" "$rid" "$skia_asset" >&2
    exit 1
  fi
}

wait_for_first() {
  if ! wait "${pids[0]}"; then
    cat "${logs[0]}" >&2
    failed=1
  else
    tail -1 "${logs[0]}"
  fi
  pids=("${pids[@]:1}")
  logs=("${logs[@]:1}")
}

queue() {
  local flavor="$1" runtime="$2" rid="$3"
  local log="$work_dir/$flavor-$runtime-$rid.log"
  (
    started=$SECONDS
    case "$flavor" in
      core) validate_core_rid "$runtime" "$rid" ;;
      dynamic) validate_dynamic_rid "$runtime" "$rid" ;;
      svg) validate_svg_rid "$runtime" "$rid" ;;
    esac
    printf 'Checked %s %s/%s in %ss.\n' "$flavor" "$runtime" "$rid" "$((SECONDS - started))"
  ) >"$log" 2>&1 &
  pids+=("$!")
  logs+=("$log")
  if (( ${#pids[@]} >= jobs )); then
    wait_for_first
  fi
}

while read -r flavor runtime rids; do
  for rid in $rids; do
    queue "$flavor" "$runtime" "$rid"
  done
done <<'MATRIX'
core MonoGame win-x64 win-arm64 linux-x64 linux-arm64 osx-x64 osx-arm64
core FNA win-x64 linux-x64 linux-arm64 osx-x64 osx-arm64
dynamic MonoGame win-x64 win-arm64 linux-x64 osx-x64 osx-arm64
dynamic FNA win-x64 linux-x64 osx-x64 osx-arm64
svg MonoGame win-x64 win-arm64 linux-x64 linux-arm64 osx-x64 osx-arm64
svg FNA win-x64 linux-x64 linux-arm64 osx-x64 osx-arm64
MATRIX

while (( ${#pids[@]} > 0 )); do
  wait_for_first
done
exit "$failed"
