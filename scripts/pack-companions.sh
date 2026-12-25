#!/usr/bin/env bash
# SPDX-License-Identifier: MIT
set -euo pipefail
cd "$(dirname "$0")/.."
out="$PWD/Artifacts/companions"
mkdir -p "$out"
for rid in ios-arm64 iossimulator-arm64; do
  RID="$rid" bash native/ios/build.sh
done
python3 -B native/ios/font-notices.py Artifacts/ios
for project in Testing Accessibility DynamicText Svg.ThorVG; do
  args=(-m:1 -c Release -p:FormaRuntime=MonoGame -o "$out")
  case "$project" in
    DynamicText|Svg.ThorVG) args+=("-p:CustomAfterDirectoryBuildProps=$PWD/native/ios/Pack.props") ;;
  esac
  dotnet pack "src/Forma.$project" "${args[@]}"
done
export GITHUB_SHA="${GITHUB_SHA:-$(git rev-parse HEAD)}"
python3 -B scripts/companions.py validate
python3 -B scripts/test-companions.py
bash scripts/test-ios-companions.sh
