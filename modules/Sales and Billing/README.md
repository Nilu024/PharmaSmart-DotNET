# PharmaSmart Sales & Billing
C# ASP.NET Core 10 Web API + React/Vite + EF Core + SQLite.
Features: POS medicine search/cart, customer selection/creation, discounts, GST, Cash/UPI/Card payment, invoice printing, sales history, FEFO batch deduction and stock movements.

Run backend in `backend/PharmaSmart.SalesBilling.Api`: `dotnet restore` then `dotnet run`.
Run frontend in `frontend`: `npm install` then `npm run dev`.
Frontend: http://localhost:5173. Backend defaults to http://localhost:5090; Swagger at /swagger.
Demo SQLite database is separate from Purchase Management. Seeded demo stock is for testing only. Integrate with the team's shared medicine/customer/batch database before production.
