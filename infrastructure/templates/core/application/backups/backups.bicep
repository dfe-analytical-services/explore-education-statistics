import { ResourceNames } from '../../../common/resource-names.bicep'

@description('Names of the backup resources.')
param backupsNames ResourceNames.backups

@description('Environment : Specifies the location in which the Azure resources should be deployed.')
param location string = resourceGroup().location

@description('Whether to give the Backup Vault the Reader role on this resource group, which it needs to back up the storage accounts and PostgreSQL server in it.')
param deployBackupVaultResourceGroupReaderRole bool

@description('Whether Backup Vault backups can be restored in the paired region. Only PostgreSQL backups support this.')
param backupVaultCrossRegionRestore bool

@description('Whether or not to create or update Recovery Services Vault and policies.')
param deployRecoveryServicesVault bool

@description('Should the Recovery Services Vault be set to immutable?')
param recoveryServicesVaultImmutable bool

@description('Whether file share backups are copied to the vault, rather than kept only as snapshots in the storage account.')
param vaultedFileShareBackups bool

@description('A set of tags with which to tag the resource in Azure.')
param tagValues object

module backupVaultModule 'backup-vault.bicep' = {
  name: 'backupVaultModuleDeploy'
  params: {
    location: location
    vaultName: backupsNames.backupVault
    deployBackupVaultResourceGroupReaderRole: deployBackupVaultResourceGroupReaderRole
    crossRegionRestoreEnabled: backupVaultCrossRegionRestore
    tagValues: tagValues
  }
}

module backupBlobsPolicyModule 'backup-vault-blobs-policy.bicep' = {
  name: 'backupVaultBlobsPolicyModuleDeploy'
  params: {
    vaultName: backupVaultModule.outputs.vaultName
    policyName: backupsNames.backupVaultBlobsPolicy
  }
}

module backupPsqlFlexibleServerPolicyModule 'backup-vault-psql-flexibleserver-policy.bicep' = {
  name: 'backupVaultPsqlFlexibleServerPolicyModuleDeploy'
  params: {
    vaultName: backupVaultModule.outputs.vaultName
    policyName: backupsNames.backupVaultPsqlFlexibleServerPolicy
  }
}

module recoveryServicesVaultModule 'recovery-services-vault.bicep' = if (deployRecoveryServicesVault) {
  name: 'recoveryServicesVaultApplicationModuleDeploy'
  params: {
    location: location
    vaultName: backupsNames.recoveryServicesVault
    immutable: recoveryServicesVaultImmutable
    vaultedFileShareBackups: vaultedFileShareBackups
    tagValues: tagValues
  }
}

output backupVaultName string = backupVaultModule.outputs.vaultName
output backupVaultBlobsPolicyName string = backupBlobsPolicyModule.outputs.policyName
