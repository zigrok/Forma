#!/usr/bin/env bash
# Copyright (c) 2026 Igor Hipólito Vieira
# SPDX-License-Identifier: MIT

set -euo pipefail

if [[ $# -ne 3 || ( "$1" != viewport-media && "$1" != shadow-linux ) ]]; then
  echo "Usage: $0 <viewport-media|shadow-linux> <verified-wpt-cache> <output-dir>" >&2
  exit 2
fi

lane=$1
cache=$2
out=$3
mkdir -p "$out"
out=$(cd "$out" && pwd)
harness=tests/Forma.HtmlFidelity/harness
status=0

run_logged() {
  local log=$1
  local result=0
  shift
  "$@" > "$out/$log.log" 2>&1 || result=$?
  cat "$out/$log.log"
  if (( result != 0 )); then
    status=1
  fi
  return "$result"
}

if [[ "$lane" == viewport-media ]]; then
  project=tests/Forma.Xaml.Build.Integration
  hosts=()
  for peer in MonoGame FNA; do
    if run_logged "$peer-build" dotnet build "$project" -m:1 -c Release \
        -p:FormaHostPropsPath= -p:FormaRuntime="$peer" --nologo; then
      hosts+=("$project/bin/$peer/Release/net10.0/Forma.Xaml.Build.Integration.dll")
    else
      hosts+=("$out/$peer-build-failed.dll")
    fi
  done
  run_logged compare node "$harness/wpt-viewport-media.mjs" "$cache" "$out/paired" "${hosts[@]}" || :
else
  filter='FullyQualifiedName~SharpOuterShadowWptAdaptationPaintsOnlyOutsideTheBorderBox|FullyQualifiedName~RoundedOuterShadowWptAdaptationPaintsSmallCorners'
  for peer in MonoGame FNA; do
    sdl_driver=x11
    if [[ "$peer" == FNA ]]; then
      sdl_driver=offscreen
    fi
    rm -f "$out/$peer-sharp.png" "$out/$peer-rounded.png"
    run_logged "$peer-render" env -u VK_ICD_FILENAMES -u VK_DRIVER_FILES \
      LIBGL_ALWAYS_SOFTWARE=1 SDL_VIDEODRIVER="$sdl_driver" SDL_AUDIODRIVER=dummy \
      FNA3D_FORCE_DRIVER=OpenGL FNA3D_OPENGL_WINDOW_DEPTHSTENCILFORMAT=None \
      FORMA_WPT_SHADOW_PNG="$out/$peer-sharp.png" FORMA_WPT_ROUNDED_SHADOW_PNG="$out/$peer-rounded.png" \
      xvfb-run -a -s '-screen 0 1440x900x24 +extension GLX' \
      dotnet test tests/Forma.RenderTests -m:1 -c Release -p:FormaHostPropsPath= \
      -p:FormaRuntime="$peer" --nologo --filter "$filter" || :
  done
  for shape in sharp rounded; do
    run_logged "compare-$shape" node "$harness/wpt-$shape-outer-shadow.mjs" "$cache" "$out/paired-$shape" \
      "$out/MonoGame-$shape.png" "$out/FNA-$shape.png" || :
  done
fi
exit "$status"
