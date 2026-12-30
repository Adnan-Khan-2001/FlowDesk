# FlowDesk: Deployment Guide

**Status:** not deployed. The release build has been run in production mode on the development machine, behind a simulated HTTPS proxy. No hosting has been set up, and any paid option needs the owner's approval first.

## What the host must provide

- ASP.NET Core 10, or the ability to run the [Dockerfile](../Dockerfile)
- A SQL Server database
- HTTPS
- A way to store settings and secrets outside the repository

The API and the web app are one deployment, so they share one address.

## Hosting options

Checked on 2026-12-30. Confirm the limits on the provider's page before signing up.

| Option | Cost | Limits to know about |
|---|---|---|
| Azure App Service (Free F1) with the [Azure SQL free offer](https://learn.microsoft.com/en-us/azure/azure-sql/database/free-offer?view=azuresql) | Free within limits | App: [60 CPU minutes a day](https://learn.microsoft.com/en-us/azure/azure-resource-manager/management/azure-subscription-service-limits), then it stops until the next day. Database: 100,000 vCore seconds a month; pauses after 15 idle minutes, so the first visit is slow. |
| Azure Container Apps with the Azure SQL free offer | Free within the [monthly grant](https://azure.microsoft.com/en-us/pricing/details/container-apps/) | 180,000 vCPU seconds and 2 million requests a month. Starts slowly after being idle. |
| [MonsterASP.NET free plan](https://www.monsterasp.net/.NET10-Hosting/) | Free, no card, according to the provider | One site and one 1 GB database on shared Windows hosting |
| Local demo with Docker Compose | Free | Nothing public; suits a screen share or a recorded walkthrough |

With the Azure SQL free offer, choose **auto-pause the database until next month** when the free amount runs out. The other choice bills for extra use and cannot be undone.

## Settings

Set these in the host's configuration, never in a file in the repository. `__` separates levels in environment variable names.

| Setting | Value |
|---|---|
| `ConnectionStrings__FlowDesk` | Connection string for the application's database login |
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `true` when the host ends HTTPS at a proxy, as Azure and most container hosts do. Set it only if visitors cannot reach the app without passing the proxy. |
| `ASPNETCORE_HTTPS_PORT` | `443`, so that plain HTTP requests are redirected |
| `DataProtection__KeysPath` | A folder that survives restarts, for container hosts. Without one, a restart signs everyone out. |

Do not set `Security__RequireHttps` to `false` on a public host.

## Release steps

Run these in PowerShell from the repository root.

1. Check that CI passed for the commit you are releasing.
2. Build the web app, then the release:

   ```powershell
   npm --prefix web ci
   npm --prefix web run build
   dotnet publish src/FlowDesk.Api -c Release -o publish
   ```

3. Back up the database if it holds anything you want to keep.
4. Update the database. Use a login that may change tables. The running application needs only the `db_datareader` and `db_datawriter` roles.

   ```powershell
   cd publish
   $env:ConnectionStrings__FlowDesk = "<migration connection string>"
   dotnet FlowDesk.Api.dll migrate
   ```

5. For a demo, create the accounts and sample data:

   ```powershell
   $env:Seed__DemoPassword = "<password for reviewers>"
   dotnet FlowDesk.Api.dll seed
   ```

6. Upload the contents of `publish` and start the application.
7. Check the release:
   - `/health` answers `Healthy`.
   - Opening the `http://` address leads to `https://`.
   - Signing in works, and the dashboard loads.
8. Close the PowerShell window, so the connection string and password do not stay in it.

## Reset the demo data

The sample dates are counted back from the day they are created, so an old demo shows most open requests as overdue. Reset it before a presentation, and regularly on a public host:

```powershell
$env:Seed__AllowReset = "true"
dotnet FlowDesk.Api.dll reset
```

This **deletes every request, request type and notification**, unlocks the accounts and creates the samples again. It does not change passwords. It refuses to run unless `Seed__AllowReset` is `true`, so leave that setting out of any database whose contents matter.

## Undo a release

Deploy the previous build again. An older build may not work after a migration that removes or renames something, so restore the backup in that case. The `ReportingIndexes` migration changes only indexes, so the build before it still works.

## Before sharing a public link

- Give reviewers the password directly. Do not put it in the repository.
- Everyone shares the demo accounts, including the admin account, so visitors can see and change each other's test data.
- Anyone can lock a demo account for five minutes by entering five wrong passwords. There is no limit on attempts by network address.
