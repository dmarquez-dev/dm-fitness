# DM Fitness

An ASP.NET Core API (`src/DMFitness.Web` and the layers behind it) and a React client
(`src/DMFitness.Client`). Today they hold the foundation (a health endpoint wired through every
layer, and a client health page that shows what the API returns), sign-in through DM Auth SSO, and
an exercise catalog seeded from free-exercise-db, listed together with a signed-in user's own
custom exercises, which that user creates, edits and deletes and nobody else sees.

DM Fitness will be a phone-first app for logging workouts and planning training programs. The
[vision](docs/vision.md) says what it is for, and the [roadmap](docs/roadmap.md) sets out the
milestones that get it there. The [deployment runbook](docs/deployment.md) covers production.

## Prerequisites

- **.NET SDK 10.** `global.json` pins `10.0.400` with `rollForward: latestPatch`.
- **Node.js.** Use Node 24 LTS or Node 26, and on Node 24 use 24.15.0 or later. jsdom 31
  declares engines `^22.22.2 || ^24.15.0 || >=26.0.0` and Vitest 5 declares
  `^22.12.0 || ^24.0.0 || >=26.0.0`, so npm warns on Node 24 below 24.15.0, Node 22 below
  22.22.2, Node 23 and 25, and anything older.
- **SQL Server**, as the local named instance `localhost\Dev`. The API's database lives there (see
  Database), and `dotnet test` needs it for the SQL Server integration tests (see API). Building
  and `/health` run without it.
- **The `dotnet-ef` tool**, to migrate and seed the database. `.config/dotnet-tools.json` pins its
  version, so install it with `dotnet tool restore` from the repository root, and again whenever
  that version changes. Until you do, `dotnet ef` fails in this repository, even if you have a
  global `dotnet-ef`.
- **Playwright's Chromium**, for `npm run test:e2e`. Install it once with
  `npx playwright install chromium` in `src/DMFitness.Client`. The end-to-end run starts the
  client's dev server on port 5173, so that port must be free (or already serving this client's
  dev server).

## API

Run these from the repository root.

```sh
dotnet build src/DMFitness.sln
dotnet test src/DMFitness.sln
dotnet run --project src/DMFitness.Web
```

The API listens on `http://localhost:5080`.

`dotnet test` needs SQL Server. The integration tests that read the exercise catalog run against a
real server, named by the environment variable `DMFITNESS_TEST_SQLSERVER`: a connection string
with no `Database` or `Initial Catalog` keyword. When it is unset or empty, they use the local
instance:

```text
Server=localhost\Dev;Integrated Security=True;TrustServerCertificate=True;Connect Timeout=5
```

Each SQL Server test class creates its own database, named `DMFitness_Test_` followed by a new
GUID, migrates and seeds it, and drops it when the class finishes. The tests never touch the
`DMFitness` database. Without a reachable server those tests fail rather than skip, and their
failure message names `DMFITNESS_TEST_SQLSERVER` and the server they tried, so `dotnet test` exits
non-zero on a machine without SQL Server.

## Database

The API reads its connection string from `ConnectionStrings:FitnessDb`, which
`appsettings.Development.json` sets to the `DMFitness` database on `localhost\Dev`. The API does
not migrate or seed at startup. Migrate the database and seed the exercise catalog from the
repository root:

```sh
dotnet tool restore
dotnet ef database update --project src/DMFitness.Infrastructure --startup-project src/DMFitness.Infrastructure --connection "Server=localhost\Dev;Database=DMFitness;Trusted_Connection=True;TrustServerCertificate=True"
```

It creates the database if it does not exist, applies the migrations, and then seeds the catalog:
876 exercises from [free-exercise-db](https://github.com/yuhonas/free-exercise-db) (the
Unlicense), vendored in `src/DMFitness.Infrastructure/Persistence/Seed/` with a `NOTICE.md`
recording the source commit. Seeding inserts only the exercises not already in the table and
never updates or deletes a row, so running the command again applies nothing and inserts nothing.

**If you already have a local database, run both commands again after you pull a new migration.** The
migration `AddDataProtectionKeys` is needed before sign-in works: the keys that protect the session
cookie are stored in the database, and without their table sign-in fails.

The migration `RemoveExerciseAttributes` drops the `Level`, `Category`, `Force`, `Mechanic` and
`Equipment` columns from `dbo.Exercises`, and their values with them. Reverting it re-adds the five
columns but does not restore their values: `Level` and `Category` come back as empty strings and
the other three as `NULL`, and seeding does not fill them, because it never updates a row.

The migration `AddUserSettings` adds the `UserSettings` table, which holds the weight unit of each
user who has saved one. A user without a row reads as `kg`. Reverting the migration drops the table,
and every saved unit with it.

In production, each API deploy applies the migrations and the seed. See the
[deployment runbook](docs/deployment.md).

## Client

Run the npm commands in `src/DMFitness.Client`.

```sh
cd src/DMFitness.Client
npm ci
npm run dev
npm run build
npm run lint
npm test
npm run test:e2e
```

- `npm ci` installs the locked dependencies.
- `npm run dev` serves the client on `http://localhost:5173`.
- `npm run build` type-checks and builds the production bundle.
- `npm run lint` runs ESLint.
- `npm test` runs the Vitest unit and component tests.
- `npm run test:e2e` runs the Playwright tests. The API is stubbed at the network layer, so no
  backend has to run.

The client reads the API's address from `VITE_API_BASE_URL`, which `.env.development` sets to
`http://localhost:5080`.

## CI/CD

`.github/workflows/ci-cd.yml`, named `CI/CD`, runs on every pull request into `main` and on every
push to `main`, and can be started by hand from the Actions tab.

Two jobs run every time. A pull request needs both to pass:

- **API checks** starts a SQL Server 2025 container (`mcr.microsoft.com/mssql/server:2025-latest`)
  for the tests, with an `sa` password generated during the run and masked in the log, and waits
  until it answers a query. It then runs `dotnet build src/DMFitness.sln` and
  `dotnet test src/DMFitness.sln`, in Release, with `DMFITNESS_TEST_SQLSERVER` pointing at that
  container.
- **Client checks** runs `npm ci`, `npm run lint`, `npm run build` and `npm test` in
  `src/DMFitness.Client`, on Node 26. It does not run `npm run test:e2e`.

The other five jobs run only on `main`:

- **Compute the version** works out the build's version from `DmFitnessMajorMinorVersion` in
  `Directory.Build.props`, the first-parent commit count of `main` and the commit's sha.
- **Package the API** publishes the API with that version and builds the migration bundle, which
  applies the migrations and the seed. It tests the bundle on an empty database.
- **Deploy the API to vm-shared** runs the bundle on the production server and replaces the API's
  files.
- **Package the SPA** builds the client for the production API address in
  `infra/dmfitness.bicepparam`.
- **Deploy the SPA to vm-shared** copies the client's files to its site.

Both package jobs wait for the two checks and the version, so nothing deploys when a check fails. The
API and the client deploy separately. The deploy jobs need the GitHub and Azure setup in the
[deployment runbook](docs/deployment.md), and fail without changing the server until it is done.

## Configuration

This section is about a developer machine. For production, where each setting comes from and how to
change it are in the [deployment runbook](docs/deployment.md).

- **Key Vault.** `KeyVault:Required` is `true` in `appsettings.json` and `false` in
  `appsettings.Development.json`. Any environment other than Development therefore needs both of
  these, and without either one the API stops at startup:
  - `KeyVault:Uri` is the address of the vault the API reads its secrets from.
  - `KeyVault:DataProtectionKeyId` is the `https` address of the Key Vault key that encrypts the
    stored Data Protection keys, which protect the session cookie. In Development it can stay unset:
    the keys are then stored in the database unencrypted.
- **Telemetry** is off unless an Application Insights connection string is set, through
  `APPLICATIONINSIGHTS_CONNECTION_STRING` or `AzureMonitor:ConnectionString`.
- **Authentication** is sign-in through DM Auth SSO, and it needs three keys:
  - `Authentication:DmAuth:Authority` is DM Auth's address. It must be an `https` address, or the
    API stops at startup. `appsettings.Development.json` sets it to `https://localhost:7259`.
  - `Authentication:DmAuth:ClientId` and `Authentication:DmAuth:ClientSecret` are the client id
    and secret DM Auth generates when you register DM Fitness as a client. No committed file holds
    them: set them with `dotnet user-secrets` locally, and in Key Vault everywhere else.

  If any of the three is missing or empty, the API stops at startup with an error that names the
  setting: `Authority`, `ClientId` or `ClientSecret`.

### Registering DM Fitness in DM Auth

Do this once, against a local DM Auth (`https://localhost:7259`). In DM Auth's dashboard, open
**Clients** and register a new client with:

- **Client type:** Confidential.
- **Redirect URI:** `http://localhost:5080/signin-oidc`. DM Auth accepts `http` here only because
  the host is `localhost`.
- **Allowed scopes:** `openid`, `profile`, `email` and `offline_access`.

DM Auth then shows the generated client id and client secret, once. Copy both before closing the
dialog: the secret is not shown again.

### Setting the client id and secret

Run these from the repository root, with the values DM Auth showed you in place of the
placeholders:

```sh
dotnet user-secrets set "Authentication:DmAuth:ClientId" "<client-id>" --project src/DMFitness.Web
dotnet user-secrets set "Authentication:DmAuth:ClientSecret" "<client-secret>" --project src/DMFitness.Web
```

User secrets live in your user profile, outside the repository, so they are never committed.

## Checking it by hand

The API starts only with the three DM Auth keys set (see Configuration).

1. Run the API: `dotnet run --project src/DMFitness.Web` (listens on `http://localhost:5080`).
2. Run the client: `npm run dev` in `src/DMFitness.Client` (serves `http://localhost:5173`).
3. Open `http://localhost:5173`. The health page shows `Healthy`, fetched from the running API;
   the browser's network tab shows the `/health` request. The page rendering `Healthy` from
   `:5080` while it is served from `:5173` is also the CORS check.
4. Stop the API and reload the page. It shows the error state instead.

Sign-in, which needs a local DM Auth running on `https://localhost:7259`, the client id and secret
set as above, and SQL Server with the database migrated (see Database):

1. Run the API and the client as above.
2. Open `http://localhost:5173` while signed out. The header shows **Sign in**.
3. Select **Sign in**. The browser goes to DM Auth; sign in there, and you come back to the client.
4. The header shows your name and **Sign out**.
5. Open `http://localhost:5173/account`. The **Account** page shows your name and email.
6. Select **Sign out**. The header shows **Sign in** again.

The exercise catalog, which needs SQL Server and sign-in as above:

1. Migrate and seed the database with the commands under Database. On a new database they apply
   `AddExerciseCatalog`, `AddDataProtectionKeys`, `AddCustomExercises`,
   `RemoveExerciseAttributes` and `AddUserSettings`; on one already migrated they apply nothing.
2. Run the API and the client as above.
3. In the browser's developer tools, switch to a phone-width viewport (for example 390 pixels
   wide), open `http://localhost:5173` and sign in.
4. Select **Exercises** in the header. The catalog lists seeded exercises, 20 to a page, under a
   count that reads `876 exercises`.
5. Type a word such as `curl` in **Search exercises** and select **Search**. The list and the
   count narrow to matching exercises.
6. Choose a value in the **Muscle** filter. The list and the count narrow again.
7. Select an exercise. Its detail page opens and shows its **Primary muscles** and, where the
   exercise has them, its **Secondary muscles** and **Instructions**.

Custom exercises, which need SQL Server and sign-in as above, a second user in your local DM Auth,
and a second browser profile to sign that user in:

1. Migrate the database with the commands under Database, so that it has
   `RemoveExerciseAttributes`.
2. Run the API and the client as above.
3. In the browser's developer tools, switch to a 360-pixel-wide viewport, open
   `http://localhost:5173`, sign in and select **Exercises** in the header.
4. Select **New exercise**. In the **New exercise** form, enter only a **Name**, such as
   `My Test Row`, and select **Create exercise**. The exercise's detail page opens and shows
   **Custom**, an **Edit** link and a **Delete** button.
5. Select **Exercises** in the header and choose **Mine** in **Source**. The list shows the new
   exercise, marked **Custom**.
6. Choose **All** in **Source**, type the name in a different case, such as `my test row`, in
   **Search exercises** and select **Search**. The list shows the exercise.
7. Select the exercise, then **Edit**. The **Edit exercise** form shows its current values. Change
   the **Name**, for example to `My Test Row Edited`, and select **Save changes**. The detail page
   shows the new name. Copy its address from the address bar.
8. In the second browser profile, open `http://localhost:5173` and sign in as the second user.
   Select **Exercises** in the header and choose **Mine** in **Source**. The list does not show
   the exercise. Choose **All**, type its name in **Search exercises** and select **Search**. The
   list does not show it either.
9. In the same profile, open the address you copied. The page shows **Exercise not found**.
10. Back in the first profile, on the exercise's detail page, select **Delete**. The **Delete
    exercise** confirmation names the exercise. Select its **Delete**. The list opens; choose
    **Mine** in **Source**, and the exercise is no longer there.

The weight unit, which needs SQL Server and sign-in as above:

1. Migrate the database with the commands under Database, so that it has `AddUserSettings`.
2. Run the API and the client as above.
3. Sign in and open `http://localhost:5173/account`. For a user who has never saved a unit, the
   **Weight unit** group shows **Kilograms (kg)** selected.
4. Choose **Pounds (lb)** and reload the page. **Pounds (lb)** is still selected.
5. Choose **Kilograms (kg)** and reload the page. **Kilograms (kg)** is selected.

Readiness, which needs SQL Server:

1. Migrate the database with the commands under Database, if you have not already.
2. Run the API: `dotnet run --project src/DMFitness.Web`.
3. Open `http://localhost:5080/health/ready`. It shows `status` `Healthy` with a `database` entry
   `Healthy`.
4. With SQL Server stopped, the same address shows `Unhealthy` and returns HTTP 503.
