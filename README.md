# BugTrack

A bug & test case management system built with ASP.NET Core MVC, EF Core & SQL Server — modelling the core workflow QA teams use to log defects, design test cases, track execution results & link failures back to bugs.

Built as a portfolio project demonstrating practical understanding of software testing & quality assurance workflows, alongside coursework on the Full Stack Web & Software Development Occupational Certificate (NQF Level 5) at the Academic Institute of Excellence.

## Features

- **Bug tracking** — create, edit, delete & view bugs with Title, Description, Steps to Reproduce, Severity, Priority, Assigned To & a creation/update timestamp.
- **Bug status lifecycle** — enforced state machine (New → In Progress → Fixed → Retest → Closed / Reopened) via `BugStatusService`. Illegal transitions (e.g. jumping straight from New to Closed via Retest) are blocked server-side.
- **Test case management** — create, edit, delete & view test cases with Module, Preconditions, Steps, Expected Result & Priority.
- **Test run history** — every execution of a test case is logged as its own record (date, tester, actual result, Pass/Fail/Blocked, notes), rather than a single overwritten status field.
- **Bug-from-failed-run linking** — logging a Fail result against a test case offers the option to generate a linked bug directly, with the relationship tracked in both directions.
- **Dashboard** — stat tiles for total & open bugs, test case count & pass rate; bug breakdowns by priority and status; recent test runs & recent bugs.
- **Filtering & search** — bug list filterable by status, priority & severity; test case list filterable by module & priority, both with keyword search.

## Tech Stack

- ASP.NET Core 8 MVC, C#
- Entity Framework Core 8 (code-first, migrations)
- SQL Server (LocalDB for development)
- Razor Views, Bootstrap 5 with a custom "Warm Cream · Terracotta" design system (CSS-variable theme, light warm-cream chambers, warm brown ink, terracotta accent, glass panels, custom fonts)
- jQuery / jQuery Validation (client-side form validation)

## Data Model

| Entity | Key Fields |
|---|---|
| `Bug` | Id, Title, Description, StepsToReproduce, Severity, Priority, Status, CreatedDate, UpdatedDate, AssignedTo, LinkedTestRunId |
| `TestCase` | Id, Title, Module, Preconditions, Steps, ExpectedResult, Priority, CreatedDate, UpdatedDate |
| `TestRun` | Id, TestCaseId, ExecutedDate, ExecutedBy, ActualResult, Result, Notes, LinkedBugId |

A `TestCase` has many `TestRun`s. A `TestRun` may optionally link to a `Bug` if its result was a Fail. A `Bug` may optionally reference the `TestRun` that originated it.

## Getting Started

### Prerequisites
- .NET 8 SDK
- SQL Server LocalDB (included with Visual Studio) or a SQL Server instance

### Setup
1. Clone the repository.
2. Update the `DefaultConnection` string in `appsettings.json` if you're not using LocalDB.
3. Apply migrations & seed the database (this also happens automatically on first run via `Program.cs`):
   ```
   dotnet ef database update
   ```
4. Run the project:
   ```
   dotnet run
   ```
5. Navigate to `https://localhost:[port]` to view the dashboard.

On first run, the database is seeded with a small set of sample test cases, bugs & test runs so the dashboard & relationships are populated immediately.

## Project Status

Current version: **1.1.0** — see the [CHANGELOG](CHANGELOG.md) for the full change history.

v1.1.0 covers the core & extended scope defined in the project brief (status lifecycle, severity/priority split, test run history, bug-test run linking, dashboard & filtering), followed by a bug-hardening pass (delete guardrails, overposting & status-bypass fixes, transactional test runs) and a complete UI modernization with the Warm Cream · Terracotta theme. Out of scope for this version: multi-user accounts & role-based permissions, automated test execution, a Kanban-style board UI & notification alerts. These are documented as potential v2 additions in the project brief, not implemented here.

The project includes an automated test suite (xUnit + Moq + EF Core InMemory) covering the BugStatusService state machine, BugsController & TestCasesController actions, DbInitializer seeding, BugsApiController/TestCasesApiController/TestRunsApiController endpoints, and GlobalExceptionMiddleware handling — 84 tests in total.

## Improvements for Later

The following are intentionally out of scope for v1.1.0 and documented here for a future v2:

- **ASP.NET Core Identity** — add login, registration & user accounts so the app is no longer single-user/open-access.
- **Role-based permissions** — Admin, QA Tester & Staff roles with `[Authorize]` policies on bug/test-case management actions; replace free-text `AssignedTo`/`ExecutedBy` strings with real user FKs and an audit trail on status changes.
- **Real notifications** — replace the logging-only `INotificationService` with SMTP/email delivery (and optionally Slack) for bug status transitions and failed test runs.
- **API authentication** — secure `api/bugs`, `api/testcases` and `api/testruns` endpoints behind JWT/cookie auth instead of allowing anonymous access.

## Author

Angelo Puza
[github.com/Ang3loSP](https://github.com/Ang3loSP) | [angelo-puza-portfolio.netlify.app](https://angelo-puza-portfolio.netlify.app)
