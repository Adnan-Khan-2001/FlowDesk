# FlowDesk

Internal request and approval management: employees submit IT, HR or procurement requests, approvers decide them in sequence, and agents fulfil them.

> This is a personal demonstration project by Adnan Khan, built with AI assistance. It is not a former employer's system, and all accounts and data are synthetic.

![Dashboard with open and overdue requests, and counts by status and type](docs/screenshots/dashboard.png)

The [case study](docs/case-study.md) explains the problem, the design decisions and the limitations. More [screenshots](docs/screenshots) show the other screens.

## What it does

- Request forms and approval routes that an admin can change, without affecting requests already submitted
- Approvals in sequence, with nobody able to approve their own request
- A full history of who did what, and when
- Lists and a dashboard limited to what each person may see
- Clear conflict messages when two people act on the same request

## Stack

.NET 10, ASP.NET Core Web API, EF Core, SQL Server, React, TypeScript, Vite, Tailwind CSS, xUnit and Playwright.

## Run it locally on Windows

You need the .NET 10 SDK (10.0.300 or a later 10.0 version), Node.js 24 and SQL Server LocalDB. Run these commands in PowerShell from the repository root.

1. Restore packages and tools:

   ```powershell
   dotnet tool restore
   dotnet restore FlowDesk.slnx
   npm --prefix web ci
   ```

2. Choose a password for the demo accounts. It needs at least 8 characters. It is stored in your user profile, not in the repository.

   ```powershell
   dotnet user-secrets set "Seed:DemoPassword" <your password> --project src/FlowDesk.Api
   ```

3. Create the database, demo accounts, request types and 30 sample requests:

   ```powershell
   dotnet run --project src/FlowDesk.Api -- migrate
   dotnet run --project src/FlowDesk.Api -- seed
   ```

4. Start the API and the web app in two terminals:

   ```powershell
   dotnet run --project src/FlowDesk.Api
   ```

   ```powershell
   npm --prefix web run dev
   ```

5. Open http://localhost:5173 and sign in with an account below.

To bring the sample data back to its original state, run the command below. It deletes every request in the database.

```powershell
$env:Seed__AllowReset = "true"
dotnet run --project src/FlowDesk.Api -- reset
```

To use a different SQL Server, set the `ConnectionStrings__FlowDesk` environment variable.

## Run it with Docker

Copy `.env.example` to `.env`, set both passwords, then run:

```shell
docker compose up --build
```

Open http://localhost:8080. This setup is for local demos only.

## Demo accounts

Every account uses the password you chose.

| Email | Roles | Approves as |
|---|---|---|
| requester@flowdesk.example, requester2@flowdesk.example | Requester | |
| manager@flowdesk.example, manager2@flowdesk.example | Requester, Approver | Manager |
| itlead@flowdesk.example | Approver | IT Lead |
| hrlead@flowdesk.example | Approver | HR Lead |
| procurement@flowdesk.example | Approver | Procurement Lead |
| finance@flowdesk.example | Approver | Finance |
| agent.it@flowdesk.example, agent.hr@flowdesk.example | Agent | |
| admin@flowdesk.example | Admin | |

Five wrong passwords lock an account for five minutes.

## Tests

```powershell
dotnet test --project tests/FlowDesk.UnitTests
dotnet test --project tests/FlowDesk.IntegrationTests
npm --prefix web run lint
```

The integration tests create their own LocalDB database and drop it afterwards. Set `FLOWDESK_TEST_SQL` to use another server.

The browser tests need the app running and the demo accounts seeded:

```powershell
npm --prefix tests/e2e ci
$env:E2E_DEMO_PASSWORD = "<your password>"
$env:E2E_BROWSER_CHANNEL = "msedge"
npm --prefix tests/e2e test
```

## Documentation

[Business requirements](docs/BRD.md) · [Software requirements](docs/SRS.md) · [Architecture](docs/architecture.md) · [Data model](docs/erd.md) · [API contract](docs/api.md) · [ADR-001](docs/ADR-001.md) · [Test report](docs/test-report.md) · [Deployment](docs/deployment.md) · [Demo script](docs/demo-script.md) · [Case study](docs/case-study.md) · [Progress](docs/progress.md)

An OpenAPI document is available at http://localhost:5080/openapi/v1.json in development.
