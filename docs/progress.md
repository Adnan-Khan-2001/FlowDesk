# FlowDesk: Progress Log

## WO-01 Discovery (2026-12-30): accepted

**Done:** wrote the requirements, architecture, data model, API contract, ADR-001 and work order plan. No application code exists yet.

**Environment checked**

| Item | Result |
|---|---|
| .NET SDK | 10.0.303 |
| Node.js / npm | 24.14.1 / 11.12.0 |
| Git | 2.56.1 |
| SQL Server LocalDB | Connected; version 17.0.925.4 (RC1, pre-release) |
| Docker | Not installed |

**Tests:** none, because there is no code to test.

**Open items**
- Docker is needed before the container setup can be verified locally.
- LocalDB should be updated to a released version.

## WO-02 Foundation (2026-12-30): accepted

**Done:** solution and projects, sign-in with roles, first migration, demo accounts, health endpoint, web shell, automated tests, CI workflow, Docker files and README.

**Checks run on the development machine**

| Check | Result |
|---|---|
| Unit tests | 2 passed |
| Integration tests on LocalDB | 19 passed |
| Browser tests in Edge, at desktop and mobile sizes | 10 passed |
| Restore, build, migrate, seed and run from a clean export of the repository | Passed |
| `dotnet format`, web lint and web build | Passed |
| NuGet and npm vulnerability audits | None found |

The commands are in the [README](../README.md).

**Verified after the push**
- CI and the Docker files first ran on GitHub Actions after the push. The first run failed because the container image ships a newer SDK than `global.json` accepted. After widening the accepted range, all three jobs passed.

**Decisions**
- The database changes only through the `migrate` and `seed` commands, never when the app starts.
- The first migration covers accounts and roles only. Request tables arrive with the code that uses them in WO-03.
- The web app shows only pages that exist, so navigation has a single entry for now.
- Dependencies stay on the 10.0 releases to match .NET 10 LTS.

**Known limitations**
- Hosting behind a proxy needs forwarded-header settings, to be added in WO-06.
- An account locks for five minutes after five wrong passwords. There is no limit on attempts by network address.

## WO-03 Domain and API (2026-12-30): awaiting owner review

**Done:** versioned templates, draft and submission, sequential approval, rejection, cancellation, assignment, fulfilment, request history, notifications, and role-based visibility. Three sample request types are seeded.

**Checks run on the development machine**

| Check | Result |
|---|---|
| Unit tests | 97 passed |
| Integration tests on LocalDB | 52 passed |
| Laptop request from draft to completion against the running app | Passed |
| `dotnet format` | Passed |

64 of the unit tests try every action in every status and confirm that only the documented transitions work.

**Decisions**
- Every rule lives on the `Request` entity, so no endpoint can skip one.
- Every read of a request goes through one visibility filter. A request the user may not see looks the same as one that does not exist.
- Roles are read from the database on each call, so removing a role takes effect immediately.
- Two approvals at the same moment are settled by the row version, with a unique index as a second safeguard.

**Defect found and fixed:** error responses named fields `Password` where the API contract says `password`. An existing test, updated to match the contract, exposed it.

**Known limitations**
- Loading a request also loads every version of its template. This is fine at demo scale and will be reviewed in WO-05.
- There are no screens for requests until WO-04. The dashboard arrives in WO-05.
