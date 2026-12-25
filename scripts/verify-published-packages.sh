#!/usr/bin/env bash
set -euo pipefail

repository_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
manifest_path="$repository_root/scripts/release-packages.json"
version="${1:-$(dotnet msbuild "$repository_root/src/Forma/Forma.csproj" -p:FormaRuntime=MonoGame -getProperty:Version -nologo)}"
local_feed="${2:-}"
verification_root="$(mktemp -d "${FORMA_PUBLISHED_PACKAGE_CHECK_DIR:-${TMPDIR:-/tmp}}/forma-install.XXXXXXXX")"
trap 'rm -rf "$verification_root"' EXIT
cd "$verification_root"
source_url=https://api.nuget.org/v3/index.json
sources=(--source "$source_url")
tool_source="$source_url"
if [[ -n "$local_feed" ]]; then
  test -d "$local_feed"
  sources+=(--source "$local_feed")
  tool_source="$local_feed"
fi

# Check both tool and library availability. An empty cache cannot substitute a later preview.
jq -er '(.packages + .tools)[] | [.id, (.command // "-")] | @tsv' "$manifest_path" > manifest.tsv
while IFS=$'\t' read -r package_id command; do
  normalized_id="$(printf '%s' "$package_id" | tr '[:upper:]' '[:lower:]')"
  if [[ -z "$local_feed" ]]; then
    curl --fail --silent --show-error --location --retry 20 --retry-delay 15 --retry-all-errors \
      --output /dev/null "https://api.nuget.org/v3-flatcontainer/$normalized_id/$version/$normalized_id.$version.nupkg"
  else
    test -s "$local_feed/$package_id.$version.nupkg"
  fi

  export NUGET_PACKAGES="$verification_root/$package_id/packages"
  if [[ "$command" != "-" ]]; then
    dotnet tool install "$package_id" --tool-path "$verification_root/$package_id/bin" \
      --version "$version" --no-http-cache --source "$tool_source"
    "$verification_root/$package_id/bin/$command" --help >/dev/null
  else
    mkdir -p "$package_id"
    cat >"$package_id/Consumer.csproj" <<XML
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="$package_id" Version="[$version]" />
  </ItemGroup>
</Project>
XML
    dotnet restore "$package_id/Consumer.csproj" "${sources[@]}" --force --no-http-cache --nologo
    if [[ -n "$local_feed" ]]; then
      cmp "$local_feed/$package_id.$version.nupkg" "$NUGET_PACKAGES/$normalized_id/$version/$normalized_id.$version.nupkg"
    fi
  fi
  printf 'Verified %s %s.\n' "$package_id" "$version"
done < manifest.tsv
