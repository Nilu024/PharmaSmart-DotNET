# PharmaSmart

PharmaSmart is a pharmacy operations application with an ASP.NET Core 10 API, EF Core/MySQL persistence, and a React 19 + Vite frontend.

## Requirements

- .NET 10 SDK
- Node.js 22.12 or newer
- MySQL 8.0 or a compatible MySQL server

## Configure and run locally

Create a MySQL database and user, then set the API configuration in the shell used to start the backend. Do not commit credentials:

```powershell
$env:ConnectionStrings__Default = "Server=localhost;Port=3306;Database=pharmasmart;User=pharmasmart;Password=<your-password>;"
$env:Jwt__Key = "<a random signing key with at least 32 characters>"
```

For Git Bash, set the same values in the terminal where you run the API:

```bash
export ConnectionStrings__Default='Server=localhost;Port=3306;Database=pharmasmart;User=<your-mysql-user>;Password=<your-mysql-password>;'
export Jwt__Key="$(openssl rand -base64 32)"
```

Replace the MySQL username and password with a database account that can access (and, on first startup, create) the `pharmasmart` database. Keep these values in your local shell or secret store, not in committed files.

In a first terminal:

```powershell
cd backend\PharmaSmart.Api
dotnet run
```

If using Git Bash and the app reports there is no active administrator, force the local Development environment before starting it:

```bash
export ASPNETCORE_ENVIRONMENT=Development
export DOTNET_ENVIRONMENT=Development
dotnet run --launch-profile http
```

In a second terminal:

```powershell
cd frontend
npm install
npm run dev
```

Open the Vite URL shown in the frontend terminal (normally http://localhost:5173). The Vite development server proxies `/api` requests to the API.

In Development only, the API seeds an administrator and a repeat-safe demo dataset:

- Email: `admin@pharmasmart.local`
- Password: `Admin@1234567`

These Development credentials are used only when there is no active administrator. Startup does not reset the password of an existing active administrator, so the credentials above may not work if the database already has an Admin account.

The demo dataset includes 12 medicines, 5 suppliers, 15 customers, purchase/receipt history, 15 sales, prescriptions, stock movements, and expiry/reorder examples. Names, invoices, and identifiers are prefixed with `Demo`/`DEMO` so sample records are easy to recognize. It is inserted once per database and only in Development. To reseed, use a separate empty development database; demo records are linked by foreign keys and should not be deleted individually. Change the administrator password after the first login. Public registrations receive the Cashier role. For non-development environments, set `Bootstrap__AdminEmail` and `Bootstrap__AdminPassword` (at least 12 characters) before the first run; the bootstrap values are used only when there is no active administrator.

The API creates the MySQL schema and initial lookup data at startup. `EnsureCreated` is currently used, so it only initializes a fresh database and does not upgrade existing databases. Back up data before any schema change. Add and apply EF Core migrations before production use.

## Project structure and request flow

- `backend/PharmaSmart.Api` is the ASP.NET Core Web API. Controllers expose `/api/...` endpoints, services contain shared business operations, and `Data/AppDbContext.cs` maps EF Core entities to MySQL.
- `frontend` is the React/Vite single-page application. Pages call the API through the shared client in `frontend/src/api`.
- The browser sends a JWT after login. The API validates the account and its current role for authenticated requests. The API is the security boundary; hiding a page or button in React is only a usability measure.
- The MySQL database stores users/roles, catalogue data, stock batches and movements, purchasing, sales, prescriptions, settings, notifications, and audit records. Prescription files are stored separately under the API's `App_Data` directory.

Typical stock-to-sale flow:

1. An administrator or inventory manager maintains suppliers and creates a purchase.
2. Receiving the purchase records goods and creates/updates inventory batches with quantities, costs, and expiry dates.
3. Staff use the medicine catalogue and inventory pages to find products and review batch availability.
4. Checkout allocates eligible batches FEFO (first-expiry-first-out), records the sale and payment, and reduces stock. A request idempotency key helps avoid duplicate checkout records on retries.
5. Returns, stock adjustments, expiry actions, and restricted-drug dispensing are recorded as operational history where applicable.

## Modules and how to use them

The signed-in workspace is available at the Vite URL (normally `http://localhost:5173`). Sign in, then use the left navigation or its mobile menu. Forms show validation/API errors in the page; a successful save refreshes the relevant data.

| Module | What it does |
|---|---|
| **Dashboard** | Shows operational and sales summaries, alerts, and shortcuts. Some summary data is currently available to every signed-in role; see the access notes below. |
| **Medicine catalogue** | Search and maintain medicines, including category, manufacturer, active ingredients, dosage form, schedule, barcode/product code, price/tax, pack size, units, and prescription requirement. Catalogue tabs also maintain categories, manufacturers, ingredients, and units. |
| **Inventory** | Search batch-level stock and view available/reserved quantities, expiry, cost, selling price, and movement history. Permitted roles can record a quantity adjustment with a reason. Receiving purchases also adds stock. |
| **Suppliers and purchasing** | Maintain supplier details, create purchase orders, receive goods into stock batches, and record supplier returns. |
| **Sales and billing** | Select a customer, add medicines, capture payment, complete checkout, view sale/invoice details, print or save an invoice through the browser, and record returns. Eligible stock is allocated FEFO. |
| **Prescriptions** | Create prescription records and attach documents. Admins and Pharmacists can verify records and retrieve attached documents. Uploaded files are stored outside the web root. |
| **Compliance register** | Review restricted-drug dispensing records, including medicine/batch, patient, prescriber, quantity, prescription, and sale references. |
| **Expiry management** | Review expiring/expired stock and record expiry actions. |
| **Reorder suggestions** | Review and update suggestions based on low stock/reorder levels. |
| **Generic alternatives** | Find medicines with matching active ingredients and strength to support an alternative-product lookup. |
| **Reports** | Run available sales, purchase, inventory valuation, expiry exposure, and estimated gross-profit reports. Sales data can be exported as CSV. Profit is an estimate, not an accounting statement. |
| **Notifications** | View account notifications such as expiry and low-stock alerts and mark them read. |
| **Administration** | Admin-only workspace for user role/status management, application settings, and viewing the latest 500 audit records. |
| **My profile** | View the signed-in user's name, email, and role. Password changes are available through the authenticated API endpoint; a password-change form is not currently present on this page. |

## Roles and access control

The application defines four roles: **Admin**, **Pharmacist**, **Cashier**, and **Inventory Manager**. Public registration always creates a Cashier account. An administrator assigns other roles in **Administration → User access**.

The table below describes the **current API behavior**, not a claim that every permission is an ideal pharmacy policy. “Any signed-in role” means all four roles can call that API after authentication.

| Area / operation | Current API access |
|---|---|
| Register and login | Public; registration assigns **Cashier**. Login rejects inactive users. |
| View own account / change own password | Any signed-in user. |
| Read medicines and catalogue lookups | Any signed-in user. |
| Create, edit, or delete medicines, categories, manufacturers, ingredients, or units | **Any signed-in role currently**; no role-specific API restriction is applied. |
| Read batches, stock movements, suppliers, and customers | Any signed-in user. |
| Add customers | Any signed-in user. |
| Add/edit/delete suppliers | Admin, Inventory Manager. |
| Adjust inventory quantities | Admin, Inventory Manager, Pharmacist. |
| View/create purchases, receive goods, and create/view purchase returns | Admin, Inventory Manager. |
| View sales, sale details, create sales, and record sales returns | **Any signed-in role currently**; no role-specific API restriction is applied. |
| Create/list prescriptions and upload prescription documents | **Any signed-in role currently**. |
| Verify prescriptions and retrieve prescription documents | Admin, Pharmacist. |
| View restricted-drug dispensing register | Admin, Pharmacist. |
| View/create expiry actions and expiry report | Admin, Inventory Manager, Pharmacist. |
| View/update reorder suggestions | Admin, Inventory Manager. |
| Sales dashboard, sales report, and sales CSV export | **Any signed-in role currently**. |
| Purchase, inventory valuation, and estimated-profit reports | Admin, Inventory Manager. |
| Audit logs and application settings | Admin. |
| User list, role list, and user role/status updates | Admin. |

The React app also hides or guards some pages: Suppliers/Purchases are limited to Admin and Inventory Manager; Expiry to Admin, Inventory Manager, and Pharmacist; Compliance to Admin and Pharmacist; Administration to Admin. Other pages—including Medicine catalogue, Sales, Prescriptions, Reports, Dashboard, and Inventory—are available to all signed-in roles in the UI.

### Important current permission gaps

- Medicine/catalogue write endpoints, sales/returns, prescription listing/creation/upload, and sales reporting/export have authentication checks but no role-specific API checks. These operations are therefore callable by any active signed-in role, even if a future UI change hides a button.
- Prescription data and uploaded-document workflow should be reviewed for patient-data privacy. Inventory Manager and Cashier accounts can currently call prescription list/create/upload APIs.
- Supplier, customer, batch, and movement read endpoints are also available to every signed-in role.
- The role table above documents actual behavior. If these permissions are not intended, update the API authorization attributes/policies first and then align frontend route/menu/button visibility. Do not rely on frontend hiding as access control.

### Changing users, roles, and application data

**For an administrator managing user access**

1. Sign in with an active Admin account and open **Administration**.
2. In **User access**, edit the name/phone if needed, select a role and status, then select **Save** for that user.
3. Set a user to **Inactive** to prevent login. A role/status change is enforced by the API on subsequent authenticated requests; ask the user to sign out and back in so the frontend also refreshes its displayed role and navigation.
4. Registration does not allow choosing a privileged role. New registrations start as Cashiers and must be promoted by an administrator.

**For staff entering pharmacy operations**

- Use the matching page and form: Medicine catalogue for product/master data; Suppliers/Purchases for ordering and receipt; Inventory for permitted adjustments; Sales & billing for checkout/returns; Prescriptions for prescription records; Expiry management for expiry actions; and Reports/Notifications for review.
- Receiving a purchase is the normal workflow for increasing stock and recording batch/cost/expiry details. Use a stock adjustment only for a documented correction and enter the reason.
- Do not edit database rows directly for routine operational changes. Use the application so validation, business rules, and audit recording can run.

**For developers changing permissions or behavior**

1. Add or update backend authorization at the controller/action level using the existing ASP.NET Core `[Authorize(Roles = "...")]` pattern, or a named policy where appropriate. Apply it to every affected API action; a React route guard alone is not protection.
2. Update the corresponding page guards, navigation visibility, and action buttons in `frontend/src/App.jsx`, `frontend/src/components/Layout.jsx`, and the affected page. Keep the frontend aligned with (but never substituting for) backend enforcement.
3. Add/update tests for allowed and denied roles, then build/test both projects. Review the intended role matrix with the pharmacy owner before changing access to patient, sales, or controlled-drug data.
4. For schema changes, use reviewed EF Core migrations; startup currently uses `EnsureCreated`, which initializes a new schema but does not migrate an existing one.

## Configuration

Configuration can be supplied using standard ASP.NET Core environment variables:

| Variable | Purpose |
|---|---|
| `ConnectionStrings__Default` | MySQL connection string |
| `Jwt__Key` | JWT signing key (at least 32 characters) |
| `Bootstrap__AdminEmail` | Initial production administrator email |
| `Bootstrap__AdminPassword` | Initial production administrator password (at least 12 characters) |

Prescription files are stored under the API's `App_Data` directory, outside the web root; configure persistent protected storage and backups before deployment. Keep the directory out of version control.

## Production and compliance notes

- Replace `EnsureCreated` with reviewed EF Core migrations before deployment or future schema upgrades.
- Use HTTPS, least-privilege MySQL credentials, strong secret management, backups, and monitored persistent storage.
- Audit immutability is enforced by the application context; add database permissions/triggers for stronger database-level controls.
- Prescription/document handling and controlled-drug workflows are operational features, not a certification of legal or regulatory compliance. Obtain jurisdiction-specific review before production use.
- Invoice PDF output uses the browser's print/save-to-PDF flow. Sales CSV export is provided; Excel workbook generation is not currently included.
- JWTs are stored in browser localStorage. Consider an HttpOnly-cookie/session design and refresh-token strategy for a public deployment.
