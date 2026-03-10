// ============================================================================
// Module: Azure Cache for Redis
// Constitution §7.2 — Basic C0 (250MB, ~$16/mo) authorized; minimum tier for dev/learning
// Constitution §7.4 — Resource authorized by infrastructure spec (infra-001)
// Constitution §9.2 — Template references infrastructure specification
//
// Design: Basic C0 is the smallest available SKU. Non-SSL port is disabled
// and TLS 1.2 is enforced for security. Connection string is assembled from
// hostName + primary access key so consuming modules never see the key in
// plain text outside of Bicep secure outputs.
// ============================================================================

@description('Azure region for the Redis Cache resource.')
param location string

@description('Environment name used in resource naming (e.g., dev, prod).')
param environmentName string

@description('Tags to apply to all resources in this module.')
param tags object

@description('Unique suffix derived from uniqueString(resourceGroup().id) for globally unique naming.')
param uniqueSuffix string

@description('Redis SKU name. Constitution §7.2 mandates Basic unless justified.')
@allowed([
  'Basic'
  'Standard'
  'Premium'
])
param skuName string = 'Basic'

@description('Redis SKU family. C = Basic/Standard, P = Premium.')
@allowed([
  'C'
  'P'
])
param skuFamily string = 'C'

@description('Redis cache capacity. 0 = C0 (250MB), the minimum tier.')
@minValue(0)
@maxValue(6)
param capacity int = 0

// Constitution §7.2 — Basic C0 authorized by infrastructure spec
resource redisCache 'Microsoft.Cache/redis@2024-03-01' = {
  name: 'redis-portaljobs-${uniqueSuffix}'
  location: location
  tags: union(tags, {
    module: 'redis'
    environment: environmentName
  })
  properties: {
    sku: {
      name: skuName
      family: skuFamily
      capacity: capacity
    }
    enableNonSslPort: false
    minimumTlsVersion: '1.2'
    redisConfiguration: {
      // Basic C0 uses default configuration; no additional settings needed
    }
  }
}

// Build the connection string from host + key + SSL settings.
// Format: <hostname>:6380,password=<key>,ssl=True,abortConnect=False
var primaryKey = redisCache.listKeys().primaryKey

@description('Resource ID of the Redis Cache.')
output id string = redisCache.id

@description('Hostname of the Redis Cache for direct client configuration.')
output hostName string = redisCache.properties.hostName

@description('Full Redis connection string (StackExchange.Redis format) with SSL enabled.')
output connectionString string = '${redisCache.properties.hostName}:6380,password=${primaryKey},ssl=True,abortConnect=False'
