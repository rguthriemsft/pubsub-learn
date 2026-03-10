// ============================================================================
// Module: App Service Plan + Web App (File Operations API)
// Constitution §7.2 — B1 Basic (~$13/mo) authorized; minimum for always-on API
// Constitution §7.4 — Resource authorized by infrastructure spec (infra-001)
// Constitution §9.2 — Template references infrastructure specification
//
// Design: B1 is the minimum SKU that supports always-on, which is required
// for a production-like API to avoid cold start delays. The app runs on
// Linux with .NET 10 runtime. User-assigned managed identity is configured
// for Entra-based auth to SQL, Redis, Event Grid, and Storage.
// ============================================================================

@description('Azure region for the App Service resources.')
param location string

@description('Environment name used in resource naming (e.g., dev, prod).')
param environmentName string

@description('Tags to apply to all resources in this module.')
param tags object

@description('Unique suffix derived from uniqueString(resourceGroup().id) for globally unique naming.')
param uniqueSuffix string

@description('Resource ID of the User-Assigned Managed Identity to attach to the Web App.')
param managedIdentityId string

@description('Client ID of the User-Assigned Managed Identity for AZURE_CLIENT_ID app setting.')
param managedIdentityClientId string

// Constitution §7.2 — B1 Basic authorized; minimum SKU for always-on API
resource appServicePlan 'Microsoft.Web/serverfarms@2024-04-01' = {
  name: 'plan-portaljobs-${uniqueSuffix}'
  location: location
  tags: union(tags, {
    module: 'appservice'
    environment: environmentName
  })
  kind: 'linux'
  sku: {
    name: 'B1'
    tier: 'Basic'
    size: 'B1'
    capacity: 1
  }
  properties: {
    reserved: true // Required for Linux
  }
}

resource webApp 'Microsoft.Web/sites@2024-04-01' = {
  name: 'app-portaljobs-${uniqueSuffix}'
  location: location
  tags: union(tags, {
    module: 'appservice'
    environment: environmentName
  })
  kind: 'app,linux'
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: {
      '${managedIdentityId}': {}
    }
  }
  properties: {
    serverFarmId: appServicePlan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|10.0'
      alwaysOn: true
      minTlsVersion: '1.2'
      ftpsState: 'Disabled'
      http20Enabled: true
      appSettings: [
        {
          // Managed Identity client ID for DefaultAzureCredential
          name: 'AZURE_CLIENT_ID'
          value: managedIdentityClientId
        }
      ]
    }
  }
}

@description('Resource ID of the Web App.')
output id string = webApp.id

@description('Default hostname of the Web App (e.g., app-portaljobs-xxx.azurewebsites.net).')
output defaultHostName string = webApp.properties.defaultHostName

@description('Name of the Web App resource for downstream app settings configuration.')
output name string = webApp.name

@description('Name of the App Service Plan resource.')
output appServicePlanName string = appServicePlan.name
