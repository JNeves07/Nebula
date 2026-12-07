@description('Base name for the resources. A unique suffix is appended to the Container Apps environment storage.')
param name string = 'nebula'

@description('Azure region. Azure for Students subscriptions commonly allow brazilsouth or eastus2.')
param location string = resourceGroup().location

@description('Container image to deploy. Use the GHCR image or replace with your own registry image.')
param image string = 'ghcr.io/jneves07/nebula:latest'

@description('Public port exposed by the container.')
param containerPort int = 8080

@minValue(1)
@description('Minimum replicas. Keep 1 to preserve the SQLite file on the mounted volume.')
param minReplicas int = 1

@minValue(1)
@description('Maximum replicas. Keep 1 while using SQLite.')
param maxReplicas int = 1

@secure()
@description('JWT HMAC key (32+ bytes). Generate with: python -c "import secrets; print(secrets.token_urlsafe(48))"')
param jwtKey string

@secure()
@description('Password for demo accounts when seed is enabled. Use a strong value or disable the seed.')
param seedDemoPassword string = 'disabled-no-seed'

@description('Enable Swagger UI at /swagger. Keep false in production.')
param swaggerEnabled bool = false

@description('Seed demo accounts on an empty database. Disable after the first successful boot.')
param seedEnabled bool = false

@description('Comma-separated CORS origins. Example: https://jneves07.github.io')
param corsAllowedOrigins string = 'https://jneves07.github.io'

@description('CPU cores per replica.')
param cpu string = '0.5'

@description('Memory per replica.')
param memory string = '1Gi'

var suffix = toLower(uniqueString(resourceGroup().id, name))
var storageAccountName = take('st${replace(name, '-', '')}${suffix}', 24)
var workspaceName = '${name}-logs'
var environmentName = '${name}-env'
var appName = '${name}-api'
var storageShareName = 'nebula-data'
var storageMountName = 'nebuladata'
var corsOrigins = empty(trim(corsAllowedOrigins))
  ? []
  : map(split(corsAllowedOrigins, ','), origin => trim(origin))

resource workspace 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {
  name: workspaceName
  location: location
  properties: {
    sku: {
      name: 'PerGB2018'
    }
    retentionInDays: 30
  }
}

resource storage 'Microsoft.Storage/storageAccounts@2023-05-01' = {
  name: storageAccountName
  location: location
  sku: {
    name: 'Standard_LRS'
  }
  kind: 'StorageV2'
  properties: {
    minimumTlsVersion: 'TLS1_2'
    allowBlobPublicAccess: false
    supportsHttpsTrafficOnly: true
  }
}

resource fileService 'Microsoft.Storage/storageAccounts/fileServices@2023-05-01' = {
  parent: storage
  name: 'default'
}

resource share 'Microsoft.Storage/storageAccounts/fileServices/shares@2023-05-01' = {
  parent: fileService
  name: storageShareName
  properties: {
    shareQuota: 5
  }
}

resource managedEnvironment 'Microsoft.App/managedEnvironments@2024-03-01' = {
  name: environmentName
  location: location
  properties: {
    appLogsConfiguration: {
      destination: 'log-analytics'
      logAnalyticsConfiguration: {
        customerId: workspace.properties.customerId
        sharedKey: workspace.listKeys().primarySharedKey
      }
    }
  }
}

resource envStorage 'Microsoft.App/managedEnvironments/storages@2024-03-01' = {
  parent: managedEnvironment
  name: storageMountName
  properties: {
    azureFile: {
      accountName: storage.name
      accountKey: storage.listKeys().keys[0].value
      shareName: share.name
      accessMode: 'ReadWrite'
    }
  }
}

resource app 'Microsoft.App/containerApps@2024-03-01' = {
  name: appName
  location: location
  properties: {
    managedEnvironmentId: managedEnvironment.id
    configuration: {
      ingress: {
        external: true
        targetPort: containerPort
        transport: 'auto'
        allowInsecure: false
      }
      secrets: [
        {
          name: 'jwt-key'
          value: jwtKey
        }
        {
          name: 'seed-demo-password'
          value: seedDemoPassword
        }
      ]
    }
    template: {
      containers: [
        {
          name: 'nebula-api'
          image: image
          resources: {
            cpu: json(cpu)
            memory: memory
          }
          env: [
            {
              name: 'ASPNETCORE_ENVIRONMENT'
              value: 'Production'
            }
            {
              name: 'ConnectionStrings__Default'
              value: 'Data Source=/data/nebula.db'
            }
            {
              name: 'Jwt__Issuer'
              value: 'Nebula'
            }
            {
              name: 'Jwt__Audience'
              value: 'Nebula'
            }
            {
              name: 'Jwt__Key'
              secretRef: 'jwt-key'
            }
            {
              name: 'Swagger__Enabled'
              value: string(swaggerEnabled)
            }
            {
              name: 'Seed__Enabled'
              value: string(seedEnabled)
            }
            {
              name: 'Seed__DemoPassword'
              secretRef: 'seed-demo-password'
            }
            {
              name: 'Security__RequireHttps'
              value: 'true'
            }
            {
              name: 'Security__TrustAllForwardedHeaders'
              value: 'true'
            }
            {
              name: 'Cors__AllowedOrigins__0'
              value: corsAllowedOrigins
            }
          ]
          volumeMounts: [
            {
              volumeName: 'data'
              mountPath: '/data'
            }
          ]
          probes: [
            {
              type: 'Startup'
              httpGet: {
                path: '/health'
                port: containerPort
                scheme: 'HTTP'
              }
              initialDelaySeconds: 5
              periodSeconds: 10
              failureThreshold: 30
            }
            {
              type: 'Liveness'
              httpGet: {
                path: '/health'
                port: containerPort
                scheme: 'HTTP'
              }
              periodSeconds: 30
            }
            {
              type: 'Readiness'
              httpGet: {
                path: '/health'
                port: containerPort
                scheme: 'HTTP'
              }
              periodSeconds: 10
            }
          ]
        }
      ]
      scale: {
        minReplicas: minReplicas
        maxReplicas: maxReplicas
      }
      volumes: [
        {
          name: 'data'
          storageType: 'AzureFile'
          storageName: envStorage.name
          // 0777 allows the non-root container user to write SQLite files on the Azure Files mount.
          // nobrl reduces SMB byte-range lock issues for SQLite.
          mountOptions: 'dir_mode=0777,file_mode=0777,nobrl'
        }
      ]
    }
  }
}

output appUrl string = 'https://${app.properties.configuration.ingress.fqdn}'
output healthUrl string = 'https://${app.properties.configuration.ingress.fqdn}/health'
output swaggerUrl string = 'https://${app.properties.configuration.ingress.fqdn}/swagger'
output storageAccount string = storage.name
output fileShare string = share.name
