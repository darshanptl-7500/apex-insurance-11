# Codebase Structure

**Analysis Date:** 2026-08-11

## Directory Layout

```
ApexInsurancenet10/
├── src/                              # Backend source code (ASP.NET Core)
│   ├── ApexInsurance.Api/            # Web API entry point + controllers
│   ├── ApexInsurance.Services/       # Business logic (18 domain modules)
│   ├── ApexInsurance.Services.Contracts/  # Service interfaces
│   ├── ApexInsurance.Data/           # EF Core repositories, DbContext
│   ├── ApexInsurance.Data.OpenBox/   # External OpenBox portal data layer
│   ├── ApexInsurance.Domain/         # Entity definitions, enums
│   ├── ApexInsurance.Dto/            # Data transfer objects
│   ├── ApexInsurance.Security/       # Auth, authorization, token services
│   ├── ApexInsurance.Shared/         # Shared utilities
│   └── ApexInsurance.UI/             # (legacy/unused)
│
├── web/                              # Frontend source code
│   ├── serve-hybrid.js               # Single-port hybrid host (Node.js, port 4200)
│   ├── apex-shell/                   # AngularJS 1.6.9 main application
│   │   ├── index.html                # Main app shell HTML
│   │   ├── app/
│   │   │   ├── app.js                # Module definition, routing
│   │   │   ├── app.config.js         # Global config
│   │   │   ├── app.run.js            # Initialization
│   │   │   ├── controllers/          # 24 AngularJS controllers
│   │   │   ├── services/             # AngularJS services
│   │   │   ├── directives/           # Custom directives
│   │   │   └── views/                # 22 AngularJS templates
│   │   ├── css/                      # Stylesheets
│   │   ├── lib/                      # Vendor AngularJS and polyfills
│   │   ├── ng8/                      # Angular 8 build output (generated)
│   │   └── config.js                 # Runtime config (API endpoint, flags)
│   │
│   ├── apex-ng8/                     # Angular 8 development (TypeScript)
│   │   ├── src/
│   │   │   ├── main.ts               # Bootstrap entry point
│   │   │   ├── app/
│   │   │   │   ├── app.module.ts     # Root module
│   │   │   │   ├── app.routing.ts    # Main routing (features lazy-loaded)
│   │   │   │   ├── core/             # Singleton services
│   │   │   │   │   ├── api.service.ts         # REST wrapper
│   │   │   │   │   ├── auth.service.ts        # Authentication
│   │   │   │   │   ├── auth.guard.ts          # Route guard
│   │   │   │   │   ├── auth.interceptor.ts    # HTTP interceptor
│   │   │   │   │   └── models.ts              # TypeScript interfaces
│   │   │   │   ├── features/         # Feature modules (lazy-loaded)
│   │   │   │   │   ├── dashboard/
│   │   │   │   │   ├── case-hub/
│   │   │   │   │   ├── modelling/
│   │   │   │   │   ├── reporting/
│   │   │   │   │   ├── admin/
│   │   │   │   │   └── login/
│   │   │   │   └── shared/           # Shared components, pipes, directives
│   │   │   ├── environments/         # Environment config (dev, prod)
│   │   │   └── assets/               # Static files
│   │   ├── angular.json              # Angular CLI config
│   │   ├── tsconfig.json             # TypeScript config
│   │   ├── package.json              # npm dependencies
│   │   └── node_modules/             # (generated, 500+ MB)
│   │
│   ├── Content/                      # Static assets (images, fonts)
│   ├── Scripts/                      # Legacy scripts
│   └── node_modules/                 # npm dependencies for web/
│
├── tests/                            # Automated tests
│   ├── ApexInsurance.Api.Tests/      # xUnit controller/integration tests
│   ├── ApexInsurance.Services.Tests/ # xUnit service unit tests
│   └── e2e/                          # Playwright end-to-end tests
│       ├── specs/                    # 10 test suites
│       │   ├── auth.spec.js
│       │   ├── connect.spec.js
│       │   ├── documents.spec.js
│       │   ├── mi-policies-claims.spec.js
│       │   ├── nav.spec.js
│       │   ├── openbox-support.spec.js
│       │   ├── pipeline-and-risk.spec.js
│       │   ├── search.spec.js
│       │   ├── tasks.spec.js
│       │   └── uw-file.spec.js
│       ├── fixtures.js               # Test utilities, mock data, API fixtures
│       ├── playwright.config.js      # Playwright config
│       └── test-results/             # (generated)
│
├── database/                         # Database-related files
│   └── (seed data, migration scripts)
│
├── docs/                             # Documentation
│   ├── uw-screens/                   # Underwriting UI specifications
│   └── ...
│
├── scripts/                          # Utility scripts
│   ├── learn-codebase.js             # Knowledge graph builder
│   └── build-knowledge-graph.js      # Graph generator
│
├── .planning/                        # RapidX planning artifacts
│   ├── PROJECT.md                    # Project overview
│   ├── RISKS.md                      # Risk register
│   └── codebase/
│       ├── ARCHITECTURE.md           # This architecture document
│       ├── STRUCTURE.md              # This structure document
│       └── STACK.md                  # Technology stack
│
├── .rapidx/                          # RapidX framework configuration
│   ├── stack.json                    # Stack definition
│   ├── knowledge/
│   │   ├── graph.json                # Dependency graph
│   │   ├── GRAPH_REPORT.md           # Graph analysis
│   │   └── graph.html                # Interactive graph viewer
│   ├── hooks/                        # CI/CD hooks
│   └── invariants/                   # QA invariants catalog
│
├── .claude/                          # Claude Code configuration
│   ├── settings.json                 # Project settings
│   ├── agents/                       # Custom agent definitions
│   ├── commands/                     # Custom slash commands
│   └── skills/                       # Installed skills
│
├── .vscode/                          # VS Code configuration
│   └── settings.json
│
└── README.md                         # Project README (if present)
```

---

## Directory Purposes

### `src/ApexInsurance.Api/`
**Purpose:** ASP.NET Core web API entry point and HTTP endpoint handlers.

**Key files:**
- `Program.cs` — application startup, DI configuration, middleware setup
- `Controllers/` — 18 controller classes + base class
- `Filters/` — `ApiExceptionFilterAttribute`, `AuditActionFilterAttribute`, `AuthorizeRoleAttribute`
- `Models/` — request/response DTOs for specific endpoints
- `Infrastructure/` — hosted services (OpenBox bus consumers)
- `Middleware/` — custom middleware (if any)

**Build output:** `bin/Debug/net10.0/ApexInsurance.Api.dll`

### `src/ApexInsurance.Services/`
**Purpose:** Business logic organized by domain module.

**Structure:** Each of 18 modules has its own subdirectory:
- `src/ApexInsurance.Services/{ModuleName}/{ModuleName}Service.cs`

Example modules:
- `Admin/AdminService.cs` — user management, rate tables
- `Auth/AuthService.cs` — authentication logic
- `Claims/ClaimService.cs` — claims processing
- `Pipeline/PipelineService.cs` — submission pipeline orchestration
- `Workbench/WorkbenchService.cs` — underwriter workbench core logic
- `Workflow/WorkflowService.cs` — workflow engine and rules

**Depends on:** `Services.Contracts`, `Data` (UnitOfWork), `Domain`, `Dto`, `Security`

### `src/ApexInsurance.Services.Contracts/`
**Purpose:** Service interface definitions (contracts).

**Structure:** Mirrors `Services/` structure:
- `src/ApexInsurance.Services.Contracts/{ModuleName}/I{ModuleName}Service.cs`

Example: `Admin/IAdminService.cs`, `Claims/IClaimService.cs`

**Benefit:** Decouples controllers from implementations, enables mocking for tests.

### `src/ApexInsurance.Data/`
**Purpose:** Data access layer using EF Core and SQL Server.

**Key files:**
- `ApexInsuranceDbContext.cs` — EF Core DbContext; defines all entities and their mappings
- `IUnitOfWork.cs` / `UnitOfWork.cs` — repository container; manages save-all-changes
- `Repositories/` — domain-specific repositories (one interface + implementation per aggregate)
  - `IRepository.cs` — generic CRUD interface
  - `SubmissionRepository.cs`, `PolicyRepository.cs`, etc.
- `Migrations/` — EF Core SQL Server migration history

**Connection:** SQL Server (connection string in `appsettings.json`)

### `src/ApexInsurance.Data.OpenBox/`
**Purpose:** External-facing OpenBox portal data and integration layer.

**Separated from main API** for security and change-control reasons.

**Contains:**
- OpenBox-specific repositories and mappers
- Integration abstractions: `IOpenBoxIntegrationBus`, `IOpenBoxGateway`
- Bus consumer implementations for async RabbitMQ message handling

### `src/ApexInsurance.Domain/`
**Purpose:** Entity definitions and business enums (domain models, not transfer objects).

**Subdirectories:**
- `Entities/` — 31 entity classes (User, Submission, Policy, Quote, Claim, Document, Broker, Insured, RateTable, etc.)
- `Enums/` — LineOfBusiness, ClaimStatus, PolicyStatus, SubmissionStatus, ReferralDecision, DocumentType, UserRole

**Ownership:** Data layer maps these to database tables; services and controllers use them.

### `src/ApexInsurance.Dto/`
**Purpose:** Data transfer objects for API serialization/deserialization.

**Files:** One per domain area (AdminDto, AuthDto, ClaimDto, DashboardDto, DocumentDto, PolicyDto, QuoteDto, RatingDto, ReportingDto, WorkbenchDto, WorkflowDto)

**Pattern:** Flattened/simplified view of entities for API contracts (e.g., `PolicyDto` may omit sensitive fields or flatten relationships).

### `src/ApexInsurance.Security/`
**Purpose:** Authentication, authorization, token services, and password hashing.

**Key abstractions:**
- `AuthorizeRoleAttribute` — custom [Authorize] filter for role-based access
- `IDemoTokenService` / `DemoTokenService` — JWT token generation
- Password utilities

### `src/ApexInsurance.Shared/`
**Purpose:** Shared utilities, constants, helpers, and cross-cutting code.

**Examples:** logging helpers, date utilities, enum converters.

### `web/apex-shell/`
**Purpose:** AngularJS 1.6.9 application shell (main container and legacy screens).

**Key files:**
- `index.html` — main app container, nav bar, router view, global styles
- `app/app.js` — module definition, routing (`ngRoute`), feature registration
- `app/app.config.js` — global config: API base URL, feature flags, environment
- `app/app.run.js` — app initialization, token/user hydration from localStorage
- `app/controllers/` — 24 AngularJS controllers for shell screens
- `app/services/` — AngularJS services (API wrapper, auth, data caching)
- `app/directives/` — custom AngularJS directives (if any)
- `app/views/` — 22 HTML templates paired with controllers
- `css/` — legacy stylesheets
- `lib/` — vendor AngularJS, polyfills, and vendor scripts
- `config.js` — runtime config file (API endpoint, feature flags)

**Build output:** `ng8/` directory (generated by `npm run build:ng8`, contains Angular 8 compiled bundles)

**Role:** Primary entry point for the application. Bootstraps on page load. Handles login, main navigation, and acts as a container for Angular 8 islands.

### `web/apex-ng8/`
**Purpose:** Angular 8 island development (TypeScript source).

**Key files:**
- `src/main.ts` — bootstrap entry point
- `src/app/app.module.ts` — root module
- `src/app/app-routing.module.ts` — main routing (feature routes are lazy-loaded)
- `src/app/core/` — singleton services (api, auth, models, guard, interceptor)
- `src/app/features/` — lazy-loaded feature modules (dashboard, case-hub, modelling, reporting, admin, login)
- `src/app/shared/` — shared components, pipes, directives
- `src/environments/` — environment-specific config (dev, prod)
- `src/assets/` — static files
- `angular.json` — Angular CLI configuration
- `tsconfig.json` — TypeScript configuration
- `package.json` — npm dependencies

**Build output:** Compiled to `web/apex-shell/ng8/` when running `npm run build:ng8`

**Served by:** `serve-hybrid.js` at `/ng8/...` routes

### `web/serve-hybrid.js`
**Purpose:** Single Node.js HTTP server that hosts both AngularJS shell and Angular 8 islands.

**Routing logic:**
- `/` or `/#/...` → serves `apex-shell/index.html` (AngularJS SPA routing)
- `/ng8` or `/ng8/...` → serves `apex-shell/ng8/index.html` (Angular 8 SPA routing)
- Static assets resolved from both `apex-shell/` and `apex-shell/ng8/`

**Port:** 4200 (default, configurable via `PORT` env var)

**Run:** `node serve-hybrid.js` or `npm start` from `web/`

### `tests/ApexInsurance.Api.Tests/`
**Purpose:** xUnit integration/smoke tests for controllers.

**Structure:** One test class per controller (or few tests per critical path)

**Example tests:**
- Login endpoint smoke test
- User creation with validation
- Claims retrieval and filtering

**Coverage:** Limited (2 smoke-test files for 18 service modules — bias toward E2E)

### `tests/ApexInsurance.Services.Tests/`
**Purpose:** xUnit unit tests for services.

**Coverage:** Sparse; focus on critical business logic

### `tests/e2e/`
**Purpose:** Playwright end-to-end tests (10 specs covering critical workflows).

**Key files:**
- `specs/` — 10 test files (auth, connect, documents, MI, nav, openbox, pipeline, search, tasks, uw-file)
- `fixtures.js` — test utilities, mock data, API mocking/fixtures
- `playwright.config.js` — Playwright browser and network configuration
- `test-results/` — test output (generated)

**Usage:** `npm test` (in `tests/e2e/`)

**Scope:** Covers critical user journeys: login, navigation, case/document management, pipeline operations, OpenBox integration.

### `.planning/`
**Purpose:** RapidX planning and knowledge artifacts.

**Contents:**
- `PROJECT.md` — project overview, stakeholders, requirements
- `RISKS.md` — risk register with mitigations
- `codebase/ARCHITECTURE.md` — (this file) architecture patterns and layers
- `codebase/STRUCTURE.md` — (this file) directory organization
- `codebase/STACK.md` — technology stack details

### `.rapidx/`
**Purpose:** RapidX framework configuration and generated artifacts.

**Contents:**
- `stack.json` — stack definition (languages, frameworks, versions)
- `knowledge/graph.json` — computed dependency graph (imports, references)
- `knowledge/GRAPH_REPORT.md` — analysis of graph (hub modules, most-imported, orphans)
- `knowledge/graph.html` — interactive graph viewer
- `hooks/` — CI/CD hooks (pre-commit, post-merge, etc.)
- `invariants/` — QA invariants and checklist (generated, /rapidx:invariant-catalog)

### `.claude/`
**Purpose:** Claude Code IDE integration and configuration.

**Contents:**
- `settings.json` — project-level settings (permissions, hooks, env vars)
- `agents/` — custom agent definitions (if any)
- `commands/` — custom slash commands (if any)
- `skills/` — installed skills metadata

---

## Key File Locations

### Entry Points

| Role | File | Language | Purpose |
|------|------|----------|---------|
| Backend API | `src/ApexInsurance.Api/Program.cs` | C# | ASP.NET Core app startup, DI, middleware |
| AngularJS Shell | `web/apex-shell/index.html` | HTML | Main app container |
| AngularJS Init | `web/apex-shell/app/app.js` | JavaScript | Module definition, routing |
| Angular 8 | `web/apex-ng8/src/main.ts` | TypeScript | Bootstrap entry point |
| Hybrid Host | `web/serve-hybrid.js` | Node.js | Single-port server (4200) |
| API Base URL | `web/apex-ng8/src/environments/environment.ts` | TypeScript | API endpoint configuration |

### Configuration Files

| File | Purpose |
|------|---------|
| `src/ApexInsurance.Api/appsettings.json` | Backend config (DB connection, CORS origins, API port) |
| `web/apex-shell/config.js` | AngularJS config (API base URL, feature flags) |
| `web/apex-ng8/src/environments/environment.ts` | Angular 8 config (dev/prod, API endpoint) |
| `.planning/PROJECT.md` | Project requirements, stakeholders, tech stack |
| `.rapidx/stack.json` | Stack definition for RapidX |

### Core Logic

| Layer | Example File | Purpose |
|-------|--------------|---------|
| Controller | `src/ApexInsurance.Api/Controllers/SubmissionsController.cs` | HTTP endpoint dispatch |
| Service | `src/ApexInsurance.Services/Workbench/WorkbenchService.cs` | Core underwriting logic |
| Contract | `src/ApexInsurance.Services.Contracts/Workbench/IWorkbenchService.cs` | Service interface |
| Repository | `src/ApexInsurance.Data/Repositories/SubmissionRepository.cs` | Data access |
| Entity | `src/ApexInsurance.Domain/Entities/Submission.cs` | Domain model |
| DTO | `src/ApexInsurance.Dto/WorkbenchDto.cs` | API data transfer |
| Angular Service | `web/apex-ng8/src/app/core/api.service.ts` | HTTP REST wrapper |
| Angular Feature | `web/apex-ng8/src/app/features/case-hub/case-hub.service.ts` | Feature-specific API calls |

### Testing

| Scope | Location | Framework | Count |
|-------|----------|-----------|-------|
| API/Controller | `tests/ApexInsurance.Api.Tests/` | xUnit | 2 files |
| Service Unit | `tests/ApexInsurance.Services.Tests/` | xUnit | 2 files |
| E2E / Integration | `tests/e2e/specs/` | Playwright | 10 specs |

---

## Naming Conventions

### C# Files & Classes
**Convention:** PascalCase for both files and class names

**Examples:**
- `AdminController.cs` — class `AdminController`
- `AdminService.cs` — class `AdminService`
- `IAdminService.cs` — interface `IAdminService`
- `Submission.cs` — entity `Submission`
- `AdminDto.cs` — DTO class `AdminDto` (may contain multiple sub-DTOs)
- `RateTable.cs` — enum or class `RateTable`

**Pattern:**
- Controllers: `{Feature}Controller.cs`
- Services: `{Feature}Service.cs`
- Interfaces: `I{Feature}Service.cs`
- Entities: `{Entity}.cs`
- DTOs: `{Feature}Dto.cs` (may hold multiple DTO classes)

### Angular/TypeScript Files
**Convention:** kebab-case for filenames; PascalCase for class/interface names

**Examples:**
- `api.service.ts` — class `ApiService`
- `auth.service.ts` — class `AuthService`
- `case-hub.component.ts` — class `CaseHubComponent`
- `dashboard.module.ts` — module `DashboardModule`
- `case-hub-list.component.ts` — class `CaseHubListComponent`
- `models.ts` — TypeScript interfaces (`ApexUser`, `Submission`, etc.)

**Pattern:**
- Services: `{feature}.service.ts`
- Components: `{feature}.component.ts` (also has `.html` and `.css`)
- Modules: `{feature}.module.ts`
- Guards: `{feature}.guard.ts`
- Interceptors: `{feature}.interceptor.ts`

### AngularJS Files
**Convention:** camelCase for files; PascalCase for controllers/services

**Examples:**
- `app.js` — module definition
- `adminController.js` — controller `AdminController`
- `apiService.js` — service `ApiService`
- `claimsView.html` — template

### Directory Names
**Convention:** kebab-case for Angular, PascalCase for C#

**Examples:**
- `web/apex-ng8/src/app/features/case-hub/` — feature directory
- `src/ApexInsurance.Services/Admin/` — service module
- `src/ApexInsurance.Domain/Entities/` — entity folder

---

## Where to Add New Code

### New Backend Feature (REST Endpoint + Service)

**Step 1:** Define the domain entity (if needed)
- Add `src/ApexInsurance.Domain/Entities/{Entity}.cs`

**Step 2:** Create the service interface
- Add `src/ApexInsurance.Services.Contracts/{Module}/I{Module}Service.cs`
- Define the public method signature

**Step 3:** Implement the service
- Add `src/ApexInsurance.Services/{Module}/{Module}Service.cs`
- Inject `IUnitOfWork` and other dependencies
- Implement the method

**Step 4:** Add the controller endpoint
- Edit `src/ApexInsurance.Api/Controllers/{Module}Controller.cs`
- Add HTTP action method (GET, POST, PUT, DELETE)
- Call the service method

**Step 5:** (Optional) Add the DTO
- Add or edit `src/ApexInsurance.Dto/{Module}Dto.cs` if a new data shape is needed

**Step 6:** Register the service (if new service class)
- Edit `src/ApexInsurance.Api/Program.cs`
- Add `builder.Services.AddScoped<I{Module}Service, {Module}Service>();`

**Example:** To add a new "ClaimApproval" action:
1. `src/ApexInsurance.Domain/Entities/ClaimApproval.cs` (if new entity)
2. `src/ApexInsurance.Services.Contracts/Claims/IClaimService.cs` — add method `ApproveClaimAsync(...)`
3. `src/ApexInsurance.Services/Claims/ClaimService.cs` — implement method
4. `src/ApexInsurance.Api/Controllers/ClaimsController.cs` — add `[HttpPost("approve")]` action
5. `Program.cs` — ensure `IClaimService` is registered (already done)

### New Angular 8 Screen / Feature

**Step 1:** Create the feature directory
- `mkdir web/apex-ng8/src/app/features/{feature}`

**Step 2:** Create the component
- `web/apex-ng8/src/app/features/{feature}/{feature}.component.ts` (class)
- `web/apex-ng8/src/app/features/{feature}/{feature}.component.html` (template)
- `web/apex-ng8/src/app/features/{feature}/{feature}.component.css` (styles)

**Step 3:** Create the module
- `web/apex-ng8/src/app/features/{feature}/{feature}.module.ts` (declare component, import CommonModule, etc.)
- `web/apex-ng8/src/app/features/{feature}/{feature}-routing.module.ts` (lazy-load routes)

**Step 4:** Create a feature service (if API calls needed)
- `web/apex-ng8/src/app/features/{feature}/{feature}.service.ts`
- Inject `ApiService`
- Define methods that call `apiService.get()`, `apiService.post()`, etc.

**Step 5:** Register the feature in main routing
- Edit `web/apex-ng8/src/app/app-routing.module.ts`
- Add lazy-load route: `{ path: 'feature', loadChildren: () => import('./features/feature/feature.module').then(m => m.FeatureModule) }`

**Step 6:** (Optional) Add navigation link in AngularJS shell or Angular 8 header component
- Edit `web/apex-shell/app/views/nav.html` (AngularJS) or Angular header component
- Add link to `/ng8/feature`

**Example:** To add a new "ClaimApproval" screen:
1. `mkdir web/apex-ng8/src/app/features/claim-approval`
2. Create `claim-approval.component.ts`, `.html`, `.css`
3. Create `claim-approval.module.ts` and `claim-approval-routing.module.ts`
4. Create `claim-approval.service.ts` (injects `ApiService`, calls `GET /api/claims/...`)
5. Register in `app-routing.module.ts`: `{ path: 'claim-approval', loadChildren: () => import('./features/claim-approval/claim-approval.module').then(m => m.ClaimApprovalModule) }`
6. Add navigation link in header: `<a routerLink="/ng8/claim-approval">Claim Approvals</a>`

### Shared Utilities

**Location:** `src/ApexInsurance.Shared/` (C#) or `web/apex-ng8/src/app/shared/` (Angular)

**Examples:**
- **C#:** Date formatters, enum converters, logging helpers
- **Angular:** Common pipes (e.g., `DateFormatPipe`), shared components (e.g., `ConfirmDialogComponent`), utility functions

### New Test

**Unit Test (xUnit):**
- Add test class in `tests/ApexInsurance.Api.Tests/` or `tests/ApexInsurance.Services.Tests/`
- Name: `{Feature}Tests.cs` (e.g., `AdminServiceTests.cs`)
- Mock dependencies using Moq
- Test public service/controller methods

**E2E Test (Playwright):**
- Add test file in `tests/e2e/specs/{feature}.spec.js`
- Use fixtures from `fixtures.js` for mock data and setup
- Test critical user journeys end-to-end

---

## Special Directories

### `web/apex-shell/ng8/` (Generated)
**What it is:** Compiled Angular 8 artifacts (build output)

**Generated by:** `npm run build:ng8` (from `web/apex-ng8/`)

**Contains:**
- `index.html` — Angular 8 SPA entry point
- `main.*.js`, `polyfills.*.js`, `runtime.*.js` — compiled bundles (hashed filenames)
- `styles.*.css` — compiled global styles
- Source maps (*.map files)

**Do not edit** — regenerate whenever Angular 8 source changes.

**Committed?** Typically yes (for CI/CD ease), but can be gitignored and regenerated during build.

### `tests/e2e/test-results/` (Generated)
**What it is:** Playwright test execution artifacts

**Contains:**
- `results.json` — test results summary
- Screenshots/videos of failed tests
- HTML report

**Do not commit** — .gitignored

### `src/ApexInsurance.{Module}/bin/`, `src/ApexInsurance.{Module}/obj/` (Generated)
**What it is:** .NET build output and intermediate files

**Do not commit** — .gitignored in proper `.gitignore`

### `web/apex-ng8/node_modules/` (Generated)
**What it is:** npm dependencies for Angular 8

**Generated by:** `npm install` (from `web/apex-ng8/`)

**Size:** ~500 MB

**Do not commit** — .gitignored

### `.rapidx/knowledge/` (Generated)
**What it is:** Computed codebase knowledge graph and analysis

**Generated by:** `/rapidx:knowledge-graph` or `node scripts/build-knowledge-graph.js`

**Files:**
- `graph.json` — full dependency graph (270 files, 1139 edges)
- `GRAPH_REPORT.md` — analysis summary (hub modules, most-imported files, orphans)
- `graph.html` — interactive graph viewer (open in browser)

**Regenerate when:** Codebase structure changes significantly; used for impact analysis

---

## Quick Reference: Common Tasks

| Task | Location | Command |
|------|----------|---------|
| Start backend API | `src/ApexInsurance.Api/` | `dotnet run` |
| Start frontend (hybrid) | `web/` | `npm start` |
| Build Angular 8 | `web/apex-ng8/` | `npm run build:ng8` |
| Run xUnit tests | `tests/ApexInsurance.Api.Tests/` | `dotnet test` |
| Run E2E tests | `tests/e2e/` | `npm test` |
| Regenerate knowledge graph | Project root | `/rapidx:knowledge-graph` |
| Add new backend feature | `src/` | See "Where to Add New Code" above |
| Add new Angular screen | `web/apex-ng8/src/app/features/` | See "Where to Add New Code" above |

---

*Structure analysis: 2026-08-11*
