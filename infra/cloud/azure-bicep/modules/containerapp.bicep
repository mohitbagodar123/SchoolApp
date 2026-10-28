@description('Location of Container Apps Environment')
param location string

@description('Environment name')
param environmentName string

@description('API App Name')
param apiAppName string

@description('Worker App Name')
param workerAppName string

resource logAnalytics 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {
  name: 'log-${environmentName}'
  location: location
  properties: {
    sku: {
      name: 'PerGB2018'
    }
    retentionInDays: 30
  }
}

resource environment 'Microsoft.App/managedEnvironments@2024-03-01' = {
  name: environmentName
  location: location
  properties: {
    appLogsConfiguration: {
      destination: 'log-analytics'
      logAnalyticsConfiguration: {
        customerId: logAnalytics.properties.customerId
        sharedKey: logAnalytics.listKeys().primarySharedKey
      }
    }
  }
}

resource apiApp 'Microsoft.App/containerApps@2024-03-01' = {
  name: apiAppName
  location: location
  properties: {
    managedEnvironmentId: environment.id
    configuration: {
      ingress: {
        external: true
        targetPort: 8080
      }
    }
    template: {
      containers: [
        {
          name: 'vidyalaya-api'
          image: 'mcr.microsoft.com/dotnet/aspnet:10.0'
          env: [
            {
              name: 'App__Role'
              value: 'api'
            }
          ]
          resources: {
            cpu: json('0.5')
            memory: '1.0Gi'
          }
        }
      ]
      scale: {
        minReplicas: 1
        maxReplicas: 3
      }
    }
  }
}

resource workerApp 'Microsoft.App/containerApps@2024-03-01' = {
  name: workerAppName
  location: location
  properties: {
    managedEnvironmentId: environment.id
    configuration: {
      ingress: null
    }
    template: {
      containers: [
        {
          name: 'vidyalaya-worker'
          image: 'mcr.microsoft.com/dotnet/aspnet:10.0'
          env: [
            {
              name: 'App__Role'
              value: 'worker'
            }
          ]
          resources: {
            cpu: json('0.5')
            memory: '1.0Gi'
          }
        }
      ]
      scale: {
        minReplicas: 1
        maxReplicas: 2
      }
    }
  }
}

output apiFqdn string = apiApp.properties.configuration.ingress.fqdn
