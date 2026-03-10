// ============================================================================
// Module: User-Assigned Managed Identity
// Constitution §7.2 — Free tier; no cost for Managed Identity
// Constitution §7.4 — Resource authorized by infrastructure spec (infra-001)
// Constitution §9.2 — Template references infrastructure specification
// ============================================================================

@description('Azure region for the Managed Identity resource.')
param location string

@description('Environment name used in resource naming (e.g., dev, prod).')
param environmentName string

@description('Tags to apply to all resources in this module.')
param tags object

@description('Unique suffix derived from uniqueString(resourceGroup().id) for globally unique naming.')
param uniqueSuffix string

// Constitution §7.2 — Managed Identity is free; no SKU cost
resource managedIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: 'id-portaljobs-${uniqueSuffix}'
  location: location
  tags: union(tags, {
    module: 'identity'
    environment: environmentName
  })
}

@description('Resource ID of the User-Assigned Managed Identity.')
output id string = managedIdentity.id

@description('Principal (Object) ID of the Managed Identity for role assignments.')
output principalId string = managedIdentity.properties.principalId

@description('Client (Application) ID of the Managed Identity for app configuration.')
output clientId string = managedIdentity.properties.clientId
