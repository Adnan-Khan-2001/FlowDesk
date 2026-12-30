# FlowDesk: Business Requirements

Status: approved in WO-01

FlowDesk is a personal demonstration project by Adnan Khan, built with AI assistance. It is not a former employer's system, and all data in it is synthetic.

## Problem

Internal IT, HR and procurement requests often travel by email and chat. Requesters cannot see where a request stands, approvals are hard to prove afterwards, and nobody can say how much work is overdue. FlowDesk models one place to submit a request, approve it in a fixed order, fulfil it and see its full history.

## Goals

| ID | Goal | How the demo shows it |
|---|---|---|
| G-1 | Every request has a visible status and history | Timeline on each request, built from stored activity records |
| G-2 | Approvals are sequential, attributable and cannot be self-granted | Server-side rules, with tests for each refusal |
| G-3 | Changing a template never changes a request already submitted | Immutable template versions |
| G-4 | Managers can see open, overdue and completed work | Dashboard computed from database queries |

## Roles

| Role | Can do | Can see |
|---|---|---|
| Requester | Create, edit and submit drafts; cancel before the first approval | Own requests |
| Approver | Approve or reject the current step when they hold its approver role | Requests waiting on a step they can decide, and requests they have decided |
| Agent | Start and complete assigned requests | Requests assigned to them |
| Admin | Manage templates and routing; assign agents | All requests |

A user can hold more than one role and sees the combined set. Being an Admin does not grant the right to approve.

## Scope

**In scope:** versioned request templates, dynamic request forms, sequential approval, assignment, fulfilment, activity history, in-app notifications, dashboard, role-based access, seeded demo data.

**Out of scope:** drag-and-drop workflow builder, parallel or conditional approvals, real email, file attachments, business-day calendars, delegation or escalation, single sign-on, self-registration, multiple tenants.

## Assumptions

| ID | Assumption |
|---|---|
| A-1 | Approval routing uses an approver role such as Manager or IT Lead. There is no reporting hierarchy, so any holder of the role can decide the step. |
| A-2 | An Admin assigns approved requests. Agents do not pick from a shared queue, because the specification limits them to assigned work. |
| A-3 | Due time is a number of calendar hours set on each template version and counted from submission. Priority affects sorting only. |
| A-4 | Accounts are created by the seed command. There is no user management screen. |
| A-5 | Times are stored in UTC and shown in the browser's time zone. |
| A-6 | The interface is in English only. |

## Risks

| Risk | Response |
|---|---|
| Docker is not available on the development machine | Develop and test on LocalDB; run SQL Server in a container in CI; report container setup as untested locally until it has been run |
| The installed LocalDB is a pre-release build | Avoid features specific to SQL Server 2025; also run integration tests against a released version in CI |
| Hosting cost | Confirm cost before provisioning; fall back to a local demo and recorded walkthrough |

## Acceptance of the MVP

An employee submits a laptop request, a manager approves it, an admin assigns it, and an IT agent completes it. The timeline, notifications and dashboard reflect each step, and the refusal cases in [SRS.md](SRS.md) are covered by passing tests.
