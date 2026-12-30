# FlowDesk: Demo Script

A walkthrough of about six minutes. For a two-minute version, show only the steps marked **(short)**.

## Before you start

1. Reset the sample data, so the dates look current. This deletes every request in your local database:

   ```powershell
   $env:Seed__AllowReset = "true"
   dotnet run --project src/FlowDesk.Api -- reset
   ```

2. Start the application, as described in the [README](../README.md).
3. Open four browser windows that do not share a sign-in, such as separate browser profiles. Sign in to each:

   | Window | Account |
   |---|---|
   | 1 | requester@flowdesk.example |
   | 2 | manager@flowdesk.example |
   | 3 | admin@flowdesk.example |
   | 4 | agent.it@flowdesk.example |

## Walkthrough

| Step | Window | Do | Say |
|---|---|---|---|
| 1 **(short)** | 1 | Open **My requests**, then **New request**. Choose **Laptop request**. | Employees ask IT, HR and procurement for things. The form comes from a template that an admin can change. |
| 2 | 1 | Submit without a business reason. | The server checks the form and names the field that is wrong. The request stays a draft. |
| 3 **(short)** | 1 | Fill in the reason and submit. | Submitting sets the due time and notifies the managers. |
| 4 **(short)** | 2 | Open **Approvals**, open the request and approve it. | Managers see only the steps they can decide, and never their own requests. |
| 5 **(short)** | 3 | Open the request from **All requests** and assign it to Ash IT Agent. | Approval and assignment are separate, so the work always has an owner. |
| 6 **(short)** | 4 | Open **My work**, start the request and complete it. | Agents can act only on work assigned to them. |
| 7 **(short)** | 1 | Open the request and point to **History**. | Every step records who did it and when. |
| 8 | 3 | Open **Request types**, then **Equipment purchase**. | Saving publishes a new version. Requests already submitted keep the form and approval route they started with. |
| 9 **(short)** | 3 | Open **Dashboard** and click the overdue number. | The totals come from the database, and each links to the requests behind it. |
| 10 | 2 | Open **Dashboard**. | A manager gets the same page, but it counts only the requests they can see. |

## Show a conflict

This shows what happens when two people act on the same request.

1. In a new window, sign in as manager2@flowdesk.example. Open an overdue laptop request from **Approvals**.
2. In window 2, open the same request and approve it.
3. Go back to the first window and approve it there.

The second manager is told that someone else changed the request, and only one decision is stored.

## If something goes wrong

- **An account is locked:** wait five minutes, or reset the data again.
- **The app will not start:** use the [screenshots](screenshots) and the [case study](case-study.md).
