// ============================================================================
// Parameter File: Production Environment
// Constitution §9.2 — Parameters derived from infrastructure specification
//
// Usage:
//   az deployment group create \
//     --resource-group rg-portaljobs-prod \
//     --template-file infra/main.bicep \
//     --parameters infra/parameters/prod.bicepparam
//
// IMPORTANT: sqlAdminPassword MUST be overridden via CI/CD pipeline secret.
// Do NOT commit real credentials to source control.
// ============================================================================

using '../main.bicep'

param environmentName = 'prod'
param location = 'eastus2'
param sqlAdminLogin = 'sqladmin'
// NOTE: In CI/CD, override sqlAdminPassword via pipeline secret:
//   --parameters sqlAdminPassword=$(PROD_SQL_PASSWORD)
// Deliberately left without a default — deployment will fail if not provided.
param sqlAdminPassword = ''
