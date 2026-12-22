# Virtual network layout

The core template deploys the subnets that every other template uses, through `virtual-network.bicep` in this folder.
The subnet names come from `vnet` in [`resource-names.bicep`](../../../common/resource-names.bicep), and their address
ranges from `vNetAddressRanges` in the core template's param files. The core pipeline only deploys subnets when it's run
with `deploySubnets` set to `Yes`.

There are two layouts: the legacy one, in the current subscriptions, and the ELZ one, for the move to the DfE Enterprise
Landing Zone. The `elz` flag in each environment's variable group chooses between them. See
[`azure-resource-update-plan-for-elz.md`](../../../../azure-resource-update-plan-for-elz.md) for the decisions behind the ELZ
layout.

## Sizing rules

- **App Service and Function App integration subnets** use one address for each instance of the App Service plan.
  Deploy slots don't use any more. Changing a plan's size or tier briefly doubles its instances while the change
  completes, so each subnet needs twice the plan's maximum instance count. A subnet can't be resized once an app is
  integrated with it. A /28 is the smallest that VNet integration accepts.
- **Private endpoint subnets** use one address for each private endpoint.
- **The Application Gateway** uses one address for each instance, and one more if it has a private frontend IP. Azure
  adds temporary instances during upgrades, which need spare addresses too. Moving the gateway to a bigger subnet means
  stopping it.
- **The Container Apps environment's** subnet can't be resized once the environment is created.
- **Azure reserves 5 addresses in every subnet**, so a /24 has 251 usable addresses, a /27 has 27 and a /28 has 11.

In the tables below, "Max instances" is the largest instance count that fits twice over in the subnet, and "Cap today"
is the most instances the templates allow now. Admin, the Content API, the Data API and the Public Site autoscale from 2
to 10 instances when autoscaling is turned on.

## Legacy layout

The VNet, `{prefix}-vnet-ees`, is in each environment's own resource group, `{prefix}-rg-ees`, where `{prefix}` is the
environment identifier. The core template creates it. Every environment uses the same address space, `10.0.0.0/16`,
and the same 23 subnets. The subnets use 6,144 of its 65,536 addresses.

| Subnet | Used by | CIDR | Usable | Max instances | Cap today |
|---|---|---|---|---|---|
| `{prefix}-snet-ees-admin` | Admin (App Service) | `10.0.0.0/24` | 251 | 125 | 10 |
| `{prefix}-snet-ees-importer` | Importer (Function App, Dedicated plan) | `10.0.1.0/24` | 251 | 125 | 1 |
| `{prefix}-snet-ees-publisher` | Publisher (Function App, Dedicated plan) | `10.0.2.0/24` | 251 | 125 | 1 |
| `{prefix}-snet-ees-notify` | Notifier (Function App, Dedicated plan) | `10.0.3.0/24` | 251 | 125 | 1 |
| `{prefix}-snet-ees-content` | Content API (App Service) | `10.0.4.0/24` | 251 | 125 | 10 |
| `{prefix}-snet-ees-data` | Data API (App Service) | `10.0.5.0/24` | 251 | 125 | 10 |
| `{prefix}-ees-papi-snet-fa-processor` | Public API Data Processor (Function App, Elastic Premium) | `10.0.6.0/24` | 251 | 125 | 1 |
| `{prefix}-ees-papi-snet-fa-processor-pep` | Private endpoints: Data Processor and its storage | `10.0.7.0/24` | 251 | 251 endpoints | |
| `{prefix}-ees-snet-cae-01` | Container Apps environment (Public API) | `10.0.8.0/23` | 507 | n/a | |
| `{prefix}-ees-snet-agw-01` | Application Gateway v2 | `10.0.10.0/24` | 251 | 125 | 10 |
| `{prefix}-ees-papi-snet-sa-pep` | Private endpoints: Public API storage | `10.0.11.0/24` | 251 | 251 endpoints | |
| `{prefix}-ees-snet-psql-flexibleserver` | Private endpoint: PostgreSQL | `10.0.12.0/24` | 251 | 251 endpoints | |
| `{prefix}-ees-snet-sa-search-pep` | Private endpoints: search storage and AI Search | `10.0.13.0/24` | 251 | 251 endpoints | |
| `{prefix}-ees-snet-fa-searchdocs` | Search Docs (Function App, Elastic Premium) | `10.0.14.0/24` | 251 | 125 | 1 |
| `{prefix}-ees-snet-fa-searchdocs-pep` | Private endpoints: Search Docs | `10.0.15.0/24` | 251 | 251 endpoints | |
| `{prefix}-ees-snet-sa-anlyt-pep` | Private endpoints: analytics storage | `10.0.16.0/24` | 251 | 251 endpoints | |
| `{prefix}-ees-snet-fa-analytics` | Analytics (Function App, Elastic Premium) | `10.0.17.0/24` | 251 | 125 | 1 |
| `{prefix}-ees-sapi-snet-sa-screener-pep` | Private endpoints: Screener and its storage | `10.0.18.0/24` | 251 | 251 endpoints | |
| `{prefix}-ees-sapi-snet-fa-screener` | Screener (Function App, Elastic Premium, container) | `10.0.19.0/24` | 251 | 125 | 4 in Prod, 1 elsewhere |
| `{prefix}-ees-snet-evgt-pep` | Private endpoints: Event Grid topics | `10.0.20.0/24` | 251 | 251 endpoints | |
| `{prefix}-ees-snet-fa-nlsearch-pep` | Private endpoints: NL Search | `10.0.21.0/24` | 251 | 251 endpoints | |
| `{prefix}-ees-snet-fa-nlsearch` | NL Search (Function App, Elastic Premium) | `10.0.22.0/24` | 251 | 125 | 1 |
| `{prefix}-ees-snet-sqlsvr-pep` | Private endpoints: both SQL Servers | `10.0.23.0/24` | 251 | 251 endpoints | |
| `{prefix}-ees-snet-publicsite-pep` | Private endpoints: Public Site | `10.0.24.0/24` | 251 | 251 endpoints | |

The Public Site has no VNet integration in the legacy layout.

## ELZ layout

The platform team create each environment's VNet, in their `core` resource group, `{environment}rg-uks-core`. The core
template doesn't create it - its ELZ param files set `createVNet = false`, and it only adds our subnets. Each environment
has a /22. The real ranges are in `core/parameters/elz/main-*.bicepparam`. This table uses `10.0.0.0/22` as an example,
and every environment uses the same layout from the start of its own range.

There are 15 subnets rather than 23. Every private endpoint shares one subnet, `snet-uks-pep`: the 10 private endpoint
entries in `resourceNames.vnet.subnets` all specify it in ELZ, and the templates that use those values don't have to change. The Public
Site will have an integration subnet in the ELZ so that it can talk to other components directly over the VNet.

| Subnet | Used by | CIDR (example) | Usable | Max instances | Cap today | Legacy equivalent |
|---|---|---|---|---|---|---|
| `snet-uks-cae` | Container Apps environment (Public API) | `10.0.0.0/24` | 251 | n/a | | `...-snet-cae-01` (/23) |
| `snet-uks-pep` | Every private endpoint: SQL Server, PostgreSQL, storage, Key Vault, Event Grid, AI Search, SignalR and Function Apps (inbound) | `10.0.1.0/25` | 123 | 123 endpoints (about 60 expected) | | The 10 private endpoint subnets |
| `snet-uks-agw` | Application Gateway v2 | `10.0.1.128/26` | 59 | 29 | 10 | `...-snet-agw-01` |
| `snet-uks-contentapi` | Content API (App Service) | `10.0.1.192/27` | 27 | 13 | 10 | `...-snet-ees-content` |
| `snet-uks-dataapi` | Data API (App Service) | `10.0.1.224/27` | 27 | 13 | 10 | `...-snet-ees-data` |
| `snet-uks-nlsearch` | NL Search (Function App, Elastic Premium) | `10.0.2.0/27` | 27 | 13 | 1 | `...-snet-fa-nlsearch` |
| `snet-uks-admin` | Admin (App Service) | `10.0.2.32/27` | 27 | 13 | 10 | `...-snet-ees-admin` |
| `snet-uks-publicsite` | Public Site (App Service, Linux container) | `10.0.2.64/27` | 27 | 13 | 10 | None (new) |
| `snet-uks-screener` | Screener (Function App, Elastic Premium, container) | `10.0.2.96/28` | 11 | 5 | 4 in Prod, 1 elsewhere | `...-sapi-snet-fa-screener` |
| `snet-uks-papiprocessor` | Public API Data Processor (Function App, Elastic Premium) | `10.0.2.112/28` | 11 | 5 | 1 | `...-papi-snet-fa-processor` |
| `snet-uks-searchdocs` | Search Docs (Function App, Elastic Premium) | `10.0.2.128/28` | 11 | 5 | 1 | `...-snet-fa-searchdocs` |
| `snet-uks-importer` | Importer (Function App, Dedicated plan) | `10.0.2.144/28` | 11 | 5 | 1 | `...-snet-ees-importer` |
| `snet-uks-analytics` | Analytics (Function App, Elastic Premium) | `10.0.2.160/28` | 11 | 5 | 1 | `...-snet-fa-analytics` |
| `snet-uks-notifier` | Notifier (Function App, Dedicated plan) | `10.0.2.176/28` | 11 | 5 | 1 | `...-snet-ees-notify` |
| `snet-uks-publisher` | Publisher (Function App, Dedicated plan) | `10.0.2.192/28` | 11 | 5 | 1 | `...-snet-ees-publisher` |
| *Spare* | | `10.0.2.208` to `10.0.3.255` | 304 addresses | | | |

The subnets take 720 of the 1,024 addresses, leaving one continuous spare range for new subnets.

Raising a plan's cap above the "Max instances" figure for its subnet means first moving the app to a bigger subnet,
because a subnet can't be resized once an app is integrated with it. Microsoft recommend a /26 for Linux Elastic Premium
plans, but our caps are low enough to allow for smaller subnets.

In the event that we do need to scale up or down a part of the service whereby doubling its current instances would not be allowed
by the size of the subnet, we would firstly need to *scale in* the resource, then scale up or down (causing the instance count to
double temporarily), and then scale out again when the plan has completed scaling up or down.

### Network security groups

The ELZ rejects a subnet without a network security group (NSG), so each ELZ subnet has its own, named
`{environment}nsg-uks-{subnet purpose}`, such as `{environment}nsg-uks-admin`. The NSG names are in
`resourceNames.vnet.networkSecurityGroups`, which only the ELZ names set, as legacy subnets have no NSGs.

The NSGs are in our own resource group rather than the VNet's, which in the ELZ lives in the core resource group
that the platform team control. The pipeline creates them even when it's not deploying the subnets (the deploySubnets
flag), so their rules can change without redeploying the subnets. It then attaches each one when it adds the subnet
to the VNet.

For now, every NSG has only Azure's default rules, except the App Gateway's. The default rules:

- allow inbound traffic from within the VNet and from Azure's load balancer, and deny all other inbound traffic;
- allow all outbound traffic.

The App Gateway's NSG also allows:

- `GatewayManager` on TCP 65200 to 65535, which App Gateway v2 needs before it will deploy;
- the internet on TCP 443, its only listener port, as its frontend is public.

The NSG on `snet-uks-pep` has no effect on private endpoints until the subnet's `privateEndpointNetworkPolicies` is
turned on.
