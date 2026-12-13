# Shortify

Shortify creates case-sensitive short links, redirects visitors and reports clicks. The dashboard supports search, editing, expiration, disabling and soft deletion.

**Local use only.** Sign in to create links, manage them or view analytics. Anyone with a short URL can follow it. Keep both servers on loopback. Avoid sensitive destinations, titles and query strings. The database retains URLs and click history after soft deletion.

## Stack and architecture

- **Frontend** — React 19, TypeScript, Vite, Tailwind CSS, React Router, TanStack Query, Recharts and Lucide. Pages and components in `frontend/src` use a shared HTTP client.
- **Backend** — ASP.NET Core 10 with Identity, EF Core 10 and SQL Server. The API hosts one process. Direct project references follow `Shortify.API → Shortify.BLL → Shortify.DAL` under `backend/src`.
- **API** handles HTTP, problem responses, rate limiting and dependency injection. It registers the database context at startup. **BLL** services validate requests, allocate codes and run asynchronous queries. **DAL** defines entities, mappings, the context and migrations.
- **Tests** — xUnit and WebApplicationFactory in `backend/tests`, Node's test runner and Playwright Core in `frontend/tests`.

## Install on Windows

Install Git, the .NET SDK specified by `global.json` (10.0.401 or a later 10.0.4xx patch), Node.js 24 with npm and a local default SQL Server instance with Windows Authentication. Browser tests also require Microsoft Edge and `sqlcmd` on PATH.

Use PowerShell from the repository root. Reserve `Shortify` for development and `Shortify_Tests` exclusively for tests. Check that neither name belongs to another application. Your Windows account needs permission to create these databases or apply migrations to empty databases provisioned by an administrator.

```powershell
dotnet dev-certs https --trust
dotnet tool restore
dotnet restore backend/Shortify.slnx
npm.cmd --prefix frontend ci

$api = 'backend/src/Shortify.API'
dotnet user-secrets set 'ConnectionStrings:Shortify' 'Server=localhost;Database=Shortify;Integrated Security=True;Encrypt=True;TrustServerCertificate=True' --project $api
dotnet user-secrets set 'ConnectionStrings:ShortifyTests' 'Server=localhost;Database=Shortify_Tests;Integrated Security=True;Encrypt=True;TrustServerCertificate=True' --project $api
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet tool run dotnet-ef database update --project backend/src/Shortify.DAL --startup-project $api
```

The connection examples use your Windows identity and trust the local certificate. User Secrets stores configuration outside Git without encryption. Never commit secrets. Repeat the EF command after pulling new migrations. The API does not migrate on startup.

## Run locally

Start the API in one terminal and Vite in another, both from the project root.

```powershell
dotnet run --project backend/src/Shortify.API --launch-profile https
```

```powershell
npm.cmd --prefix frontend run dev
```

Open the [shortener](https://localhost:5173/) or [dashboard](https://localhost:5173/dashboard). Vite proxies `/api` and `/health` to `https://localhost:7080`. [Proxied health](https://localhost:5173/health) checks connectivity. Load the dashboard to check database access. Stop each server with Ctrl+C.

Vite uses a temporary encrypted export of the .NET development certificate and verifies the API against that certificate. Use the same Windows account for both processes. Only the public redirect route remains available on `http://127.0.0.1:5080` for old links.

## Accounts and existing links

Register with an email and a password of 12–256 characters containing uppercase, lowercase, a number and a symbol. Identity hashes passwords and locks accounts for 15 minutes after five failed sign-ins. Sessions use a Secure, HttpOnly, SameSite=Strict cookie with a sliding 30-minute lifetime. Only the theme preference is saved in local storage.

The `IdentityAndLinkOwnership` migration adds Identity tables, a nullable `ShortLinks.UserId` foreign key and an owner/date/ID index. Existing rows stay unassigned. They keep their codes, redirect rules and click history, and are excluded from all accounts. New links use the signed-in user's ID.

Before assigning any legacy links, back up the database, verify ownership independently and obtain explicit approval for a list of link IDs and their intended account IDs. Apply only that mapping in a transaction restricted to still-unassigned rows. Verify the affected count and click history before committing. Registration never claims links.

## API

The [OpenAPI document](https://localhost:7080/openapi/v1.json) is available in Development. Generated URLs use `PublicBaseUrl`, which must match the local API address.

| Method | Path | Result |
|---|---|---|
| GET | `/health` | Process health without a database query |
| GET | `/api/auth/csrf` | Anti-forgery request token and cookie |
| POST | `/api/auth/register` | 201, signs in the new account |
| POST | `/api/auth/login` | 200 with email, or 401 for invalid credentials or lockout |
| GET | `/api/auth/me` | Signed-in email or 401 |
| POST | `/api/auth/logout` | 204, clears the session cookie |
| POST | `/api/links` | 201 with link metadata and a Location header |
| GET | `/{shortCode}` | Non-cacheable 302, 404 for missing, disabled or deleted links, 410 for expired links |
| GET | `/api/links` | Items, page, pageSize and totalCount |
| GET | `/api/links/{id}` | Metadata, status and lifetime click count |
| PATCH | `/api/links/{id}` | Updated metadata |
| DELETE | `/api/links/{id}` | 204 after soft deletion |
| GET | `/api/analytics/overview?days=7` | Daily counts, period total, today's clicks and up to five top links |
| GET | `/api/links/{id}/analytics?days=30` | Daily and aggregate counts for one link plus its metadata |

Send JSON with `email` and `password` for registration and login. Before each POST, PATCH or DELETE, fetch `/api/auth/csrf`, retain the cookies and send the returned `token` in the `X-CSRF-TOKEN` header. Invalid tokens return 403. All link and analytics APIs require a session (401). Requests for another account's IDs return 404.

- **Create** requires an absolute HTTP(S) `originalUrl` without credentials (up to 2,048 characters). Optional fields are `title` (150 characters), `expiresAt` (future ISO 8601 timestamp with Z or an offset) and `customAlias` (3–30 ASCII letters, digits, hyphens or underscores). Reserved routes are case-insensitive. Invalid requests return 400, taken aliases 409 and five failed automatic allocation attempts 503.
- **Edit** accepts `originalUrl`, `title`, `expiresAt` and `isActive`. Omitted fields stay unchanged. Null clears the title or expiration. Codes remain reserved after deletion.
- **List** supports `?page=1&pageSize=10&search=guide&status=active&sortBy=clickCount&sortOrder=desc`. Pages start at 1. Size defaults to 10 (1–100). Search matches title, URL or code. Status accepts `active`, `disabled` or `expired`. Expiration takes precedence in lists. Sort by `createdAt` (default) or `clickCount`, in `asc` or `desc` (default) order. Higher IDs break ties.
- **Analytics** covers 7 (default), 30 or 90 UTC calendar days through the current instant. Repeated and automated requests count. A failed click write can still redirect. Disabled and expired links retain history. Deleted links are excluded. SQL Server indexes support unique case-sensitive codes, creation ordering and global or per-link click date ranges.
- **Rate limits** use independent per-IP windows of 60 seconds for login and registration combined (10), creation (10), management including analytics (60) and redirects (300). A 429 includes `Retry-After`. In-memory counters reset on restart.

## Build and test

Run in order after installation. The integration suite applies migrations to `localhost/Shortify_Tests` using Windows Authentication. Database tests roll back transactions. HTTP and browser tests clean up their own unique destinations and users. Keep the test database empty between runs and run the suites sequentially.

```powershell
dotnet build backend/Shortify.slnx
dotnet test backend/Shortify.slnx --no-build
npm.cmd --prefix frontend run lint
npm.cmd --prefix frontend test
npm.cmd --prefix frontend run build
npm.cmd --prefix frontend run test:e2e
```

The browser script starts the Debug API on HTTPS loopback port 7088 and serves the frontend build on 5178. It uses the dedicated test database directly. Leave both ports free. The test process allows 120 management calls per minute for repeated dashboard loads. Integration tests verify throttling. The script checks sign-in, registration, logout, session expiry, account isolation, link management, redirects, analytics, error recovery, keyboard interaction and both themes at three widths. Set `$env:BROWSER_CHANNEL = 'chrome'` to use installed Chrome instead of Edge.
