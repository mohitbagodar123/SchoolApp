targetScope = 'resourceGroup'

@description('Environment name (stg or prod)')
@allowed([
  'stg'
  'prod'
])
param environment string = 'stg'

@description('Primary Azure region for all data (must reside in India per DPDP Act 2023)')
param location string = 'centralindia'

@description('Base name for resources')
param appName string = 'vidyalaya'

var suffix = '${appName}-${environment}'

module keyVault 'modules/keyvault.bicep' = {
  name: 'keyvault-deployment'
  params: {
    location: location
    keyVaultName: 'kv-${suffix}'
  }
}

module storage 'modules/storage.bicep' = {
  name: 'storage-deployment'
  params: {
    location: location
    storageAccountName: take(replace('st${suffix}', '-', ''), 24)
  }
}

module postgres 'modules/postgres.bicep' = {
  name: 'postgres-deployment'
  params: {
    location: location
    serverName: 'psql-${suffix}'
    administratorLogin: 'psqladmin'
    administratorLoginPassword: keyVault.outputs.postgresAdminPasswordSecretUri
  }
}

module containerApps 'modules/containerapp.bicep' = {
  name: 'containerapps-deployment'
  params: {
    location: location
    environmentName: 'cae-${suffix}'
    apiAppName: 'api-${suffix}'
    workerAppName: 'worker-${suffix}'
  }
}

output apiEndpoint string = containerApps.outputs.apiFqdn
output storageBlobEndpoint string = storage.outputs.blobEndpoint
