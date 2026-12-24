// ELZ version of ../main-preprod.bicepparam, used instead of it when the environment's variable group sets "elz" to "true".
// It inherits every value from that file. Override values here only where the ELZ subscription differs.
using '../../main.bicep'
extends '../main-preprod.bicepparam'

param elz = true

// The ELZ VNet is created by the platform team, in their core resource group, and we add our subnets to it.
param createVNet = false

// There's no VNet range, as we don't create the VNet. See core/application/virtual-network/README.md for the layout,
// how the subnets are sized and how many instances each one supports.
param vNetAddressRanges = {
  subnets: {
    // Shared infrastructure subnets.
    containerAppEnvironment: '10.199.8.0/24' // Container Apps scale within it.
    privateEndpoints: '10.199.9.0/25' // Shared by every private endpoint. Up to 123 are supported.
    applicationGateway: '10.199.9.128/26' // Up to 29 instances.

    // App Service plan integration subnets.
    content: '10.199.9.192/27' // Content API, up to 13 instances.
    data: '10.199.9.224/27' // Data API, up to 13 instances.
    nlSearchFunctionApp: '10.199.10.0/27' // Up to 13 instances.
    admin: '10.199.10.32/27' // Up to 13 instances.
    publicSite: '10.199.10.64/27' // Up to 13 instances.
    screenerFunctionApp: '10.199.10.96/28' // Up to 5 instances.
    publicApiDataProcessor: '10.199.10.112/28' // Up to 5 instances.
    searchDocsFunctionApp: '10.199.10.128/28' // Up to 5 instances.
    importer: '10.199.10.144/28' // Up to 5 instances.
    analyticsFunctionApp: '10.199.10.160/28' // Up to 5 instances.
    notify: '10.199.10.176/28' // Notifier, up to 5 instances.
    publisher: '10.199.10.192/28' // Up to 5 instances.

    // 10.199.10.208 - 10.199.11.255 is spare.
  }
}

// Zone-redundant storage, with a readable geo copy.
param coreStorageAccountSku = 'Standard_RAGZRS'
param publicStorageAccountSku = 'Standard_RAGZRS'

// Copy file share backups into the geo-redundant Recovery Services Vault.
param vaultedFileShareBackups = true

// Allow Backup Vault PostgreSQL backups to be restored in the paired region, which the current subscription's
// param file turns off.
param backupVaultCrossRegionRestore = true

// The release pipeline grants Admin's and the Publisher's user-assigned identities their roles instead.
param deploySystemAssignedIdentityRoleAssignments = false

// The public domain points at Application Gateway, which presents the public site's certificate and reaches Front Door
// on its default domain.
param deployFrontDoorPublicSiteCustomDomain = false

// While the ELZ and legacy environments run side by side, the ELZ uses the usual hostnames with "elz." in front (decision
// 30 in the ELZ plan). Front Door's Content API custom domain uses this hostname, so its certificate must cover it.
param contentApiUrl = 'https://elz.content.pp.explore-education-statistics.service.gov.uk'

// The Public API's listener in Application Gateway uses this hostname, so its certificate must cover it.
param publicApiApplicationGatewayFqdn = 'elz.papi.pp.explore-education-statistics.service.gov.uk'

// The SQL Servers write auditing and vulnerability assessment output to the logging storage account with their
// system-assigned identities.
param sqlServerIdentityBasedAuditStorage = true

// The apps connect to the core and public storage accounts with their managed identities, so their connection strings
// aren't stored.
param storeStorageAccountConnectionStrings = false

// Everything connects to the core, public and logging storage accounts with managed identities, so they don't accept
// account keys.
param storageSharedKeyAccessEnabled = false
