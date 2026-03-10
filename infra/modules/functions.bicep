// ============================================================================
// Module: Function App (Consumption) + Dedicated Storage Account
// Constitution §7.2 — Consumption Plan Y1 (~$0 free tier) authorized
// Constitution §7.4 — Resource authorized by infrastructure spec (infra-001)
// Constitution §9.2 — Template references infrastructure specification
//
// Design: Azure Functions on Consumption plan (Y1) provides 1M free
// executions/month — ideal for event-driven workers. A dedicated Storage
// Account is required by the Functions runtime (AzureWebJobsStorage).
// The Function App uses .NET 10 isolated worker model as mandated by
// constitution §6.5. User-assigned managed identity enables Entra-based
// auth to downstream services.
// ============================================================================

@description('Azure region for the Function App resources.')
param location string

@description('Environment name used in resource naming (e.g., dev, prod).')
param environmentName string

@description('Tags to apply to all resources in this module.')
param tags object

@description('Unique suffix derived from uniqueString(resourceGroup().id) for globally unique naming.')
param uniqueSuffix string

@description('Resource ID of the User-Assigned Managed Identity to attach to the Function App.')
param managedIdentityId string

@description('Client ID of the User-Assigned Managed Identity for AZURE_CLIENT_ID app setting.')
param managedIdentityClientId string

// Dedicated Storage Account for Functions runtime (AzureWebJobsStorage).
// Constitution §7.2 — Standard LRS authorized; cheapest redundancy
// Storage account names must be 3-24 chars, lowercase alphanumeric only.
resource functionStorage 'Microsoft.Storage/storageAccounts@2023-05-01' = {
  name: 'stfunc${uniqueSuffix}'
  location: location
  tags: union(tags, {
    module: 'functions'
    environment: environmentName
    purpose: 'functions-runtime'
  })
  kind: 'StorageV2'
  sku: {
    name: 'Standard_LRS'
  }
  properties: {
    supportsHttpsTrafficOnly: true
    minimumTlsVersion: 'TLS1_2'
    allowBlobPublicAccess: false
    defaultToOAuthAuthentication: true
  }
}

// Consumption plan (Y1) for serverless event processing.
// Constitution §7.2 — Consumption Plan authorized; no idle cost
resource functionPlan 'Microsoft.Web/serverfarms@2024-04-01' = {
  name: 'plan-func-portaljobs-${uniqueSuffix}'
  location: location
  tags: union(tags, {
    module: 'functions'
    environment: environmentName
  })
  kind: 'functionapp'
  sku: {
    name: 'Y1'
    tier: 'Dynamic'
    size: 'Y1'
    family: 'Y'
    capacity: 0
  }
  properties: {
    reserved: true // Required for Linux
  }
}

resource functionApp 'Microsoft.Web/sites@2024-04-01' = {
  name: 'func-portaljobs-${uniqueSuffix}'
  location: location
  tags: union(tags, {
    module: 'functions'
    environment: environmentName
  })
  kind: 'functionapp,linux'
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: {
      '${managedIdentityId}': {}
    }
  }
  properties: {
    serverFarmId: functionPlan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'DOTNET-ISOLATED|10.0'
      minTlsVersion: '1.2'
      ftpsState: 'Disabled'
      http20Enabled: true
      appSettings: [
        {
          name: 'AzureWebJobsStorage'
          value: 'DefaultEndpointsProtocol=https;AccountName=${functionStorage.name};EndpointSuffix=${environment().suffixes.storage};AccountKey=${functionStorage.listKeys().keys[0].value}'
        }
        {
          name: 'WEBSITE_CONTENTAZUREFILECONNECTIONSTRING'
          value: 'DefaultEndpointsProtocol=https;AccountName=${functionStorage.name};EndpointSuffix=${environment().suffixes.storage};AccountKey=${functionStorage.listKeys().keys[0].value}'
        }
        {
          name: 'WEBSITE_CONTENTSHARE'
          value: 'func-portaljobs-${uniqueSuffix}'
        }
        {
          // .NET 10 isolated worker runtime
          name: 'FUNCTIONS_WORKER_RUNTIME'
          value: 'dotnet-isolated'
        }
        {
          name: 'FUNCTIONS_EXTENSION_VERSION'
          value: '~4'
        }
        {
          // Managed Identity client ID for DefaultAzureCredential
          name: 'AZURE_CLIENT_ID'
          value: managedIdentityClientId
        }
      ]
    }
  }
}

@description('Resource ID of the Function App.')
output functionAppId string = functionApp.id

@description('Default hostname of the Function App for webhook subscription endpoints.')
output functionAppDefaultHostName string = functionApp.properties.defaultHostName

@description('Name of the Function App resource.')
output functionAppName string = functionApp.name

@description('Resource ID of the dedicated Functions Storage Account.')
output storageAccountId string = functionStorage.id

@description('Connection string for the Functions runtime storage account (for main.bicep wiring).')
#disable-next-line outputs-should-not-contain-secrets // Key must flow to app settings; no Key Vault in dev topology
output storageAccountConnectionString string = 'DefaultEndpointsProtocol=https;AccountName=${functionStorage.name};EndpointSuffix=${environment().suffixes.storage};AccountKey=${functionStorage.listKeys().keys[0].value}'
