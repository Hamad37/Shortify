# Proposed deployment plan

Shortify currently runs on loopback. Publishing the source and making the application publicly accessible are separate decisions. This proposal assumes a managed ASP.NET Core host and a private SQL Server database. It requires no Docker setup.

## 1. Prepare a private staging environment

- Build the React frontend with `npm ci` and `npm run build`. Serve the generated static files at the application origin. Publish the API in Release mode with the Production environment. Keep Vite, development certificates, test fixtures and OpenAPI out of the public service.
- Route `/api/*` to ASP.NET Core and use a dedicated HTTPS short-link hostname for `/{shortCode}`. Send dashboard and authentication routes to the SPA. Test deep links and verify a redirect cannot be mistaken for a frontend route.
- Set `PublicBaseUrl` to the short-link origin. Specify exact hostnames in `AllowedHosts`. Remove the development HTTP listener, terminate TLS with a managed certificate and use HSTS after validating HTTPS. Configure [trusted proxies and forwarded headers](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0) before the HTTPS check, authentication and IP rate limiting.

## 2. Protect accounts and data

- Use managed secrets, a least-privilege runtime identity, encrypted SQL connections with certificate validation and separate migration credentials. Keep the database off the public network.
- Persist and protect [ASP.NET Core Data Protection keys](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/configuration/overview?view=aspnetcore-10.0) across restarts. Share keys only among instances of the same environment. Verify secure cookies, anti-forgery checks and session expiry behind the proxy.
- Before open registration, define account recovery, email verification, abuse reporting, link takedown and phishing prevention. Decide how long to retain user data, soft-deleted links and click history. Exclude credentials, cookies, tokens, destinations and query strings from logs.
- Add shared rate limits at the edge before scaling beyond one process. Monitor rejected requests, authentication failures, redirect errors, missed click writes, latency and database capacity.

## 3. Validate and release only after approval

1. Restore a backup in isolation. Review the [EF migration SQL](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying) and test upgrades from both empty and existing schemas. Preserve unassigned legacy links and verify click counts. Never copy development records or test accounts into production.
2. Run security scans and the full test suite against isolated resources. Check anonymous redirects, owner isolation, proxy configuration, database readiness and expected peak load. The existing health endpoint only checks the process.
3. Review operating costs, data handling and rollback criteria before authorizing public traffic. Retain the previous build and a verified backup. On failures, stop traffic, restore the previous compatible build and reconcile writes before any database recovery. Never roll back the ownership migration blindly, because doing so drops account data.
