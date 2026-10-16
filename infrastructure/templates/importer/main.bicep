import { HttpStatusAlertConfig } from '../common/components/alerts/httpStatusAlertConfig.bicep'
import { StorageAccountSku } from '../common/components/storage/types.bicep'
import { ResourceNames } from '../common/resource-names.bicep'
import { FunctionAppServicePlanSku } from '../common/components/app-service-plan/types.bicep'
import { IpRange } from '../common/types.bicep'

@description('Names of resources in this deploy.')
param resourceNames ResourceNames

@description('Minimum TLS version supported.')
param minTlsVersion string

@description('App Service Plan SKU.')
param appServiceSku FunctionAppServicePlanSku

@description('The operating system to host the Function App on.')
param operatingSystem 'Windows' | 'Linux'

@description('SKU of the Function App\'s storage account, which sets its redundancy.')
param storageAccountSku StorageAccountSku

@description('Whether the Function App uses its user-assigned managed identity rather than a system-assigned one.')
param useUserAssignedIdentity bool = false

@description('Whether to create a content share for the Function App, which is used to store its code in Consumption and Elastic plans.')
param deployContentShare bool = true

@description('Whether to store the storage account\'s connection string in Key Vault, for the apps that connect to it with a connection string rather than a managed identity.')
param storeStorageAccountConnectionString bool = true

@description('Whether the storage account accepts its account keys, for the apps that connect to it with a connection string rather than a managed identity.')
param storageAccountSharedKeyAccessEnabled bool = true

@description('The id of the Log Analytics workspace which logs and metrics will be sent to.')
param logAnalyticsWorkspaceId string

@secure()
@description('''The database user's password.''')
param databaseUserPassword string

@description('Provides access to resources for specific IP address ranges used for service maintenance.')
param maintenanceIpRanges IpRange[]

@description('Whether or not to deploy Azure Metric alerts.')
param deployAlerts bool

@description('Optional override of the existing Http401 rule. Omit to preserve current behaviour.')
param http401Alert HttpStatusAlertConfig?

@description('Optional override of the existing Http5xx rule. Omit to preserve current behaviour.')
param http5xxAlert HttpStatusAlertConfig?

@description('Specifies a set of tags with which to tag the resource in Azure.')
param tagValues object

@secure()
@description('''
The existing appsettings for this Function App, fetched by the pipeline before deployment. Used to
prevent infrastructure deploys from overriding application-specific appsettings that the code
deployment pipeline has since applied - see importer-appsettings.bicep.
''')
param existingAppSettings object = {}

var coreSqlServerFqdn = reference('Microsoft.Sql/servers/${resourceNames.databases.coreSqlServer}', '2025-02-01-preview').fullyQualifiedDomainName

module appInsightsModule '../common/components/monitoring/appInsights.bicep' = {
  name: 'importerAppInsightsModuleDeploy'
  params: {
    appInsightsName: resourceNames.importer.appInsights
    logAnalyticsWorkspaceId: logAnalyticsWorkspaceId
    alerts: deployAlerts ? {
      alertsGroupName: resourceNames.alertsGroup
      exceptionCount: true
      exceptionServerCount: true
      failedRequests: true
    } : null
    tagValues: tagValues
  }
}

resource vNet 'Microsoft.Network/virtualNetworks@2023-11-01' existing = {
  name: resourceNames.vnet.vnet
}

resource outboundVnetSubnet 'Microsoft.Network/virtualNetworks/subnets@2023-11-01' existing = {
  name: resourceNames.vnet.subnets.importer
  parent: vNet
}

resource adminSubnet 'Microsoft.Network/virtualNetworks/subnets@2023-11-01' existing = {
  name: resourceNames.vnet.subnets.admin
  parent: vNet
}

resource dataFilesStoragePrivateEndpointSubnet 'Microsoft.Network/virtualNetworks/subnets@2023-11-01' existing = {
  name: resourceNames.vnet.subnets.dataFilesStoragePrivateEndpoints
  parent: vNet
}

var dataFilesFileShareMountPath = '\\mounts\\data-files'

module dataFilesStorageAccountModule '../common/components/storage/storage-account.bicep' = {
  name: 'dataFilesStorageAccountModuleDeploy'
  params: {
    storageAccountName: resourceNames.dataFiles.storage.storageAccountName
    publicNetworkAccessEnabled: true
    firewallRules: maintenanceIpRanges
    sku: 'Premium_ZRS'
    kind: 'FileStorage'
    alerts: deployAlerts ? {
      availability: true
      latency: true
      alertsGroupName: resourceNames.alertsGroup
    } : null
    privateEndpointSubnetIds: {
      file: dataFilesStoragePrivateEndpointSubnet.id
    }
    tagValues: tagValues
  }
}

module dataFilesFileShareModule '../common/components/storage/fileShare.bicep' = {
  name: 'dataFilesFileShareModuleDeploy'
  params: {
    fileShareName: resourceNames.dataFiles.storage.fileShareName
    fileShareQuotaGbs: 100
    storageAccountName: dataFilesStorageAccountModule.outputs.storageAccountName
    fileShareAccessTier: 'Premium'
    alerts: deployAlerts ? {
      availability: true
      latency: true
      capacity: true
      alertsGroupName: resourceNames.alertsGroup
    } : null
    tagValues: tagValues
  }
}

module dataFilesFileShareBackupModule '../common/components/recovery-services-vault/file-share-registration.bicep' = {
  name: 'dataFilesFileShareBackupModuleDeploy'
  params: {
    vaultName: resourceNames.backups.recoveryServicesVault
    backupPolicyName: 'DailyPolicy'
    storageAccountName: dataFilesStorageAccountModule.outputs.storageAccountName
    fileShareName: dataFilesFileShareModule.outputs.fileShareName
    tagValues: tagValues
  }
}

resource dataFilesStorageAccount 'Microsoft.Storage/storageAccounts@2026-04-01' existing = {
  name: resourceNames.dataFiles.storage.storageAccountName
}

module functionAppModule '../common/components/function-app/function-app.bicep' = {
  name: 'importerFunctionAppModuleDeploy'
  params: {
    userAssignedIdentityName: useUserAssignedIdentity ? resourceNames.importer.identity : ''
    functionAppName: resourceNames.importer.functionApp
    appServicePlanName: resourceNames.importer.appServicePlan
    storageAccountName: resourceNames.importer.storageAccount
    storageAccountSku: storageAccountSku
    deployContentShare: deployContentShare
    storageAccountSharedKeyAccessEnabled: storageAccountSharedKeyAccessEnabled
    storageAccountConnectionStringSecretName: storeStorageAccountConnectionString
      ? resourceNames.keyVault.secrets.importerStorageAccountConnectionString
      : null
    keyVaultName: resourceNames.keyVault.keyVault
    keyVaultRoles: {
      secretsUser: true
      legacyKeyVaultRoleAssignmentName: true
    }
    sku: appServiceSku
    functionAppRuntime: 'dotnet-isolated'
    operatingSystem: operatingSystem
    netFrameworkVersion: operatingSystem == 'Windows' ? 'v10.0' : null
    linuxFxVersion: 'DOTNET-ISOLATED|10.0'
    alwaysOn: true
    deployQueueRoleAssignment: true
    healthCheckPath: '/api/health'
    applicationInsightsConnectionString: appInsightsModule.outputs.applicationInsightsConnectionString
    outboundSubnetId: outboundVnetSubnet.id
    storageAccountAllowedSubnetIds: [adminSubnet.id]
    storageAccountPublicNetworkAccessEnabled: true
    publicNetworkAccessEnabled: true
    storageFirewallRules: maintenanceIpRanges
    ipSecurityRestrictionsDefaultAction: 'Allow'
    minTlsVersion: minTlsVersion
    connectionStrings: [
      {
        name: 'StatisticsDb'
        type: 'SQLAzure'
        connectionString: 'Data Source=tcp:${coreSqlServerFqdn},1433;Initial Catalog=${resourceNames.databases.statisticsDb};User Id=importer@${coreSqlServerFqdn};Password=${databaseUserPassword};'
      }
      {
        name: 'ContentDb'
        type: 'SQLAzure'
        connectionString: 'Data Source=tcp:${coreSqlServerFqdn},1433;Initial Catalog=${resourceNames.databases.contentDb};User Id=importer@${coreSqlServerFqdn};Password=${databaseUserPassword};'
      }
    ]
    alerts: deployAlerts ? {
      cpuPercentage: true
      functionAppHealth: true
      httpErrors: true
      http401: http401Alert
      http5xx: http5xxAlert
      memoryPercentage: true
      storageAccountAvailability: false
      storageLatency: false
      fileServiceAvailability: false
      fileServiceLatency: false
      fileServiceCapacity: false
      alertsGroupName: resourceNames.alertsGroup
    } : null
    diagnosticSettingsLogAnalyticsWorkspaceId: logAnalyticsWorkspaceId
    azureFileShares: [
      {
        storageName: dataFilesStorageAccount.name
        storageAccountKey: dataFilesStorageAccount.listKeys().keys[0].value
        storageAccountName: dataFilesStorageAccount.name
        fileShareName: dataFilesFileShareModule.outputs.fileShareName
        mountPath: dataFilesFileShareMountPath
      }
    ]
    appSettings: []
    existingAppSettings: existingAppSettings
    tagValues: tagValues
  }
}

// When the release apps use their user-assigned identities, grant them here their roles on the storage accounts that
// the Importer uses.
// TODO EES-7502 - make these grants unconditional once every environment has moved to the ELZ.
resource adminIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2024-11-30' existing = if (useUserAssignedIdentity) {
  name: resourceNames.admin.identity
}

// Allow the Importer to read and write files in the core storage account.
module coreStorageAccountRoleAssignmentModule '../common/components/storageAccountRoleAssignment.bicep' = if (useUserAssignedIdentity) {
  name: 'importerCoreStorageAccountRoleAssignmentModuleDeploy'
  params: {
    storageAccountName: resourceNames.storageAccounts.core
    principalIds: [functionAppModule.outputs.functionAppIdentityPrincipalId]
    role: 'Storage Blob Data Contributor'
  }
}

// Allow Admin to send messages to the Importer's queues.
module adminStorageAccountRoleAssignmentModule '../common/components/storageAccountRoleAssignment.bicep' = if (useUserAssignedIdentity) {
  name: 'importerAdminStorageAccountRoleAssignmentModuleDeploy'
  params: {
    storageAccountName: functionAppModule.outputs.storageAccountName
    principalIds: [adminIdentity!.properties.principalId]
    role: 'Storage Queue Data Contributor'
  }
}
