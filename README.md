# DM Fitness

An ASP.NET Core API (`src/DMFitness.Web` and the layers behind it) and a React client
(`src/DMFitness.Client`). Today they hold the foundation: a health endpoint wired through every
layer, and a client health page that shows what the API returns.

DM Fitness will be a phone-first app for logging workouts and planning training programs. The
[vision](docs/vision.md) says what it is for, and the [roadmap](docs/roadmap.md) sets out the
milestones that get it there.

## Prerequisites

- **.NET SDK 10.** `global.json` pins `10.0.400` with `rollForward: latestPatch`.
- **Node.js.** Use Node 24 LTS or Node 26, and on Node 24 use 24.15.0 or later. jsdom 31
  declares engines `^22.22.2 || ^24.15.0 || >=26.0.0` and Vitest 5 declares
  `^22.12.0 || ^24.0.0 || >=26.0.0`, so npm warns on Node 24 below 24.15.0, Node 22 below
  22.22.2, Node 23 and 25, and anything older.
- **SQL Server**, as the local named instance `localhost\Dev`. It is needed only for the readiness
  check (`/health/ready`). Building, the test suites and `/health` run without it.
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

## CI

`.github/workflows/ci.yml` runs on every pull request into `main`, and can be started by hand
from the Actions tab. It has two jobs, and any failing command fails the check.

- **api** runs `dotnet build src/DMFitness.sln` and `dotnet test src/DMFitness.sln`, in Release.
- **client** runs `npm ci`, `npm run lint`, `npm run build` and `npm test` in
  `src/DMFitness.Client`, on Node 26. It does not run `npm run test:e2e`.

## Configuration

- **Key Vault.** `KeyVault:Required` is `true` in `appsettings.json` and `false` in
  `appsettings.Development.json`. Any environment other than Development therefore needs
  `KeyVault:Uri`; without it the API stops at startup.
- **Telemetry** is off unless an Application Insights connection string is set, through
  `APPLICATIONINSIGHTS_CONNECTION_STRING` or `AzureMonitor:ConnectionString`.
- **Authentication** is deliberately absent. Sign-in through DM Auth SSO comes later.

## Checking it by hand

1. Run the API: `dotnet run --project src/DMFitness.Web` (listens on `http://localhost:5080`).
2. Run the client: `npm run dev` in `src/DMFitness.Client` (serves `http://localhost:5173`).
3. Open `http://localhost:5173`. The health page shows `Healthy`, fetched from the running API;
   the browser's network tab shows the `/health` request. The page rendering `Healthy` from
   `:5080` while it is served from `:5173` is also the CORS check.
4. Stop the API and reload the page. It shows the error state instead.

Readiness, which needs SQL Server:

1. Create the empty database once:

   ```sh
   sqlcmd -S localhost\Dev -E -C -Q "CREATE DATABASE DMFitness"
   ```

2. Run the API: `dotnet run --project src/DMFitness.Web`.
3. Open `http://localhost:5080/health/ready`. It shows `status` `Healthy` with a `database` entry
   `Healthy`.
4. With SQL Server stopped, the same address shows `Unhealthy` and returns HTTP 503.
