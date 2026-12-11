import { IpRange, FirewallRule } from '../../common/types.bicep'
import { StorageAccountSku } from '../../common/components/storage/types.bicep'
import { ResourceNames } from '../../common/resource-names.bicep'
import { keylessStorageConnectionString } from '../../common/functions.bicep'
import { SearchStorageQueueNames } from '../types.bicep'

@description('The URL of the Content API.')
param contentApiUrl string

@description('Storage container name for data set documents in the Search storage account.')
param dataSetDocumentsContainerName string

@description('Name of the indexer associated with the \'Data set\' index in Azure AI Search.')
param dataSetIndexerName string

@description('The IP address ranges that can access the Search Docs Function App endpoints.')
param functionAppFirewallRules FirewallRule[]

@description('The id of the Log Analytics workspace which logs and metrics will be sent to.')
param logAnalyticsWorkspaceId string

@description('Name of the indexer associated with the \'Release\' index in Azure AI Search.')
param releaseIndexerName string

@description('Specifies the Azure AI Search service name.')
param searchServiceName string

@description('Name of the Search storage account.')
param searchStorageAccountName string

@description('The name of the Key Vault secret holding the Search storage account\'s connection string. Not needed when the Function App connects with its managed identity.')
param searchStorageAccountConnectionStringSecretName string?

// TODO EES-7502 - remove the Key Vault alternative once every environment has moved to the ELZ.
@description('Whether the Function App connects to the Search storage account with its managed identity, given a keyless connection string, rather than with a connection string from Key Vault.')
param identityBasedStorageConnection bool = false

@description('Storage container name for release documents in the Search storage account.')
param releaseDocumentsContainerName string

@description('The IP address ranges that can access the Search Docs Function App storage account.')
param storageFirewallRules IpRange[]

@description('Specifies common resource naming variables.')
param resourceNames ResourceNames

@description('SKU of the storage accounts, which sets their redundancy.')
param storageAccountSku StorageAccountSku

@description('Whether the Function App uses its user-assigned managed identity rather than a system-assigned one.')
param useUserAssignedIdentity bool = false

@description('The Application Insights connection string that is associated with this resource.')
param applicationInsightsConnectionString string = ''

@description('Specifies the names of the storage queues that trigger functions within the Search Docs Function App.')
param storageQueueNames SearchStorageQueueNames = {
  dataSetDocumentsChanged: 'data-set-documents-changed-queue'
  publicationArchived: 'publication-archived-queue'
  publicationChanged: 'publication-changed-queue'
  publicationDeleted: 'publication-deleted-queue'
  publicationLatestPublishedReleaseReordered: 'publication-latest-published-release-reordered-queue'
  publicationRestored: 'publication-restored-queue'
  refreshPublicationDataSetDocuments: 'refresh-publication-data-set-documents-queue'
  refreshReleaseDataSetDocuments: 'refresh-release-data-set-documents-queue'
  refreshReleaseDocument: 'refresh-release-document-queue'
  releaseDocumentCreated: 'release-document-created-queue'
  releaseSlugChanged: 'release-slug-changed-queue'
  releaseVersionPublished: 'release-version-published-queue'
  removeDataSetDocuments: 'remove-data-set-documents-queue'
  removePublicationReleaseDocuments: 'remove-publication-release-documents-queue'
  removeReleaseDocument: 'remove-release-document-queue'
  themeUpdated: 'theme-updated-queue'
}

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
  name: resourceNames.vnet.subnets.searchDocsFunctionApp
  parent: vNet
}

resource searchDocsFunctionAppPrivateEndpointSubnet 'Microsoft.Network/virtualNetworks/subnets@2024-07-01' existing = {
  name: resourceNames.vnet.subnets.searchDocsFunctionAppPrivateEndpoints
  parent: vNet
}

resource searchStorageAccount 'Microsoft.Storage/storageAccounts@2023-05-01' existing = {
  name: searchStorageAccountName
}

resource searchBlobStorage 'Microsoft.Storage/storageAccounts/blobServices@2023-05-01' existing = {
  name: 'default'
  parent: searchStorageAccount
}

resource releaseDocumentsContainer 'Microsoft.Storage/storageAccounts/blobServices/containers@2023-05-01' existing = {
  parent: searchBlobStorage
  name: releaseDocumentsContainerName
}

resource dataSetDocumentsContainer 'Microsoft.Storage/storageAccounts/blobServices/containers@2023-05-01' existing = {
  parent: searchBlobStorage
  name: dataSetDocumentsContainerName
}

resource searchService 'Microsoft.Search/searchServices@2025-05-01' existing = {
  name: searchServiceName
}

module functionAppModule '../../common/components/function-app/function-app.bicep' = {
  name: 'searchDocsFunctionAppModuleDeploy'
  params: {
    userAssignedIdentityName: useUserAssignedIdentity ? resourceNames.searchDocs.identity : ''
    functionAppName: resourceNames.searchDocs.functionApp
    applicationInsightsConnectionString: applicationInsightsConnectionString
    appServicePlanName: resourceNames.searchDocs.appServicePlan
    appSettings: [
      {
        name: 'App__SearchStorageConnectionString'
        value: identityBasedStorageConnection
          ? keylessStorageConnectionString(searchStorageAccount.name)
          : '@Microsoft.KeyVault(VaultName=${keyVault.name};SecretName=${searchStorageAccountConnectionStringSecretName!})'
      }
      {
        name: 'App__ReleaseDocumentsContainerName'
        value: releaseDocumentsContainer.name
      }
      {
        name: 'App__DataSetDocumentsContainerName'
        value: dataSetDocumentsContainer.name
      }
      {
        name: 'AzureSearch__SearchServiceEndpoint'
        value: searchService.properties.endpoint
      }
      {
        name: 'AzureSearch__ReleaseIndexerName'
        value: releaseIndexerName
      }
      {
        name: 'AzureSearch__DataSetIndexerName'
        value: dataSetIndexerName
      }
      {
        name: 'ContentApi__Url'
        value: contentApiUrl
      }
      {
        name: 'DataSetDocumentsChangedQueueName'
        value: storageQueueNames.dataSetDocumentsChanged
      }
      {
        name: 'PublicationArchivedQueueName'
        value: storageQueueNames.publicationArchived
      }
      {
        name: 'PublicationChangedQueueName'
        value: storageQueueNames.publicationChanged
      }
      {
        name: 'PublicationDeletedQueueName'
        value: storageQueueNames.publicationDeleted
      }
      {
        name: 'PublicationLatestPublishedReleaseReorderedQueueName'
        value: storageQueueNames.publicationLatestPublishedReleaseReordered
      }
      {
        name: 'PublicationRestoredQueueName'
        value: storageQueueNames.publicationRestored
      }
      {
        name: 'RefreshPublicationDataSetDocumentsQueueName'
        value: storageQueueNames.refreshPublicationDataSetDocuments
      }
      {
        name: 'RefreshReleaseDataSetDocumentsQueueName'
        value: storageQueueNames.refreshReleaseDataSetDocuments
      }
      {
        name: 'RefreshReleaseDocumentQueueName'
        value: storageQueueNames.refreshReleaseDocument
      }
      {
        name: 'ReleaseDocumentCreatedQueueName'
        value: storageQueueNames.releaseDocumentCreated
      }
      {
        name: 'ReleaseSlugChangedQueueName'
        value: storageQueueNames.releaseSlugChanged
      }
      {
        name: 'ReleaseVersionPublishedQueueName'
        value: storageQueueNames.releaseVersionPublished
      }
      {
        name: 'RemoveDataSetDocumentsQueueName'
        value: storageQueueNames.removeDataSetDocuments
      }
      {
        name: 'RemovePublicationReleaseDocumentsQueueName'
        value: storageQueueNames.removePublicationReleaseDocuments
      }
      {
        name: 'RemoveReleaseDocumentQueueName'
        value: storageQueueNames.removeReleaseDocument
      }
      {
        name: 'ThemeUpdatedQueueName'
        value: storageQueueNames.themeUpdated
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
    healthCheckPath: '/api/HealthCheck'
    operatingSystem: 'Linux'
    functionAppRuntime: 'dotnet-isolated'
    linuxFxVersion: 'DOTNET-ISOLATED|10.0'
    deployQueueRoleAssignment: true
    diagnosticSettingsLogAnalyticsWorkspaceId: logAnalyticsWorkspaceId
    storageAccountName: resourceNames.searchDocs.functionStorageAccount
    storageAccountSku: storageAccountSku
    storageAccountConnectionStringSecretName: resourceNames.keyVault.secrets.searchDocsStorageAccountConnectionString
    storageAccountPublicNetworkAccessEnabled: false
    publicNetworkAccessEnabled: true
    functionAppFirewallRules: functionAppFirewallRules
    storageFirewallRules: storageFirewallRules
    deployPrivateDnsZoneGroups: deployPrivateDnsZoneGroups
    privateEndpoints: {
      functionApp: searchDocsFunctionAppPrivateEndpointSubnet.id
      storageAccounts: searchDocsFunctionAppPrivateEndpointSubnet.id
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
  name: 'searchDocsFunctionAppRoleAssignmentModuleDeploy'
  params: {
    searchServiceName: searchService.name
    principalIds: [functionAppModule.outputs.functionAppIdentityPrincipalId]
    role: 'Search Service Contributor'
  }
}

// Allow the Function App to write and delete the search documents in the search storage account.
// TODO EES-7502 - make this grant unconditional once every environment has moved to the ELZ.
module searchStorageAccountRoleAssignmentModule '../../common/components/storageAccountRoleAssignment.bicep' = if (useUserAssignedIdentity) {
  name: 'searchDocsSearchStorageAccountRoleAssignmentModuleDeploy'
  params: {
    storageAccountName: searchStorageAccount.name
    principalIds: [functionAppModule.outputs.functionAppIdentityPrincipalId]
    role: 'Storage Blob Data Contributor'
  }
}

module functionAppStorageAccountQueueServiceModule '../../common/components/queueService.bicep' = {
  name: 'searchDocsFunctionAppStorageAccountQueueServiceModuleDeploy'
  params: {
    storageAccountName: functionAppModule.outputs.storageAccountName
    queueNames: map(items(storageQueueNames), item => item.value)
  }
}

output functionAppName string = functionAppModule.outputs.name
output functionAppUrl string = functionAppModule.outputs.url
output functionAppStorageAccountName string = functionAppModule.outputs.storageAccountName
output storageQueueNames SearchStorageQueueNames = storageQueueNames
