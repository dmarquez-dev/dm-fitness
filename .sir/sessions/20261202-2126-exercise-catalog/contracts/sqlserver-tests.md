<!-- frozen: 20261202-2126-exercise-catalog, Gate 2 -->

# SQL Server integration tests: configuration and CI (contract)

Implemented by T4 (`tests/DMFitness.Tests.Integration` and `.github/workflows/ci.yml`). Consumed by
T8 (README and CLAUDE.md state what the suites need). Declarations only. This is the Gate 2 choice
for DoD7 (spec Assumptions: real SQL Server through a configured server, no new NuGet package).

## Which server

- The environment variable `DMFITNESS_TEST_SQLSERVER` holds a SQL Server connection string **without**
  a `Database` / `Initial Catalog` keyword.
- When it is unset or empty, the tests use exactly
  `Server=localhost\Dev;Integrated Security=True;TrustServerCertificate=True;Connect Timeout=5`
  (the local named instance the README already requires).
- The existing `DMFitnessApiFactory` and every test that uses it keep the unreachable connection
  string and are unchanged; only the new SQL Server tests use the server above.

## Isolation

- Each SQL Server test class creates its own database named `DMFitness_Test_` followed by 32
  lowercase hex digits (a new GUID, format `N`), migrates it with the application's migration (which
  seeds it), and drops it when the class's fixture is disposed. No test class shares a database with
  another, and no test depends on rows another test changed.
- A test that changes rows (the seeding tests) works on a database no other test reads.
- The tests never create, alter or drop the `DMFitness` database or any database whose name does
  not start with `DMFitness_Test_`.

## No reachable server: fail, never skip

When the server cannot be reached or a database cannot be created, every SQL Server test **fails**;
none is skipped or silently passed. The failure message contains the text `DMFITNESS_TEST_SQLSERVER`
and the server name it tried, so the reader knows what to set. `dotnet test src/DMFitness.sln`
therefore exits non-zero on a machine without SQL Server. No test in these classes uses `Skip`,
`Assert.Skip`, `SkipUnless`, a conditional fact, or an early `return` on connection failure.

## CI

The `api` job of `.github/workflows/ci.yml` (runs-on `ubuntu-latest`, unchanged) starts SQL Server
from the image `mcr.microsoft.com/mssql/server:2025-latest` with `ACCEPT_EULA=Y`, waits until it
accepts a query, and runs the existing Build and Test steps with `DMFITNESS_TEST_SQLSERVER` set to a
connection string for that server (`Server=localhost,1433;User ID=sa;Password=<generated>;TrustServerCertificate=True`).
The `sa` password is generated during the run and masked in the log; no password value is written in
the workflow file. The `client` job is unchanged.
