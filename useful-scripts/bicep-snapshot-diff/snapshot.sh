#!/usr/bin/env bash
#
# Snapshots every Bicep template under infrastructure/templates for two versions of the repo, then compares the
# resources that each would deploy. Runs entirely locally with "az bicep snapshot" - no Azure login is needed.
#
# Usage: snapshot.sh <base ref> <head ref | WORKTREE> <output directory> [environment] [variant]
#
#   base ref / head ref  Any git ref. Use WORKTREE as the head to include uncommitted changes.
#   output directory     Where the exported trees and snapshots go. Must be outside the repo, because
#                        "az bicep snapshot" writes its output beside each input file.
#   environment          dev (default), test, preprod or prod.
#   variant              legacy (default) or elz.
#
# Set SNAPSHOT_SUBSCRIPTION to use a particular resource name prefix (the pipelines' "subscription" variable) rather
# than the default for the environment and variant. See the README.
#
set -euo pipefail

if [ $# -lt 3 ]; then
  sed -n '2,18p' "$0"
  exit 1
fi

baseRef=$1
headRef=$2
outDir=$3
environment=${4:-dev}
variant=${5:-legacy}

scriptDir=$(cd "$(dirname "$0")" && pwd)
repoRoot=$(git -C "$scriptDir" rev-parse --show-toplevel)

mkdir -p "$outDir"
outDir=$(cd "$outDir" && pwd)
case "$outDir/" in
  "$repoRoot"/*)
    echo "The output directory must be outside the repo ($repoRoot)." >&2
    exit 1
    ;;
esac

if [ "$variant" == "elz" ]; then
  paramSubDir=parameters/elz
else
  paramSubDir=parameters
fi

# The prefix for resource names, which the pipelines pass to every template as "subscription" (and to the app settings
# templates as "environmentIdentifier") from the environment's variable group. Legacy uses the real prefixes. ELZ uses
# placeholders of the same length, to keep the real ELZ prefixes out of the repo.
case "$variant-$environment" in
  legacy-dev) defaultSubscription=s101d01 ;;
  legacy-test) defaultSubscription=s101t01 ;;
  legacy-preprod) defaultSubscription=s101p02 ;;
  legacy-prod) defaultSubscription=s101p01 ;;
  elz-dev) defaultSubscription=s000d01 ;;
  elz-test) defaultSubscription=s000t01 ;;
  elz-preprod) defaultSubscription=s000p02 ;;
  elz-prod) defaultSubscription=s000p01 ;;
  *)
    echo "Unknown environment or variant: $environment $variant." >&2
    exit 1
    ;;
esac
subscription=${SNAPSHOT_SUBSCRIPTION:-$defaultSubscription}

# Exports the infrastructure folder of a ref (or of the working tree, including untracked files) into a directory.
export_tree() {
  local ref=$1
  local dest=$2
  rm -rf "$dest"
  mkdir -p "$dest"
  if [ "$ref" == "WORKTREE" ]; then
    # "git ls-files --cached" still lists tracked files that have been deleted or renamed but not staged, so leave out
    # paths that no longer exist (keeping symlinks, even broken ones), or tar fails on them.
    (cd "$repoRoot" && git ls-files --cached --others --exclude-standard -z infrastructure \
      | while IFS= read -r -d '' path; do
          if [ -e "$path" ] || [ -L "$path" ]; then printf '%s\0' "$path"; fi
        done \
      | tar --null --files-from=- --create --file=-) | tar --extract --file=- --directory="$dest"
  else
    git -C "$repoRoot" archive "$ref" infrastructure | tar --extract --file=- --directory="$dest"
  fi
}

# Copies a param file to snapshot-input.bicepparam beside it, adds placeholder values for the parameters that the
# pipelines pass on the command line, and snapshots it. Placeholders already set in the file are left alone.
snapshot_param_file() {
  local source=$1
  shift
  local input
  input="$(dirname "$source")/snapshot-input.bicepparam"
  cp "$source" "$input"
  # A placeholder would otherwise run on from the file's last line if the file doesn't end with a newline.
  if [ -n "$(tail -c 1 "$input")" ]; then
    echo >> "$input"
  fi

  local placeholder name
  for placeholder in "$@"; do
    name=$(echo "$placeholder" | awk '{print $2}')
    if ! grep -qE "^param $name( |=)" "$source"; then
      echo "$placeholder" >> "$input"
    fi
  done

  echo "  ${source#"$treeRoot"/}"
  # sed rather than "grep -v", which fails when it has no lines to print. With pipefail, a failed snapshot fails the
  # pipeline, so it's recorded and reported at the end rather than silently missing from the comparison.
  if ! az bicep snapshot --file "$input" "${deploymentScope[@]}" --only-show-errors 2>&1 \
    | sed '/^WARNING/d' | cut -c1-300 | sed 's/^/    /'; then
    echo "    SNAPSHOT FAILED"
    failedSnapshots+=("${source#"$outDir"/}")
  fi
}

failedSnapshots=()

# Every template is deployed to a resource group, so give the snapshots a placeholder one, the same on both sides.
# Without it, resourceGroup() and subscription() are unknown and stay as expressions, and values that a template works
# out from them and passes to a module in another resource group show that module's resource group instead. See the
# README.
deploymentScope=(
  --resource-group snapshot-rg
  --subscription-id 00000000-0000-0000-0000-000000000000
  --location uksouth
)

# Placeholders for parameters that the pipelines pass in rather than setting in the param files. If a snapshot fails
# with a missing parameter, add a placeholder for it here.
templatePlaceholders=(
  "param subscription = '$subscription'"
)

mainInfrastructurePlaceholders=(
  "${templatePlaceholders[@]}"
  "param environmentPipelineVariables = { maintenanceIpRanges: [{ name: 'maintenance', cidr: '10.0.0.1/32' }] }"
  "param adminProdAppSettings = { ExistingSetting: 'prod' }"
  "param adminStagingSlotAppSettings = { ExistingSetting: 'staging' }"
  "param publisherProdAppSettings = { ExistingSetting: 'prod' }"
  "param importerProdAppSettings = { ExistingSetting: 'prod' }"
  "param notifierProdAppSettings = { ExistingSetting: 'prod' }"
  "param dateProvisioned = '2026-01-01'"
)

appSettingsPlaceholders=(
  "param environmentIdentifier = '$subscription'"
  "param deployedAt = '2026-01-01T00:00:00Z'"
)

snapshot_tree() {
  treeRoot=$1
  local templates=$treeRoot/infrastructure/templates
  local template file appDir

  for template in core public-api screener search analytics data-factory-pipelines; do
    file=$templates/$template/$paramSubDir/main-$environment.bicepparam
    [ -f "$file" ] && snapshot_param_file "$file" "${templatePlaceholders[@]}"
  done

  file=$templates/bicep-main-infrastructure-release/$paramSubDir/main-$environment.bicepparam
  [ -f "$file" ] && snapshot_param_file "$file" "${mainInfrastructurePlaceholders[@]}"

  for appDir in "$templates"/main-app-release/appsettings/*/; do
    file=$appDir$paramSubDir/appsettings-$environment.bicepparam
    [ -f "$file" ] || continue
    local extra=()
    if grep -qE "^param basicAuthEnabled " "$appDir"*-appsettings.bicep; then
      extra=("param basicAuthEnabled = false")
    fi
    snapshot_param_file "$file" "${appSettingsPlaceholders[@]}" "${extra[@]}"
  done
}

for side in base head; do
  if [ "$side" == "base" ]; then ref=$baseRef; else ref=$headRef; fi
  echo "Snapshotting $side ($ref), $environment $variant, prefix $subscription:"
  export_tree "$ref" "$outDir/$side"
  snapshot_tree "$outDir/$side"
done

echo
python3 -I "$scriptDir/diff-snapshots.py" "$outDir/base" "$outDir/head"
echo
echo "Snapshots are in $outDir/base and $outDir/head."

if [ ${#failedSnapshots[@]} -gt 0 ]; then
  echo
  echo "These snapshots failed, so the comparison above is incomplete:" >&2
  printf '  %s\n' "${failedSnapshots[@]}" >&2
  exit 1
fi
