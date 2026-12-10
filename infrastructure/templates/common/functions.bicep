import { TenantKey } from 'types.bicep'

@export()
@description('Returns a percentage of a number.')
func percentage(number int, percent int) int => int((number * percent) / 100)

@export()
@description('Converts gigabytes into bytes.')
func gbsToBytes(gbs int) int => gbs * 1073741824

@export()
@description('Replaces multiple string occurrences within a given string.')
func replaceMultiple(input string, replacements { *: string }) string =>
  reduce(items(replacements), input, (cur, next) => replace(string(cur), next.key, next.value))

// Note that currently the "any()" around removals in the reducer below is necessary
// due to limitations in the Bicep type system. See https://github.com/Azure/bicep/issues/8971
// for more examples. 
@export()
@description('Removes multiple string occurrences within a given string.')
func removeMultiple(input string, removals string[]) string =>
  replaceMultiple(input, reduce(any(removals), {}, (cur, next) => {
    ...cur
    '${next}': ''
  }))

@export()
@description('Builds the connection string for an app to reach a PostgreSQL database with its managed identity.')
func publicDataDbConnectionString(postgreSqlServerName string, managedIdentityName string) string =>
  'Server=${postgreSqlServerName}.postgres.database.azure.com;Database=public_data;Port=5432;User Id=${managedIdentityName}'

@export()
@description('''
Builds a storage account connection string with no key. The apps' storage client factories connect with this using the
app's managed identity, rather than with an account key.
''')
func keylessStorageConnectionString(storageAccountName string) string => 'AccountName=${storageAccountName};'

@export()
func keyVaultRef(vaultUri string, secretName string) string =>
  '@Microsoft.KeyVault(SecretUri=${vaultUri}secrets/${secretName}/)'

@export()
@description('''
Like keyVaultRef, but pins the reference to a specific secret version (e.g. a secret resource's
properties.secretUriWithVersion) rather than "latest". This ensures the resulting appsetting value
changes whenever the secret is rotated, because the appsettings update has a definite change
in values.
''')
func keyVaultRefFromVersionedUri(secretUriWithVersion string) string =>
  '@Microsoft.KeyVault(SecretUri=${secretUriWithVersion})'

@export()
@description('Builds a map of secret names to secret versioned URIs')
func secretRefsFromSecrets(secrets object[]) object =>
  toObject(secrets, s => last(split(s.id, '/')), s => keyVaultRefFromVersionedUri(s.properties.secretUriWithVersion))

@export()
@description('The tenant (brand) to deploy. Production must only ever use "ees", so any other tenant is ignored there.')
func validatedTenant(environmentName string, tenant TenantKey) TenantKey =>
  environmentName == 'Production' ? 'ees' : tenant
