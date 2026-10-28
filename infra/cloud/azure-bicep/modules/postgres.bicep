@description('Location of Postgres server')
param location string

@description('Postgres Flexible server name')
param serverName string

@description('Admin user')
param administratorLogin string

@secure()
@description('Admin password reference')
param administratorLoginPassword string

resource postgresServer 'Microsoft.DBforPostgreSQL/flexibleServers@2023-03-01-preview' = {
  name: serverName
  location: location
  sku: {
    name: 'Standard_B1ms'
    tier: 'Burstable'
  }
  properties: {
    version: '16'
    administratorLogin: administratorLogin
    administratorLoginPassword: administratorLoginPassword
    storage: {
      storageSizeGB: 32
    }
    backup: {
      backupRetentionDays: 7
      geoRedundantBackup: 'Disabled'
    }
    highAvailability: {
      mode: 'Disabled'
    }
  }
}

resource devDatabase 'Microsoft.DBforPostgreSQL/flexibleServers/databases@2023-03-01-preview' = {
  parent: postgresServer
  name: 'vidyalaya'
  properties: {
    charset: 'UTF8'
    collation: 'en_US.utf8'
  }
}

output postgresFqdn string = postgresServer.properties.fullyQualifiedDomainName
