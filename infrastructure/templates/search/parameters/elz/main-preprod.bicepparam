// ELZ version of ../main-preprod.bicepparam, used instead of it when the environment's variable group sets "elz" to "true".
// It inherits every value from that file. Override values here only where the ELZ subscription differs.
using '../../main.bicep'
extends '../main-preprod.bicepparam'

param elz = true

// While the ELZ and legacy environments run side by side, the ELZ uses the usual hostnames with "elz." in front (decision
// 30 in the ELZ plan).
param contentApiUrl = 'https://elz.content.pp.explore-education-statistics.service.gov.uk'
param dataApiUrl = 'https://elz.data.pp.explore-education-statistics.service.gov.uk'

// Zone-redundant storage.
param storageAccountSku = 'Standard_ZRS'

// Deploy a user-assigned managed identity for each of this pipeline's apps.
param deployAppIdentities = true

// Search Docs connects to the search storage account with its managed identity, so its connection string isn't stored.
param identityBasedStorageConnections = true

// Everything connects to the search storage account with managed identities, so it doesn't accept account keys.
param storageSharedKeyAccessEnabled = false
