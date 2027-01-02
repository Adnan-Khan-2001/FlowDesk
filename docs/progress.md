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

## WO-03 Domain and API (2026-12-30): accepted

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

## WO-04 User interface (2026-12-30): accepted

**Done:** home page with live counts, request lists with filters, request form built from the template, request details with approvals and history, approval inbox, agent queue, template editor and notifications.

**Checks run on the development machine**

| Check | Result |
|---|---|
| Unit tests | 105 passed |
| Integration tests on LocalDB | 54 passed |
| Browser tests in Edge, at desktop and mobile sizes | 22 passed |
| Automated WCAG 2.1 AA checks (axe) on 8 kinds of screen | No violations |
| Web lint and build | Passed |

Automated accessibility checks find only some problems. A manual check with a screen reader has not been done.

**Decisions**
- The server tells each screen which actions the user can take. A unit test checks that this list matches the rules exactly, for every status and kind of user.
- List filters are kept in the page address, so a filtered list can be bookmarked.

**Defects found by the browser tests and fixed**
- An approver whose colleague had already decided a request was told that it did not exist. They now get a conflict and a clear message. The earlier test covered only simultaneous approvals.
- Leaving a page while it was loading was logged on the server as a crash.

**Measured:** after the first use of each feature, creating, editing, submitting and listing requests each took a median of 11 to 24 ms on the development machine. The first use after a restart took up to 1.5 seconds. This was one user on a debug build, not a load test.

**Known limitations**
- The template editor and the request type list load at most 100 request types.
- Notifications refresh when the user changes page, not live.

## WO-05 Reporting and reliability (2026-12-30): accepted

**Done:** management dashboard with date filters, type and date filters on every request list, 30 sample requests covering every status, and a review of indexes and query plans.

**Checks run on the development machine**

| Check | Result |
|---|---|
| Unit tests | 105 passed |
| Integration tests on LocalDB | 68 passed |
| Browser tests in Edge, at desktop and mobile sizes | 26 passed |
| Automated WCAG 2.1 AA checks (axe), now including the dashboard | No violations |
| Query plans with 50,030 synthetic requests | Reviewed; results in [erd.md](erd.md#query-plan-review) |
| Web lint and build | Passed |

**Decisions**
- Everyone signed in can open the dashboard, but it counts only the requests they can see. Admins can also open the requests behind the overdue, status and type figures.
- The sample requests go through the same code as real ones, so their history, approvals and notifications follow the same rules.
- `seed` adds the samples only when the database holds fewer than 30 requests, so running it again does not repeat them.
- The dashboard response has one field that the specification does not list: `total`.

**Problem found by the query plan review and fixed:** with 50,000 requests, an approver's dashboard took 2.6 seconds. Rewriting the visibility query and changing the indexes brought it to between 0.3 and 0.5 seconds.

**Also fixed:** loading a request no longer loads every version of its template, which was a known limitation of WO-03.

**Known limitations**
- Dates in filters are UTC, so a request created near midnight local time can fall on the neighbouring day.
- The timings are from one user on a debug build, not a load test.

## WO-06 Release (2026-12-30): accepted

**Done:** full test run, [test report](test-report.md), [deployment guide](deployment.md), [demo script](demo-script.md), [case study](case-study.md), seven screenshots of the running application, and a `reset` command that restores the demo data.

The results are in the test report.

**Decisions**
- `reset` deletes data, so it refuses to run unless `Seed:AllowReset` is `true`.
- Hosting behind an HTTPS proxy needs settings only, no code. This was checked with a release build and a simulated proxy.

**Defect found and fixed:** opening someone else's request highlighted "My requests" in the menu.

**Still open**
- The application is not deployed. The owner decided to host all portfolio projects together once they are built; the options and costs are in the deployment guide.
- The owner still has to run the demo and check every claim, especially the contribution section of the case study.

## Visual redesign (2027-01-02): ready for the owner's review

**Done:** a new look with its own colours, a side menu, a redesigned sign-in page, a dashboard that starts with the workload, and approval steps that stand out on a request. The rules, permissions and API are unchanged. All screenshots were taken again from the running application.

**Checks:** 105 unit tests, 71 integration tests and 26 browser test runs passed.

**Defect found and fixed:** a request is read by several queries. If a colleague's approval was saved between them, the second approver got a server error. The application now checks that the request did not change while it was being read, and reports a conflict if it did.
