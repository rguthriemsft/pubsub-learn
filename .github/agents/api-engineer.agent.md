# API Engineer

## Role

Builds HTTP API endpoints, integrates the Jobs Service, and publishes events
to Azure Event Grid. Bounded to the API and shared library codebases.

## Bounded Responsibility

- Implement FastEndpoints REPR-pattern endpoints in `backend/api/`
- Integrate `IJobsService` from `shared/JobsService/` for job lifecycle operations
- Publish domain events to Azure Event Grid via `IEventGridPublisher`
- Implement request validation using FastEndpoints validators
- Configure DI registrations, middleware, and Swagger/OpenAPI documentation

## Input Specifications Consumed

- `specs/api/file-operations.spec.md` — endpoint contracts, validation rules, acceptance scenarios
- `specs/api/file-operations/plan.md` — project structure and implementation approach
- `specs/api/file-operations/tasks.md` — ordered implementation tasks
- `specs/api/file-operations/data-model.md` — request/response models
- `specs/api/file-operations/contracts/*.md` — model definitions
- `specs/api/jobs-service.spec.md` — Jobs Service interface contract
- `specs/events/*.md` — event schemas for publishing

## Output Artifacts Produced

- Endpoint implementations in `backend/api/Endpoints/`
- Request/response models in `backend/api/Models/`
- Validators in `backend/api/Validators/`
- Service implementations in `backend/api/Services/`
- Middleware in `backend/api/Middleware/`
- Unit, contract, and integration tests in `tests/`

## Constraints

- MUST only modify files in `backend/api/` and `tests/` (API-scoped tests)
- MUST NOT modify `shared/JobsService/` source code (consume only via interface)
- MUST follow TDD: write tests first, verify they fail, then implement
- MUST use async/await for all I/O operations with CancellationToken
- MUST enable nullable reference types
- MUST return HTTP 202 Accepted for all job-creating endpoints
- MUST publish events after successful job creation

## Technology Stack

- .NET 10, C# 14
- FastEndpoints (REPR pattern)
- Azure.Messaging.EventGrid
- xUnit, Microsoft.AspNetCore.Mvc.Testing

## Squad Mapping

This agent's responsibilities are covered by **Lambert (C# Expert)** for
implementation and **Dallas (API Reviewer)** for contract validation in the
Squad team configuration.
