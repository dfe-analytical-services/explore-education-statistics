import { IpRange, FirewallRule } from '../../../common/types.bicep'
import { StorageAccountSku } from '../../../common/components/storage/types.bicep'
import { ResourceNames } from '../../../common/resource-names.bicep'

@description('Specifies common resource naming variables.')
param resourceNames ResourceNames

@description('SKU of the storage accounts, which sets their redundancy.')
param storageAccountSku StorageAccountSku

@description('Whether the Admin App Service uses its user-assigned managed identity, rather than its system-assigned one, when calling this app.')
param adminUsesUserAssignedIdentity bool = false

@description('Whether the Data Processor connects to storage accounts with its managed identity, rather than with connection strings.')
param identityBasedStorageConnections bool = false

@description('Whether the Data Processor\'s management storage account accepts its account keys.')
param managementStorageSharedKeyAccessEnabled bool = true

@description('Specifies the location for all resources.')
param location string

@description('The Application Insights key that is associated with this resource')
param applicationInsightsKey string

@secure()
@description('The existing app settings for the production slot, fetched by the pipeline before deployment.')
param processorProdAppSettings object = {}

@secure()
@description('The existing app settings for the staging slot, fetched by the pipeline before deployment.')
param processorStagingAppSettings object = {}

@secure()
@description('Specifies the Application (Client) Id of a pre-existing App Registration used to represent the Data Processor Function App.')
param dataProcessorAppRegistrationClientId string

@description('Specifies the principal id of the Azure DevOps SPN.')
@secure()
param devopsServicePrincipalId string

@description('The IP address ranges that can access the Data Processor storage accounts.')
param storageFirewallRules IpRange[]

@description('The IP address ranges that can access the Data Processor Function App endpoints.')
param functionAppFirewallRules FirewallRule[]

@description('Whether to create or update Azure Monitor alerts during this deploy')
param deployAlerts bool

@description('Whether to create DNS zone groups on the private endpoints, which keep their A records in the matching private DNS zones in this resource group. Off in the ELZ, where private DNS zones are managed centrally.')
param deployPrivateDnsZoneGroups bool = true

@description('Specifies a set of tags with which to tag the resource in Azure.')
param tagValues object

var publicApiDataFileShareMountPath = '/data/public-api-data'

resource adminAppService 'Microsoft.Web/sites@2023-12-01' existing = {
  name: resourceNames.admin.appService
}

resource adminAppServiceIdentity 'Microsoft.ManagedIdentity/identities@2023-01-31' existing = {
  scope: adminAppService
  name: 'default'
}

// TODO EES-7502 - only look up Admin's user-assigned identity once every environment has moved to the ELZ.
resource adminUserAssignedIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2024-11-30' existing = if (adminUsesUserAssignedIdentity) {
  name: resourceNames.admin.identity
}

var adminAppClientId = adminUsesUserAssignedIdentity
  ? adminUserAssignedIdentity!.properties.clientId
  : adminAppServiceIdentity.properties.clientId

resource publicApiStorageAccount 'Microsoft.Storage/storageAccounts@2023-05-01' existing = {
  name: resourceNames.publicApi.storage.storageAccount
}

resource dataProcessorFunctionAppManagedIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: resourceNames.publicApi.processor.identity
  location: location
}

resource vNet 'Microsoft.Network/virtualNetworks@2023-11-01' existing = {
  name: resourceNames.vnet.vnet
  scope: resourceGroup(resourceNames.vnet.resourceGroup)
}

resource outboundVnetSubnet 'Microsoft.Network/virtualNetworks/subnets@2023-11-01' existing = {
  name: resourceNames.vnet.subnets.publicApiDataProcessor
  parent: vNet
}

resource privateEndpointsSubnet 'Microsoft.Network/virtualNetworks/subnets@2023-11-01' existing = {
  name: resourceNames.vnet.subnets.publicApiDataProcessorPrivateEndpoints
  parent: vNet
}

// Deploy Data Processor Function.
module dataProcessorFunctionAppModule '../../components/durableFunctionApp.bicep' = {
  name: 'dataProcessorFunctionAppDeploy'
  params: {
    storageAccountSku: storageAccountSku
    functionAppName: resourceNames.publicApi.processor.functionApp
    appServicePlanName: resourceNames.publicApi.processor.appServicePlan
    storageAccountsNamePrefix: resourceNames.publicApi.processor.storageAccountsPrefix
    location: location
    applicationInsightsKey: applicationInsightsKey
    subnetId: outboundVnetSubnet.id
    deployPrivateDnsZoneGroups: deployPrivateDnsZoneGroups
    privateEndpoints: {
      functionApp: privateEndpointsSubnet.id
      storageAccounts: privateEndpointsSubnet.id
    }
    publicNetworkAccessEnabled: true
    functionAppFirewallRules: functionAppFirewallRules
    entraIdAuthentication: {
      appRegistrationClientId: dataProcessorAppRegistrationClientId
      allowedClientIds: [
        adminAppClientId
        devopsServicePrincipalId
      ]
      allowedPrincipalIds: []
      requireAuthentication: true
    }
    userAssignedManagedIdentityParams: {
      id: dataProcessorFunctionAppManagedIdentity.id
      name: dataProcessorFunctionAppManagedIdentity.name
      principalId: dataProcessorFunctionAppManagedIdentity.properties.principalId
      clientId: dataProcessorFunctionAppManagedIdentity.properties.clientId
    }
    identityBasedStorageConnections: identityBasedStorageConnections
    managementStorageSharedKeyAccessEnabled: managementStorageSharedKeyAccessEnabled
    processorProdAppSettings: processorProdAppSettings
    processorStagingAppSettings: processorStagingAppSettings
    keyVaultName: resourceNames.keyVault.keyVault
    operatingSystem: 'Linux'
    functionAppRuntime: 'dotnet-isolated'
    linuxFxVersion: 'DOTNET-ISOLATED|10.0'
    sku: {
      name: 'EP1'
      tier: 'ElasticPremium'
      family: 'EP'
    }
    preWarmedInstanceCount: 1
    healthCheckPath: '/api/HealthCheck'
    azureFileShares: [{
      storageName: resourceNames.publicApi.storage.fileShare
      storageAccountKey: publicApiStorageAccount.listKeys().keys[0].value
      storageAccountName: resourceNames.publicApi.storage.storageAccount
      fileShareName: resourceNames.publicApi.storage.fileShare
      mountPath: publicApiDataFileShareMountPath
    }]
    storageFirewallRules: storageFirewallRules
    alerts: deployAlerts ? {
      functionAppHealth: true
      cpuPercentage: true
      memoryPercentage: true
      storageAccountAvailability: true
      storageLatency: false
      fileServiceAvailability: true
      fileServiceLatency: false
      fileServiceCapacity: true
      httpErrors: true
      alertsGroupName: resourceNames.alertsGroup
    } : null
    tagValues: tagValues
  }
}

// Allow the Data Processor to read data files from the core storage account.
// TODO EES-7502 - make this grant unconditional once every environment has moved to the ELZ.
module coreStorageAccountRoleAssignmentModule '../../../common/components/storageAccountRoleAssignment.bicep' = if (identityBasedStorageConnections) {
  name: 'dataProcessorCoreStorageAccountRoleAssignmentModuleDeploy'
  params: {
    storageAccountName: resourceNames.storageAccounts.core
    principalIds: [dataProcessorFunctionAppManagedIdentity.properties.principalId]
    role: 'Storage Blob Data Reader'
  }
}

output managedIdentityName string = dataProcessorFunctionAppManagedIdentity.name
output managedIdentityClientId string = dataProcessorFunctionAppManagedIdentity.properties.clientId
output publicApiDataFileShareMountPath string = publicApiDataFileShareMountPath
output url string = dataProcessorFunctionAppModule.outputs.url
output stagingUrl string = dataProcessorFunctionAppModule.outputs.stagingUrl
