# UserManagementAPI: Debugging Summary

This summary lists the issues found in the first version of the API, how each was fixed, and how to confirm the fix. Add your own Copilot notes in the last section, using your real prompts and results.

## Bugs found and fixed

| # | Problem in version 1 | Fix in version 2 | How to check (UserManagementAPI.http) |
|---|---|---|---|
| 1 | The `[EmailAddress]` attribute accepts values like `a@b`, so some invalid emails were stored | Extra check that the address parses cleanly and has a dot in the domain | "Email without a domain dot" returns 400 |
| 2 | Names made only of spaces could pass some checks, and padding was saved with the data | Required fields reject whitespace-only values; saved values are trimmed | "Whitespace-only name" returns 400 |
| 3 | No length limit on email | Email limited to 254 characters | n/a |
| 4 | A missing request body was not handled cleanly | Nullable body parameter plus an explicit "body required" 400 message | "Missing body" returns 400 |
| 5 | Malformed JSON or a wrong content type was reported as a 500 crash | The global handler keeps the 400 or 415 status and returns a clear message | "Malformed JSON" returns 400, "Wrong content type" returns 415 |
| 6 | Unhandled errors were not logged, so failures could not be traced | The global handler logs the exception (method, path, stack trace) and returns a generic 500 with no internal details | Force an error and check the console log |
| 7 | Two users could share the same email, including by editing a user | Case-insensitive email index; duplicates return 409 Conflict on both POST and PUT | "Duplicate email" and "Update using another user's email" return 409 |
| 8 | `GET /api/users` returned every user, sorted on each request, which slows down as data grows | Users kept in id order, paging with `page` and `pageSize` (max 100), total count in the `X-Total-Count` header | Paging requests return 200, invalid paging returns 400 |
| 9 | Concurrent requests could leave the data inconsistent (for example an update racing a delete) | One lock protects the user list and the email index together | n/a (concurrency fix) |
| 10 | Non-existent users: GET, PUT and DELETE return 404 | Kept, and now covered by more tests (including deleting twice) | "Delete the same user again" returns 404 |

## Honest limitations

- I did not compile or run this version, because the .NET SDK is not available in my environment. Please run `dotnet run` and go through `UserManagementAPI.http`. If anything fails or does not compile, send me the error and I'll fix it.
- Data is still in memory and resets on restart. Moving to a real database is a natural next step.
- No authentication yet.

## How Microsoft Copilot assisted

Fill this in from your own Copilot sessions.

- **Prompt I used to ask Copilot to review the code:** _(paste it here)_
- **Issues Copilot found:** _(list them)_
- **Issues Copilot missed that I found:** _(list them)_
- **Fixes I accepted, rejected or changed:** _(and why)_
- **Before and after test results:** _(for example, an empty name was accepted before and returns 400 now)_