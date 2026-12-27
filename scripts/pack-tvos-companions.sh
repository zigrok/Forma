#!/usr/bin/env bash
# SPDX-License-Identifier: MIT
# Experimental, local only. Keep these packages out of the release feed.
set -euo pipefail
cd "$(dirname "$0")/.."
for rid in tvos-arm64 tvossimulator-arm64; do
  RID="$rid" bash native/ios/build.sh
done
python3 -B native/ios/font-notices.py Artifacts/ios tvOS
for project in DynamicText Svg.ThorVG; do
  dotnet pack "src/Forma.$project" -m:1 -c Release -p:FormaRuntime=MonoGame \
    -o "$PWD/Artifacts/tvos-companions" -p:FormaApplePlatform=tvOS \
    "-p:CustomAfterDirectoryBuildProps=$PWD/native/ios/Pack.props"
done

# Exercise the actual transitive targets without installing a tvOS runtime.
root=$(mktemp -d)
trap 'rm -r "$root"' EXIT
for project in DynamicText Svg.ThorVG; do
  unzip -q Artifacts/tvos-companions/Forma."$project".MonoGame.tvOS.*.nupkg \
    'buildTransitive/*' -d "$root/$project"
done
cat >"$root/test.proj" <<'XML'
<Project>
  <Import Project="*/buildTransitive/*.targets" />
  <Target Name="Check" DependsOnTargets="CheckFormaAppleRuntime">
    <Error Condition="'@(NativeReference->Count())' != '$(ExpectedNative)' or '@(Compile->Count())' != '$(ExpectedInitializers)'"
           Text="Unexpected native references or package initializers." />
  </Target>
</Project>
XML
for rid in tvos-arm64 tvossimulator-arm64; do
  dotnet msbuild "$root/test.proj" -t:Check -p:OutputType=Exe -p:RuntimeIdentifier="$rid" -p:ExpectedNative=4 -p:ExpectedInitializers=2
  dotnet msbuild "$root/test.proj" -t:Check -p:OutputType=Library -p:RuntimeIdentifier="$rid" -p:ExpectedNative=0 -p:ExpectedInitializers=0
done
if dotnet msbuild "$root/test.proj" -t:CheckFormaAppleRuntime -p:OutputType=Exe -p:RuntimeIdentifier=ios-arm64 >"$root/invalid.log"; then
  echo "Unexpectedly accepted an iOS runtime." >&2
  exit 1
fi
grep -q 'Forma requires an ARM64' "$root/invalid.log"
