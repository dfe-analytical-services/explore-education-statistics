import { IpRange } from '../../../common/types.bicep'
import { VNetSubnets } from '../virtual-network/types.bicep'

@description('Name of the storage account.')
param storageAccountName string

@description('Name of the file share that holds the data files.')
param fileShareName string

@description('Firewall rules.')
param firewallRules IpRange[]

@description('Subnets from the VNet.')
param subnets VNetSubnets

@description('Whether to create a DNS zone group on the private endpoint, which keeps its A record in the matching private DNS zone in this resource group. Off in the ELZ, where private DNS zones are managed centrally.')
param deployPrivateDnsZoneGroups bool

@description('Name of the Recovery Services Vault used to back up the file share.')
param recoveryServicesVaultName string

@description('Name of the Action Group that receives alerts.')
param alertsGroupName string

@description('Whether to create or update Azure Monitor alerts during this deploy')
param deployAlerts bool

@description('Tags for the resources')
param tagValues object

module storageAccountModule '../../../common/components/storage/storage-account.bicep' = {
  name: 'dataFilesStorageAccountDeploy'
  params: {
    storageAccountName: storageAccountName
    publicNetworkAccessEnabled: true
    firewallRules: firewallRules
    sku: 'Premium_ZRS'
    kind: 'FileStorage'
    deployPrivateDnsZoneGroups: deployPrivateDnsZoneGroups
    alerts: deployAlerts ? {
      availability: true
      latency: true
      alertsGroupName: alertsGroupName
    } : null
    privateEndpointSubnetIds: {
      file: subnets.dataFilesStoragePrivateEndpoints.id
    }
    tagValues: tagValues
  }
}

module fileShareModule '../../../common/components/storage/fileShare.bicep' = {
  name: 'dataFilesFileShareDeploy'
  params: {
    fileShareName: fileShareName
    fileShareQuotaGbs: 100
    storageAccountName: storageAccountModule.outputs.storageAccountName
    fileShareAccessTier: 'Premium'
    alerts: deployAlerts ? {
      availability: true
      latency: true
      capacity: true
      alertsGroupName: alertsGroupName
    } : null
    tagValues: tagValues
  }
}

module fileShareBackupModule '../../../common/components/recovery-services-vault/file-share-registration.bicep' = {
  name: 'dataFilesFileShareBackupDeploy'
  params: {
    vaultName: recoveryServicesVaultName
    backupPolicyName: 'DailyPolicy'
    storageAccountName: storageAccountModule.outputs.storageAccountName
    fileShareName: fileShareModule.outputs.fileShareName
    tagValues: tagValues
  }
}
