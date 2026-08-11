# PROJECT.md — Apex Insurance UW Underwriting Workbench

> Onboarded: 2026-08-11 (brownfield)
> Profile: default (see recommendation below) | Stack: Angular 8 + AngularJS 1.6.9 hybrid · ASP.NET Core .NET 10 · EF Core 10 · SQL Server · RabbitMQ

## Overview

**Project name:** Apex Insurance — UW Underwriting Workbench
**One-liner:** A demo/training platform for a single underwriter workbench that unifies submissions, quoting, policy, claims, documents, and performance MI (management information) for a P&C insurance carrier.

## Engagement Type

**Brownfield / modernization.** This is an existing, working codebase — not a new build. The UI is a hybrid: legacy AngularJS 1.6.9 (loaded from CDN) driving most screens, with newer Angular 8 "islands" (Dashboard, Case Hub, Modelling, Reporting, Admin) progressively replacing them behind a single unified nav. Treat the AngularJS→Angular migration as an in-flight strangler-fig pattern, not a finished decision.

## Solution Layout

```
ApexInsurance.sln
src/
  ApexInsurance.Api/              # ASP.NET Core Web API (.NET 10), port 52840
  ApexInsurance.Domain/           # Entities, enums (ClaimStatus, PolicyStatus, LineOfBusiness, ...)
  ApexInsurance.Dto/               # DTOs
  ApexInsurance.Data/               # EF Core DbContext, repositories (interfaces + impl)
  ApexInsurance.Data.OpenBox/      # OpenBox portal data access
  ApexInsurance.Services/          # Business logic (18 modules — see below)
  ApexInsurance.Services.Contracts/ # Service interfaces
  ApexInsurance.Security/          # Auth/security helpers
  ApexInsurance.Shared/            # Shared utilities
  ApexInsurance.UI/                # (thin — see UI notes)
database/                          # MSSQL schema + seed scripts (run 01→05 in order)
web/
  serve-hybrid.js                  # Single-origin static host (port 4200)
  apex-shell/                      # AngularJS legacy shell + built Angular 8 output (ng8/)
  apex-ng8/                        # Angular 8 source: Dashboard, Case Hub, Modelling, Reporting, Admin
tests/
  ApexInsurance.Api.Tests/         # xUnit smoke tests (API)
  ApexInsurance.Services.Tests/    # xUnit smoke tests (Services/Security/Shared)
  e2e/                             # Playwright E2E specs (10 spec files)
docs/                              # Functional requirements, UI spec, E2E test case docs, solution map
```

## Domain Modules (Services / Controllers, 1:1 pairing)

Admin · Audit · Auth · Authority · Brokers · Claims · Dashboard · Documents · Insureds · Modelling · Pipeline · Policies · Quotes · Rating · Reporting · Support · Workbench · Workflow

Plus an `OpenBoxPortalController` — a separate/external-facing portal surface (`ApexInsurance.Data.OpenBox`) worth treating as its own bounded context.

## Tech Stack

| Layer | Technology | Notes |
|---|---|---|
| Legacy UI | AngularJS 1.6.9 (CDN `<script>` tag, no npm dependency) | Powers submissions, policies, claims, brokers, etc. |
| Modern UI | Angular 8.2 (`web/apex-ng8`) | Dashboard, Case Hub, Modelling, Reporting, Admin — actively growing surface |
| API | ASP.NET Core on **.NET 10** | Port 52840; controller-per-domain |
| ORM | Entity Framework Core 10 | SQL Server provider |
| Database | Microsoft SQL Server (Azure SQL for cross-platform/Mac dev) | Schema + seed in `database/` |
| Messaging | RabbitMQ (`docker-compose.rabbitmq.yml`) | Used by `ApexInsurance.Services` (RabbitMQ.Client 6.8.1) |
| Testing | xUnit (unit/smoke) + Playwright (E2E) | See coverage note in RISKS.md |

## Core Abstractions (from knowledge graph — high blast radius)

- `web/apex-ng8/src/app/core/api.service.ts` — imported 11× — central HTTP client for the Angular 8 islands
- `web/apex-ng8/src/app/core/auth.service.ts` — imported 9× — session/auth state for Angular 8
- `web/apex-ng8/src/app/core/models.ts` — imported 14× — shared TS models
- `tests/e2e/fixtures.js` — imported 10× — shared Playwright fixtures/auth setup
- `AdminService.cs` / `AdminController.cs`, `WorkflowService.cs`, `PipelineService.cs`, `AdminDto.cs` — high-degree hub modules on the .NET side

Full metrics: [`.rapidx/knowledge/GRAPH_REPORT.md`](.rapidx/knowledge/GRAPH_REPORT.md). Interactive view: `.rapidx/knowledge/graph.html`.

## Local Dev Entry Points

```bash
# API (Terminal 1)
dotnet run --project src/ApexInsurance.Api

# UI (Terminal 2, Node 12 required for the Angular 8 build step)
cd web && npm run build:ng8 && npm start   # http://localhost:4200/#!/login  (uw1 / Password1!)
```

Database: run `database/01_CreateSchema.sql` then `02_SeedData.sql` against SQL Server.

## Success Criteria for Modernization Work

- Preserve the single unified nav — the AngularJS/Angular split must stay invisible to end users
- New feature UI work defaults to Angular 8 islands, not new AngularJS controllers
- No new hardcoded secrets (see RISKS.md — existing ones need remediation, not more)
- Maintain or grow Playwright E2E coverage for any screen touched
- Preserve existing REST contracts (`Services.Contracts`) unless a change is explicitly scoped

## Open Questions (surface to the client before deep planning)

1. Is the AngularJS→Angular 8 migration meant to complete (retire AngularJS entirely), or is the hybrid the target end-state?
2. Is this genuinely a "demo/training platform" (per README) or a production system in disguise? That changes how seriously to treat the credential/compliance findings in RISKS.md.
3. Any real-world compliance regime in scope (state insurance regs, NAIC, SOC 2, GDPR/CCPA for PII)? None detected in-repo — see profile recommendation.

---
*Update this file as engagement scope is confirmed. Regenerate the knowledge sections with `/rapidx:learn`.*
