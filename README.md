<div align="center">

# UniFind

**A university lost and found platform built with ASP.NET Core MVC**

Report, search and recover lost belongings in one organized place, instead of scattered group chats.

![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core-MVC-512BD4)
![Entity Framework Core](https://img.shields.io/badge/EF%20Core-SQL%20Server-18A999)
![Bootstrap](https://img.shields.io/badge/Bootstrap-5.3-7952B3?logo=bootstrap&logoColor=white)
![Status](https://img.shields.io/badge/status-academic%20project-E6A23C)

</div>

---

## Table of contents

- [About the project](#about-the-project)
- [Features](#features)
- [Roles and permissions](#roles-and-permissions)
- [Tech stack](#tech-stack)
- [How it works](#how-it-works)
- [Project structure](#project-structure)
- [Getting started](#getting-started)
- [Demo accounts and sample data](#demo-accounts-and-sample-data)
- [Security](#security)
- [Testing checklist](#testing-checklist)
- [Screenshots](#screenshots)
- [Known limitations](#known-limitations)
- [Team](#team)

---

## About the project

Students usually report lost or found items through WhatsApp and Facebook groups, where posts get buried, duplicated or missed. **UniFind** centralizes these reports in one searchable website.

Students submit reports. An administrator reviews each one before it is published, so listings stay accurate and private details stay protected. People can then browse, search and filter published items, and contact the admin to claim an item or to say they found one.

This is a two-student academic project that demonstrates ASP.NET Core MVC, ASP.NET Core Identity with role-based authorization, Entity Framework Core, CRUD operations, and JavaScript interactivity.

## Features

**For students**
- Register, log in and log out
- Browse published Lost and Found items, with live search and filters by category and status
- Report a lost item or a found item, with an optional photo and a live image preview
- Track your own reports and their review status (Pending, Approved, Rejected), including the rejection reason
- Press **"This item is mine"** on a found item to send the admin a proof message
- Press **"I found it"** on a lost item to send the admin your contact details

**For admins**
- Dashboard with live counts and clickable cards (pending reports, returned items, registered accounts)
- Review reports: approve (publishes the item) or reject with a reason
- Full CRUD for Lost items, Found items and Categories
- View claims and finder reports in dedicated pages
- Returned items are kept for history and hidden from students by default

**General**
- Responsive design with a custom design system (navy, teal and amber)
- Client-side validation backed by server-side validation
- Secure image upload (type, size and content checks)

## Roles and permissions

| Action | Anonymous | Student (User) | Admin |
|---|:---:|:---:|:---:|
| View landing page, register, log in | Yes | Yes | Yes |
| Browse published items | No | Yes | Yes |
| Submit lost or found reports | No | Yes | No |
| View own reports | No | Yes (only their own) | All reports |
| Approve or reject reports | No | No | Yes |
| Create, edit, delete items and categories | No | No | Yes |
| Send "This item is mine" or "I found it" | No | Yes | No |
| View claims, finder reports and accounts | No | No | Yes |

Authorization is enforced on the server with `[Authorize]` and `[Authorize(Roles = "Admin")]`. Hidden buttons are cosmetic only.

## Tech stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core MVC (C#) |
| Authentication | ASP.NET Core Identity (roles: Admin, User) |
| Data access | Entity Framework Core |
| Database | SQL Server (LocalDB or SQL Server Express) |
| Front end | Razor views, HTML, CSS, JavaScript |
| UI | Bootstrap 5 plus a custom design system |
| Validation | Data annotations, jQuery Validation, jQuery Unobtrusive Validation |

## How it works

```
Student submits a report  ->  ItemReports (Pending)
                                     |
                         Admin reviews the report
                           /                     \
                     Approve                    Reject
        creates a LostItem or FoundItem     report stays visible to its
        (published, searchable)             owner with the reason
                           |
        Students browse, search, claim or send finder info
                           |
        Admin sets the item to Returned or Closed
```

- **Report status** (Pending, Approved, Rejected) is the review state of a submission.
- **Item status** is the life of a published item. Lost items are Searching, Returned or Closed. Found items are WaitingForOwner, Returned or Closed.
- Approving a report runs inside a **database transaction** with a conditional update, so a double click can never publish the same item twice.

## Project structure

```
UniFind/
├── Controllers/
│   ├── AccountController.cs        Register, login, logout, access denied
│   ├── HomeController.cs           Landing page and error page
│   ├── DashboardController.cs      Role-based dashboards, returned items, accounts
│   ├── CategoriesController.cs     Category CRUD (Admin)
│   ├── LostItemsController.cs      Lost items: browse, CRUD
│   ├── FoundItemsController.cs     Found items: browse, CRUD
│   ├── ItemReportsController.cs    Submit, track, review, approve, reject
│   └── ClaimsController.cs         "This item is mine" and "I found it" (Admin lists)
├── Models/                         Entities, enums, roles (Category, LostItem, FoundItem,
│                                   ItemReport, ItemClaim, LostItemLead, ApplicationUser)
├── ViewModels/                     Shapes of data for pages and forms
├── Data/
│   ├── ApplicationDbContext.cs     EF Core context and relationships
│   ├── DbInitializer.cs            Roles, Admin account, starter categories
│   └── SampleDataSeeder.cs         Demo data (Development only)
├── Services/
│   └── ImageService.cs             Safe image upload and private storage
├── Views/                          Razor views (shared item views, dashboards, reports...)
├── wwwroot/
│   ├── css/site.css                Design system
│   ├── js/site.js                  Live search, image preview, validation helpers
│   ├── lib/                        Bootstrap, jQuery, validation libraries
│   └── uploads/                    Public photos of published items
├── Migrations/                     EF Core migrations
├── appsettings.json
└── Program.cs                      Services and request pipeline
```

## Getting started

### Prerequisites

- [.NET SDK 10](https://dotnet.microsoft.com/download) (or change `TargetFramework` and the package versions in `UniFind.csproj` to match your SDK)
- Visual Studio 2022 or later with the **ASP.NET and web development** workload
- SQL Server: LocalDB (installed with Visual Studio) or [SQL Server Express](https://www.microsoft.com/sql-server/sql-server-downloads)

### 1. Clone the repository

```bash
git clone https://github.com/<your-username>/UniFind.git
cd UniFind
```

### 2. Configure the database

Open `appsettings.json` and set the connection string for your server.

LocalDB:

```json
"DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=UniFindDb;Trusted_Connection=True;TrustServerCertificate=True"
```

SQL Server Express:

```json
"DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=UniFindDb;Trusted_Connection=True;TrustServerCertificate=True"
```

### 3. Set the Admin account (User Secrets)

The Admin credentials are **not** stored in the repository. In Visual Studio, right-click the project, choose **Manage User Secrets**, and paste:

```json
{
  "SeedAdmin": {
    "Email": "admin@unifind.local",
    "Password": "ChangeMe12345",
    "FullName": "UniFind Administrator"
  }
}
```

Or from the command line:

```bash
dotnet user-secrets set "SeedAdmin:Email" "admin@unifind.local"
dotnet user-secrets set "SeedAdmin:Password" "ChangeMe12345"
dotnet user-secrets set "SeedAdmin:FullName" "UniFind Administrator"
```

The password must have at least 8 characters, one digit and one uppercase letter. Each team member creates their own secrets.

### 4. Create the database

In Visual Studio, open **Package Manager Console** and run:

```powershell
Update-Database
```

Or with the CLI:

```bash
dotnet ef database update
```

If the `Migrations` folder is not in the repository, create it first with `Add-Migration InitialCreate`.

### 5. Run the app

Press **Ctrl + F5** (run without the debugger, which is faster), or:

```bash
dotnet run
```

On first start the app creates the Admin and User roles, the Admin account, and seven starter categories.

## Demo accounts and sample data

When running in the **Development** environment, a one-time seeder also adds demo data: three students, sample Lost and Found items with different statuses, several reports (pending, approved, rejected), one claim and one finder report.

| Account | Email | Password |
|---|---|---|
| Admin | the email you set in User Secrets | the password you set in User Secrets |
| Student | `student1@unifind.local` | `Student12345` |
| Student | `student2@unifind.local` | `Student12345` |
| Student | `student3@unifind.local` | `Student12345` |

The demo data never runs in production, and the demo passwords are only for local development. To start over, run `Drop-Database`, then `Update-Database`, and run the app again.

## Security

| Concern | How it is handled |
|---|---|
| Unauthorized access | Server-side `[Authorize]` and role checks on controllers and actions |
| Privilege escalation | The register form has no role field, and every new account is assigned the User role |
| CSRF | Anti-forgery tokens on all POST forms |
| SQL injection | EF Core parameterized queries |
| XSS | Razor HTML-encodes output by default |
| Passwords | Hashed by ASP.NET Core Identity, with lockout after repeated failures |
| Secrets | Admin credentials live in User Secrets, not in source control |
| File upload | Allowed types only (JPEG, PNG, WebP), 5 MB limit, real content check, random file names |
| Private data | Photos of pending reports are stored outside `wwwroot` and served only to the owner or an Admin |
| Data exposure | Students can only open their own reports; other IDs return 404 |
| Open redirect | Return URLs must be local |

## Testing checklist

| # | Scenario | Expected result |
|---|---|---|
| 1 | Admin logs in | Admin dashboard with counts |
| 2 | A student registers | Account gets the User role |
| 3 | Student opens an Admin URL (for example `/Categories`) | Access denied |
| 4 | Anonymous user opens `/LostItems` | Redirected to login |
| 5 | Admin creates, edits and deletes an item | Changes persist in the database |
| 6 | Admin deletes a category that is in use | Blocked with a message |
| 7 | Student submits a report with a photo | Appears in My Reports as Pending |
| 8 | Student opens another student's report URL | 404 |
| 9 | Admin approves a report | Item is published; report shows Approved |
| 10 | Approve is clicked twice or in two tabs | Only one item is created |
| 11 | Admin rejects a report with a reason | Student sees the reason |
| 12 | Upload a non-image renamed to `.jpg`, or a file over 5 MB | Rejected |
| 13 | Submit forms with invalid data | Validation errors (client and server) |
| 14 | Disable JavaScript and submit an invalid form | Server still rejects it |
| 15 | Live search and filters | Cards narrow as you type; counter updates |
| 16 | Set an item to Returned | Hidden from students by default; visible with the Returned filter |
| 17 | Student sends a claim or finder report | Admin sees it on the Claims or Finder reports page |

## Screenshots

> Add screenshots to a `docs/screenshots/` folder and link them here.

| Landing page | Student dashboard |
|---|---|
| `docs/screenshots/landing.png` | `docs/screenshots/student-dashboard.png` |

| Items list with filters | Admin review |
|---|---|
| `docs/screenshots/items.png` | `docs/screenshots/admin-review.png` |

## Known limitations

- The live filter narrows only the items already loaded on the page (up to 60), so there is no paging yet.
- No email notifications. The admin contacts people manually.
- Claims and finder reports are messages only. The admin verifies them and sets the item to Returned by hand.
- There is no admin tool for deleting old reports or accounts.

## Team

| Name | Responsibility |
|---|---|
| Student A | Backend: database, Identity, authorization, image service, report approval logic |
| Student B | Frontend: layout, views, design system, JavaScript, dashboards |

Both students reviewed and can explain the full application.

---

<div align="center">

Built as a university web development project with ASP.NET Core MVC.

</div>
