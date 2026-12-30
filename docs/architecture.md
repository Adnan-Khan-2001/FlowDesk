# FlowDesk: Architecture

Status: approved in WO-01

FlowDesk is a modular monolith: one deployable application with separate projects for rules, use cases, infrastructure and HTTP. One team, one database and transactions that span several tables do not justify separate services.

## System view

```mermaid
flowchart LR
    user["User's browser"] -->|HTTPS| app
    subgraph app["FlowDesk application (single origin)"]
        web["React single-page app"] -->|"/api with cookie"| api["ASP.NET Core Web API"]
    end
    api -->|EF Core| db[("SQL Server")]
```

In development, Vite serves the interface and proxies `/api` to the API. In a release build, ASP.NET Core serves the compiled interface. The browser sees one origin in both cases, so no cross-origin access is needed.

## Project dependencies

```mermaid
flowchart TD
    Api["FlowDesk.Api: controllers, auth, startup"] --> Application["FlowDesk.Application: use cases, DTOs, interfaces"]
    Api --> Infrastructure["FlowDesk.Infrastructure: EF Core, Identity, seed"]
    Infrastructure --> Application
    Application --> Domain["FlowDesk.Domain: entities, state machine, rules"]
    Infrastructure --> Domain
```

`Domain` references no other project and no framework package. `Api` references `Infrastructure` only to register services at startup.

## Proposed folder structure

```text
FlowDesk/
  src/
    FlowDesk.Domain/
    FlowDesk.Application/
    FlowDesk.Infrastructure/
    FlowDesk.Api/
  web/                          React, TypeScript, Vite, Tailwind
  tests/
    FlowDesk.UnitTests/
    FlowDesk.IntegrationTests/
    e2e/                        Playwright
  docs/
  .github/workflows/ci.yml
  docker-compose.yml
  .env.example
  FlowDesk.slnx
```

## How an approval is processed

```mermaid
sequenceDiagram
    actor Approver
    participant API
    participant UseCase as Approve use case
    participant Domain as Request entity
    participant DB as SQL Server
    Approver->>API: POST /api/requests/{id}/approve with rowVersion
    API->>API: Check session and antiforgery token
    API->>UseCase: Approve(id, user, rowVersion)
    UseCase->>DB: Load request visible to user
    UseCase->>Domain: Approve(step, actor)
    Domain->>Domain: Check status, approver role, not own request
    Domain-->>UseCase: New status and activity
    UseCase->>DB: Save request, approval, activity, notifications
    alt rowVersion is stale or step already decided
        DB-->>UseCase: Conflict, nothing saved
        UseCase-->>API: Conflict
        API-->>Approver: 409 ProblemDetails
    else saved
        API-->>Approver: 200 with updated request
    end
```

Two safeguards protect against simultaneous decisions. The row version detects a request that changed since it was read, and a unique index on `(RequestId, StepId)` stops a second decision even if application code has a bug.

## Key decisions

| Decision | Choice | Tradeoff accepted |
|---|---|---|
| Template versioning | Immutable versions holding both form and steps ([ADR-001](ADR-001.md)) | More rows; a small fix needs a new version |
| Sign-in | ASP.NET Core Identity with a secure, HttpOnly, SameSite cookie and antiforgery tokens | Not suited to third-party API clients, which are out of scope |
| Workflow rules | Methods on the `Request` entity | Rules live in code; only routes and forms are configurable |
| Form definition | A small, fixed set of field types, validated by our own code | Less expressive than JSON Schema, but easy to render, test and explain |
| Time | Injected `TimeProvider` | Slightly more setup, but exact tests for overdue boundaries |
| Dashboard | Queries on live tables | Would need pre-computed data at large volumes; [measured](erd.md#query-plan-review) with 50,000 requests |

## Environments

| Environment | Database | Purpose |
|---|---|---|
| Development | SQL Server LocalDB | Daily work; integration tests create and drop their own database |
| CI (GitHub Actions) | SQL Server container, released version | Build, lint, unit, integration and browser tests |
| Docker Compose | SQL Server container | Reproducible local demo |
| Hosted demo | Not set up; the options are in [deployment.md](deployment.md) | Public demo |

The code avoids features specific to SQL Server 2025, so JSON is stored as `nvarchar(max)` with an `ISJSON` check.

## Security

- Every use case applies the visibility rule in the query itself, so a request the user may not see is reported as 404.
- Secrets come from user secrets locally, repository secrets in CI and host settings in deployment.
- Demo account passwords are supplied when the seed command runs and are never committed.
- Structured logs record identifiers and outcomes, not form contents.
