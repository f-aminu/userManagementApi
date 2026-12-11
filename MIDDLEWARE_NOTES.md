# UserManagementAPI: Middleware Summary

## What was added

| Middleware | File | What it does |
|---|---|---|
| Error handling | `ErrorHandlingMiddleware.cs` | Catches unhandled exceptions, logs the details, and returns `{ "error": "Internal server error." }` with status 500. Client errors (malformed JSON) return 400, and empty-bodied 404/415 responses get the same JSON shape. |
| Authentication | `TokenAuthenticationMiddleware.cs` | Requires `Authorization: Bearer <token>`. Tokens come from `Auth:Tokens` in `appsettings.json`. A missing or invalid token returns 401 `{ "error": "Unauthorized." }`. |
| Logging | `RequestLoggingMiddleware.cs` | Logs the HTTP method, path, response status code and duration for each request. |

## Pipeline order (Program.cs)

1. **Error handling** first, so it can catch an exception thrown by any component after it.
2. **Authentication** next, so unauthenticated requests are stopped before they reach an endpoint.
3. **Logging** last, so it records the status code the endpoint actually produced.
4. HTTPS redirection, then the endpoints.

## Design decisions to mention in your write-up

- **Rejected requests and auditing:** because logging comes after authentication, a request rejected with 401 never reaches the logging middleware. To keep the audit trail complete, the authentication middleware logs a warning (method and path) for every rejected request. The token is never logged.
- **Constant-time token comparison** avoids leaking information through response timing.
- **No request or response bodies, and no query strings, are logged**, so personal data and secrets stay out of the logs.
- **Secure default:** if no tokens are configured, every protected request is rejected and a warning is logged.
- **Validation errors:** the 400 responses for invalid user data keep the standard validation format (with per-field messages) because those details are useful to clients. Every other error uses `{ "error": "..." }`.
- **Real deployments:** keep tokens out of source control (environment variable `Auth__Tokens__0`, user secrets or a key vault). For real users, JWT bearer authentication (`AddAuthentication().AddJwtBearer()`) is the production approach. The custom middleware here satisfies the activity and shows how the pipeline works.
- `/api/debug/error` exists only in Development, to trigger an exception for testing.

## Test results

| Request | Expected | Actual | Pass? |
|---|---|---|---|
| No token | 401 | | |
| Invalid token | 401 | | |
| Wrong scheme (Basic) | 401 | | |
| Valid token, GET /api/users | 200 | | |
| GET /api/debug/error | 500 + JSON error | | |
| Unknown route | 404 + JSON error | | |
| Malformed JSON | 400 + JSON error | | |
| Console shows method, path and status for each request | yes | | |

## How Microsoft Copilot assisted

Fill this in from your own Copilot sessions.

- **Prompts I used** (for example: "Generate middleware to log HTTP requests and responses in ASP.NET Core"):
- **What Copilot generated for each middleware:**
- **What I changed or corrected:**
- **How I checked the pipeline order with Copilot:**
- **What I would prompt differently next time:**