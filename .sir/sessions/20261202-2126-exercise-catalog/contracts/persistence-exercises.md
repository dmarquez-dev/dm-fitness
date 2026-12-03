<!-- frozen: 20261202-2126-exercise-catalog, Gate 2 -->

# Exercise persistence, seed and design-time commands (contract)

Implemented by T2 (`src/DMFitness.Infrastructure`). Consumed by T4 (SQL Server integration tests,
which migrate a database, read the seed resource, and query the table directly as an independent
instrument) and T8 (README instructions). Declarations only.

## Table `dbo.Exercises`

Mapped from `Exercise` (`application-exercises.cs`) by an `IEntityTypeConfiguration<Exercise>` in
`src/DMFitness.Infrastructure/Persistence/Configurations/`. Every key and index name below is set
explicitly in that configuration, never left to EF's naming convention.

| Column | SQL type | Null | Notes |
|---|---|---|---|
| `Id` | `uniqueidentifier` | no | primary key `PK_Exercises`; EF Core sequential GUID generation (the provider default) |
| `CreatedAt` | `datetimeoffset` | no | |
| `SourceId` | `nvarchar(100)` | no | unique index `IX_Exercises_SourceId` |
| `Name` | `nvarchar(100)` | no | non-unique index `IX_Exercises_Name` (serves the list's `ORDER BY Name`) |
| `Force` | `nvarchar(50)` | yes | |
| `Level` | `nvarchar(50)` | no | |
| `Mechanic` | `nvarchar(50)` | yes | |
| `Equipment` | `nvarchar(50)` | yes | |
| `Category` | `nvarchar(50)` | no | |
| `PrimaryMuscles` | `nvarchar(max)` | no | JSON array of strings (EF Core primitive collection) |
| `SecondaryMuscles` | `nvarchar(max)` | no | JSON array of strings |
| `Instructions` | `nvarchar(max)` | no | JSON array of strings, in source order |

No other table is added. There is no owner column.

## Migration

The repository's first migration, named `AddExerciseCatalog`, in
`src/DMFitness.Infrastructure/Persistence/Migrations/` (with its designer file and
`FitnessDbContextModelSnapshot.cs`). It changes shape only: it creates the table and its key and
indexes, its `Down` drops the table, and it carries no `InsertData`, `UpdateData`, `DeleteData` or
`Sql` call. Seeding is not a migration operation.

## Seed resource

- File: `src/DMFitness.Infrastructure/Persistence/Seed/exercises.json`: the JSON array of
  free-exercise-db `dist/exercises.json` at commit `f00c92c7dcf1216a928a52c3706c7ce8e2f71ed5`, in
  the upstream order, with the `images` key removed from every record and nothing else changed (876
  records; keys `name, force, level, mechanic, equipment, primaryMuscles, secondaryMuscles,
  instructions, category, id`).
- Embedded in the Infrastructure assembly with manifest resource name exactly
  `DMFitness.Infrastructure.Persistence.Seed.exercises.json` (set with `LogicalName`), so a consumer
  can read it with `typeof(<any Infrastructure type>).Assembly.GetManifestResourceStream(...)`. The
  integration tests read it this way to compute expected values independently of the API.
- Beside it, `src/DMFitness.Infrastructure/Persistence/Seed/NOTICE.md` records the source URL
  `https://github.com/yuhonas/free-exercise-db`, the commit
  `f00c92c7dcf1216a928a52c3706c7ce8e2f71ed5`, the licence (the Unlicense), the sha256 of the upstream
  `dist/exercises.json` (`5bb747e3fc658f095a60dcbf6d53c96627acdcc6ffb6fffde86f7e26995d40bf`), and
  that the `images` field was removed.

## Seeding

- Configured on `FitnessDbContext` itself (its `OnConfiguring`), so every way the context is built
  (the Web host's registration, the design-time factory, and a test host) seeds: both
  `UseSeeding` and `UseAsyncSeeding`, with the same logic.
- Runs after every `Migrate`/`MigrateAsync`, `EnsureCreated`/`EnsureCreatedAsync` and
  `dotnet ef database update`, whether or not a migration was applied (EF Core behaviour).
- Idempotency guarantee consumers may rely on: one run inserts an `Exercise` for every seed record
  whose `id` is not already a `SourceId` in the table, and does nothing else. It never updates or
  deletes a row. On an empty table it inserts all 876; run again it inserts none and leaves every
  existing row's `Id` and `CreatedAt` unchanged; with one row deleted it inserts exactly that one.
- Seed record to entity: `id` -> `SourceId`, `name` -> `Name`, and every other key to the property
  of the same name; JSON `null` stays null.
- Errors: a missing resource or a record the `Exercise` constructor rejects throws (the
  `DomainException` or an `InvalidOperationException` naming the record's `id`); seeding is not
  partially committed past the failing save.

## Test seam

`src/DMFitness.Infrastructure/DMFitness.Infrastructure.csproj` declares
`<InternalsVisibleTo Include="DMFitness.Tests.Integration" />`, so the integration tests resolve the
internal `FitnessDbContext` from a test host's services to call `Database.MigrateAsync()` /
`Database.Migrate()` and to query `dbo.Exercises`. Consumer: T4.

## Design-time commands

- `Microsoft.EntityFrameworkCore.Design` 10.0.15 (MIT) is referenced by the Infrastructure project
  with `PrivateAssets="all"`. An `IDesignTimeDbContextFactory<FitnessDbContext>` in
  `src/DMFitness.Infrastructure/Persistence/` builds the context with SQL Server, taking the
  connection string from the environment variable `ConnectionStrings__FitnessDb` when it is set and
  otherwise configuring SQL Server with no connection string (so model-only commands need no
  database, and `database update` takes `--connection`). It does not run `Program.cs`, so no DM Auth
  setting is needed at design time.
- The commands, run from the repository root with the `dotnet-ef` 10 global tool, are exactly:

  ```sh
  dotnet ef migrations has-pending-model-changes --project src/DMFitness.Infrastructure --startup-project src/DMFitness.Infrastructure
  dotnet ef database update --project src/DMFitness.Infrastructure --startup-project src/DMFitness.Infrastructure --connection "Server=localhost\Dev;Database=DMFitness;Trusted_Connection=True;TrustServerCertificate=True"
  ```

  The second applies the migration and then seeds (through `UseSeeding`); run again, it applies
  nothing and inserts nothing. The API itself does not migrate or seed at startup.
