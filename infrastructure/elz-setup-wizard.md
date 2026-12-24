# ELZ environment setup wizard

> **Work in progress**, like the [setup guide](elz-setup-guide.md) it follows. When a step turns out to be wrong,
> missing or in the wrong order, fix it here and in the guide in the same change.

A step-by-step checklist for setting up an EES environment in the DfE Enterprise Landing Zone (ELZ), from an empty
Azure DevOps project to a fully deployed environment. Work through it in order, one step at a time.

This wizard says *what to do next and how to check it worked*. The [setup guide](elz-setup-guide.md) says *why*, and
holds the reference tables (pipeline options, variables, secrets and roles) that steps link to.

## How to use this wizard

**If you're a person:** copy the [progress checklist](#progress-checklist) into your private setup notes, and tick off
each step as its check passes. Values specific to your environments, such as names, IDs and URLs, come from your
private setup notes ([guide section 1](elz-setup-guide.md#keep-your-environments-details-in-private-setup-notes)).
Don't add them to this file.

**If you're an AI assistant helping someone through this:**

- Start by asking which environment they're setting up (Dev, Test, Pre-Prod or Prod), and which steps they've already
  done. Skip steps whose **Scope** they've already covered, such as once-per-project steps done for an earlier
  environment.
- Present one step at a time: its ID and title, what it needs, and its actions. Read any linked guide section first, and
  include what the person needs from it, such as the options to choose for a pipeline run.
- After each step, ask the person to confirm its **Check** passed before moving on. If it didn't, work through **If it
  fails**, then the linked guide section.
- Never ask for secret values (passwords, tokens, client secrets, certificate keys) to be pasted into the conversation.
  Ask only for whether a step is done, or for non-secret values when they're needed.
- Don't run commands that change Azure or Azure DevOps unless the person asks you to.
- If a step is wrong or missing, say so, and offer to update this wizard and the guide.

Each step has these fields:

| Field | Meaning |
|---|---|
| **Scope** | How often the step is done: once per Azure DevOps project, once per environment, or Dev only |
| **Needs** | What must be true or to hand before starting |
| **Do** | The actions |
| **Check** | How to tell the step worked |
| **If it fails** | Known problems and fixes |
| **Record** | What to note in your private setup notes |
| **Details** | Where the setup guide explains more |

## Progress checklist

```text
A. Before you start
[ ] A1  Private setup notes started
[ ] A2  Platform team asked for VNet ranges, role assignments and DNS
B. Azure DevOps project
[ ] B1  Environment service connections usable by pipelines
[ ] B2  Common variable group
[ ] B3  Common - <Env> variable group
[ ] B4  Microsoft-hosted parallel jobs available
[ ] B5  Core pipeline imported, triggers off
C. Key Vault
[ ] C1  Core run: Key Vault only
[ ] C2  Key Vault roles given to yourself
[ ] C3  Certificate authority added
[ ] C4  Certificates created and issued
[ ] C5  Core secrets added
[ ] C6  App Registration secrets added
D. Core
[ ] D1  Core run: main
[ ] D2  Content API domain pointed at Front Door
E. Builds
[ ] E1  Main build pipeline imported, triggers off
[ ] E2  Search build pipeline imported, triggers off
[ ] E3  NuGet service connection
[ ] E4  AcrPush role and client secret for the deployment service principal
[ ] E5  Container Registry service connection
[ ] E6  EES - Build variable group
[ ] E7  Main build run
[ ] E8  Search build run
F. Application infrastructure
[ ] F1  Analytics
[ ] F2  Search
[ ] F3  Public API: first run
[ ] F4  PostgreSQL users added
[ ] F5  Public API private DNS records requested
[ ] F6  Main infrastructure release
[ ] F7  Admin.Access app role given to Admin's identity
[ ] F8  Public API: second run
[ ] F9  Screener
[ ] F10 Data Factory pipelines
[ ] F11 Core run: final
[ ] F12 Public site domain pointed at Application Gateway
G. Finish
[ ] G1  Your Key Vault roles removed
[ ] G2  Backup Vault Reader role (when the pipelines can assign it)
[ ] G3  Pipeline triggers back on (once every environment is done)
```

## Importing a pipeline

Several steps import a pipeline. It's done the same way each time, and only once per Azure DevOps project:

1. Go to **Pipelines** > **New pipeline**, choose where the repository is, then this repository.
2. Choose **Existing Azure Pipelines YAML file**, select the file, and save it without running it (the arrow next to
   **Run**, then **Save**).
3. Rename it if it needs a particular name (**⋮** > **Rename/move**).
4. Turn off its triggers: **Edit** > **⋮** > **Triggers**. On **Continuous integration**, tick the override and choose
   **Disable continuous integration**. On **Pull request validation**, tick the override and choose **Disable pull
   request validation**. Select **Save**.

| Pipeline | YAML file | Name |
|---|---|---|
| Core infrastructure | `infrastructure/templates/core/ci/azure-pipelines.yml` | "Core infrastructure deploy" |
| Main build | `azure-pipelines-main.yml` | Must be exactly "Explore Education Statistics" |
| Search build | `infrastructure/templates/search/ci/azure-pipelines-build.yml` | Must be exactly "EES - Search - Build" |
| Analytics | `infrastructure/templates/analytics/ci/azure-pipelines.yml` | Your choice |
| Search | `infrastructure/templates/search/ci/azure-pipelines.yml` | Your choice |
| Public API | `infrastructure/templates/public-api/ci/azure-pipelines.yml` | Your choice |
| Main infrastructure release | `infrastructure/templates/bicep-main-infrastructure-release/ci/azure-pipelines.yml` | Your choice |
| Screener | `infrastructure/templates/screener/ci/azure-pipelines.yml` | Your choice |
| Data Factory pipelines | `infrastructure/templates/data-factory-pipelines/ci/azure-pipelines.yml` | Your choice |

The two build pipelines' names must match exactly, because the pipelines that deploy their output find their runs by
name (`source:` in their YAML).

## Running a pipeline

When a step runs a pipeline for an environment:

- Run it from the branch you're deploying. If that isn't the environment's own branch, set "Set to either dev or test
  to force a deploy to that environment from the chosen branch" to the environment.
- Choose the options in the linked table in the guide.
- If the pipeline deploys a build's output, open **Resources** before selecting **Run**, and check that the build run
  it will use is the one you want.

---

## A. Before you start

### A1. Start your private setup notes

- **Scope:** once per Azure DevOps project, then add to it for each environment
- **Do:** create a private document for the values this repository leaves out, with a heading for each item in
  [guide section 1](elz-setup-guide.md#keep-your-environments-details-in-private-setup-notes). Fill in what you know
  now: subscriptions, resource groups, resource name prefixes and tag values.
- **Check:** the document exists, and only people who should see it can.

### A2. Ask the platform team for what you can't do yourself

- **Scope:** once per environment
- **Needs:** your platform team contacts
- **Do:** ask for:
  1. the environment's VNet and its address range, then put our subnet ranges in that environment's core
     `parameters/elz/` param file ([ELZ plan section 5](azure-resource-update-plan-for-elz.md#5-subnet-migration));
  2. permission for the pipelines' service principal to assign the roles in
     [guide section 7](elz-setup-guide.md#7-roles-the-pipelines-assign);
  3. how to request public DNS records and private DNS records, which you'll need in D2, F5 and F12.
- **Check:** the subnet ranges are in the param file, and you know who will handle role assignments and DNS.
- **Record:** the VNet ranges and contacts.
- **Details:** [guide section 2](elz-setup-guide.md#2-what-the-elz-doesnt-let-us-do).

## B. Azure DevOps project

### B1. Let the pipelines use the environment's service connection

- **Scope:** once per environment
- **Needs:** the environment's Azure Resource Manager service connection, usually created by the platform team
- **Do:** **Project Settings** > **Service connections**, select the connection, **Edit**, tick **Grant access
  permission to all pipelines**, **Save**. Every infrastructure pipeline deploys with it.
- **Check:** the connection is listed, and shows access granted to all pipelines.
- **Record:** the connection's name.
- **Details:** [Let the pipelines use the service connections](elz-setup-guide.md#let-the-pipelines-use-the-service-connections).

### B2. Create the `Common` variable group

- **Scope:** once per Azure DevOps project. Add the environment's `serviceConnection…` variable for each later
  environment.
- **Needs:** the values from your private setup notes
- **Do:** in **Pipelines** > **Library**, create `Common` with every variable in the
  [Common table](elz-setup-guide.md#common). Set `elz` to `true`, and include the mandatory `Service Offering` and
  `Product` tags in `resourceTags`.
- **Check:** every variable in the table is there, and `resourceTags` and the JSON array variables are valid JSON.

### B3. Create the `Common - <Env>` variable group

- **Scope:** once per environment
- **Do:** create `Common - Dev` (or `Common - Test`, `Common - Pre-Prod`, `Common - Prod`) with every variable in the
  [environment table](elz-setup-guide.md#common---dev-common---test-and-so-on). While the ELZ and legacy environments
  run side by side, `publicSiteUrl` uses the `elz.` hostname
  ([guide](elz-setup-guide.md#public-site-and-content-api-domains)).
- **Check:** every variable in the table is there.

### B4. Check there are Microsoft-hosted parallel jobs

- **Scope:** once per Azure DevOps project
- **Do:** look at **Organization settings** > **Parallel jobs**, under Microsoft-hosted.
- **Check:** there's at least one, and ideally several, as the main build runs jobs in parallel.
- **If it fails:** with none, runs queue and never start. Ask whoever manages the organisation to request or buy some.

### B5. Import the Core pipeline

- **Scope:** once per Azure DevOps project
- **Do:** [import](#importing-a-pipeline) `infrastructure/templates/core/ci/azure-pipelines.yml`, name it "Core
  infrastructure deploy", and turn off its triggers.
- **Check:** the pipeline is listed, and its triggers show as overridden.

## C. Key Vault

### C1. Run Core: Key Vault only

- **Scope:** once per environment
- **Needs:** B1 to B5
- **Do:** [run](#running-a-pipeline) Core with the options in
  [1. Core infrastructure: Key Vault run](elz-setup-guide.md#1-core-infrastructure-key-vault-run).
- **Check:** the run succeeds, and the Key Vault is in the environment's resource group.

### C2. Give yourself roles on the Key Vault

- **Scope:** once per environment
- **Do:** give yourself Key Vault Secrets Officer and Key Vault Certificates Officer on the new Key Vault (or ask the
  platform team to).
- **Check:** you can open **Secrets** and **Certificates** in the portal without an access error.
- **Record:** that you have these roles, so that you remove them in G1.

### C3. Add the certificate authority

- **Scope:** once per environment
- **Needs:** the certificate authority account details from your private setup notes
- **Do:** follow [Add the certificate authority](elz-setup-guide.md#add-the-certificate-authority).
- **Check:** the authority is listed under **Certificates** > **Certificate Authorities**.

### C4. Create the certificates

- **Scope:** once per environment
- **Needs:** each certificate's subject and domain names, from your private setup notes. While the ELZ and legacy
  environments run side by side, they're the `elz.` hostnames.
- **Do:** create each certificate in the [secrets table](elz-setup-guide.md#deploy-the-key-vault-first-and-add-the-secrets-by-hand)
  as in [Create the certificates](elz-setup-guide.md#create-the-certificates).
- **Check:** each certificate shows as issued and enabled, not pending.
- **If it fails:** a certificate can stay pending while the certificate authority validates the domain. You can carry
  on with C5 and C6 meanwhile, but D1 needs `contentapi-afd-certificate`, and F11 needs the Application Gateway ones.

### C5. Add the Core secrets

- **Scope:** once per environment
- **Do:** add each secret in the [secrets table](elz-setup-guide.md#deploy-the-key-vault-first-and-add-the-secrets-by-hand),
  with its content type, as in [Add the secrets](elz-setup-guide.md#add-the-secrets).
- **Check:** every secret in the table is listed under **Secrets**.

### C6. Add the App Registration secrets

- **Scope:** once per environment
- **Needs:** each App Registration's details, from your private setup notes. DfE reuses its existing App Registrations.
- **Do:** add the secrets in [guide section 5](elz-setup-guide.md#5-app-registrations), including
  `admin-openidconnect-authority` and `admin-openidconnect-valid-issuers`. Check that the Public API App Registration
  has the `Admin.Access` app role.
- **Check:** every secret in that table is listed under **Secrets**.

## D. Core

### D1. Run Core: main run

- **Scope:** once per environment
- **Needs:** C1 to C5, with `contentapi-afd-certificate` issued
- **Do:** [run](#running-a-pipeline) Core with the options in
  [2. Core infrastructure: main run](elz-setup-guide.md#2-core-infrastructure-main-run).
- **Check:** the run succeeds. The resource group has Front Door, Data Factory, the Recovery Services and Backup
  Vaults, and in Dev the Container Registry. Our subnets are in the platform team's VNet.
- **If it fails:**
  - "Couldn't find a metric named OriginHealthPercentage": wait a few minutes and run it again with the same options.
  - "The certificate associated with a domain must contain the domain's hostname": the Content API certificate doesn't
    cover the Content API hostname in the core `parameters/elz/` param file (`contentApiUrl`).
  - Other errors: see "Other things to know" in [README.md](README.md).

### D2. Point the Content API domain at Front Door

- **Scope:** once per environment
- **Do:** in the Front Door profile, open **Domains** and find the Content API custom domain. Ask for the DNS records it
  needs: a CNAME to the Front Door endpoint, and any validation record it shows.
- **Check:** the domain's validation state is **Approved**, and the Content API hostname resolves to Front Door.
- **Record:** the DNS records and who created them.
- **Details:** [Public site and Content API domains](elz-setup-guide.md#public-site-and-content-api-domains).

## E. Builds

The build pipelines aren't tied to an environment: one build's output can be deployed to every environment. E1 to E6
are once per Azure DevOps project. Run E7 and E8 again only if there's no suitable build of the branch you're deploying.

### E1. Import the main build pipeline

- **Scope:** once per Azure DevOps project
- **Do:** [import](#importing-a-pipeline) `azure-pipelines-main.yml`, name it exactly "Explore Education Statistics",
  and turn off its triggers.
- **Check:** the name matches exactly, and its triggers show as overridden.

### E2. Import the Search build pipeline

- **Scope:** once per Azure DevOps project
- **Do:** [import](#importing-a-pipeline) `infrastructure/templates/search/ci/azure-pipelines-build.yml`, name it
  exactly "EES - Search - Build", and turn off its triggers.
- **Check:** the name matches exactly, and its triggers show as overridden.

### E3. Create the NuGet service connection

- **Scope:** once per Azure DevOps project
- **Needs:** access to the team's GitHub account
- **Do:**
  1. Signed in to GitHub as the team account, open your account's own settings (the profile picture, top right, then
     **Settings**), not a repository's or the organisation's. Go to **Developer settings** > **Personal access
     tokens** > **Tokens (classic)**, open the **Generate new token** menu, and choose **Generate new token
     (classic)**. Fine-grained tokens don't work with GitHub Packages' NuGet feed. Name it after the Azure DevOps
     project, set an expiry, tick only `read:packages`, and copy the token. GitHub only shows it once.
  2. In Azure DevOps, **Project Settings** > **Service connections** > **New service connection** > **NuGet**, then
     fill in the fields in
     [Create the main build pipeline's service connections](elz-setup-guide.md#create-the-main-build-pipelines-service-connections),
     with the token as the password.
  3. Leave **Grant access permission to all pipelines** unticked, and **Save**. Only the main build uses this
     connection.
  4. Give the main build pipeline access: open the connection, then **⋮** > **Security**. Under **Pipeline
     permissions**, select **+** and add "Explore Education Statistics".
- **Check:** the connection is listed, and its **Pipeline permissions** list only the main build pipeline. Restoring
  packages is tested in E7.
- **If it fails:** E7 fails to restore with a 401 if the token lacks `read:packages`, has expired, or the account can't
  see the `dfe-analytical-services` packages.
- **Record:** the connection's name, the GitHub account, and when the token expires.

### E4. Let the deployment service principal push to the Container Registry

- **Scope:** once per Azure DevOps project
- **Needs:** D1 run in Dev, which creates the Container Registry. Permission to assign roles on the registry and to add
  secrets to the deployment service principal's app registration, or someone on the platform team who has it.
- **Do:**
  1. Find the deployment service principal's application (client) ID: open the Dev Azure Resource Manager service
     connection and select **Manage App registration** (or **Manage service principal**).
  2. On the Container Registry, **Access control (IAM)** > **Add role assignment**, and give the service principal
     **AcrPush**.
  3. In Entra ID, **App registrations** > the deployment app > **Certificates & secrets** > **New client secret**. Copy
     the secret's **Value**, not its **Secret ID**. It's only shown once.
- **In the DfE ELZ:** we can't do steps 2 or 3 ourselves. Raise a ServiceNow ticket for each, using the "Any other
  request" ticket type, and raise them together, as neither depends on the other:
  - **AcrPush:** give the service principal's name, application (client) ID and object ID, the role (AcrPush,
    `8311e382-0749-4cb8-b61a-304f252e45ec`), and the scope: the Container Registry itself, with its resource group and
    subscription, not anything wider. Say why: the main build pushes the Public API and public site images to the
    registry, through a service connection that signs in as this service principal. Ask for a permanent assignment.
  - **Client secret:** give the app registration's name (ours are created just for EES, so the name is unique), a
    description for the secret,
    and ask for the longest expiry their policy allows. Ask them to send the secret's value by a secure method, not in
    the ticket, to tell you its expiry date, and to leave the app's existing secrets and federated credentials alone,
    as other service connections use them.
- **Check:** the registry's **Access control (IAM)** > **Role assignments** lists the service principal with AcrPush.
- **Record:** when the client secret expires, and the two ticket numbers.

### E5. Create the Container Registry service connection

- **Scope:** once per Azure DevOps project
- **Needs:** E4, and the registry's login server from its **Overview** page (it ends in `.azurecr.io`)
- **Do:**
  1. **New service connection** > **Docker Registry**, choose **Others** (not Azure Container Registry), and fill in the
     fields in
     [Create the main build pipeline's service connections](elz-setup-guide.md#create-the-main-build-pipelines-service-connections).
  2. Leave **Grant access permission to all pipelines** unticked, and **Save**. Only the main build uses this
     connection.
  3. Give the main build pipeline access: open the connection, then **⋮** > **Security**. Under **Pipeline
     permissions**, select **+** and add "Explore Education Statistics".
- **Check:** the connection is listed, and its **Pipeline permissions** list only the main build pipeline. Pushing
  images is tested in E7.
- **If it fails:** E7 fails to push if Docker ID is the object ID rather than the application (client) ID, if the
  secret's ID was used rather than its value, or if the AcrPush role assignment hasn't taken effect yet (wait a few
  minutes).
- **Record:** the connection's name.

### E6. Create the `EES - Build` variable group

- **Scope:** once per Azure DevOps project
- **Needs:** E3 and E5
- **Do:** in **Pipelines** > **Library**, create `EES - Build` with the variables in the
  [EES - Build table](elz-setup-guide.md#ees---build): `elz` set to `true`, and the two service connection names.
  Under **Pipeline permissions**, add the main build pipeline.
- **Check:** the three variables are there, and the service connection names match E3 and E5 exactly.

### E7. Run the main build

- **Scope:** when there's no suitable build of the branch you're deploying
- **Needs:** B4, E1, E3, E5 and E6
- **Do:** run the main build from the branch you're deploying, with the options in
  [3. Main build](elz-setup-guide.md#3-main-build). If the branch isn't `dev`, `test` or `master`, add it to "Branches
  that should be deployed", or the build publishes nothing.
- **Check:** the run succeeds and has published artifacts, and the Container Registry has `ees-public-api/api` and
  `ees-public-frontend` images tagged with the run's build number.
- **If it fails:** see E3 and E5. If it never starts, see B4.

### E8. Run the Search build

- **Scope:** when there's no suitable build of the branch you're deploying
- **Needs:** E2
- **Do:** run the Search build from the branch you're deploying. It has no options.
- **Check:** the run succeeds and has published a `drop` artifact.

## F. Application infrastructure

Import each pipeline the first time you need it ([Importing a pipeline](#importing-a-pipeline)).

### F1. Run Analytics

- **Scope:** once per environment
- **Needs:** D1 and E7
- **Do:** [run](#running-a-pipeline) Analytics. It has no options. Check under **Resources** that `MainBuild` is the
  run from E7.
- **Check:** the run succeeds, and the Analytics Function App is in the resource group.

### F2. Run Search

- **Scope:** once per environment
- **Needs:** D1 and E8
- **Do:** [run](#running-a-pipeline) Search with the options in [6. Search](elz-setup-guide.md#6-search). Check under
  **Resources** that `SearchBuild` is the run from E8.
- **Check:** the run succeeds, and the search service has its index.

### F3. Run the Public API: first run

- **Scope:** once per environment
- **Needs:** D1 and E7, and the Public API variable groups
  ([Public API Infrastructure](elz-setup-guide.md#public-api-infrastructure)). **To confirm:** their variables.
- **Do:** [run](#running-a-pipeline) the Public API pipeline with the options in
  [7. Public API: first run](elz-setup-guide.md#7-public-api-first-run).
- **Check:** the run succeeds, and the PostgreSQL Flexible Server and Container App Environment are in the resource
  group.

### F4. Add the PostgreSQL users

- **Scope:** once per environment
- **Needs:** F3
- **Do:** **To confirm:** which users to add and how. Write the steps here and in the guide when you do this.
- **Check:** the users exist on the PostgreSQL Flexible Server.

### F5. Request the Public API's private DNS records

- **Scope:** once per environment
- **Needs:** F3
- **Do:** look up the Container App Environment's domain and IP address, and ask the networking team for the zone and
  records, as in "Requesting the Public API's private DNS records in the ELZ" in [README.md](README.md).
- **Check:** the zone exists and is linked to the environment's VNet. It must be in place before F11.
- **Record:** the domain, IP address, and who you asked.

### F6. Run the Main infrastructure release

- **Scope:** once per environment
- **Needs:** F1 and F3
- **Do:** [run](#running-a-pipeline) the Main infrastructure release pipeline. It has no options. Check under
  **Resources** that `MainBuild` is the run from E7.
- **Check:** the run succeeds, and the App Services, Function Apps and their user-assigned identities are in the
  resource group.

### F7. Give Admin's identity the Public API's `Admin.Access` app role

- **Scope:** once per environment
- **Needs:** F6, which creates Admin's user-assigned identity
- **Do:** follow "Giving Admin the Public API's `Admin.Access` app role" in [README.md](README.md).
- **Check:** the `az rest` command returns the new assignment. To check it later, run
  `az rest --method GET --uri "https://graph.microsoft.com/v1.0/servicePrincipals/$adminPrincipalId/appRoleAssignments"`
  (with the variables from the README's commands), and look for the Public API's `resourceId` and the role's
  `appRoleId`.

### F8. Run the Public API: second run

- **Scope:** once per environment
- **Needs:** F4, F6 and F7
- **Do:** [run](#running-a-pipeline) the Public API pipeline with the options in
  [9. Public API: second run](elz-setup-guide.md#9-public-api-second-run).
- **Check:** the run succeeds, and the Public API Container App and Data Processor are in the resource group.

### F9. Run Screener

- **Scope:** once per environment
- **Do:** [run](#running-a-pipeline) Screener with the options in [10. Screener](elz-setup-guide.md#10-screener).
- **Check:** the run succeeds.

### F10. Run the Data Factory pipelines

- **Scope:** once per environment
- **Do:** [run](#running-a-pipeline) the Data Factory pipelines pipeline. It has no options.
- **Check:** the run succeeds, and the pipelines are in Data Factory.

### F11. Run Core: final run

- **Scope:** once per environment
- **Needs:** F5's DNS records in place, F8, and the Application Gateway certificates from C4 issued
- **Do:** [run](#running-a-pipeline) Core with the options in
  [12. Core infrastructure: final run](elz-setup-guide.md#12-core-infrastructure-final-run).
- **Check:** the run succeeds, and Application Gateway's backends show as healthy (**Monitoring** > **Backend
  health**).

### F12. Point the public site's domain at Application Gateway

- **Scope:** once per environment
- **Needs:** F11
- **Do:** ask for the public site's DNS record pointing at Application Gateway's public IP address, and the Public API's
  App Gateway hostname if it's in use.
- **Check:** the public site loads on its `elz.` hostname with a valid certificate.
- **Record:** the DNS records and who created them.
- **Details:** [Public site and Content API domains](elz-setup-guide.md#public-site-and-content-api-domains).

## G. Finish

### G1. Remove your Key Vault roles

- **Scope:** once per environment
- **Do:** remove the roles you gave yourself in C2.
- **Check:** they're gone from the Key Vault's **Access control (IAM)** > **Role assignments**.

### G2. Give the Backup Vault Reader on the resource group

- **Scope:** once per environment, once the pipelines' service principal can assign Reader
- **Do:** run Core with "Does the Backup Vault's Reader role on the resource group need creating?" set to Yes, and
  every other option No.
- **Check:** the run succeeds, and the Backup Vault can back up the PostgreSQL Flexible Server.

### G3. Turn the pipeline triggers back on

- **Scope:** once per Azure DevOps project, when every environment is set up
- **Do:** for each pipeline, undo the trigger overrides from [Importing a pipeline](#importing-a-pipeline).
- **Details:** action 29 in the [ELZ plan](azure-resource-update-plan-for-elz.md#2-actions).
