# DotTeach

**DotTeach** is an online learning platform where instructors publish video courses, and students enroll, learn, take quizzes, track their progress and earn certificates.

Graduation project of the **DEPI (Digital Egypt Pioneers Initiative) - Full Stack .NET** track, group **GIZ5_SWD5_S4**.

## Team

| Member | Role |
|---|---|
| Abdelrhman Osama | Team Lead and Project Manager |
| Abdelrhman Raoof | Team Member |
| Omar Mohamed | Team Member |
| Sagda Mohamed | Team Member |

## Features

- Student, Instructor, Admin and SuperAdmin roles with JWT authentication
- Course catalog with categories, search and filters
- Course builder (sections, lessons, video upload) with an admin approval workflow
- Orders, coupons and Stripe payments (test mode)
- Progress tracking, quizzes and PDF certificates
- Reviews, lesson comments and wishlist
- XP, streaks and badges
- Instructor and admin dashboards, audit log

## Technologies

ASP.NET Core Web API (.NET 10), Entity Framework Core, SQL Server, JWT, BCrypt, Stripe.net, QuestPDF, Swagger, xUnit and Moq.
Architecture: Clean Architecture (API, Application, Domain, Infrastructure) with Repository and Unit of Work patterns.

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server (the default connection string uses LocalDB)

## Run

```bash
dotnet restore
dotnet run --project DotTeach.API --launch-profile https
```

- Swagger UI: `https://localhost:7072/swagger`
- The database is created and migrated automatically on startup, and categories, badges and a default admin are seeded.
- Default admin (Development): `admin@dotteach.com` / `Admin@12345`

## Configuration

Settings are in `DotTeach.API/appsettings.json`:

| Section | Purpose |
|---|---|
| `ConnectionStrings:DefaultConnection` | SQL Server connection |
| `JwtSettings` | JWT secret, issuer, audience, expiry |
| `StripeSettings` | Stripe keys (needed for paid courses) |
| `EmailSettings` | SMTP settings (`Enabled` is `false` by default) |

## Tests

```bash
dotnet test
```

## Documentation

- API documentation: `DotTeach-API-Documentation.pdf`
- Project documentation: `DotTeach-Project-Documentation.pdf`
- Requirements, diagrams and planning: [docs](docs)
