param location string = resourceGroup().location

// Microsoft's sample image for now; later this becomes your billing-api image
param image string = 'mcr.microsoft.com/azuredocs/containerapps-helloworld:latest'
param port int = 80

// the shared space your containers run in (like an ECS cluster)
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

// your API (like an ECS service)
resource api 'Microsoft.App/containerApps@2025-01-01' = {
  name: 'app-billing'
  location: location
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    environmentId: env.id
    configuration: {
      ingress: {
        external: true
        targetPort: port
        allowInsecure: false
      }
    }
    template: {
      containers: [
        {
          name: 'billing-api'
          image: image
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

// lets your container app reach the database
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
