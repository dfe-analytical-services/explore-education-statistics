#!/usr/bin/env bash
# Creates a VMSS-based Azure Pipelines agent scale set, booting from a
# vanilla Canonical Ubuntu marketplace image, with encryption-at-host
# enabled from creation (this can only be set when a scale set/instance is
# first created, not added to an existing one).
#
# Don't run this directly. Run the wrapper for the subscriptions you're
# creating the scale set in, which supplies the settings below:
#   create-vmss-agent-pool-legacy.sh   the legacy subscriptions
#   create-vmss-agent-pool-elz.sh      the DfE Enterprise Landing Zone (ELZ)
#
# Settings (environment variables):
#   SUBSCRIPTION     Subscription to create the scale set in. Required.
#   RESOURCE_GROUP   Resource group for the scale set. Required.
#   LOCATION         Azure region. Required.
#   SUBNET_ID        Resource ID of the subnet the agents join. Required.
#   SCALE_SET_NAME   Name of the scale set. Required.
#   VM_SKU           VM size. Defaults to the "large" pool's.
#
# Any arguments are passed on to "az vmss create", e.g. --tags.
#
# Prerequisites (one-time, per subscription):
#   az feature register --namespace Microsoft.Compute --name EncryptionAtHost
#   az feature show --namespace Microsoft.Compute --name EncryptionAtHost --query properties.state
#   (wait until the above says "Registered", then:)
#   az provider register --namespace Microsoft.Compute
#
# Before running this for real, verify IMAGE_URN's sku against the live list:
#   az vm image list --all --publisher Canonical --offer ubuntu-26_04-lts -o table
set -euo pipefail

: "${SUBSCRIPTION:?SUBSCRIPTION must be set - run one of the wrapper scripts instead}"
: "${RESOURCE_GROUP:?RESOURCE_GROUP must be set - run one of the wrapper scripts instead}"
: "${LOCATION:?LOCATION must be set - run one of the wrapper scripts instead}"
: "${SUBNET_ID:?SUBNET_ID must be set - run one of the wrapper scripts instead}"
: "${SCALE_SET_NAME:?SCALE_SET_NAME must be set - run one of the wrapper scripts instead}"

set -x

# On Git Bash/MSYS2 (Windows), arguments starting with "/" - like the
# subnet resource ID - get silently mangled into Windows-style paths
# before az ever sees them, causing a confusing "incorrect usage" error.
# This disables that auto-conversion. Harmless/unused on real Bash (Cloud
# Shell, Linux, macOS).
export MSYS_NO_PATHCONV=1

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

# Defaults to "large" sizing. Set VM_SKU as well as SCALE_SET_NAME to build
# the "xlarge" scale set instead (see the wrapper scripts) - it's identical
# apart from the VM size.
VM_SKU="${VM_SKU:-Standard_D4ds_v5}"
INSTANCE_COUNT=2   # Azure Pipelines will take over managing this count once the pool is registered

# Canonical:offer:sku:version - verify the sku before running (see comment above).
IMAGE_URN="Canonical:ubuntu-26_04-lts:server:latest"

# 86GB, Standard_LRS, ephemeral (local/resource disk, read-only caching) -
# Standard_LRS is required for ephemeral OS disks.
OS_DISK_SIZE_GB=86
STORAGE_SKU="Standard_LRS"

# az vmss create requires an admin account, but nothing actually uses this
# one - the Azure Pipelines agent extension creates its own AzDevOps user
# and changes its password during agent configuration, independent of this.
#
# The --disable-overprovision through --orchestration-mode flags below
# aren't arbitrary - Azure Pipelines requires (or strongly recommends) each
# of these for a scale set it's going to manage as an agent pool, per:
# https://learn.microsoft.com/en-us/azure/devops/pipelines/agents/scale-set-agents#create-the-scale-set
az vmss create \
  --subscription "$SUBSCRIPTION" \
  --resource-group "$RESOURCE_GROUP" \
  --name "$SCALE_SET_NAME" \
  --location "$LOCATION" \
  --image "$IMAGE_URN" \
  --vm-sku "$VM_SKU" \
  --instance-count "$INSTANCE_COUNT" \
  --storage-sku "$STORAGE_SKU" \
  --os-disk-size-gb "$OS_DISK_SIZE_GB" \
  --ephemeral-os-disk true \
  --os-disk-caching readonly \
  --encryption-at-host true \
  --subnet "$SUBNET_ID" \
  --admin-username azureuser \
  --authentication-type SSH \
  --generate-ssh-keys \
  --disable-overprovision \
  --upgrade-policy-mode manual \
  --single-placement-group false \
  --platform-fault-domain-count 1 \
  --load-balancer "" \
  --orchestration-mode Uniform \
  "$@"

# Attach the bootstrap script (installs Docker, Chrome, git, and a couple of
# small utilities). Runs on every VM create/reimage, before the Azure
# Pipelines agent extension.
az vmss extension set \
  --subscription "$SUBSCRIPTION" \
  --resource-group "$RESOURCE_GROUP" \
  --vmss-name "$SCALE_SET_NAME" \
  --name CustomScript \
  --publisher Microsoft.Azure.Extensions \
  --version 2.1 \
  --protected-settings "{\"script\": \"$(base64 -w0 "$SCRIPT_DIR/vmss-agent-bootstrap.sh")\"}"

set +x

echo "Scale set created. Next: register it as a new Azure DevOps agent pool"
echo "(Project settings > Pipelines > Agent pools > Add pool > Azure virtual machine scale set) - this part is a manual UI step, not scriptable."
