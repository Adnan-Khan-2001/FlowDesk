# FlowDesk — Enterprise Request & Approval Management

Standalone implementation brief for Claude Code | Personal portfolio MVP

## Business requirements
Employees submit IT, HR or procurement requests. Department approvers review in sequence; agents fulfill approved requests; admins configure templates and routing. Roles: Requester, Approver, Agent, Admin. Requesters see only their own records; approvers see assigned steps; agents see assigned work; admins see all.
## Domain and database
RequestType(Id, Name, FormSchemaJson, Active); WorkflowVersion(Id, RequestTypeId, Version); WorkflowStep(Id, VersionId, Sequence, ApproverRole); Request(Id, TypeId, VersionId, RequesterId, PayloadJson, Priority, Status, DueAt, AssigneeId, RowVersion); Approval(Id, RequestId, StepId, ActorId, Decision, Comment, DecidedAt); Activity(Id, RequestId, ActorId, Action, At); Notification(Id, UserId, Message, ReadAt). Validate form schema server-side; snapshot workflow version at submission. Unique step sequence per version and one decision per request/step.
## Workflow and rules
Draft -> Submitted -> InReview -> Approved -> InProgress -> Completed; rejection ends request; requester may cancel before first approval. Sequential approval only; no self-approval. Rejection requires reason. Due date uses configurable calendar hours (not business days); overdue is computed for nonterminal requests. Record every transition and create in-app notifications transactionally. Email delivery is optional simulated adapter.
## API and screens
GET/POST /api/request-types; POST /api/request-types/{id}/versions; GET/POST /api/requests; GET /api/requests/{id}; POST /api/requests/{id}/submit, /approve, /reject, /assign, /start, /complete, /cancel; GET /api/dashboard; GET /api/notifications. Screens: login, requester dashboard, dynamic request form, request detail timeline, approval inbox, agent queue, template editor, management dashboard. Metrics: open requests, overdue count, median completed cycle time, counts by status/type; date filter by creation date.
## Build sequence and acceptance
WO-03 first implement versioned template and submission, then approval state machine, assignment and audit. WO-04 demonstrate employee submitting laptop request, manager approving, IT agent completing. WO-05 seed 30 requests across statuses. Test unauthorized reads, self-approval, duplicate concurrent approval, invalid required fields, version changes not affecting existing requests, rejection reason, overdue boundary and dashboard totals. Defer drag-drop workflow builder, parallel approvals and real email.

## Claude Code operating instructions
Treat this document as the MVP contract. Inspect the repository and installed SDKs first. For an empty repository, propose the folder structure and implementation plan. Work one work order at a time; stop after each for owner review. Never claim a test passed unless executed. Record blockers, changed files, commands, test results and remaining risks in docs/progress.md. Do not silently expand scope or replace the backend stack. Use synthetic data only; never copy employer code or customer records.

## Architecture and engineering baseline
Use .NET 10 LTS (or an explicitly approved installed supported SDK), ASP.NET Core Web API, EF Core and SQL Server, React/TypeScript with Vite and Tailwind. Use a modular monolith: Domain (entities and rules), Application (use cases, DTOs, interfaces), Infrastructure (EF, integrations), API (controllers, auth), web (UI), tests (unit and integration). Domain must not depend on infrastructure. Use ASP.NET Core Identity with secure same-origin cookie authentication and antiforgery protection for mutations; enforce roles and resource ownership server-side. Never commit credentials. Use environment variables, local user secrets and an .env.example without real secrets. Use UTC timestamps, GUID keys, EF migrations, explicit foreign keys and indexes for filters; use decimal for money. Use optimistic concurrency for mutable records and transactions for multi-record changes. Return validation errors as ProblemDetails; use 401/403/404/409 appropriately. Paginate lists and validate sort/filter parameters. Generate OpenAPI documentation. Log structured events without secrets or personal data.

## Setup and execution
1. Verify `dotnet --info`, `node --version`, `npm --version`, `git --version`, and `docker compose version`. Report missing dependencies rather than inventing successful setup.
2. Initialize Git, solution, projects and project references; scaffold React TypeScript. Pin dependencies and commit lockfiles. Add Docker Compose for SQL Server and app services; document a supported SQL Server host alternative if local architecture is incompatible.
3. Add migration and repeatable seed command; create demo accounts with credentials supplied locally, not hardcoded production passwords. Document exact restore, migration, seed, run and test commands in README.
4. Use responsive sidebar, top bar, accessible forms, tables, status chips, loading/empty/error states and keyboard navigation. No fake buttons or hardcoded dashboard totals. Derive metrics from database queries.
5. Add xUnit domain tests and API integration tests against a disposable SQL Server test database. Add Playwright smoke tests for the primary user journey. Test permissions, invalid input, concurrency and failure paths. CI must build, lint and test; report any unavailable environment honestly.
6. Deploy frontend and API behind HTTPS on the same origin with a managed SQL Server or supported container host. Keep secrets in host settings; apply migrations as a controlled release step. Do not provision paid resources without owner approval. Provide local demo as fallback.

## Work order gates
- WO-01 Discovery: write BRD, scope, user stories with acceptance criteria, architecture diagram, ERD, API contract and assumptions. Obtain approval before coding.
- WO-02 Foundation: solution, UI shell, auth, database, migration, seed, health endpoint and CI skeleton. Verify clean setup.
- WO-03 Domain: implement core workflow and invariants, API endpoints and unit tests. Demonstrate happy path and rejection paths.
- WO-04 UI: connect screens to actual APIs; verify role-based navigation and end-to-end workflow.
- WO-05 Reporting and reliability: implement metrics, audit trail, filters, exports where specified; test edge cases and performance with seeded records.
- WO-06 Release: run build/test/lint, fix failures, document deployment and limitations, capture actual screenshots, prepare demo script and case study. Owner signs off.

## Definition of done
Deliver working source, README, docs/BRD.md, docs/SRS.md, docs/architecture.md (Mermaid), docs/erd.md, docs/api.md, docs/ADR-001.md, docs/work-orders.md, docs/test-report.md, docs/deployment.md and docs/case-study.md. Include actual test counts and reproducible commands, not fabricated performance or business impact. Each case study must explain problem, constraints, design decisions, tradeoffs, implementation, testing, limitations and personal contribution. Label this a personal demonstration project built with AI assistance, not a former employer's production system.
