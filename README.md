# Braemer Legacy: legacy shipbroking CRM (.NET 11)

Braemer Legacy (`braemer-legacy`) is a deliberately **legacy-style** CRM for a dry bulk, tanker and gas shipbroking desk. It is the "before" system for a migration exercise: the plan is to move it to **Spring Boot + React** with a **Jenkins** CI/CD pipeline. This repo only contains the legacy .NET system.

The company, people, vessels and IMO numbers in the seed data are all made up.

## What the business does (and what the app models)

| Area | What it is | Tables |
|---|---|---|
| Companies & contacts | Shipowners, charterers, traders, operators and agents, with KYC status and an account manager | `tblCompany`, `tblContact` |
| Vessels / position list | The fleet the desks track: type, DWT, owner, where and when each ship is open | `tblVessel`, `tblVesselType`, `tblPort` |
| Enquiries | A charterer's cargo or period requirement (laycan, load/discharge port, quantity, target rate) | `tblEnquiry` |
| Offers | Owners' indications, firm offers and counters against an enquiry | `tblOffer` |
| Fixtures | The concluded charter: "on subs", then "fixed clean", then completed or failed | `tblFixture` |
| Commissions | The brokerage invoice raised to the owner and how it is split between brokers | `tblCommission`, `tblCommissionSplit` |
| Activity | Calls, emails, meetings, notes and market commentary | `tblActivity` |
| Plumbing | Users and roles, offices, FX rates, settings, audit log | `tblUser`, `tblOffice`, `tblFxRate`, `tblSystemSetting`, `tblAuditLog` |

**The main workflow:** enter an enquiry, then record offers (the app suggests open tonnage that fits the laycan). Accepting an offer creates a fixture **on subjects**. Lifting subs marks it **fixed**, and a database trigger then raises the commission invoice, splits it 100% to the broker, moves the enquiry to Fixed and rolls the vessel's open date forward. Failing subs puts the enquiry back to Working.

Seed data: 4 offices, 22 users, 38 companies, 137 contacts, 96 vessels, 36 ports, 170 enquiries, about 410 offers, 109 fixtures, 87 commission invoices and about 650 activity entries, covering January 2024 to January 2027.

## Running it

You need the **.NET 11 SDK** (11.0.100 or later; `global.json` pins the feature band). There is nothing else to install: the database is a SQLite file that is created and seeded on first run.

```bash
dotnet build
dotnet run --project src/BraemerLegacy.Web          # http://localhost:5080
dotnet test                                        # 11 tests
dotnet run --project src/BraemerLegacy.BatchJobs     # nightly housekeeping (ALL | OVERDUE | KYC | OFFERS | POSITIONS | EXPORT)
```

To reset the data, delete `src/BraemerLegacy.Web/App_Data/BraemerLegacy.db` and restart.

**Logins** (every seeded user's password is `Password1`):

| User | Role |
|---|---|
| `admin` | Admin, so it sees everything, can approve KYC and write off invoices |
| `hfraser` | Dry cargo desk head in London (can re-split commissions) |
| `slaing` | Tanker desk head |
| `pnatarajan` | Dry cargo broker |
| `fgrant` | Accounts (can mark invoices paid) |

## Why .NET 11 and not .NET Framework 4.x?

A real system like this would be ASP.NET MVC 5 or Web Forms on .NET Framework 4.x, hosted on IIS with SQL Server. That stack only builds on Windows, which would make the later Jenkins work painful and stop it running on Linux or in containers.

So this app runs on **.NET 11 (ASP.NET Core MVC)** but is written the way a 2010-era codebase that was lifted onto Core with the fewest possible changes would look:

- **`Web.config` / `App.config`** are still the source of settings, read by a home-grown `ConfigurationManager`. There is no `appsettings.json` and no dependency injection.
- **A static `SqlHelper`** (in the style of the old Data Access Application Block) with raw ADO.NET. Everything flows as `DataTable` and `DataRow`, all the way into the Razor views.
- **"Stored procedures"** are `db/procedures/usp_*.sql`, called by name through `SqlHelper.ExecuteProcedure("usp_...", "@Param", value)`. SQLite has no stored procedures, so these stand in for the T-SQL procedures the production SQL Server had (one T-SQL original is in `db/sqlserver/`).
- **Business rules live in database triggers** as well as in fat controllers.
- **Session-based "forms auth"** in a `BaseController`, with roles stored as a CSV string.
- **Static DAL classes**, static caches, magic-number status codes, inline SQL, `ViewBag` everywhere and jQuery.
- **An XML web service** at `/Services/BraemerLegacyService.asmx/*` that stands in for an old `.asmx` SOAP endpoint that other systems still call.

The trade-off is that it isn't byte-for-byte Framework code, for example `Controller` comes from `Microsoft.AspNetCore.Mvc`. But every pattern you would have to untangle in a real migration is here, and it builds and runs anywhere.

## Project layout

```
BraemerLegacy.sln
db/
  schema.sql                 tables, indexes, triggers (fixture lifecycle rules)
  seed.sql                   seed data
  procedures/usp_*.sql       17 "stored procedures"
  sqlserver/                 notes and a sample of the production T-SQL
src/
  BraemerLegacy.Common/        ConfigurationManager, Constants (status codes), FreightCalculator, Utils, Logger
  BraemerLegacy.Data/          SqlHelper, DbInitializer, static *DAL classes
  BraemerLegacy.Web/           MVC controllers and Razor views, Web.config, App_Data/ (SQLite DB and logs)
  BraemerLegacy.BatchJobs/     nightly console job (overdue invoices, KYC expiry, stale positions, CSV export)
tests/
  BraemerLegacy.Tests/         MSTest: freight maths and DB/trigger behaviour
```

## Screens

Dashboard, Enquiries (list, create, detail with offers, suggested tonnage and activity), Position list (filter and export), Vessel detail (update position), Fixtures (list, detail, recap text, lift or fail subs, commission splits), Companies (search, sort, page, detail with fleet, fixtures and contacts, create and edit with KYC rules), Activity log, Commissions (outstanding and overdue, mark paid, write off), Reports (broker league table, fixtures by month, KYC attention list, audit log) and Admin (users, settings, cache).

## Legacy smells: the migration's to-do list

These are deliberate. Each one is something the Spring Boot and React version should fix, and the tests or behaviour around it should be preserved.

| # | Smell | Where |
|---|---|---|
| 1 | Commission maths exists twice: in C# (`FreightCalculator`) and in SQL (`trg_tblFixture_OnFixed`) | Common, `schema.sql` |
| 2 | Triggers change other tables (enquiry status, vessel status and open date, invoice and split creation) | `schema.sql` |
| 3 | `DataTable` and `DataRow` passed into views. There are no models or DTOs | all controllers and views |
| 4 | Fat controllers. Fixture creation logic lives in `EnquiryController.AcceptOffer` | Web/Controllers |
| 5 | Unsalted SHA1 passwords and session auth with CSV roles | `Utils.HashPassword`, `BaseController` |
| 6 | Magic-number statuses repeated in C#, SQL procedures and triggers | `Constants.cs`, `db/` |
| 7 | Static, never-invalidated, non-thread-safe lookup cache | `LookupDAL` |
| 8 | Sort column built by string concatenation with a home-made "whitelist" | `CompanyDAL.Search` |
| 9 | Reference numbers created with `MAX()+1`, which has a known race | `usp_NextReference` |
| 10 | FX conversion done in the controller on one page and in SQL on another | `CommissionController`, `usp_Report_BrokerLeague` |
| 11 | A view runs a query itself (commission splits) | `Views/Fixture/Details.cshtml` |
| 12 | One Worldscale flat rate for every route | `FreightCalculator`, `tblSystemSetting` |
| 13 | Shared API key in the query string for the XML service | `ServicesController` |
| 14 | A paged search and its count procedure must be kept in sync by hand | `usp_Company_Search*` |
| 15 | Seed IMO numbers fail the check-digit validation that new vessels must pass | `VesselController.IsValidImo` |
| 16 | No migrations. The schema is created by running scripts by hand | `DbInitializer` |
| 17 | Very few tests (11), so behaviour is only pinned at the edges | tests/ |

## Integration contract to preserve

`GET /Services/BraemerLegacyService.asmx/GetPositionList?segment=DRY&apiKey=fd-legacy-key`, plus `GetFixtures?year=2026` and `GetCommissionInvoices`. These return DataSet-style XML (root element in the `http://tempuri.org/` namespace, one element per row, one child element per column). The comments in the code say downstream systems depend on these element names.

## Suggested next phase (not built here)

- **Spring Boot:** turn each area (companies, vessels, enquiries and offers, fixtures, commissions, activity) into a REST resource with JPA entities. Move the trigger logic into a `FixtureService`, using a state machine for enquiry and fixture status. Use Flyway migrations, BCrypt with Spring Security, and keep the XML endpoints as a compatibility controller.
- **React:** the screens listed above, calling the new APIs.
- **Jenkins:** build and test the .NET legacy app (to pin current behaviour), then the Spring Boot and React apps. Package them as containers and deploy, so you can strangle the old app one area at a time.
