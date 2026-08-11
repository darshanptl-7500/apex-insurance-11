# Technology Stack

**Analysis Date:** 2026-08-11

## Languages

**Primary:** 
- C# (.NET 10) — backend API and services
- TypeScript — Angular 8 frontend components

**Secondary:**
- JavaScript — Node.js build tooling, hybrid shell host
- T-SQL — SQL Server schema and seed data

## Runtime

**Environment:**
- Backend: .NET 10 (`dotnet run --project src/ApexInsurance.Api`)
- Frontend: Node.js 12.x (Angular 8 build), Node.js 20+ (Playwright tests)
- API server: `http://localhost:52840`
- UI server: `http://localhost:4200` (hybrid shell host)
- Port binding: Configured in `src/ApexInsurance.Api/Program.cs` and `web/serve-hybrid.js`

**Package Managers:**
- **npm** (Lockfile: `web/apex-ng8/package-lock.json` present)
- **.NET NuGet** (via `.csproj` files)

## Frameworks

**Core:**
- **ASP.NET Core 10.0** — REST API host (`src/ApexInsurance.Api/ApexInsurance.Api.csproj`)
- **Angular 8.2.14** — Modern frontend (web-based islands)
- **AngularJS 1.6.9** — Legacy portal shell (CDN-loaded from `web/apex-shell/index.html`)
- **Entity Framework Core 10.0** — ORM and data access (`Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.EntityFrameworkCore.Relational`)

**Testing:**
- **xUnit 2.9.3** — .NET unit testing (`tests/ApexInsurance.Api.Tests/ApexInsurance.Api.Tests.csproj`)
- **Playwright 1.49.1** — E2E browser automation (`tests/e2e/package.json`)

**Build/Dev:**
- **Angular CLI 8.3.29** — Build tooling for Angular 8 (`@angular-devkit/build-angular`, `@angular/cli`)
- **TypeScript 3.5.3** — TypeScript compiler
- **TSLint 5.15.0** — Linting (legacy)
- **Node.js build scripts** — Hybrid shell host and build orchestration

## Key Dependencies

**Critical (API):**
- `Microsoft.AspNetCore.Mvc.NewtonsoftJson` 10.0.0 — JSON serialization
- `Microsoft.EntityFrameworkCore.SqlServer` 10.0.0 — SQL Server provider
- `Microsoft.EntityFrameworkCore.Relational` 10.0.0 — Relational database tools

**Messaging & Integration:**
- `RabbitMQ.Client` 6.8.1 — AMQP messaging for OpenBox events

**Frontend Essentials:**
- `@angular/core` ~8.2.14
- `@angular/router` ~8.2.14
- `@angular/forms` ~8.2.14
- `@angular/platform-browser` ~8.2.14
- `rxjs` ~6.4.0 — Reactive streams
- `zone.js` ~0.9.1 — Angular zone polyfill
- `tslib` ^1.10.0 — TypeScript runtime library

**Testing:**
- `Microsoft.NET.Test.Sdk` 17.14.1
- `coverlet.collector` 6.0.4
- `xunit.runner.visualstudio` 3.1.4
- `@playwright/test` ^1.49.1

## Configuration

**Environment:**
- `src/ApexInsurance.Api/appsettings.json` — Main config file
- `src/ApexInsurance.Api/appsettings.[Environment].json` — Environment-specific overrides
- `web/apex-ng8/src/environments/environment.ts` — Angular environment config
- `web/apex-ng8/src/environments/environment.prod.ts` — Angular production config

**Build:**
- `web/apex-ng8/angular.json` — Angular CLI configuration
- `web/apex-ng8/tsconfig.json` — TypeScript configuration
- `web/apex-ng8/tsconfig.app.json` — Application-specific TypeScript config
- `ApexInsurance.sln` — Visual Studio solution file
- `.NET 10 SDK` required (no `global.json` pinning version)

**Markup & Styles:**
- `web/apex-ng8/src/styles.css` — Global stylesheet
- `web/apex-shell/index.html` — AngularJS shell entry point
- `web/apex-ng8/src/index.html` — Angular 8 entry point

## Platform Requirements

**Development:**
- **.NET 10 SDK** — Latest LangVersion via `<LangVersion>latest</LangVersion>`
- **Node.js 12.x** — Build Angular 8 islands
- **Node.js 20+** — Run Playwright tests
- **SQL Server** — Network connectivity to ApexInsurance database (Azure SQL configured)
- **RabbitMQ** — Optional (for messaging features, Docker container available)

**Production:**
- **.NET 10 runtime** — Host API and services
- **Microsoft SQL Server** — Data persistence (Azure SQL recommended)
- **RabbitMQ 3.13+** — Message broker for event integration
- **Node.js 12+** — Only if serving hybrid UI from Node (see `web/serve-hybrid.js`)
- **File system storage** — For documents (`App_Data/Documents` or configured path)

---

*Stack analysis: 2026-08-11*
