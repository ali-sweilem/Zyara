# Zyara - زيـارة

![.NET](https://img.shields.io/badge/.NET-10-512BD4)
![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core-MVC-5C2D91)
![EF Core](https://img.shields.io/badge/EF%20Core-10-blue)
![SQL Server](https://img.shields.io/badge/SQL%20Server-LocalDB%20%2F%20Express-CC2927)
![DEPI](https://img.shields.io/badge/DEPI-graduation%20project-blue)

**A web platform for booking verified doctors and nurses for home visits in Egypt.**

Patients search verified providers, choose a service and a time slot, and book a visit for themselves or a family
member. Providers set their own prices and schedule, accept or reject requests, run the visit, and keep their own wallet.
Admins verify providers and manage the catalog, fees and bookings. The platform earns a commission on every visit.

---

## Table of Contents

- [The problem](#the-problem)
- [Features](#features)
- [Business rules](#business-rules)
- [Tech stack](#tech-stack)
- [Architecture](#architecture)
- [Project structure](#project-structure)
- [Database](#database)
- [Requirements](#requirements)
- [Getting started](#getting-started)
- [Configuration](#configuration)
- [Running the tests](#running-the-tests)
- [Documentation](#documentation)
- [Team](#team)
- [License](#license)

---

## The problem

Getting a doctor or a nurse to the home is still done through phone calls and personal contacts: no way to check that
the provider is licensed, no clear price, no fixed arrival time, and no protection if either side cancels at the last
minute. Elderly patients, parents with small children, and people who cannot travel are the most affected.

Zyara puts this in one place: **verified providers, transparent prices, fixed time slots, and clear cancellation rules**.

## Features

**Patients**
- Register (email confirmation required) or sign in with Google; optional two-factor authentication
- Search verified doctors / nurses by specialty, city, gender, experience, rating, price, availability, and **distance** (GPS)
- Book a home visit or remote consultation for **themselves or up to 3 care recipients** (with medical details)
- Pay **cash on arrival** or by **card** (demo gateway); a one-time **OTP** confirms the visit start
- Cancel or reschedule, rate completed visits, read prescriptions and notes, receive notifications

**Providers (Doctor / Nurse)**
- Register and upload credentials (PDF/JPG/PNG, private storage) for admin verification
- Choose services and set **their own price**; manage one-off and **weekly recurring** time slots
- Accept / reject / start (OTP) / complete bookings; write prescriptions (doctors) and visit notes
- **Wallet** with a full ledger and withdrawals; ban + appeal flow for repeated same-day cancellations

**Admin**
- Verify or reject providers (with reason), activate / deactivate users
- Manage the service catalog, the platform commission, all bookings, and provider ban appeals

**System**
- Background jobs: expire unanswered requests, mark no-shows, auto-generate weekly slots
- Role + per-owner authorization, anti-forgery on all forms, lockout, hashed passwords (Identity)

## Business rules

| Rule | Value |
|---|---|
| Price | Set by the provider per service; the server reads it from the database (never from the form) |
| Commission | `PlatformSettings.CommissionPercentage` (default **15 %**), snapshotted on each booking |
| Payment | Cash on arrival or card; card money is *authorized* first and *captured* when the visit completes |
| Slot length | 120 minutes by default, one booking per slot (unique index in the database) |
| Free cancellation | More than **1 hour** before the visit (or before the provider accepts) |
| Late cancellation by patient | Fee = booking commission, paid to the provider; unpaid fees are added to the next booking |
| Provider cancels on the visit day | Fined the booking commission; **2 in one week → 7-day ban** (appealable) |
| Unanswered request | Expires when the slot starts |
| No-show | Marked 30 minutes after the slot starts if the visit was not started |
| Limits | 3 active care recipients, 5 saved addresses, 5 MB per credential file, minimum withdrawal 1 EGP |

**Booking statuses:** `PendingProviderApproval`, `Confirmed`, `ConfirmedCollectionPending`, `Started`, `Completed`,
`Cancelled`, `Rejected`, `Expired`, `NoShow`.

## Tech stack

| Area | Technology |
|---|---|
| Framework | **.NET 10**, **ASP.NET Core MVC** (Razor views, Areas) |
| Authentication | ASP.NET Core Identity (`IdentityUser<int>`, cookies, roles, lockout, 2FA/TOTP), Google OAuth |
| Database | **SQL Server** with **Entity Framework Core 10** (code-first migrations, TPH inheritance) |
| Email | MailKit (SMTP in production, console sender in development) |
| 2FA QR codes | QRCoder |
| Front end | Razor, HTML/CSS/JS (no SPA framework) |
| Tests | xUnit, EF Core SQLite in-memory |
| Tooling | Git / GitHub with pull requests, `dotnet-ef` |

## Architecture

A **layered monolith with an independent Domain**:

```
Zyara.Web  ──►  Zyara.Services  ──►  Zyara.Repositories  ──►  Zyara.Domain
 (MVC UI)        (use cases, jobs)     (DbContext, repos,       (entities, enums,
                                        migrations, seeders)     pure business rules)
```

| Project | Responsibility |
|---|---|
| `Zyara.Domain` | Entities, enums and pure rules (`CommissionCalculator`, `CancellationRules`, `BookingTimeRules`, `GeoDistance`). No dependency on other projects |
| `Zyara.Repositories` | `ZyaraDbContext`, entity configurations, migrations, `IRepository<T>` / `IUnitOfWork`, seeders |
| `Zyara.Services` | Feature services (Identity, Bookings, Payments, Wallet, …), authorization handlers, background jobs |
| `Zyara.Web` | Controllers, Views, Areas (`Admin`, `Provider`), `Program.cs` |

Design decisions: the server never trusts client prices; double-booking is stopped by a filtered unique index;
status changes go through one service so every transition is validated; business rules are pure and unit-tested.

## Project structure

```
Zyara/
├── src/
│   ├── Zyara.Domain/          Entities, Enums, Rules
│   ├── Zyara.Repositories/    Data (DbContext, Configurations, Repositories, Seed), Migrations
│   ├── Zyara.Services/        Features/{Identity, Bookings, Payments, Providers, Patients, Wallet, ...}, Jobs, Common
│   └── Zyara.Web/             Controllers, Areas/{Admin,Provider}, Views, wwwroot, Program.cs
├── tests/Zyara.Tests/         xUnit tests
├── deliverables/                      ERD, Project Documentation (PDF), API Documentation
├── Directory.Build.props      net10.0, Nullable, ImplicitUsings
└── Zyara.slnx
```

## Database

SQL Server, created and migrated automatically at startup (`Migrate → seed roles → seed admin`).
ASP.NET Core Identity tables plus **18 application tables** (including `Users`). `Users` uses **table-per-hierarchy**
(Patient / Doctor / Nurse / Admin share one table, discriminator `Role`).

![ERD](deliverables/ERD.png)

Full diagram: [`deliverables/ERD.png`](deliverables/ERD.png) · [`deliverables/ERD.svg`](deliverables/ERD.svg)

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- **SQL Server** (LocalDB, Express or full). LocalDB is installed with the Visual Studio *ASP.NET and web development* workload
- `dotnet-ef` tool: `dotnet tool install --global dotnet-ef`
- An IDE: Visual Studio 2026 (recommended), VS Code, or Rider
- Optional: a Google OAuth client (Google login) and an SMTP account (production email)

## Getting started

### 1. Clone and build

```bash
git clone https://github.com/ali-sweilem/Zyara.git
cd Zyara
dotnet restore
dotnet build
```

### 2. Check the connection string

`src/Zyara.Web/appsettings.json` ships with:

```
Server=.;Database=ZyaraDb;Trusted_Connection=True;TrustServerCertificate=True
```

For LocalDB use `Server=(localdb)\MSSQLLocalDB;...` (set it with user-secrets, see below).

### 3. Set the secrets (once per developer — never commit them)

```bash
cd src/Zyara.Web
dotnet user-secrets set "Seed:Admin:Email"    "admin@zyara.local"
dotnet user-secrets set "Seed:Admin:Password" "Admin@12345"        # min 8 chars, upper + lower + digit
# optional
dotnet user-secrets set "ConnectionStrings:Default" "Server=(localdb)\MSSQLLocalDB;Database=ZyaraDb;Trusted_Connection=True;TrustServerCertificate=True"
dotnet user-secrets set "Authentication:Google:ClientId"     "<id>"
dotnet user-secrets set "Authentication:Google:ClientSecret" "<secret>"
dotnet user-secrets set "Email:Password"        "<smtp password>"           # production SMTP
dotnet user-secrets set "Payment:WebhookSecret" "<any long random text>"    # optional in development
```

### 4. Create the database

The app migrates automatically on startup. To do it manually (or reset it):

```bash
dotnet ef database drop -f --project src/Zyara.Repositories --startup-project src/Zyara.Web
dotnet ef database update   --project src/Zyara.Repositories --startup-project src/Zyara.Web
```

### 5. Run

```bash
dotnet run --project src/Zyara.Web
```

Open **http://localhost:5178**. Sign in as the seeded admin, or register a patient / provider.

> **Development email:** confirmation and reset links are printed in the console (`ConsoleEmailSender`).
> Email confirmation is required before sign-in, so copy the link from the console after registering.

### Typical first run

1. Sign in as **Admin** → *Services*: create catalog services (e.g. "Doctor home visit").
2. Register a **Doctor/Nurse**, confirm the email, upload a credential.
3. As Admin → *Providers*: **verify** the provider.
4. As the provider: add a service with a price and create time slots.
5. Register a **Patient**, add a care recipient and an address, search, and book.
6. Pay by card with the demo card **`4242 4242 4242 4242`** (any other card is declined).

### Add a migration

```bash
dotnet ef migrations add <Name> --project src/Zyara.Repositories --startup-project src/Zyara.Web
```

## Configuration

| Key | Purpose | Default |
|---|---|---|
| `ConnectionStrings:Default` | SQL Server connection | `Server=.;Database=ZyaraDb;...` |
| `Seed:Admin:Email` / `Seed:Admin:Password` | Admin created at startup | *(user-secrets)* |
| `Authentication:Google:ClientId` / `ClientSecret` | Enables "Continue with Google" (hidden when empty) | empty |
| `Email:Host` / `Port` / `User` / `From` / `Password` | SMTP (used outside Development) | port 587 |
| `Payment:Provider` | Card gateway (`Fake` only) | `Fake` |
| `Payment:WebhookSecret` | HMAC secret for the payment webhook | random per process if empty |
| `AppSettings:DefaultCulture` / `SupportedCultures` | Culture settings | `en` / `en, ar` |

Provider credential files are stored in `src/Zyara.Web/App_Data/PrivateUploads` (outside `wwwroot`) and can only be
opened through `/ProviderCredentials/Download/{id}` by their owner or an admin.

## Running the tests

```bash
dotnet test
```

Covered: commission calculation, geo distance, booking authorization handlers, card payment rules (state machine,
webhook idempotency and signatures), care recipients, provider booking privacy, patient profile sync.
Domain-rule tests need no database or clock; service tests use SQLite in-memory (EF's InMemory provider ignores unique indexes).

## Documentation

| Document | Location |
|---|---|
| Entity Relationship Diagram | [`deliverables/ERD.png`](deliverables/ERD.png), [`deliverables/ERD.svg`](deliverables/ERD.svg) |
| Project Documentation (idea, problem, goals, features) | [`deliverables/Project_Documentation.pdf`](deliverables/Project_Documentation.pdf) |
| API / Endpoints Documentation | [`deliverables/API_Documentation.md`](deliverables/API_Documentation.md) |

## Team

| Name | Role |
|---|---|
| Ali Ashour Farag | Team Leader & Full-Stack Developer |
| Abdelrhman Fathy | Full-Stack Developer |
| Adham Mohamed | Full-Stack Developer |
| Youssef Mohamed | Full-Stack Developer |
| Mostafa Hamdy | Full-Stack Developer |
| Omar Hesham | Full-Stack Developer |

**Program:** Digital Egypt Pioneers Initiative (DEPI) · **Track:** Full Stack .NET Web Developer · **Instructor:** Abdulrahman Elwakeel · **Round:** 5

## License

Developed for educational purposes as a DEPI graduation project.
