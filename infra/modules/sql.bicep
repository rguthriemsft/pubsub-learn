// ============================================================================
// Module: Azure SQL Server + Serverless Database
// Constitution §7.2 — Serverless Gen5 (~$5-15/mo with auto-pause) authorized
// Constitution §7.4 — Resource authorized by infrastructure spec (infra-001)
// Constitution §9.2 — Template references infrastructure specification
//
// Design: SQL Server uses Entra-only auth in Azure (Managed Identity) with
// SQL auth as fallback for local dev containers. The database is Serverless
// tier with auto-pause to minimize idle costs. GeneralPurpose Gen5 with
// 1 vCore min/max is the cheapest serverless configuration.
// AllowAllAzureIPs firewall rule (0.0.0.0) permits Azure service access.
// ============================================================================

@description('Azure region for the SQL Server and database.')
param location string

@description('Environment name used in resource naming (e.g., dev, prod).')
param environmentName string

@description('Tags to apply to all resources in this module.')
param tags object

@description('Unique suffix derived from uniqueString(resourceGroup().id) for globally unique naming.')
param uniqueSuffix string

@description('SQL Server administrator login username. Used for SQL auth fallback.')
@secure()
param administratorLogin string

@description('SQL Server administrator login password. Must be overridden in CI/CD pipeline.')
@secure()
param administratorLoginPassword string

@description('Minutes of idle time before the serverless database auto-pauses. -1 to disable.')
param autoPauseDelay int = 60

@description('Principal ID of the Managed Identity to configure as Entra admin.')
param managedIdentityPrincipalId string

@description('Display name for the Entra admin login (typically the Managed Identity name).')
param entraAdminLoginName string = 'id-portaljobs-admin'

// Constitution §7.2 — SQL Server (Serverless) authorized
resource sqlServer 'Microsoft.Sql/servers@2023-08-01-preview' = {
  name: 'sql-portaljobs-${uniqueSuffix}'
  location: location
  tags: union(tags, {
    module: 'sql'
    environment: environmentName
  })
  properties: {
    // SQL auth retained as fallback for local dev containers (constitution §7.6.2)
    administratorLogin: administratorLogin
    administratorLoginPassword: administratorLoginPassword
    minimalTlsVersion: '1.2'
    version: '12.0'
    publicNetworkAccess: 'Enabled'
  }
}

// Entra-only admin — Managed Identity is the primary auth mechanism in Azure
resource sqlServerAadAdmin 'Microsoft.Sql/servers/administrators@2023-08-01-preview' = {
  parent: sqlServer
  name: 'ActiveDirectory'
  properties: {
    administratorType: 'ActiveDirectory'
    login: entraAdminLoginName
    sid: managedIdentityPrincipalId
    tenantId: tenant().tenantId
  }
}

// Constitution §7.2 — Serverless (auto-pause) authorized; cheapest for intermittent workloads
resource sqlDatabase 'Microsoft.Sql/servers/databases@2023-08-01-preview' = {
  parent: sqlServer
  name: 'sqldb-portaljobs'
  location: location
  tags: union(tags, {
    module: 'sql'
    environment: environmentName
  })
  sku: {
    name: 'GP_S_Gen5' // GeneralPurpose Serverless Gen5
    tier: 'GeneralPurpose'
    family: 'Gen5'
    capacity: 1 // 1 vCore max
  }
  properties: {
    collation: 'SQL_Latin1_General_CP1_CI_AS'
    maxSizeBytes: 34359738368 // 32 GB — minimum for serverless
    autoPauseDelay: autoPauseDelay
    minCapacity: json('0.5') // 0.5 vCore minimum to reduce cost
    requestedBackupStorageRedundancy: 'Local' // LRS backup — cheapest option
    zoneRedundant: false
  }
}

// Allow all Azure services to access the SQL Server.
// Required for App Service and Function App connectivity.
resource firewallRuleAllowAzure 'Microsoft.Sql/servers/firewallRules@2023-08-01-preview' = {
  parent: sqlServer
  name: 'AllowAllAzureIPs'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

@description('Resource ID of the SQL Server.')
output serverId string = sqlServer.id

@description('Fully qualified domain name of the SQL Server.')
output serverFqdn string = sqlServer.properties.fullyQualifiedDomainName

@description('Name of the SQL Database.')
output databaseName string = sqlDatabase.name
