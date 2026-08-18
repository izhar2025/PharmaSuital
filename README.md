# PharmaSuital

PharmaSuital is a pharmacy / pharmaceutical inventory and sales management system built with **ASP.NET Core 8 MVC**. It covers multi-location inventory (with batch and expiry tracking), point-of-sale, credit/loan sales, stock transfers between locations, client management, and PDF reporting.

## Features

- **Inventory management** — products with batch/expiry tracking, per-location stock levels, reorder and safety-stock thresholds, low-stock and near-expiry alerts.
- **Multi-location operations** — warehouses and stores, with a stock-transfer approval workflow (Pending → Approved/Rejected → Completed).
- **Point of sale** — cart-based sales with discounts, tax, prescription image upload, PDF invoice generation, and returns.
- **Credit / loan sales** — client credit sales with installment tracking, payment recording, and overdue tracking.
- **Client management** — customer records with referral chains and medical history/allergies.
- **Reporting** — sales, stock, and expiry reports, downloadable as PDF (via QuestPDF).
- **Role-based access control** — Admin, Pharmacist, StoreManager, and WarehouseStaff roles via ASP.NET Core Identity.

## Tech stack

- ASP.NET Core 8.0 MVC
- Entity Framework Core 8 + SQL Server
- ASP.NET Core Identity (authentication & roles)
- QuestPDF (PDF generation)

## Project structure

```
PharmaSuital.sln
PharmaSuital.Web/          # Main application (the only project referenced by the .sln)
  Controllers/              # Account, Products, Clients, Sales, Stock, Transfers, Loans, Reports, Dashboard, Api
  Models/
    Entities/                # EF Core entities (AllEntities.cs)
    ViewModels/               # Form/view-specific view models (AllViewModels.cs, PagedResult.cs)
  Services/
    Interfaces/ / Implementations/  # Business logic layer, one interface+implementation pair per domain area
  Data/ApplicationDbContext/  # EF Core DbContext
  Migrations/                 # EF Core migrations
  Views/                       # Razor views, organized per controller
  wwwroot/                     # Static assets (CSS/JS, uploaded prescriptions, generated invoices)
```

> Note: the repository also contains a `PharmaSuital/` folder with a bare Razor Pages template. It is **not** referenced by `PharmaSuital.sln` and is not part of the running application.

## Getting started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- SQL Server (local or remote)

### 1. Configure the database connection

The connection string is intentionally **not** committed to source control. Configure it locally via .NET User Secrets:

```powershell
cd PharmaSuital.Web
dotnet user-secrets init                     # only needed once, if not already set up
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=YOUR_SERVER;Database=PharmaSuitalDb;User Id=sa;Password=YOUR_PASSWORD;Encrypt=True;TrustServerCertificate=True;MultipleActiveResultSets=true;"
```

For production, set the connection string via the `ConnectionStrings__DefaultConnection` environment variable instead (see `SECURITY.md` for details).

### 2. Apply database migrations

```powershell
cd PharmaSuital.Web
dotnet ef database update
```

### 3. Run the application

```powershell
dotnet run
```

On first run against an empty database, the app seeds the standard roles (`Admin`, `Pharmacist`, `StoreManager`, `WarehouseStaff`) and a default admin account. The admin account's **randomly generated password is printed once to the startup log** — log in and change it immediately. See `SECURITY.md` for details.

## Security notes

See [`SECURITY.md`](SECURITY.md) for details on credential handling and the seeded admin account.

## License

Internal / proprietary project — no license granted for external use.
