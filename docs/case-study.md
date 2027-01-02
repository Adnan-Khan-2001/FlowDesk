# FlowDesk: Case Study

FlowDesk is a web application for internal requests. Employees ask for things such as a laptop or an employment letter, the right people approve in order, and an agent does the work.

It is a personal demonstration project by Adnan Raees Khan, built with AI assistance. It has no real users, and all accounts and data are synthetic.

![Dashboard with open and overdue requests, and counts by status and type](screenshots/dashboard.png)

## The problem

When requests travel by email and chat, nobody can easily see who has to act next, who approved what, or which requests are late. FlowDesk gives each request one page with its status, its approvals and its full history.

## Constraints

- One application and one database, small enough for one person to explain.
- .NET 10, SQL Server and React, as set in the project specification.
- No paid services without a decision first.
- Docker could not run on the development machine, so the containers are built and tested in GitHub Actions.

## How it works

| Role | What they do |
|---|---|
| Requester | Fills in a form, submits it and follows its progress |
| Approver | Approves or rejects the step that belongs to their role |
| Admin | Designs request types and assigns approved requests |
| Agent | Starts and completes assigned work |

![A completed request with three approvals and its history](screenshots/request-history.png)

See the [architecture](architecture.md), [data model](erd.md) and [API contract](api.md) for diagrams and details.

## Design decisions

**Templates are versioned.** An admin can change a form or its approval steps at any time. Each change creates a new version, and a submitted request keeps the version it started with. The cost is that even a small correction needs a new version. [ADR-001](ADR-001.md) records the alternatives.

**The rules live in one place.** The `Request` class decides which actions are allowed, so no screen or endpoint can skip a rule. A unit test tries every action in every status.

**Visibility is part of the query.** Reads return only the requests a person may see. Opening another person's request gives the same answer as one that does not exist, so the application does not reveal it.

**Conflicts are detected, not overwritten.** Each request has a version stamp. If two managers approve at the same moment, one succeeds and the other is told that the request has changed. A unique index in the database is a second safeguard.

**One application, not several services.** Approving a request updates the request, its history and its notifications together. In a single database, that is one transaction.

## Two problems worth explaining

**A misleading "not found".** A browser test had two managers open the same request. After one approved it, the other was told that the request did not exist. The visibility rule was right that they could no longer act on it, but the message was wrong. The API now recognises this case and reports a conflict. Earlier tests had missed it because they covered only approvals at the same instant.

**A slow dashboard.** The sample data is small, so the queries were also checked against 50,000 synthetic requests. An approver's dashboard took 2.6 seconds, because one long "or" condition made the database test every request against every rule. Building a list of request IDs for each rule, with matching indexes, cut the data read from about 868,700 pages to 3,800. The dashboard now takes 0.3 to 0.5 seconds. The [query plan review](erd.md#query-plan-review) has the figures, including the indexes that were not worth adding.

## Testing

105 unit tests, 71 integration tests against a real SQL Server database, and 26 browser test runs at desktop and mobile sizes all pass. The [test report](test-report.md) links them to the requirements and lists what has not been tested.

## Limitations

- It has not been deployed to a public host or tested with many users at once.
- Approval steps run one after another. There are no parallel or conditional approvals.
- Notifications appear only inside the application, and refresh when the user changes page.
- There is no user management screen, single sign-on or file attachments.
- Date filters use UTC, so a request created near midnight can fall on the neighbouring day.

## My contribution and the use of AI

I provided the project specification, which sets the scope, the technology and six work stages with acceptance checks. I approved each stage before the next one began, including the changes to the specification listed in [SRS.md](SRS.md#changes-from-the-project-specification). I also corrected the direction where needed, such as simplifying the password rule after trying to sign in.

Claude, an AI assistant, wrote the code, tests and documentation within that process, and proposed the design decisions above for my approval.
