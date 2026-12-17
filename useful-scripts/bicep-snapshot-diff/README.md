# Bicep snapshot diff

Compares the resources that two versions of the infrastructure templates would deploy, for every template under
`infrastructure/templates`. Use it to check that a change to a shared component or a refactoring only changes what you
expect, in every template that uses it.

It runs entirely locally, using [`az bicep snapshot`](https://learn.microsoft.com/en-us/azure/azure-resource-manager/bicep/bicep-cli#snapshot),
so it doesn't need an Azure login or access to any environment.

## Requirements

- The Azure CLI, with a version of Bicep that supports `az bicep snapshot` (`az bicep upgrade`).
- Python 3.
- Git.

## Usage

```bash
useful-scripts/bicep-snapshot-diff/snapshot.sh <base ref> <head ref | WORKTREE> <output directory> [environment] [variant]
```

For example, to compare your uncommitted changes with `dev`, for the dev environment's ELZ param files:

```bash
useful-scripts/bicep-snapshot-diff/snapshot.sh origin/dev WORKTREE ~/snapshots dev elz
```

- **base ref** and **head ref** are any git refs. Use `WORKTREE` as the head to include uncommitted changes and
  untracked files.
- **output directory** must be outside the repo, as `az bicep snapshot` writes its output beside each param file. The
  script exports each version of the `infrastructure` folder there, and leaves the snapshots there afterwards.
- **environment** is `dev` (the default), `test`, `preprod` or `prod`.
- **variant** is `legacy` (the default) or `elz`.

A full run takes around 3 minutes.

## Reading the output

For each template, it lists the resources added, removed and changed, and any changed outputs. For each changed
property, it shows a word-level diff, as ARM expressions are often a single very long line.

A changed resource marked **(same literals)** contains exactly the same strings and function names in both versions,
just in a different order or nesting. That's usually harmless, for example `union()` arguments being reordered, but
check the diff to be sure.

The snapshots show what the templates would deploy, not what's already in Azure. They can't show the values of things
that are only known at deploy time, such as `reference()` and `listKeys()` calls, so these appear as expressions.

### Resource group and subscription

Every template is deployed to a resource group, so the script snapshots each one as if it were deployed to a
placeholder resource group, `snapshot-rg`, in subscription `00000000-0000-0000-0000-000000000000`, in `uksouth`. Both
sides of a comparison use the same placeholders, so they never cause differences of their own. They make expressions
such as `resourceGroup().name`, `resourceGroup().location` and `resourceId()` show as values, so a resource ID that
names a different resource group, such as the ELZ VNet's, stands out.

Without them, `az bicep snapshot` leaves `resourceGroup()` and `subscription()` as expressions, and it shows the wrong
resource group in one case: a value that the calling template works out from `resourceGroup()`, passed to a module
scoped to another resource group, that ends up in a resource's `properties`. It shows the module's resource group
rather than the caller's, although a real deployment uses the caller's. For example, the core template creates the ELZ
NSGs in its own resource group and passes their IDs to the subnet module, which is scoped to the VNet's resource group.

The placeholders can't tell you whether a template is deployed to the right real resource group.

## Parameters that the pipelines supply

Some parameters are passed in by the pipelines rather than set in the param files. `snapshot.sh` adds placeholder values
for these. If a snapshot fails with a missing parameter, add a placeholder for it in `snapshot.sh`.

The resource name prefix is one of these. The pipelines pass it to every template as `subscription`, and to the app
settings templates as `environmentIdentifier`, from the environment's variable group. `snapshot.sh` uses the real prefix
for each legacy environment. For ELZ it uses a placeholder of the same length, such as `s000d01` for dev, so that the
ELZ prefixes stay out of the repo. Set `SNAPSHOT_SUBSCRIPTION` to use a different prefix, for example the real ELZ one:

```bash
SNAPSHOT_SUBSCRIPTION=<prefix> useful-scripts/bicep-snapshot-diff/snapshot.sh origin/dev WORKTREE ~/snapshots dev elz
```

The core template's `deploySubnets` parameter is one of these, and it defaults to `false`, so the core snapshots don't
include the subnets. To check a change to the subnets, copy the core `snapshot-input.bicepparam` that the script
leaves in the output directory, in the same folder, add `param deploySubnets = true` to the copy, and run
`az bicep snapshot` on it with the same resource group, subscription and location options as `snapshot.sh`.
