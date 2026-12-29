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

## Medicine management
- The protected `/medicines` page manages medicines, categories, manufacturers, active ingredients, and medicine-unit types.
- Medicines reference categories and optional manufacturers; their active-ingredient composition records strength and unit, and their selling-unit mappings record base conversion, price, base-unit, and sellable flags.
- The authenticated `api/medicine-catalog` routes provide list/create/update/delete operations for `categories`, `manufacturers`, `ingredients`, and `units`. Catalog forms and API requests require all data fields except descriptions; manufacturer contact details and medicine-unit abbreviations are required and validated. Status must be explicitly selected where available. Catalog entries referenced by medicines cannot be deleted; categories and manufacturers can instead be deactivated.
- The authenticated `api/medicines` routes support list/search/detail/create/update/delete. Server and client validation cover required fields, related IDs, unique codes, ingredient composition, exactly one base unit, conversion factors, and prices.
- Existing medicine category/manufacturer text is migrated into lookup records when the API starts. Stock batches, suppliers, purchasing, and sales remain outside this module.

## Before production
- `appsettings.Development.json` is git-ignored. On a fresh clone, recreate it with
  `{ "Jwt": { "Key": "<random string, 32+ characters>" } }`.
  In production, set the `Jwt__Key` environment variable.
- Use EF Core migrations instead of `EnsureCreated`.
- Serve over HTTPS, with the frontend and `/api` on the same domain (or add CORS).
- The token is kept in localStorage; consider HttpOnly cookies and refresh tokens.
