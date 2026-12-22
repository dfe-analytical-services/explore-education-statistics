import { ResourceNames } from '../../../common/resource-names.bicep'
import { VNetAddressRanges, VNetSubnets } from 'types.bicep'
import { NetworkSecurityGroupRule } from '../../../common/components/virtual-network/types.bicep'

@description('Names of the VNet and its subnets.')
param vnetNames ResourceNames.vnet

@description('Whether to create the VNet. If not, it must already exist in vnetNames.resourceGroup, and only our subnets are added to it.')
param createVNet bool

@description('Whether or not to deploy the subnets.')
param deploySubnets bool

@description('CIDR address ranges for the VNet and each of its subnets.')
param addressRanges VNetAddressRanges

@description('A set of tags with which to tag the resource in Azure.')
param tagValues object

var vNetName = vnetNames.vnet

var vNetResourceGroupName = vnetNames.resourceGroup

// Core shared infrastructure subnets.
var applicationGatewaySubnetName = vnetNames.subnets.applicationGateway
var eventGridCustomTopicPrivateEndpointsSubnetName = vnetNames.subnets.eventGridCustomTopicPrivateEndpoints

// Core application subnets.
var adminSubnetName = vnetNames.subnets.admin
var importerSubnetName = vnetNames.subnets.importer
var publisherSubnetName = vnetNames.subnets.publisher
var notifySubnetName = vnetNames.subnets.notifier
var contentSubnetName = vnetNames.subnets.contentApi
var dataSubnetName = vnetNames.subnets.dataApi
var sqlServerPrivateEndpointsSubnetName = vnetNames.subnets.sqlServerPrivateEndpoints
var publicSitePrivateEndpointsSubnetName = vnetNames.subnets.publicSitePrivateEndpoints

// Screener subnets.
var screenerFunctionAppSubnetName = vnetNames.subnets.screenerFunctionApp
var screenerStoragePrivateEndpointsSubnetName = vnetNames.subnets.screenerStoragePrivateEndpoints

// Public API subnets.
var publicApiDataProcessorSubnetName = vnetNames.subnets.publicApiDataProcessor
var publicApiDataProcessorPrivateEndpointsSubnetName = vnetNames.subnets.publicApiDataProcessorPrivateEndpoints
var publicApiStoragePrivateEndpointsSubnetName = vnetNames.subnets.publicApiStoragePrivateEndpoints
var containerAppEnvironmentSubnetName = vnetNames.subnets.containerAppEnvironment
var psqlFlexibleServerSubnetName = vnetNames.subnets.psqlFlexibleServer

// NL Search subnets.
var nlSearchFunctionAppSubnetName = vnetNames.subnets.nlSearchFunctionApp
var nlSearchFunctionAppPrivateEndpointsSubnetName = vnetNames.subnets.nlSearchFunctionAppPrivateEndpoints

// Search subnets.
var searchDocsFunctionAppSubnetName = vnetNames.subnets.searchDocsFunctionApp
var searchDocsFunctionAppPrivateEndpointsSubnetName = vnetNames.subnets.searchDocsFunctionAppPrivateEndpoints
var searchStoragePrivateEndpointsSubnetName = vnetNames.subnets.searchStoragePrivateEndpoints

// Analytics subnets.
var analyticsFunctionAppSubnetName = vnetNames.subnets.analyticsFunctionApp
var analyticsStoragePrivateEndpointsSubnetName = vnetNames.subnets.analyticsStoragePrivateEndpoints

// Public Site subnet, only in the ELZ subscriptions.
var publicSiteSubnetName = vnetNames.subnets.?publicSite

// The range of the one private endpoints subnet that every private endpoint shares, in the ELZ subscriptions.
var sharedPrivateEndpointsRange = addressRanges.subnets.?privateEndpoints

// Every subnet other than the private endpoint and Public Site subnets, which are added below.
var subnetDefinitions = [{
  name: adminSubnetName
  properties: {
    addressPrefix: addressRanges.subnets.admin
    serviceEndpoints: [
      'Microsoft.Sql'
      'Microsoft.Storage'
    ]
    delegations: ['webapp']
  }
}
{
  name: importerSubnetName
  properties: {
    addressPrefix: addressRanges.subnets.importer
    serviceEndpoints: [
      'Microsoft.Sql'
      'Microsoft.Storage'
    ]
    delegations: ['webapp']
  }
}
{
  name: publisherSubnetName
  properties: {
    addressPrefix: addressRanges.subnets.publisher
    serviceEndpoints: [
      'Microsoft.Sql'
      'Microsoft.Storage'
    ]
    delegations: ['webapp']
  }
}
{
  name: notifySubnetName
  properties: {
    addressPrefix: addressRanges.subnets.notify
    serviceEndpoints: [
      'Microsoft.Sql'
      'Microsoft.Storage'
    ]
    delegations: ['webapp']
  }
}
{
  name: contentSubnetName
  properties: {
    addressPrefix: addressRanges.subnets.content
    serviceEndpoints: [
      'Microsoft.Sql'
      'Microsoft.Storage'
    ]
    delegations: ['webapp']
  }
}
{
  name: dataSubnetName
  properties: {
    addressPrefix: addressRanges.subnets.data
    serviceEndpoints: [
      'Microsoft.Sql'
      'Microsoft.Storage'
    ]
    delegations: ['webapp']
  }
}
{
  name: publicApiDataProcessorSubnetName
  properties: {
    addressPrefix: addressRanges.subnets.publicApiDataProcessor
    serviceEndpoints: [
      'Microsoft.Sql'
      'Microsoft.Storage'
    ]
    delegations: ['webapp']
  }
}
{
  name: containerAppEnvironmentSubnetName
  properties: {
    addressPrefix: addressRanges.subnets.containerAppEnvironment
    serviceEndpoints: ['Microsoft.Storage']
    delegations: ['environment']
  }
}
{
  name: applicationGatewaySubnetName
  properties: {
    addressPrefix: addressRanges.subnets.applicationGateway
  }
}
{
  name: searchDocsFunctionAppSubnetName
  properties: {
    addressPrefix: addressRanges.subnets.searchDocsFunctionApp
    serviceEndpoints: ['Microsoft.Storage']
    delegations: ['webapp']
  }
}
{
  name: analyticsFunctionAppSubnetName
  properties: {
    addressPrefix: addressRanges.subnets.analyticsFunctionApp
    serviceEndpoints: ['Microsoft.Storage']
    delegations: ['webapp']
  }
}
{
  name: screenerFunctionAppSubnetName
  properties: {
    addressPrefix: addressRanges.subnets.screenerFunctionApp
    serviceEndpoints: ['Microsoft.Storage']
    delegations: ['webapp']
  }
}
{
  name: nlSearchFunctionAppSubnetName
  properties: {
    addressPrefix: addressRanges.subnets.nlSearchFunctionApp
    serviceEndpoints: ['Microsoft.Storage']
    delegations: ['webapp']
  }
}]

var publicSiteSubnetDefinitions = publicSiteSubnetName != null && addressRanges.subnets.?publicSite != null
  ? [{
      name: publicSiteSubnetName!
      properties: {
        addressPrefix: addressRanges.subnets.publicSite!
        delegations: ['webapp']
      }
    }]
  : []

// In the ELZ subscriptions, every private endpoint shares one subnet. In the legacy subscriptions, each private
// endpoint role has its own.
var privateEndpointsSubnetDefinitions = sharedPrivateEndpointsRange != null
  ? [{
      name: vnetNames.subnets.privateEndpoints!
      properties: {
        addressPrefix: sharedPrivateEndpointsRange!
      }
    }]
  : [
      {
        name: publicApiDataProcessorPrivateEndpointsSubnetName
        properties: {
          addressPrefix: addressRanges.subnets.publicApiDataProcessorPrivateEndpoints!
        }
      }
      {
        name: publicApiStoragePrivateEndpointsSubnetName
        properties: {
          addressPrefix: addressRanges.subnets.publicApiStoragePrivateEndpoints!
        }
      }
      {
        name: psqlFlexibleServerSubnetName
        properties: {
          addressPrefix: addressRanges.subnets.psqlFlexibleServer!
        }
      }
      {
        name: searchStoragePrivateEndpointsSubnetName
        properties: {
          addressPrefix: addressRanges.subnets.searchStoragePrivateEndpoints!
        }
      }
      {
        name: searchDocsFunctionAppPrivateEndpointsSubnetName
        properties: {
          addressPrefix: addressRanges.subnets.searchDocsFunctionAppPrivateEndpoints!
        }
      }
      {
        name: analyticsStoragePrivateEndpointsSubnetName
        properties: {
          addressPrefix: addressRanges.subnets.analyticsStoragePrivateEndpoints!
        }
      }
      {
        name: screenerStoragePrivateEndpointsSubnetName
        properties: {
          addressPrefix: addressRanges.subnets.screenerStoragePrivateEndpoints!
        }
      }
      {
        name: eventGridCustomTopicPrivateEndpointsSubnetName
        properties: {
          addressPrefix: addressRanges.subnets.eventGridCustomTopicPrivateEndpoints!
        }
      }
      {
        name: nlSearchFunctionAppPrivateEndpointsSubnetName
        properties: {
          addressPrefix: addressRanges.subnets.nlSearchFunctionAppPrivateEndpoints!
        }
      }
      {
        name: sqlServerPrivateEndpointsSubnetName
        properties: {
          addressPrefix: addressRanges.subnets.sqlServerPrivateEndpoints!
        }
      }
      {
        name: publicSitePrivateEndpointsSubnetName
        properties: {
          addressPrefix: addressRanges.subnets.publicSitePrivateEndpoints!
        }
      }
    ]

// See if there are NSG names available for this deploy (there will be in ELZ but not in legacy).
var networkSecurityGroupNames = vnetNames.?networkSecurityGroups

// App Gateway v2 won't deploy into a subnet whose NSG blocks its management ports from GatewayManager. It also needs
// its listener port open to the internet, as its frontend is public. Azure's default rules already allow traffic from
// Azure's load balancer.
var applicationGatewaySecurityRules NetworkSecurityGroupRule[] = [
  {
    name: 'allow-gatewaymanager-inbound'
    description: 'App Gateway v2 infrastructure ports, used by Azure to manage the gateway.'
    priority: 100
    direction: 'Inbound'
    access: 'Allow'
    protocol: 'Tcp'
    sourceAddressPrefix: 'GatewayManager'
    sourcePortRange: '*'
    destinationAddressPrefix: '*'
    destinationPortRange: '65200-65535'
  }
  {
    name: 'allow-https-inbound'
    description: 'HTTPS to the App Gateway\'s public listeners.'
    priority: 110
    direction: 'Inbound'
    access: 'Allow'
    protocol: 'Tcp'
    sourceAddressPrefix: 'Internet'
    sourcePortRange: '*'
    destinationAddressPrefix: '*'
    destinationPortRange: '443'
  }
]

// We are creating one NSG per subnet. Apart from the App Gateway's, they only have Azure's default rules so far.
var networkSecurityGroupDefinitions = networkSecurityGroupNames == null
  ? []
  : [
      {
        name: networkSecurityGroupNames!.applicationGateway
        subnetName: applicationGatewaySubnetName
        securityRules: applicationGatewaySecurityRules
      }
      { name: networkSecurityGroupNames!.admin, subnetName: adminSubnetName, securityRules: [] }
      { name: networkSecurityGroupNames!.contentApi, subnetName: contentSubnetName, securityRules: [] }
      { name: networkSecurityGroupNames!.dataApi, subnetName: dataSubnetName, securityRules: [] }
      { name: networkSecurityGroupNames!.importer, subnetName: importerSubnetName, securityRules: [] }
      { name: networkSecurityGroupNames!.notifier, subnetName: notifySubnetName, securityRules: [] }
      { name: networkSecurityGroupNames!.publisher, subnetName: publisherSubnetName, securityRules: [] }
      {
        name: networkSecurityGroupNames!.privateEndpoints
        subnetName: vnetNames.subnets.privateEndpoints!
        securityRules: []
      }
      { name: networkSecurityGroupNames!.publicSite, subnetName: publicSiteSubnetName!, securityRules: [] }
      {
        name: networkSecurityGroupNames!.screenerFunctionApp
        subnetName: screenerFunctionAppSubnetName
        securityRules: []
      }
      {
        name: networkSecurityGroupNames!.publicApiDataProcessor
        subnetName: publicApiDataProcessorSubnetName
        securityRules: []
      }
      {
        name: networkSecurityGroupNames!.containerAppEnvironment
        subnetName: containerAppEnvironmentSubnetName
        securityRules: []
      }
      {
        name: networkSecurityGroupNames!.nlSearchFunctionApp
        subnetName: nlSearchFunctionAppSubnetName
        securityRules: []
      }
      {
        name: networkSecurityGroupNames!.searchDocsFunctionApp
        subnetName: searchDocsFunctionAppSubnetName
        securityRules: []
      }
      {
        name: networkSecurityGroupNames!.analyticsFunctionApp
        subnetName: analyticsFunctionAppSubnetName
        securityRules: []
      }
    ]

var networkSecurityGroupsBySubnetName = toObject(networkSecurityGroupDefinitions, nsg => nsg.subnetName)

// Attaches each subnet's NSG, if it has one. The NSGs are in this deployment's resource group, which may not be the
// VNet's, so the subnets name them by their full resource IDs.
var subnetDefinitionsWithNetworkSecurityGroups = map(
  concat(subnetDefinitions, privateEndpointsSubnetDefinitions, publicSiteSubnetDefinitions),
  subnet => contains(networkSecurityGroupsBySubnetName, subnet.name)
    ? {
        name: subnet.name
        properties: {
          ...subnet.properties
          networkSecurityGroup: {
            id: resourceId(
              'Microsoft.Network/networkSecurityGroups',
              networkSecurityGroupsBySubnetName[subnet.name].name
            )
          }
        }
      }
    : subnet
)

var subnets = deploySubnets ? subnetDefinitionsWithNetworkSecurityGroups : null

// The NSGs are deployed even when the subnets aren't, so their rules can be changed without redeploying the subnets.
module networkSecurityGroupModules '../../../common/components/virtual-network/network-security-group.bicep' = [
  for nsg in networkSecurityGroupDefinitions: {
    name: '${nsg.name}ModuleDeploy'
    params: {
      name: nsg.name
      securityRules: nsg.securityRules
      tagValues: tagValues
    }
  }
]

module vNetModule '../../../common/components/virtual-network/virtual-network.bicep' = if (createVNet) {
  name: '${vNetName}ModuleDeploy'
  params: {
    vNetName: vNetName
    addressSpacePrefix: addressRanges.vNet!
    subnets: subnets
    tagValues: tagValues
  }
  dependsOn: [
    networkSecurityGroupModules
  ]
}

// Adds our subnets to a VNet that someone else owns. The ELZ VNet is created by the platform team in their core
// resource group.
@batchSize(1)
module externalVNetSubnetModules '../../../common/components/virtual-network/subnet.bicep' = [
  for subnet in (createVNet ? [] : subnets ?? []): {
    name: '${subnet.name}ModuleDeploy'
    scope: resourceGroup(vNetResourceGroupName)
    params: {
      vNetName: vNetName
      config: subnet
    }
    dependsOn: [
      networkSecurityGroupModules
    ]
  }
]

output vNetName string = vNetName
output vNetResourceGroupName string = vNetResourceGroupName
output eventGridCustomTopicPrivateEndpointsSubnetName string = eventGridCustomTopicPrivateEndpointsSubnetName
output applicationGatewaySubnetName string = applicationGatewaySubnetName

output subnets VNetSubnets = {
  admin: {
    name: adminSubnetName
    id: resourceId(vNetResourceGroupName, 'Microsoft.Network/virtualNetworks/subnets', vNetName, adminSubnetName)
  }
  importer: {
    name: importerSubnetName
    id: resourceId(vNetResourceGroupName, 'Microsoft.Network/virtualNetworks/subnets', vNetName, importerSubnetName)
  }
  publisher: {
    name: publisherSubnetName
    id: resourceId(vNetResourceGroupName, 'Microsoft.Network/virtualNetworks/subnets', vNetName, publisherSubnetName)
  }
  notify: {
    name: notifySubnetName
    id: resourceId(vNetResourceGroupName, 'Microsoft.Network/virtualNetworks/subnets', vNetName, notifySubnetName)
  }
  content: {
    name: contentSubnetName
    id: resourceId(vNetResourceGroupName, 'Microsoft.Network/virtualNetworks/subnets', vNetName, contentSubnetName)
  }
  data: {
    name: dataSubnetName
    id: resourceId(vNetResourceGroupName, 'Microsoft.Network/virtualNetworks/subnets', vNetName, dataSubnetName)
  }
  publicApiDataProcessor: {
    name: publicApiDataProcessorSubnetName
    id: resourceId(vNetResourceGroupName, 'Microsoft.Network/virtualNetworks/subnets', vNetName, publicApiDataProcessorSubnetName)
  }
  publicApiDataProcessorPrivateEndpoints: {
    name: publicApiDataProcessorPrivateEndpointsSubnetName
    id: resourceId(vNetResourceGroupName, 'Microsoft.Network/virtualNetworks/subnets', vNetName, publicApiDataProcessorPrivateEndpointsSubnetName)
  }
  containerAppEnvironment: {
    name: containerAppEnvironmentSubnetName
    id: resourceId(vNetResourceGroupName, 'Microsoft.Network/virtualNetworks/subnets', vNetName, containerAppEnvironmentSubnetName)
  }
  applicationGateway: {
    name: applicationGatewaySubnetName
    id: resourceId(vNetResourceGroupName, 'Microsoft.Network/virtualNetworks/subnets', vNetName, applicationGatewaySubnetName)
  }
  publicApiStoragePrivateEndpoints: {
    name: publicApiStoragePrivateEndpointsSubnetName
    id: resourceId(vNetResourceGroupName, 'Microsoft.Network/virtualNetworks/subnets', vNetName, publicApiStoragePrivateEndpointsSubnetName)
  }
  psqlFlexibleServer: {
    name: psqlFlexibleServerSubnetName
    id: resourceId(vNetResourceGroupName, 'Microsoft.Network/virtualNetworks/subnets', vNetName, psqlFlexibleServerSubnetName)
  }
  searchStoragePrivateEndpoints: {
    name: searchStoragePrivateEndpointsSubnetName
    id: resourceId(vNetResourceGroupName, 'Microsoft.Network/virtualNetworks/subnets', vNetName, searchStoragePrivateEndpointsSubnetName)
  }
  searchDocsFunctionApp: {
    name: searchDocsFunctionAppSubnetName
    id: resourceId(vNetResourceGroupName, 'Microsoft.Network/virtualNetworks/subnets', vNetName, searchDocsFunctionAppSubnetName)
  }
  searchDocsFunctionAppPrivateEndpoints: {
    name: searchDocsFunctionAppPrivateEndpointsSubnetName
    id: resourceId(vNetResourceGroupName, 'Microsoft.Network/virtualNetworks/subnets', vNetName, searchDocsFunctionAppPrivateEndpointsSubnetName)
  }
  analyticsStoragePrivateEndpoints: {
    name: analyticsStoragePrivateEndpointsSubnetName
    id: resourceId(vNetResourceGroupName, 'Microsoft.Network/virtualNetworks/subnets', vNetName, analyticsStoragePrivateEndpointsSubnetName)
  }
  analyticsFunctionApp: {
    name: analyticsFunctionAppSubnetName
    id: resourceId(vNetResourceGroupName, 'Microsoft.Network/virtualNetworks/subnets', vNetName, analyticsFunctionAppSubnetName)
  }
  screenerStoragePrivateEndpoints: {
    name: screenerStoragePrivateEndpointsSubnetName
    id: resourceId(vNetResourceGroupName, 'Microsoft.Network/virtualNetworks/subnets', vNetName, screenerStoragePrivateEndpointsSubnetName)
  }
  screenerFunctionApp: {
    name: screenerFunctionAppSubnetName
    id: resourceId(vNetResourceGroupName, 'Microsoft.Network/virtualNetworks/subnets', vNetName, screenerFunctionAppSubnetName)
  }
  eventGridCustomTopicPrivateEndpoints: {
    name: eventGridCustomTopicPrivateEndpointsSubnetName
    id: resourceId(vNetResourceGroupName, 'Microsoft.Network/virtualNetworks/subnets', vNetName, eventGridCustomTopicPrivateEndpointsSubnetName)
  }
  nlSearchFunctionAppPrivateEndpoints: {
    name: nlSearchFunctionAppPrivateEndpointsSubnetName
    id: resourceId(vNetResourceGroupName, 'Microsoft.Network/virtualNetworks/subnets', vNetName, nlSearchFunctionAppPrivateEndpointsSubnetName)
  }
  nlSearchFunctionApp: {
    name: nlSearchFunctionAppSubnetName
    id: resourceId(vNetResourceGroupName, 'Microsoft.Network/virtualNetworks/subnets', vNetName, nlSearchFunctionAppSubnetName)
  }
  sqlServerPrivateEndpoints: {
    name: sqlServerPrivateEndpointsSubnetName
    id: resourceId(vNetResourceGroupName, 'Microsoft.Network/virtualNetworks/subnets', vNetName, sqlServerPrivateEndpointsSubnetName)
  }
  publicSitePrivateEndpoints: {
    name: publicSitePrivateEndpointsSubnetName
    id: resourceId(vNetResourceGroupName, 'Microsoft.Network/virtualNetworks/subnets', vNetName, publicSitePrivateEndpointsSubnetName)
  }
}
