using '../main.bicep'

param environmentConfigParam = {
  environmentIdentifier: 's101t01'
  environmentName: 'Test'
  domain: 'test.explore-education-statistics.service.gov.uk'
  detailedErrors: true
  autoscaleAppServices: false
}

param adminConfigParam = {
  appServiceSku: {
    tier: 'Standard'
    name: 'S1'
  }
  signalRSku: {
    name: 'Free_F1'
    capacity: 1
  }
}

param contentApiConfigParam = {
  appServiceSku: {
    tier: 'Standard'
    name: 'S1'
  }
}

param dataApiConfigParam = {
  appServiceSku: {
    tier: 'Standard'
    name: 'S1'
  }
}

param importerConfigParam = {
  appServiceSku: {
    tier: 'PremiumV2'
    name: 'P1V2'
  }
}

param notifierConfigParam = {
  appServiceSku: {
    tier: 'Basic'
    name: 'B1'
  }
}

param publisherConfigParam = {
  appServiceSku: {
    tier: 'Basic'
    name: 'B1'
  }
}

param publicSiteConfigParam = {
  appServiceSku: {
    tier: 'PremiumV3'
    name: 'P0V3'
  }
}

// The Content API's DNS has been cut over to Azure Front Door, so only accept traffic routed through it.
param contentApiConfigParam = {
  restrictOriginToFrontDoor: true
}

// Alerts each fire on a Total strictly greater than the threshold. Services not listed (importer,
// publisher, notifier) keep the default Minimum > 0 rule.
param http5xxAlerts = {
  publicSite: {
    threshold: 50
    aggregation: 'Total'
    windowSize: 'PT15M'
    evaluationFrequency: 'PT5M'
    severity: 'Warning'
  }
  dataApi: {
    threshold: 10
    aggregation: 'Total'
    windowSize: 'PT15M'
    evaluationFrequency: 'PT5M'
    severity: 'Warning'
  }
  contentApi: {
    threshold: 10
    aggregation: 'Total'
    windowSize: 'PT15M'
    evaluationFrequency: 'PT5M'
    severity: 'Warning'
  }
  admin: {
    threshold: 10
    aggregation: 'Total'
    windowSize: 'PT15M'
    evaluationFrequency: 'PT5M'
    severity: 'Warning'
  }
}

param http401Alerts = {
  admin: {
    threshold: 10
    aggregation: 'Total'
    windowSize: 'PT15M'
    evaluationFrequency: 'PT5M'
    severity: 'Warning'
  }
  publicSite: {
    threshold: 10
    aggregation: 'Total'
    windowSize: 'PT15M'
    evaluationFrequency: 'PT5M'
    severity: 'Warning'
  }
}
