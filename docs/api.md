# FlowDesk: API Contract

Status: approved in WO-01. An OpenAPI document will be generated from the code in WO-02 and later.

## Conventions

- JSON over HTTPS, with camelCase names, GUID identifiers and UTC times in ISO 8601 format.
- The session is a cookie. Every `POST`, `PUT` and `PATCH` also needs the `X-XSRF-TOKEN` header.
- Lists accept `page` (from 1) and `pageSize` (default 20, maximum 100), and return `{ items, page, pageSize, totalCount }`.
- Changes to an existing request send the `rowVersion` last read. Successful changes return the updated request with a new `rowVersion`.
- Errors use ProblemDetails. Validation errors add an `errors` object keyed by field, such as `dueHours` or `payload.model`.

| Status | Meaning |
|---|---|
| 400 | Invalid input, or missing antiforgery token |
| 401 | Not signed in |
| 403 | The user's role does not allow the action, or they can see the resource but may not do this to it |
| 404 | The resource does not exist, or the user may not see it |
| 409 | The action does not fit the current state, `rowVersion` is stale, or a colleague has already decided the step |

## Endpoints

"Added" marks endpoints that are not in the project specification.

### Session

| Method and path | Access | Purpose | Source |
|---|---|---|---|
| GET /api/auth/antiforgery | Anyone | Issue an antiforgery token | Added |
| POST /api/auth/login | Anyone | Sign in | Added |
| POST /api/auth/logout | Signed in | Sign out | Added |
| GET /api/auth/me | Signed in | Current user and roles | Added |

### Templates

| Method and path | Access | Purpose | Source |
|---|---|---|---|
| GET /api/request-types | Signed in | List types with their current version; Admins also see inactive types | Spec |
| POST /api/request-types | Admin | Create a type and version 1 | Spec |
| POST /api/request-types/{id}/versions | Admin | Publish the next version | Spec |
| PATCH /api/request-types/{id} | Admin | Activate or deactivate | Added |

### Requests

| Method and path | Access | Purpose | Source |
|---|---|---|---|
| GET /api/requests | Signed in | List visible requests | Spec |
| POST /api/requests | Requester | Create a draft | Spec |
| GET /api/requests/{id} | If visible | Details, form, approvals and timeline | Spec |
| PUT /api/requests/{id} | Owner | Edit a draft | Added |
| POST /api/requests/{id}/submit | Owner | Submit for approval | Spec |
| POST /api/requests/{id}/approve | Eligible approver | Approve the current step | Spec |
| POST /api/requests/{id}/reject | Eligible approver | Reject, with a reason | Spec |
| POST /api/requests/{id}/assign | Admin | Assign or reassign an agent | Spec |
| POST /api/requests/{id}/start | Assigned agent | Start work | Spec |
| POST /api/requests/{id}/complete | Assigned agent | Complete work | Spec |
| POST /api/requests/{id}/cancel | Owner | Cancel before the first approval | Spec |

Request details include `allowedActions`: what the current user can do now, such as `["Approve", "Reject"]`. Screens use it to decide which buttons to show. The server still checks every action.

`GET /api/requests` accepts these filters:

| Parameter | Values |
|---|---|
| view | `mine`, `inbox` (steps you can decide), `queue` (assigned to you), `all`. Each narrows what the user can already see and never widens it. Default `all`. |
| status, priority, typeId | One or more values; repeat the parameter for each |
| overdue | `true` or `false` |
| createdFrom, createdTo | UTC dates, both included |
| sort | `createdAt`, `dueAt`, `priority`; prefix with `-` for descending. Default `-createdAt`. |

### Other

| Method and path | Access | Purpose | Source |
|---|---|---|---|
| GET /api/dashboard | Signed in | Metrics over visible requests; accepts `createdFrom` and `createdTo`, as in the request list | Spec |
| GET /api/notifications | Signed in | Own notifications; accepts `unreadOnly` | Spec |
| POST /api/notifications/{id}/read | Owner | Mark as read | Added |
| GET /api/agents | Admin | Agents available for assignment | Added |
| GET /health | Anyone | Application and database health | Added |

## Request bodies

Create a type. Publishing a version uses the same body without `name`.

```json
{
  "name": "Laptop request",
  "dueHours": 72,
  "formSchema": {
    "fields": [
      { "key": "model", "label": "Model", "type": "select", "required": true, "options": ["Standard", "Developer"] },
      { "key": "justification", "label": "Business reason", "type": "textarea", "required": true, "maxLength": 500 }
    ]
  },
  "steps": [{ "sequence": 1, "approverRole": "Manager" }]
}
```

Field types are `text`, `textarea`, `number`, `date`, `select` and `checkbox`. Text types accept `maxLength`, numbers accept `min` and `max`, and `select` requires `options`. Keys must be unique, and payload keys that are not in the form are refused.

Create a draft. Editing a draft sends `priority`, `payload` and `rowVersion`.

```json
{
  "typeId": "5f0c6c0e-6f0b-4e0e-9a51-0d7f3b1f2a10",
  "priority": "Normal",
  "payload": { "model": "Developer", "justification": "Current laptop cannot run the test suite." }
}
```

| Action | Body |
|---|---|
| submit, start, complete, cancel | `{ "rowVersion": "..." }` |
| approve | `{ "rowVersion": "...", "comment": "optional" }` |
| reject | `{ "rowVersion": "...", "comment": "required" }` |
| assign | `{ "rowVersion": "...", "assigneeId": "..." }` |

## Example responses

Dashboard:

```json
{
  "total": 30,
  "open": 14,
  "overdue": 3,
  "medianCycleHours": 41.5,
  "byStatus": [{ "status": "Submitted", "count": 5 }],
  "byType": [{ "typeId": "5f0c6c0e-6f0b-4e0e-9a51-0d7f3b1f2a10", "name": "Laptop request", "count": 9 }]
}
```

Values are illustrative. `medianCycleHours` is `null` when no request has been completed. `byStatus` lists every status, including those with no requests. `byType` lists only types that have requests.

Conflict:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "The request has changed since you opened it.",
  "status": 409,
  "code": "stale-request"
}
```

Other conflict codes are `invalid-transition`, `type-inactive` and `no-eligible-approver`.
