param location string = resourceGroup().location

param image string
param port int = 8080

resource env 'Microsoft.App/managedEnvironments@2025-01-01' = {
  name: 'env-billing'
  location: location
  properties: {
    workloadProfiles: [
      {
        name: 'Consumption'
        workloadProfileType: 'Consumption'
      }
    ]
  }
}

resource api 'Microsoft.App/containerApps@2025-01-01' = {
  name: 'app-billing'
  location: location
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: {
      '${apiIdentity.id}': {}
    }
  }
  properties: {
    environmentId: env.id
    configuration: {
      ingress: {
        external: true
        targetPort: port
        allowInsecure: false
      }
      // fetch the secrets from Key Vault
      secrets: [
        {
          name: 'api-key'
          keyVaultUrl: apiKeySecret.properties.secretUri
          identity: apiIdentity.id
        }
        {
          name: 'billing-db'
          keyVaultUrl: dbSecret.properties.secretUri
          identity: apiIdentity.id
        }
      ]
    }
    template: {
      containers: [
        {
          name: 'billing-api'
          image: image
          env: [
            {
              name: 'ASPNETCORE_ENVIRONMENT'
              value: 'Production'
            }
            {
              name: 'ASPNETCORE_FORWARDEDHEADERS_ENABLED'
              value: 'true'
            }
            {
              name: 'Swagger__Enabled'
              value: 'true'
            }
            {
              name: 'ApiKey__Key'
              secretRef: 'api-key'
            }
            {
              name: 'ConnectionStrings__Billing'
              secretRef: 'billing-db'
            }
            {
              name: 'APPLICATIONINSIGHTS_CONNECTION_STRING'
              value: appInsights.properties.ConnectionString
            }
          ]
          resources: {
            cpu: json('0.25')
            memory: '0.5Gi'
          }
        }
      ]
      scale: {
        minReplicas: 0
        maxReplicas: 1
      }
    }
  }
  // the vault access must exist before the app starts
  dependsOn: [
    apiCanReadSecrets
  ]
}

output apiUrl string = 'https://${api.properties.configuration.ingress.fqdn}'

param sqlAdminLogin string = 'billingadmin'

@secure()
param sqlAdminPassword string

var suffix = uniqueString(resourceGroup().id)

// the server: login and network rules
resource sqlServer 'Microsoft.Sql/servers@2023-08-01' = {
  name: 'sql-billing-${suffix}'
  location: location
  properties: {
    administratorLogin: sqlAdminLogin
    administratorLoginPassword: sqlAdminPassword
    minimalTlsVersion: '1.2'
  }
}

// the database
resource billingDb 'Microsoft.Sql/servers/databases@2023-08-01' = {
  parent: sqlServer
  name: 'Billing'
  location: location
  sku: {
    name: 'GP_S_Gen5_2'
    tier: 'GeneralPurpose'
  }
  properties: {
    useFreeLimit: true
    freeLimitExhaustionBehavior: 'AutoPause'
  }
}

// lets  container app reach the database
resource allowAzure 'Microsoft.Sql/servers/firewallRules@2023-08-01' = {
  parent: sqlServer
  name: 'AllowAzureServices'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

output sqlServerName string = sqlServer.properties.fullyQualifiedDomainName

@secure()
param apiKey string

// the vault
resource vault 'Microsoft.KeyVault/vaults@2023-07-01' = {
  name: 'kv-billing-${suffix}'
  location: location
  properties: {
    tenantId: tenant().tenantId
    sku: {
      family: 'A'
      name: 'standard'
    }
    enableRbacAuthorization: true
    softDeleteRetentionInDays: 7
  }
}

// secret 1: the key callers send in X-Api-Key
resource apiKeySecret 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = {
  parent: vault
  name: 'ApiKey'
  properties: {
    value: apiKey
  }
}

// secret 2: how the API logs in to the database
resource dbSecret 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = {
  parent: vault
  name: 'BillingDb'
  properties: {
    value: 'Server=tcp:${sqlServer.properties.fullyQualifiedDomainName},1433;Database=${billingDb.name};User ID=${sqlAdminLogin};Password=${sqlAdminPassword};Encrypt=True;Connect Timeout=60'
  }
}

// an Azure login for the API
resource apiIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: 'id-billing'
  location: location
}

// Azure's built-in "Key Vault Secrets User" role: read secrets, nothing else
var secretsUserRole = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', '4633458b-17de-408a-b874-0445c86b69e6')

// gives that login read access to this vault only
resource apiCanReadSecrets 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(vault.id, apiIdentity.id, secretsUserRole)
  scope: vault
  properties: {
    roleDefinitionId: secretsUserRole
    principalId: apiIdentity.properties.principalId
    principalType: 'ServicePrincipal'
  }
}

// where the telemetry is stored
resource logs 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {
  name: 'log-billing'
  location: location
  properties: {
    sku: {
      name: 'PerGB2018'
    }
    retentionInDays: 30
    workspaceCapping: {
      dailyQuotaGb: json('0.1')
    }
  }
}

// the monitoring views on top of that store
resource appInsights 'Microsoft.Insights/components@2020-02-02' = {
  name: 'appi-billing'
  location: location
  kind: 'web'
  properties: {
    Application_Type: 'web'
    WorkspaceResourceId: logs.id
  }
}
