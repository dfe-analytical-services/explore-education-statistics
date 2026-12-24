# Setting up an environment in the DfE Enterprise Landing Zone

> **Work in progress.** This guide is incomplete and will change. The Department for Education (DfE) team that runs
> Explore Education Statistics (EES) is recording each step as it carries it out, while moving EES into the DfE
> Enterprise Landing Zone (ELZ). Steps may be missing, in the wrong order, or replaced as we learn more. When you carry
> out a step, or find one that's wrong, update this guide in the same change.

This guide covers the one-off setup in Azure DevOps and Azure that an environment needs before its infrastructure
pipelines can run. After that, run the pipelines in the order given in "Deploying a new environment" in
[README.md](README.md).

Related documents:

- [elz-setup-wizard.md](elz-setup-wizard.md): the steps in this guide as an ordered checklist, with a check for each
  step, to work through one at a time. Keep it in step with this guide.
- [azure-resource-update-plan-for-elz.md](azure-resource-update-plan-for-elz.md): the plan for the move to the ELZ, with
  its decisions, open questions and the status of each action.
- [README.md](README.md): the order to run the infrastructure pipelines in, and things that have caught us out.

## 1. Before you start

### Your Azure environment may be different

This repository is open source, and this guide is written from DfE's experience. Every organisation's Azure set-up is
different, so treat the steps as a starting point rather than a recipe.

The templates support two set-ups, chosen by the `elz` variable (see [section 4](#4-create-the-variable-groups)):

- **Legacy**: the subscriptions DfE has run EES in until now.
- **ELZ**: DfE's Enterprise Landing Zone, a centrally managed Azure platform with its own policies and shared services.
  [Section 2](#2-what-the-elz-doesnt-let-us-do) lists the constraints it puts on EES.

Your subscriptions may have neither set of constraints, or different ones: other policies, required tags, naming rules,
network address ranges, DNS, and limits on which roles your pipelines can assign. Check these with whoever runs your
Azure platform before you start. The places in the templates you're most likely to need to change are:

- the param files in each template's `parameters/` and `parameters/elz/` folders;
- the resource names in `templates/common/resource-names.bicep`;
- the tags in `resourceTags` (see [section 4](#4-create-the-variable-groups)).

If you don't use Azure, the templates and pipelines here won't apply. They're written in Bicep for Azure Resource
Manager and run in Azure DevOps.

### Keep your environment's details in private setup notes

This guide leaves out values specific to any one deployment, such as subscription IDs, resource name prefixes, tag
values, group names and URLs. The DfE EES team keeps its own in a private setup document. If you're setting up EES from
this repository, we suggest you do the same, rather than committing them.

Your private setup notes should record:

- **Subscriptions:** the name and ID of each environment's subscription, and its resource group.
- **Resource name prefix** for each environment (the `subscription` variable in [section 4](#4-create-the-variable-groups)).
- **Network:** the address ranges allocated to each environment's VNet.
- **Azure DevOps:** the names of each environment's service connection and of the main build pipeline's NuGet and
  Container Registry service connections, the GitHub account the NuGet one uses, and when its token and the deployment
  service principal's client secret expire.
- **Entra ID groups:** the name, object ID and portal link of the group that administers the SQL Servers.
- **Tags:** the values of every tag in `resourceTags`, including any your platform makes mandatory.
- **App Registrations:** the name and client ID of each one in [section 5](#5-app-registrations), for each environment.
- **Public DNS:** the public site's and Content API's domains, and the DNS records pointing them at Application Gateway
  and Front Door (see [section 6](#public-site-and-content-api-domains)).
- **Public API private DNS:** the Container App Environment's domain and IP address, and who you asked to create its
  records (see [section 6](#6-run-the-infrastructure-pipelines)).
- **Certificates:** the Key Vault certificate issuer's name, the certificate authority account it uses, and each
  certificate's subject and domain names.
- **Contacts:** who to ask on your Azure platform team, for example for IP ranges, DNS records and role assignments.

## 2. What the ELZ doesn't let us do

These are the ELZ constraints we know of so far, and how the templates handle them. Add to this list as we find more.

| Constraint | What it means for EES | How we handle it |
|---|---|---|
| **Mandatory tags.** Resources need the tags the ELZ requires, including `Service Offering` and `Product`. | Every resource the pipelines create must carry them. | Add them to `resourceTags` in the `Common` variable group ([section 4](#4-create-the-variable-groups)). The Main infrastructure, Core, Public API, Screener, Search and Analytics pipelines pass `resourceTags` to their templates. |
| **No private DNS zones.** The DfE networking team manages private DNS zones centrally, and we can't create our own. | The templates can't create the `privatelink` zones that private endpoints register in, or the private zone the Public API Container App Environment needs. | With `elz` on, the templates don't create private DNS zones, records or DNS zone groups. We ask the networking team for the Public API's records (see "Requesting the Public API's private DNS records in the ELZ" in [README.md](README.md)). [Section 7.1 of the ELZ plan](azure-resource-update-plan-for-elz.md#71-private-dns) lists every change. |
| **IP address ranges are allocated by the platform team.** | We can't choose our own VNet and subnet ranges, and the ranges we're given must fit our subnet layout. | The ranges go in the core `parameters/elz/` param files. [Section 5 of the ELZ plan](azure-resource-update-plan-for-elz.md#5-subnet-migration) has the subnet layout and the size of range it needs. |

Still to find out (see [Open questions](azure-resource-update-plan-for-elz.md#8-open-questions) in the ELZ plan): which roles our pipelines' service principal can assign ([section 7](#7-roles-the-pipelines-assign) lists the ones it needs to), how
traffic is routed through the hub network, and whether policy requires NSGs or particular subnets.

## 3. Import the core infrastructure pipeline

1. In Azure DevOps, go to **Pipelines** > **Create Pipeline**.
2. Select **Git**, then this repository.
3. Select the existing YAML file `infrastructure/templates/core/ci/azure-pipelines.yml`.
4. Name the pipeline "Core infrastructure deploy".

The other infrastructure pipelines will be imported the same way. Add them here as we do them.

### Import the main build pipeline

The main build pipeline (`azure-pipelines-main.yml`) builds, tests and publishes the code that the Analytics, Public
API and Main infrastructure release pipelines deploy. Import it the same way, and name it "Explore Education
Statistics". Those pipelines find its runs by this name (`source: Explore Education Statistics` in their
`ci/azure-pipelines.yml`), so it must match exactly. We'll rename it "Main code build, test and publish" at some point,
and change `source` in those pipelines at the same time.

### Import the Search build pipeline

The Search build pipeline (`infrastructure/templates/search/ci/azure-pipelines-build.yml`) builds, tests and publishes
the Search Docs Function App, which the Search pipeline deploys. Import it the same way, and name it "EES - Search -
Build". The Search pipeline finds its runs by this name (`source: EES - Search - Build`), so it must match exactly.

### Turn off the pipelines' automatic triggers

While we set up the ELZ environments by hand, changes pushed to the repo or raised as pull requests mustn't start runs
in the ELZ. So for every pipeline you import:

1. Open the pipeline and select **Edit**, then the **⋮** (more actions) menu, then **Triggers**.
2. On the **Continuous integration** tab, tick **Override the YAML continuous integration trigger from here** and
   choose **Disable continuous integration**.
3. On the **Pull request validation** tab, tick **Override the YAML pull request trigger from here** and choose
   **Disable pull request validation**.
4. Select **Save**.

We'll turn the triggers back on once all the infrastructure is set up ([action 29 in the ELZ
plan](azure-resource-update-plan-for-elz.md#2-actions)).

### Create the main build pipeline's service connections

The main build pipeline needs two service connections of its own, as well as the ones the infrastructure pipelines use.
Name each one in the `EES - Build` variable group ([section 4](#ees---build)), and keep their names in your private
setup notes.

**The NuGet feed.** The build downloads versioned packages of our own code from the `dfe-analytical-services` GitHub
Packages feed (the `dfe-analytical-services-github` source in `src/nuget.config`).

1. Go to **Project Settings** > **Service connections** > **New service connection**, and choose **NuGet**.
2. Choose **Basic Authentication**.
3. Set **Feed URL** to `https://nuget.pkg.github.com/dfe-analytical-services/index.json`.
4. Set **Username** to the team's GitHub account, and **Password** to a GitHub personal access token (classic) for that
   account that can read packages. Keep a note of when the token expires: the build can't restore packages after that.
5. Name it, leave **Grant access permission to all pipelines** unticked, and select **Save**. Put the name in
   `NuGetServiceConnectionName`.
6. Give only the main build pipeline access: open the connection, then **⋮** > **Security**. Under **Pipeline
   permissions**, select **+** and add the main build pipeline.

**The Container Registry.** Only the main build uses this one, to push the Public API and public site Docker images to
the Container Registry. It signs in with the deployment service principal and a client secret. The Container Registry
is created by the Core main run ([2. Core infrastructure: main run](#2-core-infrastructure-main-run)), so create this
connection after that run.

1. Give the deployment service principal the **AcrPush** role on the Container Registry.
2. Add a client secret to the deployment service principal, under **Certificates & secrets** in its app registration.
   Keep a note of when it expires: the build can't push images after that.

   In the DfE ELZ, we can't do steps 1 or 2 ourselves, so we raise a ServiceNow "Any other request" ticket for each.
   Step E4 of the [setup wizard](elz-setup-wizard.md#e4-let-the-deployment-service-principal-push-to-the-container-registry)
   says what each ticket needs.
3. Go to **Project Settings** > **Service connections** > **New service connection**, and choose **Docker Registry**.
4. Choose the **Others** registry type, not **Azure Container Registry**.
5. Set **Docker Registry** to the Container Registry's full URL, `https://<registry name>.azurecr.io`.
6. Set **Docker ID** to the deployment service principal's application (client) ID, and **Docker Password** to the
   client secret.
7. Name it, leave **Grant access permission to all pipelines** unticked, and select **Save**. Put the name in
   `AcrServiceConnection`.
8. Give only the main build pipeline access, as for the NuGet connection.

### Let the pipelines use the service connections

In a new Azure DevOps project, a pipeline can't use a service connection until it's been given permission to. Every
infrastructure pipeline uses the environments' service connections, so let all pipelines use them. The main build
pipeline's own connections are only for that pipeline (see above).

1. Go to **Project Settings** > **Service connections**.
2. For each environment's service connection, select it, then select **Edit**.
3. Tick **Grant access permission to all pipelines**, then select **Save**.

## 4. Create the variable groups

The infrastructure pipelines read their settings from variable groups in **Pipelines** > **Library**. Each pipeline
uses the shared `Common` group, plus one group per environment named after the deploy stage's environment: `Common -
Dev`, `Common - Test`, `Common - Pre-Prod` and `Common - Prod`.

### Common

| Variable | What it holds |
|---|---|
| `serviceConnectionDev` | The name of the Azure DevOps service connection for the Dev subscription |
| `serviceConnectionTest` | The same, for Test |
| `serviceConnectionPreProd` | The same, for Pre-Prod |
| `serviceConnectionProd` | The same, for Prod |
| `sqlAdministratorLogin` | The admin user of the Core and Public SQL Servers |
| `sqlAzureAdministratorLogin` | The name of the Entra ID group that administers the SQL Servers |
| `sqlAzureAdministratorSid` | The object ID of that Entra ID group |
| `teamEmailAddresses` | Email addresses to notify of SQL security alerts and vulnerability assessment scans, as a JSON array |
| `maintenanceFirewallRules` | IP ranges allowed in for maintenance, as a JSON array of `{"name": ..., "cidr": ...}` objects |
| `resourceTags` | The tags to put on every resource, as a JSON object (see below) |
| `elz` | `true` when this Azure DevOps project deploys to the ELZ. This switches the pipelines to the ELZ param files (`parameters/elz/`) and resource names. Anything else, or leaving it out, means legacy |

`resourceTags` has `CostCentre`, `Department`, `Solution`, `ServiceOwner`, `CreatedBy` and `DeploymentRepoUrl`. In the
ELZ, also add the mandatory `Service Offering` and `Product` tags ([section 2](#2-what-the-elz-doesnt-let-us-do)). The
`ResourceTags` type in `templates/common/types.bicep` lists them all. Any other tags are passed through to the resources
as they are.

### Common - Dev, Common - Test, and so on

| Variable | What it holds |
|---|---|
| `resourceGroupName` | The environment's resource group |
| `subscription` | The environment's prefix for resource names |
| `subscriptionId` | The environment's subscription ID |
| `publicSiteUrl` | The public site's URL, used by Application Gateway's public site listener and, in legacy environments, Front Door's public site custom domain |

DfE has created `Common - Dev` and `Common - Test` so far. `Common - Pre-Prod` and `Common - Prod` are still to do.

### EES - Build

The main build pipeline (`azure-pipelines-main.yml`) uses the `EES - Build` group. It has to exist before the build
can run ([3. Main build](#3-main-build)).

| Variable | What it holds |
|---|---|
| `elz` | `true` in the ELZ (see below) |
| `NuGetServiceConnectionName` | The name of the NuGet service connection for the `dfe-analytical-services` GitHub Packages feed, which has the EES packages listed in `src/nuget.config` |
| `AcrServiceConnection` | The name of the Docker Registry service connection for the Container Registry, which the build pushes the Public API and public site images to |

[Create the main build pipeline's service connections](#create-the-main-build-pipelines-service-connections) says how
to set them up.

Setting `elz` to `true` means that:

- the .NET apps are built for Linux, which is what the ELZ App Services run on
- the jobs that use our self-hosted scale set agent pools in legacy run on Microsoft-hosted agents instead, as the ELZ
  doesn't use scale sets

The Main infrastructure release pipeline does the same for its Robot UI tests job, using `elz` from `Common`.

The ELZ's Azure DevOps project needs enough Microsoft-hosted parallel jobs for the build's jobs to run at the same time.

### Public API Infrastructure

The Public API pipeline has its own variable groups: `Public API Infrastructure - Common`, and one per environment. Their
variables will be listed here when we set up the Public API pipeline.

## 5. App registrations

EES uses these App Registrations in Entra ID, one of each per environment. App Registrations belong to the Entra ID
tenant, not to a subscription, so if your new environments are in the same tenant as your old ones, you can reuse the
existing App Registrations. DfE is reusing its own.

Their details go into the environment's Key Vault by hand, once the Core pipeline has created the Key Vault. No pipeline
writes these secrets. The secret names below are the ELZ ones. The legacy names are in `templates/common/resource-names.bicep`.

| App Registration | What it's for | Key Vault secrets (ELZ names) |
|---|---|---|
| Admin | The Admin single-page app signs users in with it | `admin-openidconnect-client-id` |
| Admin API | Exposes the `access-admin-api` scope that the Admin single-page app asks for when calling the Admin API, and is the audience Admin checks for on those tokens | `admin-openidconnect-valid-audience`, `admin-openidconnect-fully-qualified-scope-name` |
| Public API | Protects the Public API Container App with Entra ID authentication. It needs an `Admin.Access` app role (see below) | `papi-app-registration-client-id` |
| Public API Data Processor | Protects the Data Processor Function App with Entra ID authentication | `papiprocessor-app-registration-client-id` |
| Screener | Protects the Screener Function App with Entra ID authentication | `screener-app-registration-client-id` |

Admin also needs `admin-openidconnect-authority` and `admin-openidconnect-valid-issuers`, which identify the Entra ID
tenant that signs its users in, rather than any one App Registration.

### The Public API's `Admin.Access` app role

Admin calls the Public API for privileged actions, such as seeing draft API data set versions that aren't published yet.
The Public API only allows these when Admin's access token carries the `Admin.Access` app role.

1. On the Public API App Registration, create an app role with the value `Admin.Access`, and allow it to be assigned to
   applications. If you're reusing an existing App Registration, check that the role is already there.
2. Assign the role to the identity Admin calls the Public API with, once that identity exists. Admin gets its token with
   its managed identity, not with the Admin App Registration, so the role goes on the managed identity's service
   principal. In the ELZ that's Admin's user-assigned identity, which the Main infrastructure pipeline creates. Legacy
   environments assigned it to Admin's system-assigned identity.

Admin can then request access tokens for the Public API with the role in them. Nothing fails at deploy time without the
role, but Admin gets not found or forbidden responses for draft API data set versions. No pipeline assigns it: see
"Giving Admin the Public API's `Admin.Access` app role" in [README.md](README.md) for the commands.

## 6. Run the infrastructure pipelines

Follow "Deploying a new environment" in [README.md](README.md). In the ELZ, also see "Requesting the Public API's private
DNS records in the ELZ" there, as we can't create private DNS zones in the ELZ and have to ask the DfE networking team
for them.

### Deploy the Key Vault first, and add the secrets by hand

The Core pipeline reads secrets and certificates from the environment's Key Vault, which it also creates. No pipeline
creates these secrets and certificates, so in a new environment:

1. Run the Core pipeline with **Deploy only the Key Vault?** set to Yes. It deploys the Key Vault and nothing else,
   whatever the other options say.
2. Give yourself the Key Vault Secrets Officer and Key Vault Certificates Officer roles on the new Key Vault, so that you
   can add what's below. Remove them when you've finished.
3. [Add the certificate authority](#add-the-certificate-authority) to the Key Vault.
4. [Create the certificates](#create-the-certificates).
5. [Add the secrets](#add-the-secrets).
6. Run the Core pipeline again with **Deploy only the Key Vault?** set to No, and the other options set as described in
   [2. Core infrastructure: main run](#2-core-infrastructure-main-run).

The names below are the ELZ ones. The legacy names are in `templates/common/resource-names.bicep`.

| Secret or certificate | Needed by | Content type | What it holds |
|---|---|---|---|
| `sql-admin-password` | Core, every run | `text/plain` | The password of the Core and Public SQL Servers' admin user, `sqlAdministratorLogin` in the `Common` variable group |
| `alerts-slack-config` | Core, every run | `application/json` | The Slack workspaces to post alerts to, as a JSON array of `{ "channels": ["<channel id>"], "authToken": "<app token>" }` objects |
| `alerts-teams-webhook-url` | Core and Data Factory pipelines, every run | `text/plain` | The Power Automate webhook URL that posts alerts to Teams |
| `papi-agw-fauapi-headers` | Core, with Application Gateway | `application/json` | The secret header values that FaUAPI sends to the Public API, as a JSON array of strings. Several values let one be rotated without downtime |
| `publicsite-agw-certificate` (certificate) | Core, with Application Gateway | `application/x-pkcs12` | The public site's TLS certificate for Application Gateway |
| `contentapi-afd-certificate` (certificate) | Core, with Front Door | `application/x-pkcs12` | The Content API's TLS certificate for Front Door |
| `papi-agw-certificate` (certificate) | Core, with Application Gateway | `application/x-pkcs12` | The Public API's TLS certificate for Application Gateway |

The other pipelines need more secrets by hand, including the App Registration ones in
[section 5](#5-app-registrations). Add them to this table as we set up each pipeline.

Certificate names say what uses them, as `{workload}-{using-resource}-certificate`: `afd` for Front Door, `agw` for Application
Gateway. Name any new certificates the same way, in `templates/common/resource-names.bicep`.

#### Add the certificate authority

The certificates aren't imported. They're created in the Key Vault, which requests them from a certificate authority
that it's integrated with, and renews them before they expire. DfE uses GlobalSign.

> **To confirm:** which kind of GlobalSign account this needs, and whether each certificate's domains need to be
> verified with GlobalSign before Key Vault can request certificates for them.

You need these details of your GlobalSign account, which belong in your private setup notes:

- the account ID and password;
- the first name, last name, email address and phone number of the account's administrator.

Then, in the Azure portal:

1. Open the Key Vault, and go to **Certificates** > **Certificate Authorities**.
2. Select **Add**.
3. Set **Name** to a name you'll recognise, such as `GlobalSignCA`, and **Provider** to GlobalSign.
4. Fill in the account ID and password, and the administrator's details.
5. Select **Create**.

To get emails about the certificates, for example if a renewal fails, add your team's email address under
**Certificates** > **Certificate Contacts**.

#### Create the certificates

For each certificate in the table, in the Azure portal:

1. Go to **Certificates**, and select **Generate/Import**.
2. Fill in:
   - **Method of Certificate Creation:** Generate.
   - **Certificate Name:** the name in the table.
   - **Type of Certificate Authority (CA):** Certificate issued by an integrated CA.
   - **Certificate Authority (CA):** the one you added above.
   - **Subject:** `CN=<domain>`, and **DNS Names:** each domain the certificate covers. These are in your private setup
     notes.
   - **Validity Period (in months)**, as your certificate authority allows.
   - **Content Type:** PKCS #12.
   - **Lifetime Action Type:** leave it to renew automatically.
3. Under **Advanced Policy Configuration**, check that **Exportable Private Key** is Yes. Front Door and Application
   Gateway read the whole certificate, including its private key, from the Key Vault.
4. Select **Create**.

The certificate stays pending until GlobalSign issues it.

> **To confirm:** how long GlobalSign takes to issue a certificate, and whether anything needs approving on the GlobalSign
> side first.

#### Add the secrets

Add each secret in the table with its content type, either in the portal (**Secrets** > **Generate/Import**) or with the
Azure CLI. With the CLI, read the value in rather than typing it into the command, so that it doesn't end up in your
shell history:

```bash
read -rs value  # Paste the value, then press Enter. Paste JSON as a single line.
az keyvault secret set --vault-name <Key Vault name> --name <secret name> --content-type <content type> \
  --value "$value" --output none
unset value
```

The content type is a label that records what format the value is in. The templates don't check it.

### Pipeline runs for a new environment

These are the pipeline runs for a new environment, in order, with the options to choose for each. They follow
"Deploying a new environment" in [README.md](README.md), which says why they have to run in this order. Some runs are
followed by a step done by hand, which has to be done before the next run.

Every pipeline also has a "Set to either dev or test to force a deploy to that environment from the chosen branch"
option. Set it to the environment you're setting up, unless you're running the pipeline from that environment's own
branch. It's left out of the tables below.

#### 1. Core infrastructure: Key Vault run

| Option | Choose | Why |
|---|---|---|
| Deploy only the Key Vault? | Yes | Nothing else can be deployed until the secrets and certificates are in the Key Vault. The other options are ignored |

Then [add the certificate authority, certificates and secrets](#deploy-the-key-vault-first-and-add-the-secrets-by-hand).

#### 2. Core infrastructure: main run

| Option | Choose | Why |
|---|---|---|
| Deploy only the Key Vault? | No | |
| Do subnets need creating or updating? | Yes | In the ELZ, this adds our subnets and their NSGs to the platform team's VNet. It doesn't create the VNet |
| Do Private DNS Zones need creating or updating? | No | Ignored in the ELZ, where private DNS zones are managed centrally |
| Does Azure Front Door need creating or updating? | Yes | In the ELZ, Front Door only gets a custom domain for the Content API, not the public site. See [Public site and Content API domains](#public-site-and-content-api-domains) |
| Does Application Gateway need creating or updating? | No | It routes to the Public API Container App, which doesn't exist yet. It's deployed in the final Core run |
| Does Data Factory need creating or updating? | Yes | |
| Does the Container Registry need creating or updating? | Yes in Dev, otherwise No | The Core pipeline only creates it in Dev, in the Dev resource group, as in legacy. It's ignored in other environments. Moving it to a shared tooling resource group is on hold (decision 13 in the ELZ plan) |
| Does Recovery Services Vault or its policies need creating or updating? | Yes | |
| Does the Backup Vault's Reader role on the resource group need creating? | No, until it can be assigned | The Backup Vault needs it to back up the Public API's PostgreSQL Flexible Server. Our ELZ pipelines' service principal can't assign Reader yet. Once it can, run Core again with this set to Yes. PostgreSQL backups won't work until then |
| Do the Azure Monitor alerts need creating or updating? | Yes | |

This run can fail with "Couldn't find a metric named OriginHealthPercentage" (or another Front Door metric). It creates
Front Door's alerts in the same deployment as the Front Door profile, and Azure Monitor can take a few minutes to
recognise a new resource's metrics. Wait a few minutes, then run Core again with the same options. Front Door's alerts
are only created when Front Door is deployed, so keep "Does Azure Front Door need creating or updating?" set to Yes.

Admin and the Publisher don't need to exist yet. In legacy environments, Core gives their system-assigned identities
roles on the Event Grid topics and Front Door, so it looks them up. In the ELZ, the release pipeline gives their
user-assigned identities these roles instead, so Core doesn't look them up.

#### 3. Main build

Run the main build pipeline ("Explore Education Statistics"). Analytics deploys the Analytics Function App from this
build's artifacts, and the Public API and Main infrastructure release runs use them too. It needs the `EES - Build`
variable group ([section 4](#ees---build)) and its service connections, which it uses to restore our NuGet packages and
push its Docker images to the Container Registry. Create the Container Registry's connection after the main run (see
[Create the main build pipeline's service connections](#create-the-main-build-pipelines-service-connections)).

| Option | Choose | Why |
|---|---|---|
| Branches that should be deployed | Add the branch you're running from, if it isn't `dev`, `test` or `master` | The build only publishes its artifacts and Docker images for these branches |
| Run test steps | Yes | |
| Run formatting and linting checks | Yes | |

When you run the pipelines that use this build, check that they pick up this run: select it under **Resources** when
starting them, if they don't.

#### 4. Analytics

No options to set.

#### 5. Search build

Run the Search build pipeline ("EES - Search - Build"). The Search pipeline deploys the Search Docs Function App from
this build's artifacts. It has no options to set, needs no variable group, and publishes its artifacts from any branch.

As with the main build, check that the Search pipeline picks up this run: select it under **Resources** when starting
it, if it doesn't.

#### 6. Search

| Option | Choose | Why |
|---|---|---|
| Create/update the Azure AI Search configuration after deployment? | Yes | Creates the search index and its configuration |

Analytics and Search can run in either order, as long as each one's build has run first.

#### 7. Public API: first run

| Option | Choose | Why |
|---|---|---|
| Does the PostgreSQL Flexible Server need creating or updating? | Yes | |
| Does the Public API Container App need creating or updating? | No | It needs the PostgreSQL users, added by hand after this run, and it allows calls from Admin's identity, which Main creates |
| Does the Data Processor need creating or updating? | No | It also allows calls from Admin's identity |
| Does the Public API static docs site need creating or updating? | Yes | |
| Do the Azure Monitor alerts need creating or updating? | Yes | |
| Should this deploy wait for active orchestrations in Function Apps to complete prior to deploying? | No | There's no Data Processor yet, so nothing to wait for |
| Should this deploy wait for the Data Processor staging slot to be healthy after deploying settings, prior to deploying to the slot? | No | The Data Processor isn't being deployed |

Then add the PostgreSQL users by hand. In the ELZ, also ask the DfE networking team for the Container App Environment's
private DNS records. See "Requesting the Public API's private DNS records in the ELZ" in [README.md](README.md).

#### 8. Main infrastructure release

No options to set.

Then give Admin's user-assigned identity, which this run creates, the Public API's `Admin.Access` app role (see
[The Public API's `Admin.Access` app role](#the-public-apis-adminaccess-app-role)).

#### 9. Public API: second run

| Option | Choose | Why |
|---|---|---|
| Does the PostgreSQL Flexible Server need creating or updating? | No | Created in the first run |
| Does the Public API Container App need creating or updating? | Yes | |
| Does the Data Processor need creating or updating? | Yes | |
| Does the Public API static docs site need creating or updating? | No | Created in the first run |
| Do the Azure Monitor alerts need creating or updating? | Yes | |
| Should this deploy wait for active orchestrations in Function Apps to complete prior to deploying? | No | The Data Processor is being created, so nothing is running on it yet |
| Should this deploy wait for the Data Processor staging slot to be healthy after deploying settings, prior to deploying to the slot? | Yes | |

#### 10. Screener

| Option | Choose | Why |
|---|---|---|
| Do the Azure Monitor alerts need creating or updating? | Yes | |

#### 11. Data Factory pipelines

No options to set.

#### 12. Core infrastructure: final run

| Option | Choose | Why |
|---|---|---|
| Deploy only the Key Vault? | No | |
| Do subnets need creating or updating? | No | Unless the subnets have changed since the main run |
| Do Private DNS Zones need creating or updating? | No | Ignored in the ELZ |
| Does Azure Front Door need creating or updating? | No | Deployed in the main run |
| Does Application Gateway need creating or updating? | Yes | The Public API Container App it routes to now exists |
| Does Data Factory need creating or updating? | No | Deployed in the main run |
| Does the Container Registry need creating or updating? | No | |
| Does Recovery Services Vault or its policies need creating or updating? | No | Deployed in the main run |
| Does the Backup Vault's Reader role on the resource group need creating? | No, until it can be assigned | See the main run |
| Do the Azure Monitor alerts need creating or updating? | Yes | Creates Application Gateway's alerts |

### Public site and Content API domains

In the ELZ, the two public domains reach their apps in different ways:

- **The public site's domain** points at Application Gateway, which presents `publicsite-agw-certificate`. Application
  Gateway then forwards requests to Front Door's default domain (`*.azurefd.net`, the `publicSiteInternalServiceFqdn`
  param in the core param files), with Front Door's default domain as the host name. So Front Door doesn't need a custom
  domain or certificate for the public site, and the param files in `templates/core/parameters/elz` turn them off
  (`deployFrontDoorPublicSiteCustomDomain = false`).
- **The Content API's domain** points straight at Front Door, which has a custom domain for it and presents
  `contentapi-afd-certificate`.

Legacy environments also have a Front Door custom domain for the public site, using the same certificate as Application
Gateway.

If an earlier deploy created the public site's custom domain on Front Door in an ELZ environment, deploying the Core
pipeline won't remove it, as it doesn't delete resources that are no longer in the template. Delete the custom domain
and its certificate secret from the Front Door profile by hand.

Which domain points where, and the DNS records for them, belong in your private setup notes.

While the ELZ and legacy environments run side by side, the ELZ uses the usual hostnames with `elz.` in front, for
example `elz.dev.explore-education-statistics.service.gov.uk` for the Dev public site, and
`elz.papi.dev.explore-education-statistics.service.gov.uk` for the Public API's App Gateway. Set `publicSiteUrl` to the
`elz.` hostname, and create the certificates and DNS records for the `elz.` hostnames. The core, Search and Public API
`parameters/elz/` files already use the `elz.` hostnames for the Content API, the Data API and the Public API's App
Gateway, so the Content API and Public API App Gateway certificates must cover them. [Section 6.13 of the ELZ
plan](azure-resource-update-plan-for-elz.md#613-test-hostnames-while-dual-running) has the full list, and the template
changes still needed.

## 7. Roles the pipelines assign

The pipelines give the apps' identities, and some Azure services' identities, the roles they need. For this, the
pipelines' service principal needs to be able to create role assignments. Many platforms, including the legacy DfE
subscriptions, only allow this for named roles, using conditions on the Role Based Access Control Administrator or User
Access Administrator role. Ask your platform team to allow the roles below, at the scopes shown.

| Role | Role definition ID | Scope | Given to |
|---|---|---|---|
| Key Vault Secrets User | `4633458b-17de-408a-b874-0445c86b69e6` | Key Vault | The App Services and Function Apps, Application Gateway, Data Factory |
| Key Vault Certificate User | `db79e9a7-68ee-4b58-9aeb-b90e7c24fcba` | Key Vault | The App Services and Function Apps, Application Gateway, Front Door (for its own certificates) |
| Key Vault Secrets Officer | `b86a8fe4-44ce-4948-aee5-eccb2c155cd7` | Key Vault | Admin, Content API and Data API |
| Key Vault Crypto User | `12338af0-0e69-4776-bea7-57ae8d297424` | Key Vault | Admin, Content API and Data API |
| Storage Blob Data Owner | `b7e6dc6d-f1e8-4753-8033-0f276bb0955b` | Storage account | The Function Apps, on their own storage accounts |
| Storage Blob Data Contributor | `ba92f5b4-2d11-453d-a403-e96b0029c9fe` | Storage account | Admin, Content API, Data API, Importer, Publisher, the Search Docs Function App, and the SQL Servers (for audit logs) |
| Storage Blob Data Reader | `2a2b9908-6ea1-4ae2-8e65-a410df84e7d1` | Storage account | The Public API Data Processor, and the Search service |
| Storage Queue Data Contributor | `974c5e8b-45b9-4653-ba55-5f855dd0fb88` | Storage account | The Function Apps, Importer, Notifier and Screener |
| Storage Queue Data Message Sender | `c6a89b2d-59bc-44d0-9896-0f6e12d7b80a` | Storage account | Event Grid topics, which deliver events to storage queues |
| Storage Table Data Contributor | `0a9a7e1f-b9d0-4cc4-a60d-0319b160aaa3` | Storage account | The Function Apps |
| Storage Account Backup Contributor | `e5e2a7ff-d759-4cd2-bb51-3152d37e2eb1` | The core and public storage accounts | The Backup Vault |
| Search Index Data Reader | `1407120a-92aa-4202-b7e9-c0e197c71c8f` | Search service | The Public API, the public site and the NL Search Function App |
| Search Service Contributor | `7ca78c08-252a-4471-8644-bb5ff32d4ba0` | Search service | The Search Docs Function App |
| EventGrid Data Sender | `d5a91429-5739-47e2-a06b-3470a27159e7` | Event Grid topics | Admin and Publisher |
| CDN Profile Contributor | `ec156ff8-a8d1-4d15-830c-5b80698ca432` | Front Door endpoint | Publisher, to purge the Front Door cache |
| Reader | `acdd72a7-3385-48ef-bd42-f606fba81ae7` | Resource group | The Backup Vault. Only when the Core pipeline's "Does the Backup Vault's Reader role on the resource group need creating?" option is Yes |
| PostgreSQL Flexible Server Long Term Retention Backup Role | `c088a766-074b-43ba-90d4-1fb21feae531` | PostgreSQL Flexible Server | The Backup Vault |

AcrPull (`7f951dda-4ed3-4680-a7ca-43fe172d538d`) on the Container Registry, for the Public API Container App's identity,
is commented out for now. The Container Registry is in the Dev resource group, and the pipelines can't assign roles on
it from other environments. It may be needed if the Container Registry moves to a shared tooling resource group later.

Keep this table up to date when adding a role assignment to the templates. The roles are assigned in
`templates/common/components` (`*RoleAssignment.bicep`, `*roleAssignment.bicep` and `*role-assignment.bicep`) and
`templates/public-api/components/containerRegistryRoleAssignment.bicep`.
