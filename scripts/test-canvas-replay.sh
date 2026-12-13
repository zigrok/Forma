#!/usr/bin/env bash
# Run the same solid-path commands in pinned Chromium and the standalone Forma runtime peers.
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
fixture="$root/tests/Forma.CanvasReplayFixture"
harness="$root/tests/Forma.HtmlFidelity/harness"
output="${1:-$root/artifacts/canvas-replay}"
mkdir -p "$output"
output="$(cd "$output" && pwd)"
cd "$root"

host="$(uname -s)"
case "$host" in
  Linux)
    if ! command -v xvfb-run >/dev/null; then
      printf 'Install Xvfb to run the Linux graphics peers.\n' >&2
      exit 2
    fi
    display=(xvfb-run -a -s '-screen 0 1440x900x24 +extension GLX')
    ;;
  Darwin) display=() ;;
  *) printf 'The Canvas replay runner supports macOS and Linux.\n' >&2; exit 2 ;;
esac

if [[ ! -f external/XamlX/src/XamlX/XamlX.csproj ]]; then
  git submodule update --init external/XamlX
fi
npm --prefix "$harness" ci --no-audit --no-fund
PLAYWRIGHT_SKIP_BROWSER_GC=1 "$harness/node_modules/.bin/playwright" install chromium --only-shell

for runtime in MonoGame FNA; do
  project="$fixture/Forma.CanvasReplayFixture.csproj"
  properties=(-p:FormaHostPropsPath= -p:FormaRuntime="$runtime")
  environment=()
  case "$runtime" in
    MonoGame)
      label=monogame
      properties+=(-p:MonoGamePlatform=DesktopGL)
      if [[ "$host" == Linux ]]; then environment=(LIBGL_ALWAYS_SOFTWARE=1 SDL_VIDEODRIVER=x11); fi
      ;;
    FNA)
      label=fna
      if [[ "$host" == Linux ]]; then
        environment=(LIBGL_ALWAYS_SOFTWARE=1 SDL_VIDEODRIVER=offscreen FNA3D_FORCE_DRIVER=OpenGL FNA3D_OPENGL_WINDOW_DEPTHSTENCILFORMAT=None)
      fi
      ;;
  esac
  dotnet build "$project" -c Release -m:1 "${properties[@]}" --nologo
  env ${environment[@]+"${environment[@]}"} ${display[@]+"${display[@]}"} dotnet run --project "$project" -c Release "${properties[@]}" --no-build -- \
    "$fixture/commands.json" "$output" "$label"
done
node "$harness/canvas-replay.mjs" "$output" monogame fna
