# Feature Specification: Infrastructure as Code

**Feature ID:** infra-001
**Status:** Draft
**Author:** Kane (Infrastructure Specialist)
**Constitution Reference:** §7 (Azure Cost Discipline), §8 (Repository Structure)

## Overview

Provision all Azure resources required by the Portal Job System using Bicep modules. The infrastructure follows the constitution's cost discipline mandate: consumption/serverless SKUs for all resources, Managed Identity for authentication, and environment-parameterized deployments.

## Scope

### In Scope

- Bicep module library for each Azure resource
- Main orchestration template with module composition
- Environment parameter files (dev, prod)
- GitHub Actions CI/CD pipeline for build, test, and deploy
- Managed Identity for inter-service authentication
- Resource naming conventions with uniqueString()

### Out of Scope

- Custom domain and SSL certificate provisioning
- Azure Front Door / CDN configuration
- Monitoring alert rules (deferred to observability feature)
- Disaster recovery and geo-replication
- Network security groups and VNet integration (deferred to security hardening)

## Architecture

### Resource Topology

```
Resource Group: rg-portaljobs-{env}
├── Event Grid Topic: evgt-portaljobs-{unique}
├── Redis Cache: redis-portaljobs-{unique} (Basic C0)
├── SQL Server: sql-portaljobs-{unique} (Serverless)
│   └── Database: sqldb-portaljobs
├── App Service Plan: plan-portaljobs-{unique} (B1)
│   └── App Service: app-portaljobs-{unique} (File Operations API)
├── Function App: func-portaljobs-{unique} (Consumption)
│   └── Storage Account: stfunc{unique} (required by Functions)
├── Storage Account: st-portaljobs-{unique} (Standard LRS)
├── Static Web App: swa-portaljobs-{unique} (Portal UI)
└── User-Assigned Managed Identity: id-portaljobs-{unique}
```

### SKU Justification (Constitution §7)

| Resource | SKU | Monthly Est. | Rationale |
|----------|-----|-------------|-----------|
| Event Grid | Custom Topic | ~$0.60/M events | Pay-per-event, no idle cost |
| Redis Cache | Basic C0 (250MB) | ~$16 | Minimum tier for dev/learning |
| SQL Database | Serverless (Gen5, 1 vCore) | ~$5-15 | Auto-pause after 1hr idle |
| App Service | B1 (Basic) | ~$13 | Minimum for always-on API |
| Functions | Consumption | ~$0 (free tier) | 1M free executions/month |
| Storage | Standard LRS | ~$0.02/GB | Cheapest redundancy |
| Static Web App | Free | $0 | Free tier for SPA hosting |
| Managed Identity | Free | $0 | No cost for identity |

**Estimated monthly cost (dev):** ~$35-45

### Module Structure

```
infra/
├── main.bicep                 # Orchestration — composes all modules
├── main.bicepparam            # Default parameters
├── parameters/
│   ├── dev.bicepparam         # Dev environment overrides
│   └── prod.bicepparam        # Prod environment overrides
└── modules/
    ├── eventgrid.bicep        # Event Grid Custom Topic
    ├── redis.bicep            # Azure Cache for Redis
    ├── sql.bicep              # SQL Server + Database
    ├── appservice.bicep       # App Service Plan + Web App
    ├── functions.bicep        # Function App + Storage
    ├── storage.bicep          # General-purpose Storage Account
    ├── staticwebapp.bicep     # Static Web App for Portal (PLANNED, not yet implemented)
    └── identity.bicep         # User-Assigned Managed Identity
```

> **Note**: The `staticwebapp.bicep` module is planned for future implementation but has been deferred. The Portal UI is currently developed and tested locally via Aspire orchestration. Static Web App deployment will be added in a later sprint when production hosting requirements are defined.

## Parameter Contracts

### Required Parameters

| Parameter | Type | Description |
|-----------|------|-------------|
| `environmentName` | string | Environment identifier (dev, prod) |
| `location` | string | Azure region (default: resource group location) |
| `sqlAdminLogin` | string | SQL Server admin username |
| `sqlAdminPassword` | securestring | SQL Server admin password |

### Optional Parameters

| Parameter | Type | Default | Description |
|-----------|------|---------|-------------|
| `redisSku` | string | 'Basic' | Redis SKU family |
| `redisCapacity` | int | 0 | Redis cache size (C0) |
| `sqlAutoPauseDelay` | int | 60 | SQL auto-pause minutes |
| `appServiceSkuName` | string | 'B1' | App Service plan SKU |
| `tags` | object | {} | Resource tags |

## Module Contracts

### Each Module MUST

1. Accept `location` and `tags` parameters
2. Use `@description` decorators on all parameters
3. Output the resource ID and any connection information needed by dependents
4. Use `uniqueString(resourceGroup().id)` for globally unique names
5. Follow naming convention: `{prefix}-portaljobs-{uniqueSuffix}`

### Each Module MUST NOT

1. Hardcode secrets or connection strings
2. Use deprecated API versions
3. Include SKUs above the constitution's cost discipline mandate
4. Create resources without proper tagging

## CI/CD Pipeline

### GitHub Actions Workflow

```yaml
Triggers: push to main, pull_request
Jobs:
  1. build-and-test: dotnet build, dotnet test (non-integration)
  2. portal-build: npm ci, npm test, npm run build
  3. bicep-validate: az bicep build, what-if (on PR only)
  4. deploy-dev: deploy to dev environment (on push to main)
```

### Deployment Strategy

- **Pull Requests:** Validate Bicep (build + what-if), run all tests
- **Push to main:** Deploy to dev environment automatically
- **Manual trigger:** Deploy to prod with approval gate

## Security Requirements

1. SQL Server MUST use Managed Identity for app authentication (no connection string passwords in app config)
2. Event Grid MUST use Managed Identity for publishing (no access keys)
3. Redis connection string MUST be stored in App Service configuration (from Bicep output)
4. All secrets MUST flow through Bicep outputs → App Settings, never hardcoded

## Testing

1. `az bicep build` — syntax validation for all modules
2. `az deployment group what-if` — dry-run validation
3. Manual deployment to dev resource group for integration verification

## Governance

- Constitution §7 mandates consumption/serverless SKUs
- Constitution §8 defines repository structure (infra/ directory)
- All infrastructure changes require spec update first
