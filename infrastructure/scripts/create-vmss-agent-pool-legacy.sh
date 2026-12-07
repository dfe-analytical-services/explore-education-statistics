#!/usr/bin/env bash
# Creates an Azure Pipelines agent scale set in the legacy subscriptions.
# See create-vmss-agent-pool.sh for what it creates.
#
# Pass any tags with --tags, which goes through to "az vmss create",
# quoting any tag whose name has a space.
#
# Usage:
#   SCALE_SET_NAME=ees-ubuntu2604-large-v2 \
#     bash infrastructure/scripts/create-vmss-agent-pool-legacy.sh \
#       --tags "Service Offering=<value>" "Product=<value>" ...          # creates the "large" scale set
#   SCALE_SET_NAME=ees-ubuntu2604-xlarge-v2 VM_SKU=Standard_D8ds_v5 \
#     bash infrastructure/scripts/create-vmss-agent-pool-legacy.sh \
#       --tags "Service Offering=<value>" "Product=<value>" ...          # creates the "xlarge" scale set
set -euo pipefail

export SUBSCRIPTION="48ea0797-73c6-4202-bf90-b01c817058e9"
export RESOURCE_GROUP="S101D01-RG-EES"
export LOCATION="westeurope"   # confirmed from the resource group's "West Europe" location in the portal

# EES runner agents subnet - shared by both the large and xlarge scale sets.
# Reusing the same subnet used by the old ubuntu2204 scale sets for speed/convenience. We could change/update this
# at a later date if we felt it necessary.
export SUBNET_ID="/subscriptions/${SUBSCRIPTION}/resourceGroups/${RESOURCE_GROUP}/providers/Microsoft.Network/virtualNetworks/s101d01-vnet-ees-runners/subnets/s101d01-snet-ees-runners-ubuntu2204"

exec bash "$(dirname "${BASH_SOURCE[0]}")/create-vmss-agent-pool.sh" "$@"
