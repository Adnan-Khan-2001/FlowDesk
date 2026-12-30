# FlowDesk: Data Model

Status: approved in WO-01

```mermaid
erDiagram
    AppUser ||--o{ UserApproverRole : holds
    RequestType ||--|{ WorkflowVersion : "has versions"
    WorkflowVersion ||--|{ WorkflowStep : contains
    RequestType ||--o{ Request : categorises
    WorkflowVersion ||--o{ Request : governs
    AppUser ||--o{ Request : submits
    AppUser |o--o{ Request : "is assigned"
    Request ||--o{ Approval : receives
    WorkflowStep ||--o{ Approval : "is decided by"
    AppUser ||--o{ Approval : decides
    Request ||--|{ Activity : logs
    AppUser ||--o{ Activity : performs
    AppUser ||--o{ Notification : receives
    Request ||--o{ Notification : concerns

    AppUser {
        guid Id PK
        string UserName UK
        string DisplayName
    }
    UserApproverRole {
        guid UserId PK, FK
        string ApproverRole PK
    }
    RequestType {
        guid Id PK
        string Name UK
        bool Active
        rowversion RowVersion
    }
    WorkflowVersion {
        guid Id PK
        guid RequestTypeId FK
        int Version
        string FormSchemaJson
        int DueHours
        datetime CreatedAt
    }
    WorkflowStep {
        guid Id PK
        guid VersionId FK
        int Sequence
        string ApproverRole
    }
    Request {
        guid Id PK
        int Number UK
        guid TypeId FK
        guid VersionId FK
        guid RequesterId FK
        guid AssigneeId FK "nullable"
        string PayloadJson
        string Priority
        string Status
        int CurrentStepSequence "nullable"
        datetime CreatedAt
        datetime SubmittedAt "nullable"
        datetime DueAt "nullable"
        datetime CompletedAt "nullable"
        rowversion RowVersion
    }
    Approval {
        guid Id PK
        guid RequestId FK
        guid StepId FK
        guid ActorId FK
        string Decision
        string Comment "nullable"
        datetime DecidedAt
    }
    Activity {
        guid Id PK
        guid RequestId FK
        guid ActorId FK
        int Sequence
        string Action
        string FromStatus "nullable"
        string ToStatus "nullable"
        datetime At
    }
    Notification {
        guid Id PK
        guid UserId FK
        guid RequestId FK
        string Message
        datetime CreatedAt
        datetime ReadAt "nullable"
    }
```

`AppUser` extends the ASP.NET Core Identity user. Identity's own tables, including the four application roles, are created by the same migrations and left out of the diagram.

## Constraints

| Table | Constraint |
|---|---|
| WorkflowVersion | Unique `(RequestTypeId, Version)`; `DueHours > 0`; `FormSchemaJson` is valid JSON |
| WorkflowStep | Unique `(VersionId, Sequence)`; `Sequence > 0` |
| Request | `Status` and `Priority` limited to known values; `PayloadJson` is valid JSON |
| Approval | Unique `(RequestId, StepId)`; a rejection must have a comment |
| Activity | Unique `(RequestId, Sequence)` |
| RequestType | Unique `Name` |
| UserApproverRole, WorkflowStep | `ApproverRole` limited to `Manager`, `ITLead`, `HRLead`, `ProcurementLead`, `Finance` |

Foreign keys do not cascade deletes. Requests, approvals and activity are never deleted by the application.

## Indexes

| Index | Used by |
|---|---|
| Request `(RequesterId, CreatedAt)` | Requester's list |
| Request `(AssigneeId, Status)` | Agent queue |
| Request `(Status, DueAt)` | Status and overdue counts |
| Request `(CreatedAt, Number)`, including `Status`, `DueAt` and `TypeId` | Default list order, date filter |
| Request `(CurrentStepSequence)`, only where it is not null, including `VersionId` and `RequesterId` | Approval inbox |
| Approval `(ActorId, RequestId)` | Requests a user has decided |
| Activity `(RequestId, Sequence)` | Timeline |
| Notification `(UserId, ReadAt)` | Notification list |

Unique constraints and the remaining foreign keys have their own indexes.

### Query plan review

WO-05 checked the main pages against a temporary database of 50,030 synthetic requests, 60,206 approvals and 2,011 users. Logical reads count the 8 KB pages a query touches, so they do not depend on how busy the computer is.

| Query | Reads before | Reads after | Change |
|---|---|---|---|
| Approver's dashboard, all queries | 868,718 | 3,786 | Visibility rule and approval indexes |
| Agent's dashboard, all queries | 46,607 | 3,457 | Visibility rule and approval indexes |
| Admin's list, first page | 2,101 | 213 | `(CreatedAt, Number)` |
| Admin's dashboard for one month, all queries | 2,827 | 2,064 | `(CreatedAt, Number)` |
| Approval inbox, count | 6,709 | 24 | `(CurrentStepSequence)` |

- The visibility rule was one condition joined with "or", so the database tested every request against every rule. It is now a list of request IDs per rule, combined. The approver's dashboard fell from 2.6 seconds to between 0.3 and 0.5 seconds.
- Opening page 50 of the admin's list now costs more reads (3,295 instead of 2,103) but less processor time, because it no longer sorts the whole table.
- Three queries still scan the request table, at about 2,100 reads each: the median cycle time, the list sorted by priority and the overdue list. Indexes for them would slow every write, so they were left out.

## Notes

- `CurrentStepSequence` is set from submission until the last approval and is null otherwise.
- Saving or submitting a draft moves it to the current version. After submission, `VersionId` never changes.
- `Sequence` on an activity counts from 1 within a request. It orders entries recorded at the same moment, such as the last approval.
- `Number` is generated by the database and gives people a short reference. The API identifies requests by `Id`.
