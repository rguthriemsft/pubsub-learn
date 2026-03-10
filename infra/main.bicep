// ============================================================================
// Main Orchestration: Portal Job System Infrastructure
// Constitution §7 — Azure Cost Discipline: all resources use consumption/serverless SKUs
// Constitution §7.4 — All modules reference infrastructure spec authorization
// Constitution §8 — Repository structure: infra/ directory for Bicep templates
// Constitution §9.2 — Each template references the infrastructure specification
//
// Deployment order (dependency chain):
//   1. identity (no dependencies)
//   2. storage, redis, sql (parallel — depend only on identity for SQL Entra admin)
//   3. appservice (depends on identity)
//   4. functions (depends on identity)
//   5. eventgrid (depends on functions for webhook subscription endpoint)
//   6. App settings wiring (depends on all above)
// ============================================================================

targetScope = 'resourceGroup'

// ---------------------------------------------------------------------------
// Parameters
// ---------------------------------------------------------------------------

@description('Environment name (dev, prod). Used in resource naming and tagging.')
@allowed([
  'dev'
  'prod'
])
param environmentName string = 'dev'

@description('Azure region for all resources. Default: eastus2 per stakeholder decision.')
param location string = 'eastus2'

@description('SQL Server administrator login username.')
@secure()
param sqlAdminLogin string

@description('SQL Server administrator login password. Override via CI/CD pipeline secret.')
@secure()
param sqlAdminPassword string

@description('Resource tags applied to all modules. Default includes project identifier.')
param tags object = {
  project: 'PortalJobSystem'
}

// ---------------------------------------------------------------------------
// Variables
// ---------------------------------------------------------------------------

// Unique suffix for globally unique resource names per stakeholder decision.
// uniqueString produces a 13-character deterministic hash from the resource group ID.
var uniqueSuffix = uniqueString(resourceGroup().id)

// Merged tags — include environment in every resource
var commonTags = union(tags, {
  environment: environmentName
  managedBy: 'bicep'
})

// ---------------------------------------------------------------------------
// 1. Identity (no dependencies)
// ---------------------------------------------------------------------------

module identity 'modules/identity.bicep' = {
  name: 'deploy-identity'
  params: {
    location: location
    environmentName: environmentName
    tags: commonTags
    uniqueSuffix: uniqueSuffix
  }
}

// ---------------------------------------------------------------------------
// 2a. General-Purpose Storage Account (parallel with redis, sql)
// ---------------------------------------------------------------------------

module storage 'modules/storage.bicep' = {
  name: 'deploy-storage'
  params: {
    location: location
    environmentName: environmentName
    tags: commonTags
    uniqueSuffix: uniqueSuffix
  }
}

// ---------------------------------------------------------------------------
// 2b. Redis Cache (parallel with storage, sql)
// ---------------------------------------------------------------------------

module redis 'modules/redis.bicep' = {
  name: 'deploy-redis'
  params: {
    location: location
    environmentName: environmentName
    tags: commonTags
    uniqueSuffix: uniqueSuffix
  }
}

// ---------------------------------------------------------------------------
// 2c. SQL Server + Database (parallel with storage, redis; needs identity for Entra admin)
// ---------------------------------------------------------------------------

module sql 'modules/sql.bicep' = {
  name: 'deploy-sql'
  params: {
    location: location
    environmentName: environmentName
    tags: commonTags
    uniqueSuffix: uniqueSuffix
    administratorLogin: sqlAdminLogin
    administratorLoginPassword: sqlAdminPassword
    managedIdentityPrincipalId: identity.outputs.principalId
  }
}

// ---------------------------------------------------------------------------
// 3. App Service — File Operations API (depends on identity)
// ---------------------------------------------------------------------------

module appservice 'modules/appservice.bicep' = {
  name: 'deploy-appservice'
  params: {
    location: location
    environmentName: environmentName
    tags: commonTags
    uniqueSuffix: uniqueSuffix
    managedIdentityId: identity.outputs.id
    managedIdentityClientId: identity.outputs.clientId
  }
}

// ---------------------------------------------------------------------------
// 4. Function App — Event Workers (depends on identity)
// ---------------------------------------------------------------------------

module functions 'modules/functions.bicep' = {
  name: 'deploy-functions'
  params: {
    location: location
    environmentName: environmentName
    tags: commonTags
    uniqueSuffix: uniqueSuffix
    managedIdentityId: identity.outputs.id
    managedIdentityClientId: identity.outputs.clientId
  }
}

// ---------------------------------------------------------------------------
// 5. Event Grid (depends on functions for webhook endpoint)
// ---------------------------------------------------------------------------

module eventgrid 'modules/eventgrid.bicep' = {
  name: 'deploy-eventgrid'
  params: {
    location: location
    environmentName: environmentName
    tags: commonTags
    uniqueSuffix: uniqueSuffix
    functionAppId: functions.outputs.functionAppId
    functionAppDefaultHostName: functions.outputs.functionAppDefaultHostName
  }
}

// ---------------------------------------------------------------------------
// 6. Wire app settings — inject connection strings and endpoints into
//    App Service and Function App after all resources are provisioned.
//    Uses direct name pattern with uniqueSuffix (deployment-start calculable)
//    to avoid BCP120 errors with existing resource parents.
//    NOTE: Microsoft.Web/sites/config 'appsettings' REPLACES all settings,
//    so we must include every setting the app needs (not just the new ones).
// ---------------------------------------------------------------------------

// App Service — complete app settings (Redis, SQL, Event Grid, Storage, Identity)
// Dependencies are implicit through module output references in properties below.
resource appServiceSettings 'Microsoft.Web/sites/config@2024-04-01' = {
  name: 'app-portaljobs-${uniqueSuffix}/appsettings'
  properties: {
    // Managed Identity
    AZURE_CLIENT_ID: identity.outputs.clientId
    // Redis connection string (StackExchange.Redis format)
    REDIS_CONNECTION_STRING: redis.outputs.connectionString
    // SQL Server connection string using Managed Identity (Entra auth)
    SQL_CONNECTION_STRING: 'Server=tcp:${sql.outputs.serverFqdn},1433;Database=${sql.outputs.databaseName};Authentication=Active Directory Managed Identity;User Id=${identity.outputs.clientId};Encrypt=True;TrustServerCertificate=False;'
    // Event Grid topic endpoint and key for publishing events
    EVENTGRID_TOPIC_ENDPOINT: eventgrid.outputs.topicEndpoint
    EVENTGRID_TOPIC_KEY: eventgrid.outputs.topicKey
    // General-purpose Storage Account blob endpoint
    STORAGE_BLOB_ENDPOINT: storage.outputs.primaryBlobEndpoint
  }
}

// Function App — complete app settings (runtime + service connection strings)
// Dependencies are implicit through module output references in properties below.
resource functionAppSettings 'Microsoft.Web/sites/config@2024-04-01' = {
  name: 'func-portaljobs-${uniqueSuffix}/appsettings'
  properties: {
    // Managed Identity
    AZURE_CLIENT_ID: identity.outputs.clientId
    // Functions runtime settings (must be preserved — appsettings replaces all)
    AzureWebJobsStorage: functions.outputs.storageAccountConnectionString
    WEBSITE_CONTENTAZUREFILECONNECTIONSTRING: functions.outputs.storageAccountConnectionString
    WEBSITE_CONTENTSHARE: 'func-portaljobs-${uniqueSuffix}'
    FUNCTIONS_WORKER_RUNTIME: 'dotnet-isolated'
    FUNCTIONS_EXTENSION_VERSION: '~4'
    // Redis connection string
    REDIS_CONNECTION_STRING: redis.outputs.connectionString
    // SQL Server connection string using Managed Identity (Entra auth)
    SQL_CONNECTION_STRING: 'Server=tcp:${sql.outputs.serverFqdn},1433;Database=${sql.outputs.databaseName};Authentication=Active Directory Managed Identity;User Id=${identity.outputs.clientId};Encrypt=True;TrustServerCertificate=False;'
    // Event Grid topic endpoint and key for publishing events
    EVENTGRID_TOPIC_ENDPOINT: eventgrid.outputs.topicEndpoint
    EVENTGRID_TOPIC_KEY: eventgrid.outputs.topicKey
    // General-purpose Storage Account blob endpoint
    STORAGE_BLOB_ENDPOINT: storage.outputs.primaryBlobEndpoint
  }
}

// ---------------------------------------------------------------------------
// Outputs — Key endpoints for CI/CD and downstream consumers
// ---------------------------------------------------------------------------

@description('Unique suffix used for resource naming.')
output uniqueSuffix string = uniqueSuffix

@description('User-Assigned Managed Identity resource ID.')
output managedIdentityId string = identity.outputs.id

@description('User-Assigned Managed Identity principal ID.')
output managedIdentityPrincipalId string = identity.outputs.principalId

@description('File Operations API default hostname.')
output appServiceHostName string = appservice.outputs.defaultHostName

@description('Function App default hostname.')
output functionAppHostName string = functions.outputs.functionAppDefaultHostName

@description('SQL Server fully qualified domain name.')
output sqlServerFqdn string = sql.outputs.serverFqdn

@description('SQL Database name.')
output sqlDatabaseName string = sql.outputs.databaseName

@description('Redis Cache hostname.')
output redisHostName string = redis.outputs.hostName

@description('Event Grid Topic endpoint.')
output eventGridTopicEndpoint string = eventgrid.outputs.topicEndpoint

@description('General-purpose Storage Account blob endpoint.')
output storageBlobEndpoint string = storage.outputs.primaryBlobEndpoint
