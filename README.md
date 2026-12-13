# Shortify

Shortify is a URL shortener in development. Phase 2 adds a SQL Server schema and integration tests to the React and ASP.NET Core foundation. Link creation and redirects are future work.

## Architecture

The backend is one ASP.NET Core 10 application. The API is the only executable. The BLL and DAL compile into libraries that ship with it. Splitting the code this way makes responsibilities clear without requiring network calls between layers.

Direct project references follow **API → BLL → DAL**. The API entry point registers the DAL context through the transitive reference supplied by the BLL. Controllers handle HTTP and never query a database. Future business rules belong in BLL services.

```text
backend/
  Shortify.slnx
  src/
    Shortify.API/               Controllers, middleware, configuration and DI
    Shortify.BLL/               Business services, interfaces, DTOs and validation
    Shortify.DAL/               Entities, EF Core context, mappings and migrations
  tests/
    Shortify.UnitTests/         Layer dependency checks and future business rules
    Shortify.IntegrationTests/  HTTP tests and isolated SQL Server tests
frontend/
  src/                          React and TypeScript connection status page
  vite.config.ts                React, Tailwind CSS and development proxy
```

## SQL Server setup

Use a local default SQL Server instance with Windows Authentication. Reserve two database names exclusively for this project, `Shortify` and `Shortify_Tests`. Check the names are unused before first setup. If you lack creation permissions, ask the instance administrator to provision just these databases.

Run these commands from the repository root in PowerShell on a fresh checkout. The connection examples use Windows identity and trust the local development certificate. Use a validated certificate outside local development. User Secrets keeps settings outside Git but does not encrypt them.

```powershell
dotnet tool restore
dotnet restore backend/Shortify.slnx
$api = 'backend/src/Shortify.API'
dotnet user-secrets set 'ConnectionStrings:Shortify' 'Server=localhost;Database=Shortify;Integrated Security=True;Encrypt=True;TrustServerCertificate=True' --project $api
dotnet user-secrets set 'ConnectionStrings:ShortifyTests' 'Server=localhost;Database=Shortify_Tests;Integrated Security=True;Encrypt=True;TrustServerCertificate=True' --project $api
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet tool run dotnet-ef database update --project backend/src/Shortify.DAL --startup-project $api
```

EF Core creates the development database from the DAL migrations. The API does not apply migrations on startup. The test fixture applies the same migrations to the separate local test database and rolls back each test transaction on disposal.

### Data model

- Each short link can have many click events. A required foreign key prevents orphan clicks and blocks physical deletion of a link with click history.
- A unique, case-sensitive short code index preserves the full Base62 alphabet. Deleted links keep their codes reserved. The creation date and ID index supports stable ordering.
- Clicks contain only an ID, link ID and timestamp. Indexes support time ranges across all links and for a single link.
- EF converts DateTimeOffset values to UTC datetime2 and restores a zero offset on read. SQL Server supplies UTC creation and click times by default. Any direct SQL writes must also use UTC.

## Run locally on Windows

Use the .NET 10 SDK (10.0.401 with latestPatch roll-forward), Node.js 24 and npm. Run these commands from the repository root in PowerShell.

In the first terminal, start the API.

```powershell
dotnet restore backend/Shortify.slnx
dotnet run --project backend/src/Shortify.API --launch-profile http
```

In a second terminal, install the locked dependencies and start Vite.

```powershell
npm.cmd --prefix frontend ci
npm.cmd --prefix frontend run dev
```

Open [Shortify](http://127.0.0.1:5173/). The status should read **API connected**. Use Ctrl+C in each terminal to stop the servers.

Vite forwards requests for `/health` and `/api` to the API on port 5080. The browser can use relative URLs without a separate cross-origin policy. Both development servers listen on loopback using local HTTP.

- [API health](http://127.0.0.1:5080/health) checks that the API can respond. It does not test a database.
- [Proxied health](http://127.0.0.1:5173/health) checks the Vite connection.
- [OpenAPI JSON](http://127.0.0.1:5080/openapi/v1.json) is available in Development only.

## Verify

After restoring dependencies, run these checks from the repository root.

```powershell
dotnet build backend/Shortify.slnx
dotnet test backend/Shortify.slnx --no-build
npm.cmd --prefix frontend run lint
npm.cmd --prefix frontend run build
```

The architecture tests inspect direct project references in the source checkout. The integration tests start an in-memory API host and verify the health response and environment-specific OpenAPI access. Frontend checks cover linting, TypeScript and the production build.

## Roadmap

Next comes shortening and redirection, followed by management and basic click analytics. Authentication and link ownership are required before public access. Browser and device analytics, account recovery, Docker and deployment are deferred until the core application is complete.
