# Shortify

Shortify is a URL shortener in development. The React homepage creates links through the ASP.NET Core API. The API manages case-sensitive short links, redirects visitors and records clicks in SQL Server. Keep both servers on loopback because management is unauthenticated.

## Architecture

The backend is one ASP.NET Core 10 application. The API is the only executable. The BLL and DAL compile into libraries that ship with it. Splitting the code this way makes responsibilities clear without requiring network calls between layers.

Direct project references follow **API → BLL → DAL**. The API entry point registers the DAL context through the transitive reference supplied by the BLL. Controllers handle HTTP and never query a database. BLL services validate input, allocate codes and resolve destinations.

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
  src/                          React pages, components, hooks, types, validation and API client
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

EF Core creates the development database from the DAL migrations. The API does not apply migrations on startup. The test fixture applies the same migrations to the separate local test database. Database tests roll back their transactions. HTTP tests commit across requests and clean up only their own unique destinations.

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

Open [Shortify](http://127.0.0.1:5173/), enter a destination URL and choose **Shorten URL**. Advanced options accept a custom alias, title and local expiration time. The form sends the time in UTC. Use **Copy link** or open the returned URL to test the redirect. Theme preferences persist in this browser. Use Ctrl+C in each terminal to stop the servers.

Vite forwards requests for `/health` and `/api` to the API on port 5080. The browser can use relative URLs without a separate cross-origin policy. Both development servers listen on loopback using local HTTP.

- [API health](http://127.0.0.1:5080/health) checks that the API can respond. It does not test a database.
- [Proxied health](http://127.0.0.1:5173/health) checks the Vite connection.
- [OpenAPI JSON](http://127.0.0.1:5080/openapi/v1.json) is available in Development only.

## Try the API

Start the API as above. No frontend is required. In another PowerShell terminal run the following commands. This creates a real development link and records one click. The final command prints the response headers without following the redirect.

```powershell
$body = @{ originalUrl = 'https://example.org/guide'; title = 'Guide' } | ConvertTo-Json
$link = Invoke-RestMethod -Method Post -Uri 'http://127.0.0.1:5080/api/links' -ContentType 'application/json' -Body $body
$link
curl.exe -sS -D - -o NUL $link.shortUrl
```

- `POST /api/links` returns 201 with the generated URL in both the Location header and the JSON response. Set `PublicBaseUrl` in API configuration to match the address visitors use. The API does not use the incoming Host header to build links.
- Supply an absolute HTTP(S) `originalUrl` of up to 2048 characters without credentials. Validation does not contact the destination. Optional fields are `title` (150 characters), `expiresAt` (future ISO 8601 timestamp with UTC offset) and `customAlias` (3–30 ASCII letters, digits, hyphens or underscores).
- Reserved routes are excluded regardless of case. Other codes are case-sensitive. Invalid requests return 400, taken aliases return 409 and five unsuccessful automatic allocation attempts return 503.
- `GET /{shortCode}` returns a non-cacheable 302. Missing, disabled and deleted links return 404. Expired links return 410. A failed click insert is logged and the visitor can still redirect. Clicks count requests, including automated visitors.

## Manage links

Open the [dashboard](http://127.0.0.1:5173/dashboard) to create, copy, edit, disable or delete links. Select a summary card to filter by status. The cards use the API's total count for each status across all pages, independent of the current search. Search, sorting and paging run on the server. Changing a link invalidates the cached list and totals.

The editor preserves omitted fields. Clear the expiration to remove it, or enter a new local time. Deleting a link requires confirmation and keeps its code reserved.

| Method | Path | Result |
|---|---|---|
| GET | `/api/links` | 200 with items, page, pageSize and totalCount |
| GET | `/api/links/{id}` | 200 with one link including clickCount, status and isActive |
| PATCH | `/api/links/{id}` | 200 with the updated link |
| DELETE | `/api/links/{id}` | 204 after soft deletion |

Use the numeric ID returned by creation. Deleted links return 404 and disappear from lists. Click history is preserved and the code stays reserved.

List example: `GET /api/links?page=1&pageSize=10&search=guide&status=active&sortBy=clickCount&sortOrder=desc`

- Page numbers start at 1. Page size defaults to 10 and accepts 1–100. Search matches a substring of the title, original URL or case-sensitive code.
- Status accepts `active`, `disabled` or `expired`. Expiration takes precedence in management views. A disabled link still returns 404 on redirect.
- Sort by `createdAt` (default) or `clickCount` in `asc` or `desc` (default) order. Higher IDs come first for ties.
- PATCH accepts a JSON object containing any of `originalUrl`, `title`, `expiresAt` and `isActive`. Omitted fields are preserved. Explicit null clears the title or expiration. Use a future date with an offset to set expiration. Empty updates, code changes and invalid values return 400.

After creating a link above, try the following in the same terminal.

```powershell
$endpoint = "http://127.0.0.1:5080/api/links/$($link.id)"
Invoke-RestMethod -Uri $endpoint
$update = @{ title = 'Updated guide'; expiresAt = $null; isActive = $false } | ConvertTo-Json
Invoke-RestMethod -Method Patch -Uri $endpoint -ContentType 'application/json' -Body $update
```

The API configuration section `RateLimiting` sets per-IP fixed windows. Defaults allow 10 creations, 60 management requests and 300 redirects in independent 60-second windows. Excess requests receive a 429 problem response with Retry-After. Counters are in memory and reset on restart.

## Click analytics

The dashboard shows all non-deleted links, independently of the management table filters. Pick the last 7, 30 or 90 days. Select a ranked link, table title or click count to open its details. Use the refresh button to request fresh analytics.

| Endpoint | Scope |
|---|---|
| `GET /api/analytics/overview?days=7` | Daily clicks and up to five links ranked by clicks in the selected period, with ID as the tie-breaker |
| `GET /api/links/{id}/analytics?days=30` | Daily clicks for one link and its metadata, including lifetime click count |

The default is seven UTC calendar days, starting at midnight six days ago and ending at the current instant. Unsupported periods return 400. SQL Server groups the requests by UTC date. The service fills missing days with zero and derives the period total and today's count from those groups. Disabled and expired links retain their history. Soft-deleted links are excluded from the overview and return 404 on the details endpoint.

Each click represents a recorded redirect request. Repeated visits and automated traffic can contribute multiple clicks. Shortify does not identify unique visitors.

## Verify

After restoring dependencies, run these checks from the repository root.

```powershell
dotnet build backend/Shortify.slnx
dotnet test backend/Shortify.slnx --no-build
npm.cmd --prefix frontend run lint
npm.cmd --prefix frontend test
npm.cmd --prefix frontend run build
```

Unit tests check layer dependencies, URL and alias rules, and generated code format. Integration tests host the API in memory with real SQL Server storage for link tests. They cover concurrent alias claims, retries, expiry, error responses, redirects and clicks. Frontend checks cover linting, TypeScript and the production build.

## Roadmap

Authentication and link ownership are required before public access. Browser and device analytics, account recovery, Docker and deployment are deferred until the core application is complete.
