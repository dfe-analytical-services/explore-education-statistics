import { ConnectionString } from '../../types.bicep'
import { AzureFileShareMount } from '../storage/types.bicep'

@description('Name of the App Service that owns the swap slot.')
param appServiceName string

@description('Id of the App Service Plan that the owning App Service belongs to.')
param appServicePlanId string

@description('The operating system to use to host App Services.')
param operatingSystem 'Windows' | 'Linux' = 'Linux'

@description('''The kind of App Service to create. Use "app" with the "Windows" operating system for code on Windows,
"app,linux" with "Linux" for code on Linux, and "app,linux,container" with "Linux" for Docker.''')
param kind 'app' | 'app,linux' | 'app,linux,container' = 'app'

@description('Name of the swap slot.')
param slotName string

@description('Minimum TLS version supported.')
param minTlsVersion string

@description('Path the platform should ping to judge the app healthy.')
param healthCheckPath string?

@description('''
Database connection strings. Connection strings (like appsettings) are NOT slot-specific by
default - they swap along with the deployment content unless explicitly marked as sticky via a
slotConfigNames resource, which this setup does not use. Since these connection strings don't
differ between the production and staging slots anyway, the fix is to configure the same values
on both slots, so a swap has no effect on them, rather than relying on sticky-setting semantics.
''')
param connectionStrings ConnectionString[]?

@description('''
Access restrictions for this slot, in the shape of the "ipSecurityRestrictions" site config property. These are
slot-specific and are not swapped.
''')
param ipSecurityRestrictions object[] = []

@description('''
The action to take for inbound requests matching none of the "ipSecurityRestrictions". Leave unset to use the
Azure default of allowing unmatched requests.
''')
param ipSecurityRestrictionsDefaultAction ('Allow' | 'Deny')?

@description('Name of the VNet.')
param vnetLink {
  vnetName: string

  @description('Resource group holding the VNet.')
  vnetResourceGroupName: string

  subnetName: string
}?

@description('File Shares to mount on this App Service slot.')
param azureFileShares AzureFileShareMount[]?

@description('The resource id of an existing user-assigned managed identity for the slot to use instead of a system-assigned one, shared with the owning App Service.')
param userAssignedIdentityId string = ''

// TODO EES-7502 - remove once Admin logs in to PostgreSQL with its user-assigned identity.
@description('Whether the slot keeps a system-assigned identity alongside the user-assigned one, for anything that still needs it. Only applies with userAssignedIdentityId.')
param keepSystemAssignedIdentity bool = false

@description('Specifies a set of tags with which to tag the resource in Azure.')
param tagValues object

var vnetIntegrationSubnetRef = vnetLink != null 
  ? resourceId(
      vnetLink!.vnetResourceGroupName,
      'Microsoft.Network/virtualNetworks/subnets',
      vnetLink!.vnetName,
      vnetLink!.subnetName
    )
  : null

// Code on Linux takes its runtime stack from linuxFxVersion, and code on Windows from netFrameworkVersion. Docker App
// Services get their image in linuxFxVersion from the application release pipeline, so this leaves it unset for them.
var runtimeStackConfig = kind == 'app,linux' ? { linuxFxVersion: 'DOTNETCORE|10.0' } : { netFrameworkVersion: 'v10.0' }

resource stagingSlot 'Microsoft.Web/sites/slots@2025-03-01' = {
  name: '${appServiceName}/${slotName}'
  kind: kind
  location: resourceGroup().location
  tags: tagValues
  identity: !empty(userAssignedIdentityId)
    ? {
        type: keepSystemAssignedIdentity ? 'SystemAssigned, UserAssigned' : 'UserAssigned'
        userAssignedIdentities: {
          '${userAssignedIdentityId}': {}
        }
      }
    : {
        type: 'SystemAssigned'
      }
  properties: union({
    serverFarmId: appServicePlanId
    httpsOnly: true
    reserved: operatingSystem == 'Linux'
    virtualNetworkSubnetId: vnetIntegrationSubnetRef ?? ''
    siteConfig: union(runtimeStackConfig, {
      http20Enabled: true
      minTlsVersion: minTlsVersion
      ftpsState: 'FtpsOnly'
      alwaysOn: true
      webSocketsEnabled: false
      remoteDebuggingEnabled: false
      httpLoggingEnabled: true
      detailedErrorLoggingEnabled: true
      requestTracingEnabled: true
      use32BitWorkerProcess: false
      healthCheckPath: healthCheckPath
      connectionStrings: connectionStrings
      ipSecurityRestrictions: length(ipSecurityRestrictions) > 0 ? ipSecurityRestrictions : null
      ipSecurityRestrictionsDefaultAction: ipSecurityRestrictionsDefaultAction
    })
  }, !empty(userAssignedIdentityId) ? { keyVaultReferenceIdentity: userAssignedIdentityId } : {})
}

module azureStorageAccountsConfigModule '../storage/file-share-mounts-for-site-slot.bicep' = {
  name: '${appServiceName}${slotName}StorageAccountsConfigDeploy'
  params: {
    siteName: appServiceName
    slotName: slotName
    azureFileShares: azureFileShares
  }
}

// Only set for a system-assigned identity.
output slotIdentityPrincipalId string = empty(userAssignedIdentityId) ? stagingSlot.identity.principalId : ''
