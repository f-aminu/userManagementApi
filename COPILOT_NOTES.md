# How Microsoft Copilot Assisted the UserManagementAPI

Fill this in with what actually happened in your own Copilot sessions. Keep your real prompts and results.

## 1. Project setup and Program.cs
- **Prompt I gave Copilot:** _(paste it here)_
- **What Copilot generated:** _(e.g. boilerplate, service registration, OpenAPI setup)_
- **What I changed or fixed:** _(e.g. target framework, removed unused code)_

## 2. CRUD endpoints
- **Prompt:** _(paste it here)_
- **What Copilot generated:** _(GET all, GET by id, POST, PUT, DELETE)_
- **What I changed or fixed:** _(e.g. status codes, route constraints)_

## 3. Enhancements
- **Validation:** _(how Copilot helped, or what you asked it for)_
- **Error handling:** _(global exception handler, 404 responses)_
- **Other improvements:** _(e.g. thread-safe store, ProblemDetails)_

## 4. Testing
| Endpoint | Request | Expected | Actual | Pass? |
|---|---|---|---|---|
| GET /api/users | | 200 + list | | |
| GET /api/users/1 | | 200 + user | | |
| GET /api/users/999 | | 404 | | |
| POST /api/users (valid) | | 201 | | |
| POST /api/users (invalid) | | 400 | | |
| PUT /api/users/1 | | 200 | | |
| PUT /api/users/999 | | 404 | | |
| DELETE /api/users/2 | | 204 | | |
| DELETE /api/users/999 | | 404 | | |

## 5. Reflection
- Where Copilot saved time:
- Where Copilot's output was wrong or needed review:
- What I would prompt differently next time: