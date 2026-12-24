// ELZ version of ../main-prod.bicepparam, used instead of it when the environment's variable group sets "elz" to "true".
// It inherits every value from that file. Override values here only where the ELZ subscription differs.
using '../../main.bicep'
extends '../main-prod.bicepparam'

param elz = true

// While the ELZ and legacy environments run side by side, the ELZ uses the usual hostnames with "elz." in front (decision
// 30 in the ELZ plan). This replaces the whole object, so the Public API's public URL is restated unchanged: whether it
// moves while dual-running is still to decide.
param publicUrls = {
  contentApi: 'https://elz.content.explore-education-statistics.service.gov.uk'
  publicSite: 'https://elz.explore-education-statistics.service.gov.uk'
  publicApi: 'https://api.education.gov.uk/statistics'
}

// Zone-redundant storage for the Data Processor. The data file share keeps its Premium_ZRS default.
param storageAccountSku = 'Standard_ZRS'

// Spread the Container App Environment across availability zones.
param containerAppEnvironmentZoneRedundant = true

// As ../main-prod.bicepparam, but with at least 2 replicas so that the Public API keeps running if a zone fails.
param publicApiContainerAppConfig = {
  cpuCores: 4
  memoryGis: 8
  minReplicas: 2
  maxReplicas: 100
  scaleAtConcurrentHttpRequests: 10
  workloadProfileName: 'Consumption'
}

// Admin calls this pipeline's apps with its user-assigned identity.
param adminUsesUserAssignedIdentity = true

// The Data Processor's host and Durable Functions connect to their storage accounts with its managed identity.
param dataProcessorIdentityBasedStorageConnections = true

// The Data Processor connects to its management storage account with its managed identity, so it doesn't accept account
// keys.
param dataProcessorManagementStorageSharedKeyAccessEnabled = false
