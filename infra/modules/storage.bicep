// ============================================================================
// Module: General-Purpose Storage Account
// Constitution §7.2 — Standard LRS (~$0.02/GB) authorized; cheapest redundancy
// Constitution §7.4 — Resource authorized by infrastructure spec (infra-001)
// Constitution §9.2 — Template references infrastructure specification
//
// Design: This is the application's general-purpose storage account for
// blob storage (file uploads, job artifacts, etc.). Separate from the
// Functions runtime storage account to maintain clean separation of concerns.
// HTTPS-only and TLS 1.2 enforced for security.
// ============================================================================

@description('Azure region for the Storage Account resource.')
param location string

@description('Environment name used in resource naming (e.g., dev, prod).')
param environmentName string

@description('Tags to apply to all resources in this module.')
param tags object

@description('Unique suffix derived from uniqueString(resourceGroup().id) for globally unique naming.')
param uniqueSuffix string

// Constitution §7.2 — Standard LRS authorized; cheapest redundancy option
// Storage account names: 3-24 chars, lowercase alphanumeric only.
// "stportal" (8) + uniqueString (13) = 21 chars — within 24-char limit.
resource storageAccount 'Microsoft.Storage/storageAccounts@2023-05-01' = {
  name: 'stportal${uniqueSuffix}'
  location: location
  tags: union(tags, {
    module: 'storage'
    environment: environmentName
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
    accessTier: 'Hot'
  }
}

@description('Resource ID of the Storage Account.')
output id string = storageAccount.id

@description('Name of the Storage Account.')
output name string = storageAccount.name

@description('Primary Blob endpoint URL for constructing blob URIs.')
output primaryBlobEndpoint string = storageAccount.properties.primaryEndpoints.blob
