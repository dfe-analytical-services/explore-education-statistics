using '../main.bicep'

// Environment Params
param environmentName = 'Development'

param publicSiteInternalServiceFqdn = 's101d01-ees-fde-eve8c8hmd6gxgqcr.a03.azurefd.net'

param contentApiUrl = 'https://content.dev.explore-education-statistics.service.gov.uk'
param publicApiApplicationGatewayFqdn = 'dev.statistics.api.education.gov.uk'
param publicApiPublicUrl = 'https://pp-api.education.gov.uk/statistics-dev'

param blobDeleteRetentionDays = 35

// No cross-region restore for Backup Vault backups outside production environments.
param backupVaultCrossRegionRestore = false

param contentDbConfig = {
  sku: {
    name: 'Standard'
    tier: 'Standard'
    capacity: 50
  }
  licenseType: 'LicenseIncluded'
  maxSizeBytes: 2147483648
}

param statisticsDbConfig = {
  sku: {
    name: 'GP_Gen5'
    tier: 'GeneralPurpose'
    capacity: 2
  }
  licenseType: 'LicenseIncluded'
  maxSizeBytes: 1099511627776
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

param appGatewayGlobalWafMode = 'Prevention'
