import { IpRange, FirewallRule } from '../../common/types.bicep'
import { StorageAccountSku } from '../../common/components/storage/types.bicep'
import { ResourceNames } from '../../common/resource-names.bicep'

@description('The URL of the Data API.')
param dataApiUrl string

@description('The IP address ranges that can access the Natural Language Search Function App endpoints.')
param functionAppFirewallRules FirewallRule[]

@description('The id of the Log Analytics workspace which logs and metrics will be sent to.')
param logAnalyticsWorkspaceId string

@description('Specifies the Azure AI Search service name.')
param searchServiceName string

@description('Name of the \'Filter\' index in Azure AI Search.')
param searchServiceFilterIndexName string

@description('Name of the \'Data set\' index in Azure AI Search.')
param searchServiceDataSetIndexName string

@description('The IP address ranges that can access the Natural Language Search Function App storage account.')
param storageFirewallRules IpRange[]

@description('Specifies common resource naming variables.')
param resourceNames ResourceNames

@description('SKU of the storage accounts, which sets their redundancy.')
param storageAccountSku StorageAccountSku

@description('Whether the Function App uses its user-assigned managed identity rather than a system-assigned one.')
param useUserAssignedIdentity bool = false

@description('The Application Insights connection string that is associated with this resource.')
param applicationInsightsConnectionString string = ''

@description('Whether to create DNS zone groups on the private endpoints, which keep their A records in the matching private DNS zones in this resource group. Off in the ELZ, where private DNS zones are managed centrally.')
param deployPrivateDnsZoneGroups bool = true

@description('Specifies a set of tags with which to tag the resource in Azure.')
param tagValues object

resource keyVault 'Microsoft.KeyVault/vaults@2026-02-01' existing = {
  name: resourceNames.keyVault.keyVault
}

resource vNet 'Microsoft.Network/virtualNetworks@2024-07-01' existing = {
  name: resourceNames.vnet.vnet
  scope: resourceGroup(resourceNames.vnet.resourceGroup)
}

resource outboundVnetSubnet 'Microsoft.Network/virtualNetworks/subnets@2024-07-01' existing = {
  name: resourceNames.vnet.subnets.nlSearchFunctionApp
  parent: vNet
}

resource nlSearchFunctionAppPrivateEndpointSubnet 'Microsoft.Network/virtualNetworks/subnets@2024-07-01' existing = {
  name: resourceNames.vnet.subnets.nlSearchFunctionAppPrivateEndpoints
  parent: vNet
}

resource searchService 'Microsoft.Search/searchServices@2025-05-01' existing = {
  name: searchServiceName
}

var azureOpenAIApiBaseUrlSecretName = 'nlsearch-azure-openai-api-base-url'
var azureOpenAIApiKeySecretName = 'nlsearch-azure-openai-api-subscription-key'

module functionAppModule '../../common/components/function-app/function-app.bicep' = {
  name: 'nlSearchFunctionAppModuleDeploy'
  params: {
    userAssignedIdentityName: useUserAssignedIdentity ? resourceNames.nlSearch.identity : ''
    functionAppName: resourceNames.nlSearch.functionApp
    applicationInsightsConnectionString: applicationInsightsConnectionString
    appServicePlanName: resourceNames.nlSearch.appServicePlan
    appSettings: [
      {
        name: 'AZURE_SEARCH_ENDPOINT'
        value: searchService.properties.endpoint
      }
      {
        name: 'AZURE_SEARCH_FILTER_INDEX'
        value: searchServiceFilterIndexName
      }
      {
        name: 'AZURE_SEARCH_DATASET_INDEX'
        value: searchServiceDataSetIndexName
      }
      {
        name: 'AZURE_OPENAI_ENDPOINT'
        value: '@Microsoft.KeyVault(VaultName=${keyVault.name};SecretName=${azureOpenAIApiBaseUrlSecretName})'
      }
      {
        name: 'AZURE_OPENAI_API_KEY'
        value: '@Microsoft.KeyVault(VaultName=${keyVault.name};SecretName=${azureOpenAIApiKeySecretName})'
      }
      {
        name: 'AZURE_OPENAI_DEPLOYMENT'
        value: 'gpt-4.1-mini'
      }
      {
        name: 'AZURE_OPENAI_EMBEDDING_DEPLOYMENT'
        value: 'text-embedding-3-large'
      }
      {
        name: 'AZURE_OPENAI_API_VERSION'
        value: '2024-10-21'
      }
      {
        name: 'EES_URL_API_DATA'
        value: dataApiUrl
      }
    ]
    keyVaultName: keyVault.name
    keyVaultRoles: {
      secretsUser: true
      legacyKeyVaultRoleAssignmentName: false
    }
    sku: {
      name: 'EP1'
      tier: 'ElasticPremium'
      family: 'EP'
    }
    elasticCapacity: {
      minimumInstanceCount: 1
      maximumInstanceCount: 1
      instanceMemoryMB: 2048
    }
    healthCheckPath: '/health_check'
    operatingSystem: 'Linux'
    functionAppRuntime: 'python'
    linuxFxVersion: 'Python|3.14'
    diagnosticSettingsLogAnalyticsWorkspaceId: logAnalyticsWorkspaceId
    storageAccountName: resourceNames.nlSearch.functionStorageAccount
    storageAccountSku: storageAccountSku
    storageAccountConnectionStringSecretName: resourceNames.keyVault.secrets.nlSearchStorageAccountConnectionString
    storageAccountPublicNetworkAccessEnabled: false
    publicNetworkAccessEnabled: true
    functionAppFirewallRules: functionAppFirewallRules
    storageFirewallRules: storageFirewallRules
    deployPrivateDnsZoneGroups: deployPrivateDnsZoneGroups
    privateEndpoints: {
      functionApp: nlSearchFunctionAppPrivateEndpointSubnet.id
      storageAccounts: nlSearchFunctionAppPrivateEndpointSubnet.id
    }
    outboundSubnetId: outboundVnetSubnet.id
    alerts: {
      cpuPercentage: true
      functionAppHealth: true
      httpErrors: true
      memoryPercentage: true
      storageAccountAvailability: true
      storageLatency: false
      fileServiceAvailability: true
      fileServiceLatency: false
      fileServiceCapacity: true
      alertsGroupName: resourceNames.alertsGroup
    }
    tagValues: tagValues
  }
}

module functionAppIdentityRoleAssignmentModule '../../common/components/search/searchServiceRoleAssignment.bicep' = {
  name: 'nlSearchFunctionAppRoleAssignmentModuleDeploy'
  params: {
    searchServiceName: searchService.name
    principalIds: [functionAppModule.outputs.functionAppIdentityPrincipalId]
    role: 'Search Index Data Reader'
  }
}

output functionAppName string = functionAppModule.outputs.name
output functionAppUrl string = functionAppModule.outputs.url
output functionAppStorageAccountName string = functionAppModule.outputs.storageAccountName
