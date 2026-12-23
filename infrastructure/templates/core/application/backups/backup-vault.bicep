@description('Name of the Backup Vault.')
param vaultName string

@description('Environment : Specifies the location in which the Azure resources should be deployed.')
param location string = resourceGroup().location

@description('Whether to give the Backup Vault the Reader role on this resource group, which it needs to back up the storage accounts and PostgreSQL server in it.')
param deployBackupVaultResourceGroupReaderRole bool

@description('Whether backups can be restored in the paired region. Only PostgreSQL backups support this.')
param crossRegionRestoreEnabled bool

@description('A set of tags with which to tag the resource in Azure.')
param tagValues object

module backupVaultModule '../../../common/components/data-protection/backupVault.bicep' = {
  name: '${vaultName}Deploy'
  params: {
    name: vaultName
    location: location
    vaultStorageRedundancy: 'GeoRedundant'
    crossRegionRestoreEnabled: crossRegionRestoreEnabled
    tagValues: tagValues
  }
}

module resourceGroupReaderRoleAssignmentModule '../../../common/components/resource-group/roleAssignment.bicep' = if (deployBackupVaultResourceGroupReaderRole) {
  name: '${vaultName}ResourceGroupRoleAssignmentDeploy'
  params: {
    principalIds: [backupVaultModule.outputs.principalId]
    role: 'Reader'
  }
}

output vaultName string = vaultName
