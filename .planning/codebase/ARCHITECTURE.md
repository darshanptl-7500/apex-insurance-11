# Architecture

**Analysis Date:** 2026-08-11

## Pattern Overview

**Overall:** Brownfield hybrid application. Layered backend (ASP.NET Core) with 18 domain-modular services, REST API, and a dual-frontend (AngularJS 1.6.9 shell + Angular 8 islands on a unified port). Single-origin hybrid architecture allows both UI frameworks to coexist, sharing localStorage for authentication and navigation context.

**Key Characteristics:**
- **Backend layering:** Controller → Service (contract-driven) → Repository (EF Core + SQL Server)
- **Service modules:** 18 domain-driven modules (Admin, Audit, Auth, Authority, Brokers, Claims, Dashboard, Documents, Insureds, Modelling, Pipeline, Policies, Quotes, Rating, Reporting, Support, Workbench, Workflow)
- **Frontend:** AngularJS 1.6.9 shell (EOL, being phased out) + Angular 8 feature islands (dashboard, case-hub, modelling, reporting, admin) served from the same origin via `serve-hybrid.js`
- **Portal surface:** Separate OpenBox portal (`src/ApexInsurance.Data.OpenBox/`, `OpenBoxPortalController`) for external-facing integration

---

## Layers

### Controllers Layer
**Location:** `src/ApexInsurance.Api/Controllers/`

**Purpose:** HTTP endpoint dispatch, routing, request validation, authorization checks, and HTTP response shaping.

**Contains:**
- 18 controller classes (AdminController, AuditController, AuthController, AuthorityController, BrokersController, ClaimsController, DashboardController, DocumentsController, InsuredsController, ModellingController, PoliciesController, QuotesController, ReportsController, SubmissionsController, etc.)
- `ApexApiControllerBase` — shared base for all API controllers
- `OpenBoxPortalController` — separate external-facing portal surface
- Custom filters: `ApiExceptionFilterAttribute`, `AuditActionFilterAttribute`, `AuthorizeRoleAttribute`

**Depends on:**
- `IAdminService`, `IAuditService`, `IAuthService`, ... (contracts from `ApexInsurance.Services.Contracts`)
- Domain enums (`ApexInsurance.Domain.Enums`)
- DTOs (`ApexInsurance.Dto`)

**Used by:**
- Angular 8 `ApiService` and feature modules (e.g., `DashboardService`, `CaseHubService`)
- AngularJS shell controllers and services
- External integrations (OpenBox portal)

### Services Layer
**Location:** `src/ApexInsurance.Services/`

**Purpose:** Business logic, domain orchestration, and service contracts. Each of the 18 modules is self-contained.

**Contains:**
- **Admin** — user management, rate tables, referral rules, parameters
- **Audit** — audit trail recording and querying
- **Auth** — authentication, token generation, role mapping
- **Authority** — authorization and role/permission management
- **Brokers** — broker data and operations
- **Claims** — claims processing and lifecycle
- **Dashboard** — aggregated metrics and KPIs
- **Documents** — document storage, retrieval, and lifecycle
- **Insureds** — insured party management
- **Modelling** — exposure modelling and analytics
- **Pipeline** — submission pipeline and stage tracking
- **Policies** — policy lifecycle and management
- **Quotes** — quote generation and costing
- **Rating** — rate table lookups and rating logic
- **Reporting** — premium, loss ratio, and pipeline reporting
- **Support** — support/help utilities and health checks
- **Workbench** — underwriter workbench orchestration (core UW module)
- **Workflow** — workflow orchestration, rules engine, and async processes

**Depends on:**
- `ApexInsurance.Services.Contracts` (own interfaces, injected via DI)
- `IUnitOfWork` from `ApexInsurance.Data` (repository access)
- Domain entities and DTOs
- Infrastructure services (auth, audit, document storage)

**Used by:**
- Controllers (via dependency injection)

### Contracts Layer (Service Interfaces)
**Location:** `src/ApexInsurance.Services.Contracts/`

**Purpose:** Abstract service contracts. Every service in the Services layer implements one interface here, enabling loose coupling and testability.

**Contains:**
- `IAdminService`, `IAuditService`, `IAuthService`, ... (18 interfaces, one per module)
- Shared types: `ApexInsurance.Services.Dto` namespace
- OpenBox integration abstractions: `IOpenBoxIntegrationBus`, `IOpenBoxGateway`

**Depends on:**
- Domain DTOs and enums

**Used by:**
- Controllers
- Dependency injection configuration (`Program.cs`)
- Tests (mocking)

### Data/Repository Layer
**Location:** `src/ApexInsurance.Data/`

**Purpose:** Data access, entity mapping, and persistence. Implements the Unit of Work pattern with EF Core.

**Contains:**
- **`ApexInsuranceDbContext`** — EF Core DbContext (all entity mappings)
- **`IUnitOfWork` / `UnitOfWork`** — repository container and transaction management
- **`Repositories/`** — domain-specific repositories:
  - `IRepository<T>` (generic base)
  - `IBrokerRepository`, `IClaimRepository`, `IDashboardRepository`, `IDocumentRepository`, `IPolicyRepository`, `IQuoteRepository`, `ISubmissionRepository`, `IUserRepository`
  - Implementation classes: `BrokerRepository`, `ClaimRepository`, `DashboardRepository`, `DocumentRepository`, `PolicyRepository`, `QuoteRepository`, `SubmissionRepository`, `UserRepository`
- **`Migrations/`** — EF Core SQL Server migration history

**Depends on:**
- `ApexInsurance.Domain` (entities)
- SQL Server (via EF Core)

**Used by:**
- Services (injected via `IUnitOfWork`)

### OpenBox Portal Data Layer
**Location:** `src/ApexInsurance.Data.OpenBox/`

**Purpose:** Separate data/integration surface for the external OpenBox portal. Isolated from the main API.

**Contains:**
- OpenBox-specific repositories and DTOs
- Bus consumer hosted services for async integration

**Depends on:**
- `ApexInsurance.Services.Contracts` (for integration abstractions)
- Message broker (RabbitMQ)

**Used by:**
- `OpenBoxPortalController`
- Hosted services for async message consumption

### Domain & DTO Layer
**Location:** `src/ApexInsurance.Domain/`, `src/ApexInsurance.Dto/`

**Purpose:**
- **Domain:** Entity definitions, aggregates, and business enums (LineOfBusiness, ClaimStatus, PolicyStatus, SubmissionStatus, ReferralDecision, DocumentType)
- **DTO:** Data transfer objects for API serialization/deserialization

**Contains:**
- Entities: User, Submission, Policy, Quote, Claim, Document, Broker, Insured, RateTable, Dashboard models, etc. (31 entity types)
- Enums: LineOfBusiness, ClaimStatus, PolicyStatus, SubmissionStatus, ReferralDecision, DocumentType, UserRole, DocumentType
- DTOs: AdminDto, AuthDto, ClaimDto, DashboardDto, DocumentDto, PolicyDto, QuoteDto, RatingDto, ReportingDto, WorkbenchDto, WorkflowDto

**Depends on:** Microsoft.EntityFrameworkCore (for `[Key]`, `[Table]` attributes)

**Used by:** Controllers, Services, Repositories

### Security Layer
**Location:** `src/ApexInsurance.Security/`

**Purpose:** Custom authentication/authorization handlers, token services, and role-based access control.

**Contains:**
- `AuthorizeRoleAttribute` — custom [Authorize(Role=...)] filter
- `DemoTokenService` — JWT token generation for demo mode
- Password hashing and validation utilities

**Used by:**
- Controllers (via `[AuthorizeRole]` attribute)
- `Program.cs` (dependency injection)

### Angular 8 Frontend — Core Services
**Location:** `web/apex-ng8/src/app/core/`

**Purpose:** Singleton services and models shared across all Angular 8 islands.

**Contains:**
- **`api.service.ts`** (degree 17, imported 11×) — thin REST wrapper, base URL, param handling, error normalization
  - `GET/POST/PUT/DELETE` methods; centralizes `environment.apiBaseUrl`
  - Shared by all feature modules
- **`auth.service.ts`** (degree 17, imported 9×) — token/user hydration from login, localStorage sync, role normalization
  - Handles hybrid app auth handoff: AngularJS shell passes `?token=...` on island links
  - Token adoption into localStorage (scoped to origin/port)
  - Standalone `/login` route for dev
- **`models.ts`** (imported 14×) — TypeScript interfaces for domain objects (ApexUser, Submission, Policy, Quote, Claim, Document, RateTable, Dashboard, etc.)
- **`auth.guard.ts`** — route guard; blocks access if no token in localStorage
- **`auth.interceptor.ts`** — HTTP interceptor; adds Bearer token to all requests

**Depends on:**
- `@angular/core`, `@angular/common/http`, `rxjs`
- `environment` config

**Used by:**
- All feature modules (dashboard, case-hub, modelling, reporting, admin)

### Angular 8 Frontend — Feature Modules
**Location:** `web/apex-ng8/src/app/features/`

**Purpose:** Lazy-loaded or standalone Angular 8 screens, each an island that can be navigated to from the AngularJS shell or standalone.

**Contains:**
- **Dashboard** — KPI tiles, metrics, links to case, claims, policies
- **Case Hub** — submission/case list, case detail, underwriting actions
- **Modelling** — exposure modelling, grouping by LOB/territory/broker
- **Reporting** — premium-vs-target, broker league tables, pipeline, loss ratio
- **Admin** — user management, rate tables, referral rules
- **Login** — standalone login screen (for dev; prod uses AngularJS shell login)

Each feature has:
- `{feature}.component.ts` — component class
- `{feature}.component.html` — template
- `{feature}.component.css` — styles
- `{feature}.module.ts` — lazy-load module
- `{feature}-routing.module.ts` — local routes
- `{feature}.service.ts` — feature-specific API calls (wraps core `ApiService`)

**Depends on:**
- `ApiService`, `AuthService`, `models`
- `@angular/common`, `@angular/forms`, `@angular/router`
- `rxjs`

**Used by:**
- App routing (lazy-loaded)
- AngularJS shell navigation

### Angular 8 Frontend — Shared Module
**Location:** `web/apex-ng8/src/app/shared/`

**Purpose:** Reusable components, pipes, directives, and utilities for Angular 8 features.

**Contains:**
- Common UI components (buttons, modals, grids, pagination)
- Utility pipes (date formatting, currency, status labels)
- Shared directives

### AngularJS 1.6.9 Legacy Shell
**Location:** `web/apex-shell/`

**Purpose:** Application container, main navigation, layout, and legacy screens. Bootstraps Angular 8 islands as embedded iframes or loaded modules depending on navigation.

**Contains:**
- **`index.html`** — main app shell, navigation bar, router views
- **`app/app.js`** — module definition, routing configuration (`ng-route`)
- **`app/app.config.js`** — global config: API base URL, feature flags, logging
- **`app/app.run.js`** — app initialization, token/user from localStorage
- **`app/controllers/`** — 24 AngularJS controllers for shell screens (login, nav, admin, brokers, claims, dashboard, documents, etc.)
- **`app/services/`** — AngularJS services (auth, API calls, data caching)
- **`app/directives/`** — custom AngularJS directives
- **`app/views/`** — 22 AngularJS templates (login, nav, dashboard, claims, etc.)
- **`lib/`** — polyfills, vendor AngularJS and dependencies (CDN-loaded via `<script>` tags)
- **`css/`** — legacy stylesheets

**Build output:**
- **`ng8/`** — built Angular 8 artifacts (generated by `npm run build:ng8`, output of Angular CLI)

**Depends on:**
- AngularJS 1.6.9 (CDN)
- Angular 8 bundles (from `ng8/` build output)

**Used by:**
- `serve-hybrid.js` — static file serving and routing

### Hybrid Host (Single-Port Entry Point)
**Location:** `web/serve-hybrid.js`

**Purpose:** Single HTTP server (port 4200 by default, configurable) that serves both AngularJS shell and Angular 8 islands with routing logic.

**Architecture:**
- Requests to `/` or `/#/...` → AngularJS shell (`web/apex-shell/index.html`)
- Requests to `/ng8` or `/ng8/...` → Angular 8 SPA (`web/apex-shell/ng8/index.html` with client-side routing fallback)
- Static assets resolved from both roots with cache-busting headers (no-store, no-cache)
- Dev-only: warns if `ng8/` build missing

**Depends on:**
- Node.js `http`, `fs`, `path` modules
- Built Angular 8 at `web/apex-shell/ng8/` (requires `npm run build:ng8`)

**Used by:**
- User browser (http://localhost:4200)

---

## Data Flow

### Request Flow: Claims List (Example)

**UI Initiation (Angular 8 case-hub):**
1. User navigates to `/ng8/case-hub` or clicks a link from AngularJS shell
2. `serve-hybrid.js` routes to `apex-shell/ng8/index.html` (SPA fallback)
3. Angular 8 bootstraps `AppModule` (from `web/apex-ng8/src/main.ts`)
4. Router loads `CaseHubModule` lazily
5. `CaseHubComponent` injects `CaseHubService` and calls `getSubmissions()`

**Service Call:**
6. `CaseHubService` calls `apiService.get('/api/workbench/submissions')`
7. `ApiService.get()` constructs URL (`http://localhost:52840/api/workbench/submissions`) and adds Bearer token via `AuthInterceptor`
8. HTTP request: `GET /api/workbench/submissions` with `Authorization: Bearer <token>`

**Backend Processing:**
9. `serve-hybrid.js` proxies to backend API (or CORS request) at `http://localhost:52840`
10. ASP.NET Core routing matches `GET /api/workbench` → `SubmissionsController`
11. `SubmissionsController.GetSubmissions()` injects `IWorkbenchService`
12. `WorkbenchService.GetSubmissions()` calls `_unitOfWork.SubmissionRepository.GetAll()` (or query with filters)
13. `SubmissionRepository` queries `ApexInsuranceDbContext` for Submission entities
14. EF Core translates LINQ to SQL: `SELECT * FROM Submissions WHERE ...`
15. SQL Server returns rows; EF Core materializes entities
16. Service maps entities to `WorkbenchDto` DTO objects
17. Controller returns `Ok(dtos)` → serialized to JSON

**Response Back to UI:**
18. HTTP 200 response with JSON array of submissions
19. `ApiService` deserializes JSON to `Submission[]` (via TypeScript interface from `models.ts`)
20. `CaseHubComponent` receives array, updates template with `*ngFor`
21. User sees claims list

**State Management:**
- **Frontend:** Each feature component holds local state (via `@Component()` properties + RxJS `Observable`). Auth token in `localStorage` (shared across AngularJS shell).
- **Backend:** Stateless. Services are request-scoped; repositories are EF Core-backed. Database is source of truth.

---

## Key Abstractions

### Service Contracts (Dependency Inversion)
**Pattern:** Interface-first design via `ApexInsurance.Services.Contracts/*`

**Purpose:** Decouple controllers from service implementations, enable testing via mocks.

**Example:** `IAdminService` interface in `src/ApexInsurance.Services.Contracts/Admin/IAdminService.cs`
```csharp
public interface IAdminService
{
    IEnumerable<UserDto> GetUsers(bool activeOnly = false);
    UserDto CreateUser(CreateUserRequest request);
    void UpdateUser(UpdateUserRequest request);
    void DeactivateUser(int id);
    void ResetPassword(int id, string newPassword);
    IEnumerable<RateTableDto> GetRateTables(LineOfBusiness? filter = null);
    // ...
}
```

Controller injects via constructor:
```csharp
public AdminController(IAdminService adminService) { _adminService = adminService; }
```

Implementation registered in `Program.cs`:
```csharp
builder.Services.AddScoped<IAdminService, AdminService>();
```

### Repository Pattern (Unit of Work)
**Pattern:** Generic + domain-specific repositories managed by `IUnitOfWork`

**Purpose:** Centralize data access, enable batching updates, abstract EF Core details.

**Structure:**
- `IRepository<T>` — generic CRUD interface
- `IUnitOfWork` — container holding typed repositories (SubmissionRepository, PolicyRepository, etc.)
- `UnitOfWork` — implements save-all-changes logic; injected as scoped

**Example flow:**
```csharp
var submission = _unitOfWork.SubmissionRepository.GetById(id);
submission.Status = SubmissionStatus.Approved;
_unitOfWork.SaveChanges(); // flushes all pending changes to DB in a transaction
```

### Angular Core Services (Singletons)
**Pattern:** Angular `@Injectable({ providedIn: 'root' })` for app-wide singletons

**Key services:**
- `ApiService` — HTTP base URL, param handling, error normalization
- `AuthService` — token/user from localStorage, token adoption from query string (hybrid shell handoff)
- Guard/Interceptor — route guards and HTTP interceptors

**Benefit:** Shared across all feature modules without explicit import.

### Feature Modules (Lazy Loading)
**Pattern:** Angular module per feature (dashboard, case-hub, modelling, reporting, admin)

**Purpose:** Code splitting, independent testing, parallel development

**Structure:**
```
feature/{name}/
  {name}.component.ts      # class + template + styles
  {name}.module.ts         # NgModule with declarations
  {name}-routing.module.ts # local routes (lazy-loaded)
  {name}.service.ts        # API calls via ApiService
```

---

## Entry Points

### Backend Entry Point
**File:** `src/ApexInsurance.Api/Program.cs`

**Startup sequence:**
1. Creates WebApplicationBuilder
2. Sets listener URL: `http://localhost:52840`
3. Adds controllers with global filters (exception, audit, authorization)
4. Configures CORS (allowed origins from config)
5. Adds DbContext with SQL Server connection
6. Registers all 18 service + contract pairs via DI
7. Registers OpenBox bus consumer hosted services (for RabbitMQ integration)
8. Builds and runs the app

### Frontend Entry Points

**AngularJS Shell:**
- `web/apex-shell/index.html` — main HTML container
- `web/apex-shell/app/app.js` — module definition and routing
- Loaded as entry point when user hits `/` or any `/#/...` hashbang route

**Angular 8 Islands:**
- `web/apex-ng8/src/main.ts` — bootstraps `AppModule`
- `web/apex-ng8/src/app/app.module.ts` — root module, imports all features
- Loaded by `serve-hybrid.js` when user hits `/ng8/*` routes
- Each feature is lazy-loaded on first access

**Hybrid Server:**
- `web/serve-hybrid.js` — Node.js HTTP server entry point
- Start with: `node serve-hybrid.js` (or `npm start` from `web/`)
- Listens on port 4200 (configurable via `PORT` env var)
- Routes requests to AngularJS shell or Angular 8 islands

---

## Error Handling

**Strategy:** Layered error handling from UI through API to database.

**API Layer (`src/ApexInsurance.Api/`):**
- `ApiExceptionFilterAttribute` — global exception handler; catches unhandled exceptions and returns HTTP 500 with error message
- Controllers return `BadRequest(message)` for validation errors (HTTP 400)
- Controllers return `Ok(result)` for success (HTTP 200)
- Serializer configured to skip null values and ignore circular references

**Service Layer:**
- Services throw application-specific exceptions (e.g., `InvalidOperationException`, `ArgumentException`)
- Caught by `ApiExceptionFilterAttribute`

**Frontend (Angular):**
- `ApiService.handleError()` — normalizes HTTP error responses
  - HTTP 0 → "Could not reach API" (connection error)
  - HTTP 4xx/5xx → uses error message from response body or status text
  - Returns `Observable<never>` with `ApiError` object
- Feature services handle `ApiError` and display toast notifications or redirect to error screen
- `AuthInterceptor` — detects 401 Unauthorized and redirects to login

**AngularJS Shell:**
- Global error handler logs errors to console
- API calls return promise-based responses; `.error()` handler displays alerts

---

## Cross-Cutting Concerns

### Logging
**Strategy:** Structured logging via Microsoft.Extensions.Logging

**Implementation:**
- `ILogger<T>` injected into services
- `[RapidX]` prefix on log messages (per coding standards)
- Levels: Debug, Information, Warning, Error, Critical
- Log sink configured via `appsettings.json` (console, file, or event log)

**Example:**
```csharp
_logger.LogError("[RapidX] Failed to process claim {ClaimId}: {Exception}", claimId, ex);
```

### Validation
**Strategy:** Multi-layer validation

**API Layer:**
- Controller method parameters validated via model binding
- `ApiModelStateFilter` (potential custom filter) validates `ModelState`
- Business logic validation in services (e.g., workflow state transitions)
- Database constraints (NOT NULL, UNIQUE, FOREIGN KEY)

**Frontend:**
- Angular reactive forms: `FormGroup` with validators (required, minlength, pattern)
- TypeScript interfaces enforce shape (compile-time type safety)
- Feature services validate API responses

### Authentication
**Strategy:** JWT bearer tokens issued at login, validated on each API request

**Issuance:**
- Login endpoint (`POST /api/auth/login`) in `AuthController`
- `DemoTokenService` generates JWT with claims (UserId, Role, Username)
- Token returned in response body and stored in `localStorage` (keys: `apex_token`, `apex_user`)

**Validation:**
- `AuthInterceptor` adds `Authorization: Bearer <token>` header to all requests
- Backend: `[AuthorizeRole(UserRole.Admin)]` attribute restricts access by role
- Custom `AuthorizeRoleAttribute` extracts role from token claims and checks

**Handoff (Hybrid App):**
- AngularJS shell handles login, stores token in `localStorage`
- When user navigates to Angular 8 island, shell appends `?token=...` to URL
- `AuthService` in Angular 8 adopts token into `localStorage` (cross-origin localStorage is not shared; this workaround syncs manually)
- Subsequent island navigation uses token from `localStorage`

### Authorization
**Pattern:** Role-based access control (RBAC)

**Roles:** Admin, UnderwritingManager, Underwriter, BrokerOps, ClaimsHandler

**Enforcement:**
- `[AuthorizeRole(UserRole.Admin)]` on controller actions
- Service-level checks: e.g., "only ClaimsHandler can approve claims"
- UI: hide/disable features based on current user role (from `AuthService.currentUser.role`)

### Auditing
**Implementation:** `AuditActionFilterAttribute` intercepts all controller actions

**What's captured:**
- User ID, username
- Timestamp
- Controller and action name
- HTTP method and endpoint
- Request parameters (sanitized)
- Response status code
- IP address (if available)

**Storage:** Audit table in SQL Server; queryable via `GET /api/audit`

### OpenBox Integration
**Pattern:** Async message-based integration via RabbitMQ

**Hosted Services:**
- `OpenBoxBusConsumerHostedService` — listens for OpenBox messages, delegates to `IOpenBoxGateway`
- `InsuredPartyBusConsumerHostedService` — processes insured party updates

**Abstraction:**
- `IOpenBoxIntegrationBus` — message broker interface
- `LocalOpenBoxGateway` — in-dev implementation (mocked responses)
- Routes events to relevant services (e.g., InsuredService, DocumentService)

---

*Architecture analysis: 2026-08-11*
