@description('Name of the Key Vault whose certificates to watch.')
param keyVaultName string

@description('Name of the Event Grid system topic that Key Vault publishes its events to.')
param systemTopicName string

@description('Name of the Action Group that the alerts go to.')
param alertsGroupName string

@description('Location of the system topic, which must match the Key Vault\'s.')
param location string

@description('Name of the environment e.g. Production, shown in the alert so that alerts from different environments can be told apart.')
param environmentName string

@description('A set of tags with which to tag the resource in Azure.')
param tagValues object

resource keyVault 'Microsoft.KeyVault/vaults@2026-02-01' existing = {
  name: keyVaultName
}

resource alertsActionGroup 'Microsoft.Insights/actionGroups@2023-01-01' existing = {
  name: alertsGroupName
}

resource systemTopic 'Microsoft.EventGrid/systemTopics@2025-02-15' = {
  name: systemTopicName
  location: location
  tags: tagValues
  properties: {
    source: keyVault.id
    topicType: 'Microsoft.KeyVault.vaults'
  }
}

// Key Vault raises CertificateNearExpiry 30 days before the current version of a certificate expires. This turns it
// into an Azure Monitor alert, which the Action Group passes to the alerts Logic App to post to Teams and Slack.
resource certificateNearExpirySubscription 'Microsoft.EventGrid/systemTopics/eventSubscriptions@2025-02-15' = {
  parent: systemTopic
  name: 'certificate-near-expiry'
  properties: {
    // The only schema that the Azure Monitor alerts destination accepts.
    eventDeliverySchema: 'CloudEventSchemaV1_0'
    filter: {
      includedEventTypes: [
        'Microsoft.KeyVault.CertificateNearExpiry'
      ]
    }
    destination: {
      endpointType: 'MonitorAlert'
      properties: {
        severity: 'Sev2'
        description: 'A certificate in the ${environmentName} Key Vault expires in 30 days. Renew it and upload the new version.'
        actionGroups: [
          alertsActionGroup.id
        ]
      }
    }
  }
}
