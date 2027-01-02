# FlowDesk: Test Report

Run on 2027-01-02, after the visual redesign, on the development machine: Windows 11, .NET SDK 10.0.303, SQL Server LocalDB 2025 (pre-release) and Microsoft Edge.

## Results

| Suite | Tests | Passed | Failed |
|---|---|---|---|
| Unit | 105 | 105 | 0 |
| Integration, against a real SQL Server database | 71 | 71 | 0 |
| Browser, 13 tests at desktop and mobile sizes | 26 | 26 | 0 |

| Other check | Result |
|---|---|
| `dotnet format`, web lint, web build | Passed |
| Automated WCAG 2.1 AA checks (axe) inside the browser tests | No violations |
| Known vulnerabilities in NuGet and npm packages | None found |
| Pattern search for passwords, keys and tokens in the full Git history | None found |
| Release build run in production mode behind a simulated HTTPS proxy | Passed |

GitHub Actions repeats the unit, integration and browser tests on every push, using SQL Server 2022 and Chromium. The current result is on the [Actions page](https://github.com/Adnan-Khan-2001/FlowDesk/actions).

## Required tests

These are the tests listed in [SRS.md](SRS.md).

| Requirement | Where it is tested |
|---|---|
| Unauthorized reads, for each role | `AccessTests` |
| Self-approval refused | `RequestLifecycleTests`, `RequestWorkflowTests` |
| Two simultaneous approvals produce one decision, also when one is saved while the other is still reading | `ConcurrencyTests` |
| Missing and invalid form fields | `FormSchemaTests`, `RequestWorkflowTests` |
| New template version leaves submitted requests unchanged | `RequestWorkflowTests` |
| Rejection without a reason refused | `RequestLifecycleTests`, `RequestWorkflowTests` |
| Overdue just before, at and just after the due time | `RequestLifecycleTests`, `AccessTests`, `DashboardTests` |
| Dashboard totals match seeded data | `DashboardTests` |
| Every transition not shown in the lifecycle is refused | `RequestLifecycleTests` |
| A failure while saving leaves no partial change | `ConcurrencyTests` |
| Laptop request from submission to completion | `requests.spec.ts` |

## Defects found by testing

| Defect | Found by | Fix |
|---|---|---|
| An approver whose colleague had already decided a request was told that it did not exist | Browser test | The API now answers with a conflict, and the page explains it |
| With 50,000 requests, an approver's dashboard took 2.6 seconds | Query plan review | Rewritten visibility query and new indexes: 0.3 to 0.5 seconds |
| Error responses named fields `Password` instead of `password` | Integration test | Names now follow the API contract |
| Leaving a page while it was loading was logged as a crash | Browser test | Cancelled requests are no longer treated as errors |
| Opening someone else's request highlighted "My requests" in the menu | Review of the screenshots | The menu now highlights that entry only on the list itself |
| In rare cases, the second of two simultaneous approvers saw a server error instead of a conflict. No wrong decision was saved. | Integration test, on a busy computer | A request that changes while it is being read now counts as changed. A new test causes this timing every time. |

## Not tested

- **Load:** the timings come from one user on a debug build. There has been no test with many users at once.
- **Screen readers:** automated checks find only some accessibility problems.
- **Browsers:** Edge locally and Chromium in CI. Firefox and Safari have not been tried.
- **Docker on the development machine:** the containers run only in GitHub Actions.
- **A real host:** the application has not been deployed yet.

## Run the tests

The commands are in the [README](../README.md#tests).
