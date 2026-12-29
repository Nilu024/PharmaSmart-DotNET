# PharmaSmart — Purchase Management

A standalone Purchase Management module for PharmaSmart:
- ASP.NET Core 10 Web API (C#)
- React + Vite frontend
- SQLite database (created automatically on first run)
- Supplier management
- Purchase order creation and listing
- Purchase item totals, GST and grand total calculation
- Receive purchase orders into medicine stock batches (batch number, expiry, quantity, purchase price)
- Stock batch listing

## Prerequisites
- .NET 10 SDK
- Node.js 20.19+ or 22.12+
- Visual Studio 2026 / VS Code (optional)

## Run backend
Open a terminal in `backend/PharmaSmart.Api`:

```bash
dotnet restore
dotnet run
```

The API prints its local URL. Swagger is available at `/swagger` in Development.
SQLite file `pharmasmart-purchase.db` is created in the API project folder.

## Run frontend
Open another terminal in `frontend`:

```bash
npm install
npm run dev
```

Open the Vite URL shown in the terminal (normally http://localhost:5173).

The frontend calls `http://localhost:5080` by default. If `dotnet run` prints a different HTTP port,
change `VITE_API_URL` in `frontend/.env` (copy `.env.example` to `.env`).

## Workflow
1. Add suppliers.
2. Create a purchase with one or more medicine lines.
3. Open the purchase in the list and receive it.
4. Enter the received batch number, expiry date and received quantity for each line.
5. The backend creates stock batches and marks the purchase as Received.

## Notes
This is a standalone purchase-management module, not the complete PharmaSmart application.
It intentionally does not include billing or sales screens. It uses SQLite so it can run locally
without installing SQL Server or MySQL. For production, add authentication, authorization,
audit logging, validation policies, backups and a proper deployment database.
