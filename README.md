# PharmaSmart base template

ASP.NET Core (.NET 10) API with JWT auth, plus React + Tailwind (Vite).

## Requirements
.NET 10 SDK and Node.js 22.12 or newer.

## Run
Terminal 1:

    cd backend/PharmaSmart.Api
    dotnet run

Terminal 2:

    cd frontend
    npm install
    npm run dev

Open http://localhost:5173 and create an account. The SQLite database is created on first run.

## API
| Method | Route | Auth |
|---|---|---|
| POST | /api/auth/register | no |
| POST | /api/auth/login | no |
| GET | /api/auth/me | Bearer token |

## Reusing it
- Rename `PharmaSmart` in folders, namespaces and UI text.
- Change brand colours in `frontend/src/index.css`.
- Add menu items in `components/Layout.jsx` and routes in `App.jsx`.
- Protect new controllers with `[Authorize]` or `[Authorize(Roles = "Admin")]`.

## Before production
- `appsettings.Development.json` is git-ignored. On a fresh clone, recreate it with
  `{ "Jwt": { "Key": "<random string, 32+ characters>" } }`.
  In production, set the `Jwt__Key` environment variable.
- Use EF Core migrations instead of `EnsureCreated`.
- Serve over HTTPS, with the frontend and `/api` on the same domain (or add CORS).
- The token is kept in localStorage; consider HttpOnly cookies and refresh tokens.
