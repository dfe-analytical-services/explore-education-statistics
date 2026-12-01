#!/usr/bin/env bash
# Creates an Azure Pipelines agent scale set in the ELZ subscriptions.
# See create-vmss-agent-pool.sh for what it creates.
#
# Usage:
#   SCALE_SET_NAME=ees-ubuntu2604-large-v2 \
#     bash infrastructure/scripts/create-vmss-agent-pool-elz.sh            # creates the "large" scale set
#   SCALE_SET_NAME=ees-ubuntu2604-xlarge-v2 VM_SKU=Standard_D8ds_v5 \
#     bash infrastructure/scripts/create-vmss-agent-pool-elz.sh            # creates the "xlarge" scale set
set -euo pipefail

export SUBSCRIPTION="684c1c57-3bdb-4869-ab27-5f1d30e2f82e"
export RESOURCE_GROUP="s292d01rg-uks-ees"
export LOCATION="uksouth"   # confirmed from the resource group's "West Europe" location in the portal

# EES runner agents subnet - shared by both the large and xlarge scale sets.
# Reusing the same subnet used by the old ubuntu2204 scale sets for speed/convenience. We could change/update this
# at a later date if we felt it necessary.
export SUBNET_ID="/subscriptions/${SUBSCRIPTION}/resourceGroups/${RESOURCE_GROUP}/providers/Microsoft.Network/virtualNetworks/s292d01vnet-uks-eesrunners/subnets/s292d01snet-uks-eesrunners"

exec bash "$(dirname "${BASH_SOURCE[0]}")/create-vmss-agent-pool.sh"
