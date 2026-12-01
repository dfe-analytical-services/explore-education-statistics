# EES agent scale set scripts

These scripts create and provision the Azure VM Scale Sets used as Azure
DevOps self-hosted build agents (`ees-ubuntu2604-large-v2`,
`ees-ubuntu2604-xlarge-v2`, in the legacy resource group `S101D01-RG-EES`). They
replace the previous approach of manually building a custom VM image with
Packer - these scale sets boot from a vanilla Canonical Ubuntu marketplace
image instead, with a small startup script installing the handful of things
the image doesn't already have.

## Files

- **`create-vmss-agent-pool-legacy.sh`** and
  **`create-vmss-agent-pool-elz.sh`** - run one of these to create a scale
  set, in the legacy subscriptions or the DfE Enterprise Landing Zone (ELZ).
  Each supplies the subscription, resource group, location and subnet for
  those subscriptions, then calls `create-vmss-agent-pool.sh`. See their
  header comments for usage.
- **`create-vmss-agent-pool.sh`** - creates a scale set with the right size,
  disk, networking, and encryption-at-host settings, and attaches the
  bootstrap script below to it. It takes the subscription, resource group,
  location and subnet from environment variables, which the wrappers above
  set. Run a wrapper to build a replacement for an existing pool (e.g. an
  OS version bump), or a new pool size variant. See this script's header
  comment for prerequisites and settings.
- **`vmss-agent-bootstrap.sh`** - runs once on every VM the scale set
  creates or reimages, before the Azure Pipelines agent starts. Installs
  Docker, Chrome, git, and a few small utilities.

## When to change `vmss-agent-bootstrap.sh`

Only add something here if one of these applies:

- **It genuinely can't be installed per-job.** Docker is the only current
  example - it's a background service the OS needs running before a job
  even starts, not something a pipeline step can reasonably set up.
- **It could be installed per-job, but there's no reason to.** Chrome is the
  current example: unlike .NET/Node/Python, nothing in this repo pins a
  specific Chrome version that has to be matched, so there's no benefit to
  fetching it fresh on every job the way those are. Baking it in (refreshed
  on every VM create/reimage, so it's still always current) gets the same
  result without paying an install cost on every job that lands on an
  already-warm agent.

**Don't add general dev tooling here just because you can.** .NET, Node,
and Python are deliberately installed fresh per job by the pipelines
instead (see `azure-pipelines-install-python.yml` for why) - specifically
because those *do* have a version pinned in the project's own config that
must be matched exactly, which something baked in at VM-creation time can't
guarantee stays in sync with.

## What's installed, beyond stock Ubuntu

The base OS is whatever `IMAGE_URN` in `create-vmss-agent-pool.sh` points
at - currently Ubuntu 26.04 LTS via Canonical's marketplace image, pinned
to `version: latest`, so it (and its own OS-level security patches) update
automatically with no action needed here.

On top of that, `vmss-agent-bootstrap.sh` installs:

- **Docker** - Engine, CLI, Buildx plugin, Compose plugin, containerd
- **Google Chrome** (stable channel)
- **git, zip, unzip, jq** - small utilities some pipeline tasks assume exist
- **libicu** - a native dependency .NET needs at runtime, not something
  UseDotNet@2 installs

Docker and Chrome are deliberately *not* version-pinned anywhere - every
fresh/reimaged VM installs whatever's currently available from Docker's and
Google's own repos. That means there's no fixed version number to document
here that wouldn't be stale within days; the actual apt package names
installed are the real source of truth, in the script itself. To check
what's actually running on a live agent right now, either SSH into one, or
add a temporary pipeline step running `docker --version` /
`google-chrome-stable --version`.

**Not installed on the image** - deliberately, installed fresh per pipeline
job instead, so they always match what the project's own config currently
declares: .NET (`global.json`), Node (`.nvmrc`), Python
(`.python-version`, via `azure-pipelines-install-python.yml`), Ruby (pinned
inline in `azure-pipelines-main.yml`).

## Creating scale sets in the DfE Enterprise Landing Zone (ELZ)

Run `create-vmss-agent-pool-elz.sh`. The subscription, resource group and
subnet are specific to your environment, so they aren't kept in the
repository: set them as the `SUBSCRIPTION`, `RESOURCE_GROUP` and `SUBNET_ID`
environment variables when you run it. The ELZ makes some tags mandatory,
so pass every tag the scale set needs as a `"Name=value"` argument. The
script's header comment has an example.

## When to change `create-vmss-agent-pool.sh`

- **Different pool size**: set `SCALE_SET_NAME`, and `VM_SKU` for anything
  but the "large" size, when running a wrapper - no need to edit the file.
- **OS version bump** (e.g. the next Ubuntu LTS): update `IMAGE_URN`. Verify
  the exact marketplace SKU string against the live list first (see the
  script's header) - Canonical's naming isn't fully consistent between
  releases.
- **Disk size, or other settings shared by every pool**: these are
  defined once and used by both pool sizes - update them in one place here
  rather than duplicating per size.
- **Different subscription, resource group, location or subnet**: change
  the legacy values in `create-vmss-agent-pool-legacy.sh`, or pass different
  ones to `create-vmss-agent-pool-elz.sh`.

## What's deliberately not automated here

- **Registering a created scale set as an Azure DevOps agent pool** is a
  manual step - Project settings > Pipelines > Agent pools > Add pool >
  Azure virtual machine scale set. Not scriptable via the Azure CLI.
- **Keeping Chrome and Docker current** needs no ongoing action - the
  bootstrap script always installs whatever's currently available from
  their own vendor repos, on every fresh/reimaged VM, rather than a version
  pinned at build time. Only the Ubuntu version itself (`IMAGE_URN`) is a
  deliberate, manually-made decision.
