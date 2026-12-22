using '../main.bicep'

// Environment Params
param environmentName = 'Production'

param averagePublicSiteResponseTimeAlertThresholdMillis = 15000

param publicSiteInternalServiceFqdn = 's101p01-ees-fde-hzgvd4b5effuaua2.a02.azurefd.net'

param contentApiUrl = 'https://content.explore-education-statistics.service.gov.uk'
param publicApiApplicationGatewayFqdn = 'statistics.api.education.gov.uk'
param publicApiPublicUrl = 'https://api.education.gov.uk/statistics'

param recoveryServicesVaultImmutable = true

// TODO EES-7502 - remove once migrated to the ELZ. Keeps cross-region restore off for the Backup Vault in the
// current subscription, so that it stays unchanged. The ELZ param files turn it back on.
param backupVaultCrossRegionRestore = false

param contentDbConfig = {
  sku: {
    name: 'GP_S_Gen5'
    tier: 'GeneralPurpose'
    capacity: 4
  }
  licenseType: 'LicenseIncluded'
  maxSizeBytes: 6442450944
  minCapacity: '0.5'
}

param statisticsDbConfig = {
  sku: {
    name: 'GP_Gen5'
    tier: 'GeneralPurpose'
    capacity: 12
  }
  licenseType: 'BasePrice'
  maxSizeBytes: 3298534883328
}

param vNetAddressRanges = {
  vNet: '10.0.0.0/16'
  subnets: {
    // Core shared infrastructure subnets.
    applicationGateway: '10.0.10.0/24' // Up to 125 instances.
    eventGridCustomTopicPrivateEndpoints: '10.0.20.0/24' // Up to 251 private endpoints.

    // Core application subnets.
    admin: '10.0.0.0/24' // Up to 125 instances.
    importer: '10.0.1.0/24' // Up to 125 instances.
    publisher: '10.0.2.0/24' // Up to 125 instances.
    notify: '10.0.3.0/24' // Up to 125 instances.
    content: '10.0.4.0/24' // Up to 125 instances.
    data: '10.0.5.0/24' // Up to 125 instances.
    sqlServerPrivateEndpoints: '10.0.23.0/24' // Up to 251 private endpoints.
    publicSitePrivateEndpoints: '10.0.24.0/24' // Up to 251 private endpoints.

    // Screener subnets.
    screenerFunctionApp: '10.0.19.0/24' // Up to 125 instances.
    screenerStoragePrivateEndpoints: '10.0.18.0/24' // Up to 251 private endpoints.

    // Public API subnets.
    publicApiDataProcessor: '10.0.6.0/24' // Up to 125 instances.
    publicApiDataProcessorPrivateEndpoints: '10.0.7.0/24' // Up to 251 private endpoints.
    publicApiStoragePrivateEndpoints: '10.0.11.0/24' // Up to 251 private endpoints.
    containerAppEnvironment: '10.0.8.0/23' // Container Apps scale within it. Can't be resized once created.
    psqlFlexibleServer: '10.0.12.0/24' // Up to 251 private endpoints.

    // NL Search subnets.
    nlSearchFunctionApp: '10.0.22.0/24' // Up to 125 instances.
    nlSearchFunctionAppPrivateEndpoints: '10.0.21.0/24' // Up to 251 private endpoints.

    // Search subnets.
    searchDocsFunctionApp: '10.0.14.0/24' // Up to 125 instances.
    searchDocsFunctionAppPrivateEndpoints: '10.0.15.0/24' // Up to 251 private endpoints.
    searchStoragePrivateEndpoints: '10.0.13.0/24' // Up to 251 private endpoints.

    // Analytics subnets.
    analyticsFunctionApp: '10.0.17.0/24' // Up to 125 instances.
    analyticsStoragePrivateEndpoints: '10.0.16.0/24' // Up to 251 private endpoints.
  }
}
