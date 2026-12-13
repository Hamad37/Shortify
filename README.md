# Shortify

Shortify is a URL shortener built with ASP.NET Core and React. Each account manages its own links and click reports. Visitors can follow an active short link without signing in.

- Generate a seven-character Base62 code or choose a case-sensitive alias.
- Set an expiration, change the destination, disable a link or soft-delete it.
- Search, filter, sort and page through links on the server.
- Compare daily clicks over 7, 30 or 90 UTC calendar days and inspect individual links.

## Screenshots

These browser captures use a synthetic account, example destinations and sample click events.

[![Shortify homepage with the URL form](docs/screenshots/homepage.png)](docs/screenshots/homepage.png)

| Dashboard | Link analytics |
| --- | --- |
| [![Link status, trends and management table](docs/screenshots/dashboard.png)](docs/screenshots/dashboard.png) | [![Individual link history in dark mode](docs/screenshots/analytics.png)](docs/screenshots/analytics.png) |
| **Sign in** | **Registration** |
| [![Sign-in page](docs/screenshots/login.png)](docs/screenshots/login.png) | [![Registration form and password requirements](docs/screenshots/registration.png)](docs/screenshots/registration.png) |

## Architecture

The N-tier backend runs in one ASP.NET Core process. Controllers handle HTTP, the business layer enforces ownership and link rules, and the data layer defines the EF Core model and migrations.

```mermaid
flowchart LR
    UI["React 19 · TypeScript"] -->|HTTPS| API
    subgraph Backend["ASP.NET Core 10"]
        API["Shortify.API<br/>Controllers and middleware"] --> BLL["Shortify.BLL<br/>Services and validation"]
        BLL --> DAL["Shortify.DAL<br/>EF Core 10 and Identity stores"]
    end
    DAL --> SQL[("SQL Server")]
```

The frontend uses Vite, Tailwind CSS, React Router, TanStack Query and Recharts. Tests use xUnit, WebApplicationFactory, Node's test runner and Playwright Core.

### Database relationships

```mermaid
erDiagram
    AspNetUsers |o--o{ ShortLinks : owns
    ShortLinks ||--o{ ClickEvents : records
    AspNetUsers ||--o{ AspNetUserClaims : has
    AspNetUsers ||--o{ AspNetUserLogins : has
    AspNetUsers ||--o{ AspNetUserTokens : has
    AspNetUsers {
        string Id PK
        string Email
    }
    ShortLinks {
        long Id PK
        string UserId FK "Nullable for legacy links"
        string ShortCode UK
        string OriginalUrl
        boolean IsActive
        datetime2 ExpiresAt
        datetime2 DeletedAt
    }
    ClickEvents {
        long Id PK
        long ShortLinkId FK
        datetime2 ClickedAt
    }
```

New links take their owner from the authenticated session. The ownership migration leaves earlier links unassigned. They retain their redirect rules and history but appear in no account. The unique code index keeps deleted codes reserved. A click stores a link ID and timestamp, with indexes for time ranges and per-link queries.

## Run locally on Windows

Use PowerShell from the repository root. Install Git, the .NET 10 SDK (10.0.401 or a later 10.0.4xx patch), Node.js 24 with npm, and a running default SQL Server instance on `localhost` with Windows Authentication. Browser tests also require Microsoft Edge or Chrome and `sqlcmd` on PATH.

### 1. Restore dependencies

```powershell
dotnet dev-certs https --trust
dotnet tool restore
dotnet restore backend/Shortify.slnx
npm.cmd --prefix frontend ci
```

### 2. Configure SQL Server

Reserve `Shortify` for development and `Shortify_Tests` exclusively for tests. Check both names before first use. Your Windows account needs permission to create the databases or migrate empty databases provided by an administrator. Back up an existing Shortify database before upgrading it.

```powershell
$api = 'backend/src/Shortify.API'
dotnet user-secrets set 'ConnectionStrings:Shortify' 'Server=localhost;Database=Shortify;Integrated Security=True;Encrypt=True;TrustServerCertificate=True' --project $api
dotnet user-secrets set 'ConnectionStrings:ShortifyTests' 'Server=localhost;Database=Shortify_Tests;Integrated Security=True;Encrypt=True;TrustServerCertificate=True' --project $api
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet tool run dotnet-ef database update --project backend/src/Shortify.DAL --startup-project $api
```

The API does not migrate on startup. Repeat the EF command after pulling new migrations. The integration suite migrates the test database separately. User Secrets keeps settings outside Git without encrypting them. The certificate trust override is for local SQL Server only.

### 3. Start both applications

Run the API in one terminal.

```powershell
dotnet run --project backend/src/Shortify.API --launch-profile https
```

Start Vite in a second terminal under the same Windows account.

```powershell
npm.cmd --prefix frontend run dev
```

Open [Shortify](https://localhost:5173/), register and create a link. Open it once, then check the [dashboard](https://localhost:5173/dashboard). Vite uses a temporary encrypted export of the .NET development certificate and proxies `/api` and `/health` to `https://localhost:7080`. [Health](https://localhost:5173/health) checks connectivity. The dashboard also requires database access.

Keep the servers on loopback. Port 5080 on `127.0.0.1` accepts only legacy HTTP redirects. Stop both processes with Ctrl+C.

## Authentication and API

The [OpenAPI document](https://localhost:7080/openapi/v1.json) is available in Development. Registration and login accept JSON with `email` and `password`. Use 12–256 characters with uppercase, lowercase, a number and a symbol. ASP.NET Core Identity hashes passwords and locks accounts for 15 minutes after five failed sign-ins.

Sessions use Secure, HttpOnly, SameSite=Strict cookies with a sliding 30-minute lifetime. Before a POST, PATCH or DELETE, fetch `/api/auth/csrf`, retain the cookies and send the returned `token` in the `X-CSRF-TOKEN` header. Fetch a fresh token when the session changes. The browser client handles this automatically.

| Method | Route | Result |
| --- | --- | --- |
| GET | `/health` | Process health |
| GET | `/api/auth/csrf` | Anti-forgery token and cookie |
| POST | `/api/auth/register` | 201 and a signed-in session |
| POST | `/api/auth/login` | Account email and session cookie |
| GET | `/api/auth/me` | Signed-in email |
| POST | `/api/auth/logout` | 204 and cleared session |
| POST | `/api/links` | 201 with metadata and a Location header |
| GET | `/api/links` | Paginated links and total count |
| GET, PATCH, DELETE | `/api/links/{id}` | Read, update or soft-delete a link |
| GET | `/api/analytics/overview?days=7` | Daily totals and up to five top links |
| GET | `/api/links/{id}/analytics?days=30` | Link details, lifetime count and daily clicks |
| GET | `/{shortCode}` | Anonymous 302 redirect, 404 if unavailable or 410 if expired |

- **Create** requires an absolute HTTP(S) `originalUrl` without credentials (2,048 characters maximum). Optional fields are `title` (150 characters), `customAlias` (3–30 ASCII letters, digits, hyphens or underscores) and `expiresAt` (future ISO 8601 timestamp with an offset).
- **Update** accepts `originalUrl`, `title`, `expiresAt` and `isActive`. Omitted fields stay unchanged. Null clears the title or expiration.
- **List** accepts `page`, `pageSize` (1–100), `search`, `status` (active, disabled, expired), `sortBy` (createdAt, clickCount) and `sortOrder` (asc, desc).
- **Access** requires a session for link management and analytics. Missing sessions return 401, invalid anti-forgery tokens 403, other owners' link IDs 404 and taken aliases 409.
- **Limits** per IP per minute are 10 registration and login attempts combined, 10 creations, 60 management and analytics requests, and 300 redirects. A 429 includes `Retry-After`.

## Build and test

Run these commands in order. The browser suite uses the Debug API and frontend build on HTTPS ports 7088 and 5178. It raises the management quota to 120 for repeated dashboard checks. Integration tests check throttling independently.

```powershell
dotnet build backend/Shortify.slnx
dotnet test backend/Shortify.slnx --no-build
npm.cmd --prefix frontend run lint
npm.cmd --prefix frontend test
npm.cmd --prefix frontend run build
npm.cmd --prefix frontend run test:e2e
```

Set `$env:BROWSER_CHANNEL = 'chrome'` before the last command to use Chrome instead of Edge. Run the suites sequentially. SQL tests use transactions or clean up their own synthetic accounts, links and events in `Shortify_Tests`.

## Limitations

- This setup is local only. The [deployment plan](docs/deployment.md) describes work required before public access.
- Email verification, account recovery, external sign-in and two-factor authentication are unavailable.
- Clicks include repeat visits and bots. A redirect can succeed if recording fails. Soft deletion retains the destination and history.
- Rate counters are in memory and reset on restart. Shortify validates URL syntax without checking whether a destination is safe.
