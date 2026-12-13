# Shortify

Shortify is a URL shortener in development. Phase 1 provides a working React-to-API connection. Link creation, storage and redirection are future work.

## Architecture

The backend is one ASP.NET Core 10 application. The API is the only executable. The BLL and DAL compile into libraries that ship with it. Splitting the code this way makes responsibilities clear without requiring network calls between layers.

Direct project references follow **API → BLL → DAL**. Controllers handle HTTP and delegate business decisions to services. They never query a database. The API may reference the DAL later for dependency registration only. If that becomes necessary, update the architecture test to allow that specific reference.

```text
backend/
  Shortify.slnx
  src/
    Shortify.API/               Controllers, middleware, configuration and DI
    Shortify.BLL/               Business services, interfaces, DTOs and validation
    Shortify.DAL/               Entities, EF Core context, mappings and migrations
  tests/
    Shortify.UnitTests/         Layer dependency checks and future business rules
    Shortify.IntegrationTests/  HTTP tests using WebApplicationFactory
frontend/
  src/                          React and TypeScript connection status page
  vite.config.ts                React, Tailwind CSS and development proxy
```

BLL and DAL are intentionally empty. Short code generation belongs in the BLL. PostgreSQL integration belongs in the DAL. No database or Docker setup is needed for Phase 1.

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

Next comes local PostgreSQL and EF Core setup, followed by shortening, redirects, management and basic click analytics. Authentication and link ownership are required before public access. Browser and device analytics, account recovery, Docker and deployment are deferred until the core application is complete.
