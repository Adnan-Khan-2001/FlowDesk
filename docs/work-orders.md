# FlowDesk: Work Orders

Each work order stops for owner review. The next one starts only after approval, and accepted work is committed.

| Work order | Status |
|---|---|
| WO-01 Discovery | Accepted |
| WO-02 Foundation | Accepted |
| WO-03 Domain and API | Awaiting owner review |
| WO-04 User interface | Not started |
| WO-05 Reporting and reliability | Not started |
| WO-06 Release | Not started |

## WO-01 Discovery
**Deliver:** business and software requirements, architecture, data model, API contract, ADR-001.
**Accept when:** the owner approves the assumptions in [BRD.md](BRD.md) and the changes in [SRS.md](SRS.md).

## WO-02 Foundation
**Deliver:** solution and projects, React shell, sign-in, first migration, seeded accounts, health endpoint, CI, Docker Compose file, README.
**Accept when:** a clean clone can be restored, migrated, seeded and run using only the README; sign-in works for each role; CI passes.

## WO-03 Domain and API
**Deliver:** versioned templates and submission first, then the approval state machine, then assignment, fulfilment, activity and notifications.
**Accept when:** the unit and integration tests listed in the SRS for these rules pass, including refusals and simultaneous approval.

## WO-04 User interface
**Deliver:** requester dashboard, request form, request detail with timeline, approval inbox, agent queue, template editor, notifications.
**Accept when:** the laptop request journey passes in Playwright, and each role sees only its own navigation and data.

## WO-05 Reporting and reliability
**Deliver:** management dashboard, date filters, 30 seeded requests across all statuses, index review.
**Accept when:** dashboard totals match the seeded data, the overdue boundary tests pass, and query plans have been checked.

## WO-06 Release
**Deliver:** full test run, test report, deployment guide, actual screenshots, demo script, case study.
**Accept when:** the owner has run the demo, checked every claim and signed off.
