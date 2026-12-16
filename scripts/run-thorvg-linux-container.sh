#!/usr/bin/env bash
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$repo_root"

THORVG_ARTIFACTS_DIR="$repo_root/artifacts/native/thorvg/linux-x64" bash scripts/build-thorvg-spike.sh

for runtime in MonoGame FNA; do
    dotnet test tests/Forma.ThorVG.Tests/Forma.ThorVG.Tests.csproj \
        --configuration Release -p:FormaRuntime="$runtime" --nologo
done

bash scripts/test-svg-package-consumers.sh
bash scripts/compare-svg-backends.sh
THORVG_AOT_RID=linux-x64 bash scripts/test-thorvg-nativeaot.sh
bash scripts/test-thorvg-static-host.sh --use-built-archive

THORVG_SANITIZE=true THORVG_ARTIFACTS_DIR=/tmp/forma-thorvg-linux-sanitized \
    bash scripts/build-thorvg-spike.sh
