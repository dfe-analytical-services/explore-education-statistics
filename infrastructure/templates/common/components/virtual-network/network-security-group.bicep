import { NetworkSecurityGroupRule } from 'types.bicep'

@description('Name of the NSG.')
param name string

@description('Specifies the location for all resources. Defaults to the Resource Group location.')
param location string = resourceGroup().location

@description('Rules to add to the NSG. Azure\'s default rules apply after these. They allow traffic within the VNet and from Azure\'s load balancer, deny all other inbound traffic and allow all outbound traffic.')
param securityRules NetworkSecurityGroupRule[] = []

@description('A set of tags with which to tag the resource in Azure.')
param tagValues object

resource networkSecurityGroup 'Microsoft.Network/networkSecurityGroups@2025-07-01' = {
  name: name
  location: location
  tags: tagValues
  properties: {
    securityRules: [
      for rule in securityRules: {
        name: rule.name
        properties: {
          priority: rule.priority
          direction: rule.direction
          access: rule.access
          protocol: rule.protocol
          sourceAddressPrefix: rule.sourceAddressPrefix
          sourcePortRange: rule.sourcePortRange
          destinationAddressPrefix: rule.destinationAddressPrefix
          destinationPortRange: rule.destinationPortRange
          description: rule.?description
        }
      }
    ]
  }
}

output id string = networkSecurityGroup.id
output name string = networkSecurityGroup.name
