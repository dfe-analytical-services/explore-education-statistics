// ELZ version of ../main-test.bicepparam, used instead of it when the environment's variable group sets "elz" to "true".
// It inherits every value from that file. Override values here only where the ELZ subscription differs.
using '../../main.bicep'
extends '../main-test.bicepparam'

param elz = true

// The ELZ VNet is created by the platform team, in their core resource group, and we add our subnets to it.
param createVNet = false

// There's no VNet range, as we don't create the VNet. See core/application/virtual-network/README.md for the layout,
// how the subnets are sized and how many instances each one supports.
param vNetAddressRanges = {
  subnets: {
    // Shared infrastructure subnets.
    containerAppEnvironment: '10.197.8.0/24' // Container Apps scale within it.
    privateEndpoints: '10.197.9.0/25' // Shared by every private endpoint. Up to 123 are supported.
    applicationGateway: '10.197.9.128/26' // Up to 29 instances.

    // App Service plan integration subnets.
    content: '10.197.9.192/27' // Content API, up to 13 instances.
    data: '10.197.9.224/27' // Data API, up to 13 instances.
    nlSearchFunctionApp: '10.197.10.0/27' // Up to 13 instances.
    admin: '10.197.10.32/27' // Up to 13 instances.
    publicSite: '10.197.10.64/27' // Up to 13 instances.
    screenerFunctionApp: '10.197.10.96/28' // Up to 5 instances.
    publicApiDataProcessor: '10.197.10.112/28' // Up to 5 instances.
    searchDocsFunctionApp: '10.197.10.128/28' // Up to 5 instances.
    importer: '10.197.10.144/28' // Up to 5 instances.
    analyticsFunctionApp: '10.197.10.160/28' // Up to 5 instances.
    notify: '10.197.10.176/28' // Notifier, up to 5 instances.
    publisher: '10.197.10.192/28' // Up to 5 instances.

    // 10.197.10.208 - 10.197.11.255 is spare.
  }
}

// Zone-redundant storage.
param coreStorageAccountSku = 'Standard_ZRS'
param publicStorageAccountSku = 'Standard_ZRS'

// Copy file share backups into the geo-redundant Recovery Services Vault.
param vaultedFileShareBackups = true

// The release pipeline grants Admin's and the Publisher's user-assigned identities their roles instead.
param deploySystemAssignedIdentityRoleAssignments = false

// The public domain points at Application Gateway, which presents the public site's certificate and reaches Front Door
// on its default domain.
param deployFrontDoorPublicSiteCustomDomain = false

// While the ELZ and legacy environments run side by side, the ELZ uses the usual hostnames with "elz." in front (decision
// 30 in the ELZ plan). Front Door's Content API custom domain uses this hostname, so its certificate must cover it.
param contentApiUrl = 'https://elz.content.test.explore-education-statistics.service.gov.uk'

// The Public API's listener in Application Gateway uses this hostname, so its certificate must cover it.
param publicApiApplicationGatewayFqdn = 'elz.papi.test.explore-education-statistics.service.gov.uk'

// The SQL Servers write auditing and vulnerability assessment output to the logging storage account with their
// system-assigned identities.
param sqlServerIdentityBasedAuditStorage = true

// The apps connect to the core and public storage accounts with their managed identities, so their connection strings
// aren't stored.
param storeStorageAccountConnectionStrings = false

// Everything connects to the core, public and logging storage accounts with managed identities, so they don't accept
// account keys.
param storageSharedKeyAccessEnabled = false
