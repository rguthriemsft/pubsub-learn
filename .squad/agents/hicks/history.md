# Hicks — DevOps Engineer

## Project Context

- **Owner:** Richard Guthrie
- **Project:** Portal job processing system — C#/.NET 10, ASP.NET FastEndpoints, Azure Event Grid, Redis, Azure SQL
- **Stack:** C# 14, .NET 10, FastEndpoints, Azure Event Grid, Redis, Azure SQL, GitHub Spec Kit
- **Platform:** GitHub, GitHub Actions, Azure (Bicep deployments)
- **Created:** 2026-03-12

## Learnings

### 2026-03-12 — Onboarding Context

- **Split from Kane**: Hicks was created to take over DevOps/Cloud responsibilities that were overloading Kane. Kane retains Platform (Aspire, Docker, local dev). Hicks owns CI/CD, Azure deployment, dev tunnels, and integration test infrastructure.
- **Key gap**: Zero integration/E2E tests. This is the team's #1 technical debt, identified in two retros (March 8 and March 12). Building integration test infrastructure in CI is Hicks' first priority.
- **Dev tunnel knowledge**: Ephemeral tunnels (`devtunnel host -p 7071 --allow-anonymous`) are reliable. Pre-created tunnels frequently fail to forward traffic. Scripts in `scripts/devtunnel-*.sh`.
- **Current CI state**: No GitHub Actions workflows exist yet. Build/test is manual: `dotnet build` from root, `dotnet test --filter "FullyQualifiedName!~Integration"`.
- **Aspire in CI**: Unknown if Aspire can run in GitHub Actions. Needs research. Testcontainers.Redis is used for integration tests locally.
- **Azure target**: Bicep templates in `infra/`. Deployment target TBD.
