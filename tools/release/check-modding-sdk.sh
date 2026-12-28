#!/usr/bin/env bash
# Check the actual release packages with fresh mod projects. Restore the solution once to prime the dependency cache.
#   bash tools/release/check-modding-sdk.sh <version> [existing-package-directory]
set -euo pipefail

version="${1:?usage: check-modding-sdk.sh <version> [existing-package-directory]}"
[[ "$version" =~ ^[0-9][0-9A-Za-z.-]*$ ]] || { echo "Expected a package version" >&2; exit 1; }
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
mkdir -p "$root/artifacts"
work="$(mktemp -d "$root/artifacts/sdk-check.XXXXXXXX")"
echo "Checking SDK $version in $work"
mkdir "$work/feed" "$work/client"
if [[ -n "${2:-}" ]]; then
    cp "$2"/OpenIGI.*."$version".nupkg "$work/feed/"
else
    bash "$root/tools/release/pack-modding-sdk.sh" "$version" "$work/feed"
fi

# Read third-party dependencies from the existing cache. Only our private feed may supply OpenIGI packages.
cache="$(dotnet nuget locals global-packages --list --force-english-output | tr -d '\r')"
cd "$work/client"
unset OPENIGI_ROOT NUGET_PACKAGES
echo '<Project />' > Directory.Build.props
echo '<Project />' > Directory.Build.targets
cp "$root/Directory.Packages.props" .
cat > NuGet.Config <<'EOF'
<configuration>
  <config><add key="globalPackagesFolder" value="../packages" /></config>
  <packageSources><clear /><add key="sdk" value="../feed" /></packageSources>
  <packageSourceMapping>
    <clear />
    <packageSource key="sdk"><package pattern="OpenIGI.*" /></packageSource>
    <packageSource key="dependencies"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
EOF
dotnet nuget add source "${cache#*: }" --name dependencies --configfile NuGet.Config

# Keep the author's installed templates and SDK resolution independent of this checkout.
hive=(--debug:custom-hive "$work/hive")
dotnet new install "$work/feed/OpenIGI.Modding.Templates.$version.nupkg" "${hive[@]}"
new_mod() { dotnet new openigi-mod -n "$1" --modId "$2" --kind "$2" "${hive[@]}"; }
new_mod CustomCode code
new_mod DataPack data
new_mod Census guard-count
new_mod Logbook mission-log
new_mod MyLook shader
mkdir -p DataPack/data/common
printf 'field kit' > DataPack/data/common/inventory.txt

# Compile the template, then verify all of its generated forms are reproducible.
shader_tool="$root/tools/OpenIGI.Tools.ShaderBuild"
dotnet run --project "$shader_tool" -c Release --no-restore -- --project "$PWD/MyLook/shaders"
dotnet run --project "$shader_tool" -c Release --no-build -- --project "$PWD/MyLook/shaders" --check

mkdir Tests
cp "$root/sdk/DistributionTests/DistributionTests.cs" Tests/
sed "s/SDK_VERSION/$version/" "$root/sdk/DistributionTests/DistributionTests.csproj.in" > Tests/DistributionTests.csproj
dotnet test Tests/DistributionTests.csproj -c Release -p:OpenIgiFromSource=false
