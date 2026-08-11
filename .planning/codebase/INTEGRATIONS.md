# External Integrations

**Analysis Date:** 2026-08-11

## APIs & External Services

**Not Detected** — The application does not integrate with external third-party APIs. All business logic and data processing is handled internally:
- No OAuth/OpenID Connect providers integrated
- No external payment gateways
- No third-party document services
- No SaaS integrations (Salesforce, Zendesk, etc.)
- No external rating/pricing engines

**Internal Service Mesh:**
- OpenBox Portal integration via RabbitMQ event bus (see Webhooks & Callbacks section)
- Local gateway pattern: `IOpenBoxGateway` with `LocalOpenBoxGateway` implementation (`src/ApexInsurance.Api/Program.cs` line 70)

---

## Data Storage

### Databases

**Microsoft SQL Server — ApexInsurance**
- **Provider:** `Microsoft.EntityFrameworkCore.SqlServer` 10.0.0
- **Connection:** Azure SQL configured (cloud-hosted SQL Server — hostname redacted here, see `src/ApexInsurance.Api/appsettings.json`)
- **Schema location:** `database/01_CreateSchema.sql` (DDL for all tables)
- **Seed data:** `database/02_SeedData.sql` (initial reference data and demo users)
- **Connection string key:** `ApexInsurance` (see `src/ApexInsurance.Api/appsettings.json`)
- **Credentials:** Embedded in connection string (see Security section below)

**Core Tables (from schema):**
- `Users`, `Teams` — Auth & organizational structure
- `Brokers`, `Insureds`, `Contacts` — Party/CRM data
- `Submissions`, `Quotes`, `Policies`, `Claims` — Core underwriting/claims domain
- `Documents`, `DocumentAccessLogs` — Document management with audit trail
- `RateTables`, `AuthorityRules`, `ReferralRules` — Business rule configuration
- `AuditLogs`, `LoginAudits`, `Notifications` — Compliance and event tracking
- `WorkflowTasks` — Workflow/task management
- `Trades`, `Territories`, `Coverages`, `RiskAnswers` — Reference data

### File Storage

**Local File System:**
- **Default path:** `App_Data/Documents` (relative to API content root)
- **Configurable:** Via `Apex:Documents:RootPath` or `DocumentStoragePath` in `appsettings.json` (`src/ApexInsurance.Api/Program.cs` lines 99–114)
- **Service:** `IDocumentService` (implemented in `ApexInsurance.Services.Documents`)
- **Upload limits:** `MaxUploadSizeBytes: 26214400` (25 MB)
- **Allowed file types:** `.pdf, .doc, .docx, .xls, .xlsx, .png, .jpg, .jpeg, .tif, .tiff, .msg, .eml`

### Caching

**Not Detected** — No explicit caching layer (Redis, memcached, etc.) is configured.
- ASP.NET Core in-memory options available but not provisioned
- EF Core first-level identity map used for entity tracking within scopes

---

## Authentication & Identity

**Custom Authentication Scheme:**
- **Type:** Username/password + JWT tokens
- **User store:** `dbo.Users` table in SQL Server
- **Auth endpoint:** `POST /api/auth/login` (see `src/ApexInsurance.Api/Controllers/AuthController.cs`)
- **Credentials stored:** Password hashes + salt in database (not plaintext)
- **Password for demo:** Default demo users seeded with `Password1!` (see `database/02_SeedData.sql`)

**Demo Users (hardcoded for testing):**
| Username | Password | Role |
|----------|----------|------|
| admin | Password1! | Admin |
| uw1 | Password1! | Underwriter |
| mgr1 | Password1! | Underwriting Manager |
| cl1 | Password1! | Claims Handler |

**JWT Configuration:**
- **Token signing key:** `Apex:Auth:TokenSigningKey` = `CHANGE_ME_IN_PRODUCTION_32_BYTE_MIN_SECRET_KEY_0001` (DEFAULT VALUE — **SECURITY RISK**, see Security section)
- **Token issuer:** `ApexInsurance.Api`
- **Token lifetime:** `TokenLifetimeMinutes: 480` (8 hours)
- **Implementation:** Custom `IDemoTokenService` for demo purposes (`src/ApexInsurance.Security/`)

**Authorization:**
- **Pattern:** Role-based access control (RBAC)
- **Enforcement:** `AuthorizeRoleAttribute` in action filters (`src/ApexInsurance.Api/Filters/AuthorizeRoleAttribute.cs`)
- **Roles:** Admin, Underwriter, Manager, Claims Handler (extensible via `dbo.Users.Role` enum)

---

## Monitoring & Observability

### Logging

**Built-in ASP.NET Core Logging:**
- **Provider:** `Microsoft.Extensions.Logging`
- **Configuration:** `appsettings.json` → `Logging:LogLevel`
- **Default levels:**
  - `Default: Information`
  - `Microsoft.AspNetCore: Warning`
  - `Microsoft.EntityFrameworkCore: Warning`
- **Log output:** Console (development), configurable sink (production)

### Audit Trail

**Custom Audit Service:**
- **Service:** `IAuditService` (implemented in `ApexInsurance.Services.Audit`)
- **Table:** `dbo.AuditLogs`
- **Captured events:** API action execution, parameter values, results
- **Filter:** `AuditActionFilterAttribute` in `src/ApexInsurance.Api/Filters/` (applied globally)

**Document Access Audit:**
- **Table:** `dbo.DocumentAccessLogs`
- **Tracked:** Document download/upload/delete with user context
- **Service:** Part of `IDocumentService`

**Login Audit:**
- **Table:** `dbo.LoginAudits`
- **Tracked:** Successful/failed login attempts, timestamp, user ID

### Health Checks

**Custom Support Health Endpoint:**
- **Service:** `ISupportHealthService`
- **Controller:** `SupportAndUwFileControllers` (see `/api/support/health` pattern)
- **Details:** Not auto-detected; check implementation for heartbeat/dependency checks

---

## CI/CD & Deployment

### Hosting

**Development:**
- **API:** `dotnet run --project src/ApexInsurance.Api` → `http://localhost:52840`
- **UI:** `node web/serve-hybrid.js` → `http://localhost:4200`
- **Database:** Network-connected SQL Server (see `appsettings.json` connection string)

**Production:**
- **API Host:** ASP.NET Core Kestrel (via `builder.WebHost.UseUrls("http://localhost:52840")`)
- **UI Host:** Node.js server for hybrid shell + static files (see `web/serve-hybrid.js`)
- **Database:** Azure SQL Server (recommended; on-premises SQL Server supported)

### CI Pipeline

**Not Detected:**
- No `.github/workflows/` folder found
- No CI/CD configuration files (no Azure Pipelines, GitHub Actions, GitLab CI, etc.)
- **Manual build/test required** until CI/CD is set up

**Recommended setup:**
- Use `dotnet build`, `dotnet test`, `npm test` in pipeline
- Deploy .NET app as container or to App Service
- Serve Angular 8 from CDN or as static files

### Build Process

**Backend:**
```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project src/ApexInsurance.Api
```

**Frontend:**
```bash
cd web/apex-ng8
npm install
npm run build -- --base-href /ng8/ --deploy-url /ng8/
cd ..
npm run build:ng8     # Orchestrated from web/package.json
npm start              # Hybrid host on port 4200
```

**E2E:**
```bash
cd tests/e2e
npm install
npm run test           # Run Playwright suite
```

---

## Environment Configuration

### Required Environment Variables / Configuration

**appsettings.json (mandatory keys):**

| Key | Example | Purpose |
|-----|---------|---------|
| `ConnectionStrings:ApexInsurance` | `Server=tcp:...;User ID=...;Password=...` | SQL Server connection |
| `Apex:Auth:TokenSigningKey` | `[32+ byte key]` | JWT signing (must change from default) |
| `Apex:Cors:AllowedOrigins` | `http://localhost:4200,http://localhost:4201` | CORS policy |
| `Apex:Documents:RootPath` | `App_Data/Documents` | Document storage directory |
| `Apex:Documents:MaxUploadSizeBytes` | `26214400` | Max file upload size (25 MB) |
| `Apex:RabbitMQ:Enabled` | `true` | Enable message bus integration |
| `Apex:RabbitMQ:Host` | `127.0.0.1` | RabbitMQ broker hostname |
| `Apex:RabbitMQ:Port` | `5672` | RabbitMQ AMQP port |
| `Apex:RabbitMQ:Username` | `guest` | RabbitMQ user (default) |
| `Apex:RabbitMQ:Password` | `guest` | RabbitMQ password (default) |
| `Apex:RabbitMQ:VirtualHost` | `/` | RabbitMQ vhost |

**Angular Environment (web/apex-ng8/src/environments/):**
- Production: `environment.prod.ts` — API endpoint for build (adjust for production host)
- Development: `environment.ts` — Defaults to `http://localhost:52840`

---

## Security Concerns — Hardcoded Credentials & Secrets

⚠️ **CRITICAL RISK ITEMS** (documented in `.planning/RISKS.md` #1):

1. **SQL Server credentials embedded in `appsettings.json`**
   - User ID and password both visible in plaintext in source (see `src/ApexInsurance.Api/appsettings.json`) — not reproduced here
   - **Mitigation:** Move to Azure Key Vault or environment variables; never commit to version control

2. **JWT token signing key uses default placeholder**
   - Current value: `CHANGE_ME_IN_PRODUCTION_32_BYTE_MIN_SECRET_KEY_0001`
   - **Mitigation:** Generate random 32-byte key; store in secrets manager

3. **RabbitMQ default credentials (guest/guest)**
   - Hardcoded in `docker-compose.rabbitmq.yml` and `appsettings.json`
   - Also visible in both `docker-compose.rabbitmq.yml` (line 9–10) and config
   - **Mitigation:** Use `RABBITMQ_DEFAULT_USER` / `RABBITMQ_DEFAULT_PASS` environment variables; generate strong credentials for production

4. **Demo user passwords hardcoded in seed data**
   - `database/02_SeedData.sql` contains `Password1!` for all demo accounts
   - **Mitigation:** Remove from seed script; use secure random passwords or federated auth in production

**Compliance:**
- No `.env.example` file to guide secrets management
- No `.gitignore` entry preventing `appsettings.*.json` commits (if sensitive files exist)
- No secret scanning tools configured (Gitleaks, GitHub Secret Scanning)

**Recommended Actions:**
- Implement Azure Key Vault or HashiCorp Vault
- Rotate all credentials immediately
- Add pre-commit hooks to prevent secret commits
- Enable GitHub secret scanning and protected branch rules

---

## Webhooks & Callbacks

### OpenBox Integration Bus

**Purpose:** Receive external events from OpenBox system (third-party party/insured data platform).

**Architecture:**
- **Broker:** RabbitMQ (AMQP)
- **Pattern:** Publish/Subscribe via fanout exchange
- **Configuration** (in `appsettings.json`):
  ```json
  "RabbitMQ": {
    "Enabled": "true",
    "Host": "127.0.0.1",
    "Port": "5672",
    "Exchange": "apex.openbox",
    "RoutingKey": "obx.events",
    "Queue": "apex.workbench.obx"
  }
  ```

**Consumer Services:**
- `OpenBoxBusConsumerHostedService` (`src/ApexInsurance.Api/Infrastructure/OpenBoxBusConsumerHostedService.cs`)
  - Listens on queue `apex.workbench.obx`
  - Routing key: `obx.events`
  - Handles OpenBox entity events (create/update/delete)
  - Service: `IOpenBoxIntegrationBus` (singleton, thread-safe)

- `InsuredPartyBusConsumerHostedService` (`src/ApexInsurance.Api/Infrastructure/InsuredPartyBusConsumerHostedService.cs`)
  - Listens on queue `apex.workbench.insured`
  - Routing key: `party.insured`
  - Handles insured/party updates from external party system
  - Syncs `dbo.Insureds.ExternalId` column (auto-migrated on startup)

**Event Flow:**
1. External OpenBox/Party system publishes event to RabbitMQ
2. Apex workbench consumer receives and deserializes message
3. Service layer processes (create/update Insured entities)
4. Changes persisted to `dbo.Insureds`
5. Audit trail recorded in `dbo.AuditLogs`

**Deployment Requirement:**
- RabbitMQ must be running and accessible on configured host:port
- Queues auto-created by consumer (idempotent)
- Both hosted services start on application startup and run continuously

---

## Testing Integration

### Unit Tests

**xUnit Test Project:** `tests/ApexInsurance.Api.Tests/`
- Targets: API services and business logic
- **Coverage:** Thin (2 test files per spec)
- **Run:** `dotnet test tests/ApexInsurance.Api.Tests/`

### E2E Tests

**Playwright Test Suite:** `tests/e2e/`
- **Coverage:** 10 spec files covering 50+ manual test cases (see `.planning/DOMAIN.md` for test case catalog)
- **Specs:**
  - `auth.spec.js` — Authentication (login, logout, role access)
  - `nav.spec.js` — Navigation & sidebar
  - `pipeline-and-risk.spec.js` — Pipeline & risk management
  - `uw-file.spec.js` — Underwriter file operations
  - `documents.spec.js` — Document upload/download/search
  - `tasks.spec.js` — Task management & workflow
  - `search.spec.js` — Global search
  - `connect.spec.js` — Broker/insured connection flows
  - `openbox-support.spec.js` — OpenBox integration & support panel
  - `mi-policies-claims.spec.js` — MI, policies, claims views
- **Run:** `cd tests/e2e && npm run test` (requires API on :52840, UI on :4200)
- **UI mode:** `npm run test:ui` (interactive debugging)
- **Smoke tests:** `npm run test:smoke` (subset marked with `@smoke` tag)

---

## Summary

**Integration Topology:**
```
┌─────────────┐ HTTP REST ┌──────────────┐ SQL Server (Azure)
│ AngularJS + ├──────────>│ ASP.NET Core ├──────────────────>
│ Angular 8   │ :4200     │ API :52840   │ ApexInsurance DB
└─────────────┘           └──────────────┘
                                 │
                                 │ AMQP
                                 v
                           ┌────────────────┐
                           │   RabbitMQ     │
                           │   :5672        │
                           └────────────────┘
                                 ^
                                 │ Publishes
                          OpenBox Party System
```

**No external third-party APIs** — All integrations are internal (SQL, RabbitMQ, file system).

---

*Integration audit: 2026-08-11*
