import { FrontDoorCertificateType } from '../common/components/front-door/types.bicep'
import { IpRange, ResourceTags } from '../common/types.bicep'
import { StorageAccountSku } from '../common/components/storage/types.bicep'
import { AzureSqlDatabaseConfig } from '../common/components/azure-sql/types.bicep'
import { VNetAddressRanges } from 'application/virtual-network/types.bicep'
import { getResourceNamesForEnvironment } from '../common/resource-names.bicep'

@description('Environment : Subscription name. Used as a prefix for created resources.')
param subscription string = ''

@description('Environment : Specifies the location in which the Azure resources should be deployed.')
param location string = resourceGroup().location

@description('Tagging : Environment name e.g. Development. Used for tagging resources created by this infrastructure pipeline.')
param environmentName string

@description('Whether to use the naming convention for the DfE Enterprise Landing Zone (ELZ) subscriptions. Set to true by the param files in "parameters/elz".')
param elz bool = false

@description('The public site URL for use with Azure Front Door.')
param publicSiteUrl string = ''

@description('The public Content API URL for use with Azure Front Door.')
param contentApiUrl string

@description('FQDN of the service hosting the public site, rather than the public URL as used by custom domains.')
param publicSiteInternalServiceFqdn string

@description('The base public URL for accessing the public API and its documentation site. This is the base FaUAPI URL that users use to interact with the API.')
param publicApiPublicUrl string

@description('FQDN of the public API listener in Application Gateway. This is the FQDN that FaUAPI uses to proxy traffic to the public API.')
param publicApiApplicationGatewayFqdn string = ''

@description('Certificate type for Azure Front Door.')
param certificateType FrontDoorCertificateType = 'BringYourOwn'

@description('The minimum average response time from the public site (via Azure Front Door) before latency alerts fire.')
param averagePublicSiteResponseTimeAlertThresholdMillis int = 2500

@description('Specify if manual deletion of backups is allowed in Recovery Services Vault.')
param recoveryServicesVaultImmutable bool = false

@description('Retention of storage account blobs in days.')
param blobDeleteRetentionDays int = 90

@description('SKU of the core storage account, which sets its redundancy. Legacy accounts can\'t be converted to zone-redundant by a deploy, so only the param files in "parameters/elz" set a zone-redundant SKU.')
param coreStorageAccountSku StorageAccountSku = 'Standard_RAGRS'

@description('SKU of the public storage account, which sets its redundancy. Legacy accounts can\'t be converted to zone-redundant by a deploy, so only the param files in "parameters/elz" set a zone-redundant SKU.')
param publicStorageAccountSku StorageAccountSku = 'Standard_LRS'

@description('Whether the file share backup policy copies backups into the Recovery Services Vault, rather than keeping them as snapshots only. A policy can\'t move from the snapshot tier to the vault tier in place, so only the param files in "parameters/elz" turn this on.')
param vaultedFileShareBackups bool = false

@description('Whether Backup Vault backups can be restored in the paired region. Only PostgreSQL backups support this, not blobs. On by default, and turned off for non-production environments in their param files.')
param backupVaultCrossRegionRestore bool = true

@description('Provides access to resources for specific IP address ranges used for service maintenance.')
param maintenanceIpRanges IpRange[] = []

@description('Whether to give the Backup Vault the Reader role on this resource group, which it needs to back up the PostgreSQL Flexible Server in it.')
param deployBackupVaultResourceGroupReaderRole bool = false

@description('Whether to deploy only the Key Vault, ignoring every other deploy setting. Used when setting up a new environment, so that the secrets the rest of this template needs can be added to the Key Vault before deploying everything else.')
param deployKeyVaultOnly bool = false

@description('Whether or not to deploy subnets.')
param deploySubnets bool = false

@description('Whether to create the VNet. In the ELZ subscriptions the platform team create it, in their own resource group, and we only add our subnets to it.')
param createVNet bool = true

@description('CIDR address ranges for the VNet and each of its subnets.')
param vNetAddressRanges VNetAddressRanges

@description('Whether or not to deploy Private DNS Zones. Ignored in the ELZ, where they are managed centrally.')
param deployPrivateDnsZones bool = false

@description('Whether or not to deploy Azure Front Door.')
param deployAzureFrontDoor bool = false

// TODO EES-7502 - remove, along with the public site's Front Door custom domain, once every environment has moved to
// the ELZ.
@description('Whether to give the public site a custom domain and certificate on Front Door. Where the public domain points at Application Gateway, Application Gateway presents the certificate and reaches Front Door on its default domain, so the param files in "parameters/elz" turn this off.')
param deployFrontDoorPublicSiteCustomDomain bool = true

@description('Whether or not to deploy Application Gateway and its configuration.')
param deployApplicationGateway bool = false

@description('Whether or not to deploy Data Factory.')
param deployDataFactory bool = false

@description('Whether or not to deploy Recovery Services Vault and its policies.')
param deployRecoveryServicesVault bool = false

@description('Whether or not to deploy the Container Registry.')
param deployContainerRegistry bool = false

// TODO EES-7502 - remove once every environment has moved to the ELZ, along with the core grants it controls and the
// lines that turn it off in "parameters/elz".
@description('Whether to grant the Admin App Service\'s and Publisher Function App\'s system-assigned identities permission to send Event Grid events, and the Publisher\'s permission to purge the Front Door cache. In ELZ, the release pipeline grants these roles to their user-assigned identities instead, so the param files in "parameters/elz" turn this off.')
param deploySystemAssignedIdentityRoleAssignments bool = true

// TODO EES-7502 - remove, leaving identity-based audit storage on, once every environment has moved to the ELZ.
@description('Whether the SQL Servers write audit logs and vulnerability assessment scans to the logging storage account with their system-assigned identities, rather than with the account\'s access key. Only the param files in "parameters/elz" turn this on, for the new environments.')
param sqlServerIdentityBasedAuditStorage bool = false

// TODO EES-7502 - remove, leaving the connection strings unstored, once every environment has moved to the ELZ.
@description('Whether to store the core and public storage accounts\' connection strings in Key Vault. The apps read them in legacy. In ELZ they connect with their managed identities instead, so the param files in "parameters/elz" turn this off.')
param storeStorageAccountConnectionStrings bool = true

// TODO EES-7502 - remove, leaving shared key access off, once every environment has moved to the ELZ.
@description('Whether the core, public and logging storage accounts accept their account keys. In ELZ everything connects to them with managed identities, so the param files in "parameters/elz" turn this off.')
param storageSharedKeyAccessEnabled bool = true

@description('Do Azure Monitor alerts need creating or updating?')
param deployAlerts bool = false

@description('The admin user of the Core and Public SQL Servers.')
param sqlAdministratorLogin string = ''

@description('The login name of the Entra ID admin for the Core and Public SQL Servers.')
param sqlAzureAdministratorLogin string = ''

@description('The object id of the Entra ID admin for the Core and Public SQL Servers.')
param sqlAzureAdministratorSid string = ''

@description('Whether or not public access is enabled for the Core and Public SQL Servers.')
param sqlServerPublicNetworkAccess 'Enabled' | 'Disabled' = 'Disabled'

@description('Email addresses to notify for SQL security alerts and vulnerability assessment scans.')
param teamEmailAddresses string[] = []

@description('Number of days to retain SQL database audit logs for in blob storage.')
param databaseAuditBlobRetentionDays int = 365

@description('Configuration for the Content database.')
param contentDbConfig AzureSqlDatabaseConfig = {
  sku: {
    name: 'GP_S_Gen5'
    tier: 'GeneralPurpose'
    capacity: 1
  }
  licenseType: 'LicenseIncluded'
  maxSizeBytes: 1073741824
}

@description('Configuration for the Statistics database and its geo-replica.')
param statisticsDbConfig AzureSqlDatabaseConfig = {
  sku: {
    name: 'GP_Gen5'
    tier: 'GeneralPurpose'
    capacity: 2
  }
  licenseType: 'LicenseIncluded'
  maxSizeBytes: 268435456000
}

@description('Tagging : Used for tagging resources created by this infrastructure pipeline.')
param resourceTags ResourceTags?

@description('Tagging : Date Provisioned. Used for tagging resources created by this infrastructure pipeline.')
param dateProvisioned string = utcNow('u')

var tagValues = union(resourceTags ?? {}, {
  Environment: environmentName
  DateProvisioned: dateProvisioned
})

var resourceNames = getResourceNamesForEnvironment({
  environmentIdentifier: subscription
  environmentName: environmentName
  elz: elz
})

module vNetModule 'application/virtual-network/virtual-network.bicep' = if (!deployKeyVaultOnly) {
  name: 'vNetModuleDeploy'
  params: {
    vnetNames: resourceNames.vnet
    createVNet: createVNet
    deploySubnets: deploySubnets
    addressRanges: vNetAddressRanges
    tagValues: tagValues
  }
}

// The ELZ's private DNS zones are managed centrally by the DfE networking team, and we can't create our own.
module privateDnsZonesModule 'application/virtual-network/private-dns-zones.bicep' = if (!deployKeyVaultOnly && deployPrivateDnsZones && !elz) {
  name: 'privateDnsZonesApplicationModuleDeploy'
  params: {
    vnetName: vNetModule!.outputs.vNetName
    vnetResourceGroupName: vNetModule!.outputs.vNetResourceGroupName
    tagValues: tagValues
  }
}

module keyVaultModule 'application/keyVault/keyVault.bicep' = {
  name: 'keyVaultModuleDeploy'
  params: {
    keyVaultName: resourceNames.keyVault.keyVault
    tagValues: tagValues
  }
}

module logAnalyticsWorkspaceModule 'application/log-analytics-workspace/log-analytics-workspace.bicep' = if (!deployKeyVaultOnly) {
  name: 'logAnalyticsWorkspaceApplicationModuleDeploy'
  params: {
    workspaceName: resourceNames.logAnalyticsWorkspace
    location: location
    tagValues: tagValues
  }
}

module alertsModule 'application/alerts/alerts.bicep' = if (!deployKeyVaultOnly) {
  name: 'alertsModuleDeploy'
  params: {
    subscription: subscription
    actionGroupName: resourceNames.alertsGroup
    alertsLogicAppName: resourceNames.alertsLogicApp
    keyVaultName: keyVaultModule.outputs.keyVaultName
    slackConfigSecretName: resourceNames.keyVault.secrets.alertsSlackConfig
    teamsWebhookUrlSecretName: resourceNames.keyVault.secrets.alertsTeamsWebhookUrl
    logAnalyticsWorkspaceId: logAnalyticsWorkspaceModule!.outputs.logAnalyticsWorkspaceId
  }
}

module backupsModule 'application/backups/backups.bicep' = if (!deployKeyVaultOnly) {
  name: 'backupsModuleDeploy'
  params: {
    location: location
    backupsNames: resourceNames.backups
    deployBackupVaultResourceGroupReaderRole: deployBackupVaultResourceGroupReaderRole
    deployRecoveryServicesVault: deployRecoveryServicesVault
    recoveryServicesVaultImmutable: recoveryServicesVaultImmutable
    vaultedFileShareBackups: vaultedFileShareBackups
    backupVaultCrossRegionRestore: backupVaultCrossRegionRestore
    tagValues: tagValues
  }
}

module eventMessagingModule 'application/eventMessaging/eventMessaging.bicep' = if (!deployKeyVaultOnly) {
  name: 'eventMessagingModuleDeploy'
  params: {
    deployPrivateDnsZoneGroups: !elz
    location: location
    eventGridNames: resourceNames.eventGrid
    resourceNames: {
      adminApp: resourceNames.admin.appService
      alertsGroup: alertsModule!.outputs.actionGroupName
      publisherFunction: resourceNames.publisher.functionApp
      vNet: vNetModule!.outputs.vNetName
      vNetResourceGroup: vNetModule!.outputs.vNetResourceGroupName
      subnets: {
        eventGridCustomTopicPrivateEndpoints: vNetModule!.outputs.eventGridCustomTopicPrivateEndpointsSubnetName
      }
    }
    deploySystemAssignedIdentityRoleAssignments: deploySystemAssignedIdentityRoleAssignments
    deployAlerts: deployAlerts
    tagValues: tagValues
  }
}

module frontDoorModule 'application/frontDoor/frontDoor.bicep' = if (!deployKeyVaultOnly && deployAzureFrontDoor) {
  name: 'frontDoorModuleDeploy'
  params: {
    frontDoorNames: resourceNames.frontDoor
    publicSiteCertificateName: resourceNames.keyVault.certificates.publicSite
    deployPublicSiteCustomDomain: deployFrontDoorPublicSiteCustomDomain
    contentApiCertificateName: resourceNames.keyVault.certificates.contentApiFrontDoor
    publicSiteAppServiceName: resourceNames.publicSite.appService
    contentApiAppServiceName: resourceNames.contentApi.appService
    alertsGroupName: alertsModule!.outputs.actionGroupName
    keyVaultName: keyVaultModule.outputs.keyVaultName
    publicSiteUrl: publicSiteUrl
    contentApiUrl: contentApiUrl
    publisherFunctionName: resourceNames.publisher.functionApp
    deploySystemAssignedIdentityRoleAssignments: deploySystemAssignedIdentityRoleAssignments
    certificateType: certificateType
    logAnalyticsWorkspaceId: logAnalyticsWorkspaceModule!.outputs.logAnalyticsWorkspaceId
    averagePublicSiteResponseTimeAlertThresholdMillis: averagePublicSiteResponseTimeAlertThresholdMillis
    deployAlerts: deployAlerts
    tagValues: tagValues
  }
}

module appGatewayModule 'application/applicationGateway/appGateway.bicep' = if (!deployKeyVaultOnly && deployApplicationGateway) {
  name: 'appGatewayModuleDeploy'
  params: {
    location: location
    resourceNames: resourceNames
    subnetName: vNetModule!.outputs.applicationGatewaySubnetName
    alertsGroupName: alertsModule!.outputs.actionGroupName
    keyVaultName: keyVaultModule.outputs.keyVaultName
    vnetName: vNetModule!.outputs.vNetName
    vnetResourceGroupName: vNetModule!.outputs.vNetResourceGroupName
    publicApiAppGatewayFqdn: publicApiApplicationGatewayFqdn
    publicApiPublicUrl: publicApiPublicUrl
    publicSiteFqdn: replace(publicSiteUrl, 'https://', '')
    publicSiteInternalServiceFqdn: publicSiteInternalServiceFqdn
    deployAlerts: deployAlerts
    tagValues: tagValues
  }
}

module dataFactoryModule 'application/data-factory/data-factory.bicep' = if (!deployKeyVaultOnly && deployDataFactory) {
  name: 'dataFactoryModuleDeploy'
  params: {
    dataFactoryName: resourceNames.dataFactory
    alertsGroupName: alertsModule!.outputs.actionGroupName
    keyVaultName: keyVaultModule.outputs.keyVaultName
    deployAlerts: deployAlerts
    tagValues: tagValues
  }
}

module containerRegistryModule 'application/container-registry/container-registry.bicep' = if (!deployKeyVaultOnly && deployContainerRegistry && environmentName == 'Development') {
  name: 'containerRegistryModuleDeploy'
  params: {
    containerRegistryName: resourceNames.acr.serverName
    tagValues: tagValues
  }
}

module loggingStorageAccountModule 'application/logging-storage-account/logging-storage-account.bicep' = if (!deployKeyVaultOnly) {
  name: 'loggingStorageAccountModuleDeploy'
  params: {
    storageAccountName: resourceNames.storageAccounts.logging
    sharedKeyAccessEnabled: storageSharedKeyAccessEnabled
    alertsGroupName: alertsModule!.outputs.actionGroupName
    blobDeleteRetentionDays: blobDeleteRetentionDays
    deployAlerts: deployAlerts
    tagValues: tagValues
  }
}

module coreStorageAccountModule 'application/core-storage-account/core-storage-account.bicep' = if (!deployKeyVaultOnly) {
  name: 'coreStorageAccountModuleDeploy'
  params: {
    storageAccountName: resourceNames.storageAccounts.core
    sharedKeyAccessEnabled: storageSharedKeyAccessEnabled
    sku: coreStorageAccountSku
    connectionStringSecretName: storeStorageAccountConnectionStrings
      ? resourceNames.keyVault.secrets.coreStorageAccountConnectionString
      : null
    subnets: vNetModule!.outputs.subnets
    keyVaultName: keyVaultModule.outputs.keyVaultName
    backupVaultName: backupsModule!.outputs.backupVaultName
    backupBlobsPolicyName: backupsModule!.outputs.backupVaultBlobsPolicyName
    alertsGroupName: alertsModule!.outputs.actionGroupName
    blobDeleteRetentionDays: blobDeleteRetentionDays
    firewallRules: maintenanceIpRanges
    deployAlerts: deployAlerts
    tagValues: tagValues
  }
}

module publicStorageAccountModule 'application/public-storage-account/public-storage-account.bicep' = if (!deployKeyVaultOnly) {
  name: 'publicStorageAccountModuleDeploy'
  params: {
    storageAccountName: resourceNames.storageAccounts.public
    sharedKeyAccessEnabled: storageSharedKeyAccessEnabled
    sku: publicStorageAccountSku
    connectionStringSecretName: storeStorageAccountConnectionStrings
      ? resourceNames.keyVault.secrets.publicStorageAccountConnectionString
      : null
    subnets: vNetModule!.outputs.subnets
    keyVaultName: keyVaultModule.outputs.keyVaultName
    backupVaultName: backupsModule!.outputs.backupVaultName
    backupBlobsPolicyName: backupsModule!.outputs.backupVaultBlobsPolicyName
    alertsGroupName: alertsModule!.outputs.actionGroupName
    blobDeleteRetentionDays: blobDeleteRetentionDays
    firewallRules: maintenanceIpRanges
    deployAlerts: deployAlerts
    tagValues: tagValues
  }
}

module coreSqlServerModule 'application/core-sql-server/sql-server.bicep' = if (!deployKeyVaultOnly) {
  name: 'coreSqlServerModuleDeploy'
  params: {
    deployPrivateDnsZoneGroups: !elz
    serverName: resourceNames.databases.coreSqlServer
    location: location
    sqlAdministratorLogin: sqlAdministratorLogin
    keyVaultName: keyVaultModule.outputs.keyVaultName
    sqlAdminPasswordSecretName: resourceNames.keyVault.secrets.sqlAdminPassword
    sqlAzureAdministratorLogin: sqlAzureAdministratorLogin
    sqlAzureAdministratorSid: sqlAzureAdministratorSid
    sqlServerPublicNetworkAccess: sqlServerPublicNetworkAccess
    subnets: vNetModule!.outputs.subnets
    firewallRules: maintenanceIpRanges
    teamEmailAddresses: teamEmailAddresses
    databaseAuditBlobRetentionDays: databaseAuditBlobRetentionDays
    loggingStorageAccountName: loggingStorageAccountModule!.outputs.storageAccountName
    identityBasedAuditStorage: sqlServerIdentityBasedAuditStorage
    contentDbConfig: contentDbConfig
    statisticsDbConfig: statisticsDbConfig
    logAnalyticsWorkspaceId: logAnalyticsWorkspaceModule!.outputs.logAnalyticsWorkspaceId
    alertsGroupName: alertsModule!.outputs.actionGroupName
    deployAlerts: deployAlerts
    tagValues: tagValues
  }
}

module publicSqlServerModule 'application/public-sql-server/sql-server.bicep' = if (!deployKeyVaultOnly) {
  name: 'publicSqlServerModuleDeploy'
  params: {
    deployPrivateDnsZoneGroups: !elz
    serverName: resourceNames.databases.publicSqlServer
    location: location
    sqlAdministratorLogin: sqlAdministratorLogin
    keyVaultName: keyVaultModule.outputs.keyVaultName
    sqlAdminPasswordSecretName: resourceNames.keyVault.secrets.sqlAdminPassword
    sqlAzureAdministratorLogin: sqlAzureAdministratorLogin
    sqlAzureAdministratorSid: sqlAzureAdministratorSid
    sqlServerPublicNetworkAccess: sqlServerPublicNetworkAccess
    subnets: vNetModule!.outputs.subnets
    firewallRules: maintenanceIpRanges
    teamEmailAddresses: teamEmailAddresses
    databaseAuditBlobRetentionDays: databaseAuditBlobRetentionDays
    loggingStorageAccountName: loggingStorageAccountModule!.outputs.storageAccountName
    identityBasedAuditStorage: sqlServerIdentityBasedAuditStorage
    statisticsDbConfig: statisticsDbConfig
    statisticsPrimaryDatabaseId: coreSqlServerModule!.outputs.statisticsDatabaseId
    logAnalyticsWorkspaceId: logAnalyticsWorkspaceModule!.outputs.logAnalyticsWorkspaceId
    alertsGroupName: alertsModule!.outputs.actionGroupName
    deployAlerts: deployAlerts
    tagValues: tagValues
  }
}
