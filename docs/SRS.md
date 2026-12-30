# FlowDesk: Software Requirements

Status: approved in WO-01. Business context is in [BRD.md](BRD.md).

## Request lifecycle

```mermaid
stateDiagram-v2
    [*] --> Draft
    Draft --> Submitted: submit
    Draft --> Cancelled: cancel
    Submitted --> InReview: first step approved
    Submitted --> Rejected: reject
    Submitted --> Cancelled: cancel
    InReview --> InReview: further step approved
    InReview --> Approved: last step approved
    InReview --> Rejected: reject
    Approved --> InProgress: start
    InProgress --> Completed: complete
    Rejected --> [*]
    Cancelled --> [*]
    Completed --> [*]
```

- `Submitted` means no decision has been made. `InReview` means at least one step is approved.
- When a template has a single step, approving it records `Submitted -> InReview` and `InReview -> Approved` in the same transaction.
- `Rejected`, `Cancelled` and `Completed` are terminal.

## Business rules

| ID | Rule |
|---|---|
| BR-01 | Only the requester can edit, submit or cancel their request. |
| BR-02 | Only drafts can be edited. |
| BR-03 | Submission uses the template's current version, validates the payload against that version's form, and fixes the version on the request. |
| BR-04 | A draft cannot be created or submitted for an inactive request type. |
| BR-05 | Steps are decided in sequence, and only by a user with the Approver role who holds that step's approver role. |
| BR-06 | Nobody can approve or reject their own request, whatever roles they hold. |
| BR-07 | Each step on a request has at most one decision. |
| BR-08 | Rejection requires a non-blank reason and ends the request. |
| BR-09 | A request can be cancelled only while it is `Draft` or `Submitted`. |
| BR-10 | Submission is refused if any step has no eligible approver other than the requester, so a request cannot get stuck. |
| BR-11 | Only an Admin can assign, only to a user with the Agent role, and only while the request is `Approved` or `InProgress`. |
| BR-12 | Only the assigned agent can start or complete a request. |
| BR-13 | `DueAt` is the submission time plus the version's due hours. A request is overdue when it is submitted, not terminal, and the current time is later than `DueAt`. At exactly `DueAt` it is not overdue. |
| BR-14 | Each state change, its activity record and its notifications are saved in one transaction. |
| BR-15 | A change based on stale data is refused with 409 and leaves the request unchanged. |

## User stories and acceptance criteria

### US-01 Sign in
As a user, I want to sign in so that I see only what my roles allow.
- Valid credentials start a session; invalid ones return 401 without saying which field was wrong.
- API calls without a session return 401.
- Changes sent without a valid antiforgery token are refused.

### US-02 Manage templates
As an Admin, I want to define a form and approval steps so that requests follow the right route.
- Creating a type also creates version 1.
- Publishing a change creates the next version and leaves earlier versions unchanged.
- Invalid field definitions, no steps, or duplicate step sequences return 400.
- Other roles receive 403 when they try to change a template.

### US-03 Create and submit a request
As a Requester, I want to fill in a form and submit it so that it goes for approval.
- The form is generated from the template's current version.
- A draft can be saved incomplete.
- Submitting with a missing or invalid field returns 400 with an error for each field, and the request stays a draft.
- Submitting sets the due time and notifies eligible approvers for step 1.
- If the template changed after the draft was saved, submission validates against the new version.

### US-04 Track and cancel my requests
As a Requester, I want to follow my requests so that I know where they stand.
- The list shows only my requests, with paging and filters.
- Opening another user's request returns 404 unless one of my other roles grants access.
- The timeline shows who did what, and when.
- Cancelling after the first approval returns 409.

### US-05 Decide a request
As an Approver, I want an inbox of steps waiting on me so that I can decide them.
- The inbox shows only requests whose current step I can decide, and never my own requests.
- Approving moves to the next step, or to `Approved` after the last one.
- Rejecting without a reason returns 400.
- Deciding my own request returns 403.
- If two approvers decide the same step at once, one succeeds and the other receives 409.

### US-06 Assign work
As an Admin, I want to assign approved requests so that someone is responsible for them.
- Only users with the Agent role can be chosen.
- The assigned agent is notified.
- Assigning before approval returns 409.

### US-07 Fulfil a request
As an Agent, I want to start and complete assigned work so that the requester knows it is done.
- My queue shows only requests assigned to me.
- Completing before starting returns 409.
- The requester is notified on start and on completion.

### US-08 See performance
As an Admin, I want a dashboard so that I can see workload and delays.
- It shows open requests, overdue count, median cycle time, and counts by status and by type.
- The date filter applies to creation date, and both end dates are included.
- Totals match the database for the same filter.
- Other roles see the same metrics limited to requests they can view.

### US-09 Receive notifications
As a user, I want in-app notifications so that I know when I need to act.
- I see only my own notifications and can mark them as read.

## Metric definitions

| Metric | Definition |
|---|---|
| Open | Status is `Submitted`, `InReview`, `Approved` or `InProgress` |
| Overdue | Open and past `DueAt` (BR-13) |
| Median cycle time | Median of `CompletedAt - SubmittedAt` for completed requests; shown as "no data" when there are none |

## Non-functional requirements

- **Security:** roles and ownership are enforced on the server. Secrets stay out of the repository. Logs contain no payloads, credentials or personal data.
- **Accessibility:** forms have labels, all actions work by keyboard, status is never shown by colour alone, and text contrast targets WCAG 2.1 AA.
- **Usability:** each screen has loading, empty and error states and works at mobile width.
- **Reliability:** lists are paged with a maximum of 100 items, and sort and filter values are validated.

## Required tests

| Test | Covers | Level |
|---|---|---|
| Unauthorized reads, for each role | US-04, US-05, US-07 | Integration |
| Self-approval refused | BR-06 | Unit, integration |
| Two simultaneous approvals produce one decision | BR-07, BR-15 | Integration |
| Missing and invalid form fields | BR-03 | Unit, integration |
| New template version leaves submitted requests unchanged | BR-03 | Integration |
| Rejection without a reason refused | BR-08 | Unit, integration |
| Overdue just before, at and just after `DueAt` | BR-13 | Unit, integration |
| Dashboard totals match seeded data | US-08 | Integration |
| Every transition not shown in the lifecycle is refused | Lifecycle | Unit |
| A failure while saving leaves no partial change | BR-14 | Integration |
| Laptop request from submission to completion | US-03 to US-07 | Playwright |

## Changes from the project specification

The owner approved C-1 to C-5 in WO-01 and C-6 in WO-03. They add to or alter `PROJECT_SPEC.md`.

| ID | Change | Reason |
|---|---|---|
| C-1 | Move `FormSchemaJson` from `RequestType` to `WorkflowVersion` | Otherwise editing a form would change requests already submitted. See [ADR-001](ADR-001.md). |
| C-2 | Add `UserApproverRole` | The specification names an approver role on each step but not who holds it. |
| C-3 | Add `CreatedAt`, `SubmittedAt`, `CompletedAt`, `CurrentStepSequence` and `Number` to `Request` | Needed for the date filter, cycle time, inbox query and a readable reference. |
| C-4 | Add `DueHours` to `WorkflowVersion`, and `FromStatus` and `ToStatus` to `Activity` | Needed for configurable due times and a complete timeline. |
| C-5 | Add supporting endpoints, marked "Added" in [api.md](api.md) | The specification has no way to sign in, edit a draft, deactivate a type, list agents or mark a notification as read. |
| C-6 | Add `Sequence` to `Activity` and `RequestId` to `Notification` (approved in WO-03) | One approval can record two changes at the same moment, and a notification should link to its request. |
