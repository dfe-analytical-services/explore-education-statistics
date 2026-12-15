@export()
type Subnet = {
  name: string
  properties: {
    addressPrefix: string
    serviceEndpoints: ('Microsoft.Sql' | 'Microsoft.Storage')[]?
    delegations: ('webapp' | 'environment')[]?

    @description('The NSG to attach to the subnet.')
    networkSecurityGroup: {
      id: string
    }?
  }
}

@export()
@description('An NSG security rule. See the Microsoft.Network/networkSecurityGroups/securityRules properties for what each value means.')
type NetworkSecurityGroupRule = {
  name: string
  priority: int
  direction: 'Inbound' | 'Outbound'
  access: 'Allow' | 'Deny'
  protocol: 'Tcp' | 'Udp' | 'Icmp' | '*'

  @description('An address range, or a service tag such as "Internet" or "GatewayManager".')
  sourceAddressPrefix: string
  sourcePortRange: string

  @description('An address range, or a service tag such as "Internet" or "GatewayManager".')
  destinationAddressPrefix: string
  destinationPortRange: string
  description: string?
}
