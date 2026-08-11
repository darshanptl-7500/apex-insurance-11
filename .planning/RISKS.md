# RISKS.md — Technical Debt & Risk Areas

> Identified during onboarding scan, 2026-08-11. Severity is a starting point for triage, not a final verdict — confirm with the client before treating any of these as blocking.

## Critical

### 1. Live-looking credentials committed to source control
`src/ApexInsurance.Api/appsettings.json` contains a full SQL Server/Azure SQL connection string with an embedded `User ID` and `Password`, plus a RabbitMQ config using the default `guest`/`guest` credentials. The project's own [README.md](../README.md) already flags this: *"Rotate the SQL credentials in appsettings.json if this repo is shared; they were carried forward from the legacy Web.config."*
- **Why it matters:** if this repo is pushed anywhere public, or even shared broadly internally, that connection string is a live credential leak.
- **Recommended action:** rotate the SQL credentials immediately regardless of engagement plans; move all secrets to environment variables / a secrets manager (Azure Key Vault, given the Azure SQL usage) before any further work; add `appsettings.*.json` secrets to `.gitignore` patterns and scrub git history if the credentials are still valid.
- This is exactly the kind of finding `/rapidx:invariant-catalog --from-knowledge` should turn into an enforced, always-on check.

## High

### 2. No CI/CD, no automated quality gates
No `.github/workflows`, no CODEOWNERS, no Dependabot, no CodeQL/Semgrep, no secret-scanning pipeline detected. Tests exist (xUnit + Playwright) but nothing appears to run them automatically on push/PR.
- **Why it matters:** regressions and the credential issue above can land silently; there's no backstop.
- **Recommended action:** stand up a basic pipeline (build → xUnit → Playwright smoke → secret scan) before scaling team size or change velocity. RapidX ships a `secret-scanner` hook locally now, but that only covers the local Claude Code session, not CI.

### 3. Thin automated test coverage relative to surface area
Only two backend test files exist — `UwStructureSmokeTests.cs` and `SecurityAndSharedSmokeTests.cs` — both named "smoke tests" against 18 service modules and 19 controllers. Playwright E2E coverage is healthier (10 spec files covering nav, auth, tasks, search, documents, connect, OpenBox support, MI policies/claims, pipeline/risk) but is still the only real regression net for the AngularJS side.
- **Why it matters:** refactors (especially anything touching the AngularJS→Angular boundary) have little unit-level protection.
- **Recommended action:** grow xUnit coverage per-service before/while modifying that service; treat Playwright specs as the source of truth for legacy AngularJS behavior since there's no other test layer there.

### 4. Two UI frameworks in production simultaneously
AngularJS 1.6.9 (loaded via CDN `<script>` tag — not npm-managed, not version-pinned in any lockfile) coexists with Angular 8.2 islands. AngularJS itself has been EOL since Jan 2022 (no security patches).
- **Why it matters:** the CDN-loaded AngularJS is unpinned (`angular.min.js` latest-1.6.x-style URL patterns are a supply-chain risk if the CDN path isn't hard-pinned to an immutable version), and the framework itself gets no security fixes.
- **Recommended action:** confirm the CDN URL is pinned to an exact, immutable version (not `@latest` or a mutable tag); scope and prioritize the migration of remaining AngularJS controllers into Angular 8 islands (or a newer Angular version — see #5).

## Medium

### 5. Angular 8 and Node 12 are both long past EOL
`web/apex-ng8/package.json` pins `@angular/*` to `~8.2.14` and requires Node `>=10.9.0 <13.0.0`. Angular 8 EOL'd in 2020; Node 12 EOL'd April 2022.
- **Why it matters:** no security patches for the dev toolchain; new contributors need an old Node via `nvm` just to build; growing complexity gap vs. the .NET 10 backend (bleeding-edge) is a striking mismatch.
- **Recommended action:** plan an Angular upgrade path (8 → at least a current LTS major) as its own tracked workstream, ideally before adding much more code to `apex-ng8`.

### 6. .NET 10 / EF Core 10 — very new, verify support maturity
The backend targets `net10.0` throughout (API, Services, Tests). This is cutting-edge rather than legacy debt, but for a "brownfield" engagement it's worth flagging: confirm the client's actual production target framework, since a demo repo built against the newest SDK may not match what's really deployed.
- **Recommended action:** verify with the client whether `net10.0` is genuinely the production target or an artifact of this demo/training repo.

### 7. No linting/formatting configuration
No ESLint, Prettier, `.editorconfig`, or `.csproj`-level analyzers detected (per `.rapidx/knowledge/guidelines.md`). Style consistency currently depends entirely on convention.
- **Recommended action:** low-cost win — add `.editorconfig` + ESLint/Prettier for the TS/JS side and `.editorconfig` + Roslyn analyzers for the C# side.

### 8. Repository-pattern interfaces with no visible implementation edges
The static import graph flags several interfaces as orphans (no imports in or out): `IUnitOfWork`, `IBrokerRepository`, `IClaimRepository`, `IDashboardRepository`, `IDocumentRepository`, `IPolicyRepository`, `IQuoteRepository`, `IRepository`, `ISubmissionRepository`, `IUserRepository` (all in `src/ApexInsurance.Data/Repositories/`).
- **Why it matters:** likely a false positive of the heuristic graph builder (DI container registration via reflection/convention isn't visible to a regex-based import scanner), but worth a human check that these interfaces are actually wired up and not dead code.
- **Recommended action:** spot-check DI registration (`Program.cs` / `Startup`) confirms each interface has a bound implementation; if any turn out to be genuinely unused, remove them.

## Low

### 9. Domain enums also flagged as orphans
`ClaimStatus`, `DocumentType`, `LineOfBusiness`, `PolicyStatus`, `ReferralDecision`, `SubmissionStatus` show as no-inbound/no-outbound in the graph — almost certainly another false positive (enums are referenced by type name, not `import`/`using` edges the heuristic scanner tracks). No action needed beyond awareness that the auto-generated graph undercounts C# enum usage.

### 10. No SECURITY.md, threat model, or documented mandates
Nothing in `.rapidx/inputs/` yet, so `mandates.md` and `security.md` in the knowledge base are effectively empty scaffolding. Not a defect, but it means the `security-reviewer` agent and the invariant catalog currently have no org-specific policy to enforce beyond generic defaults.
- **Recommended action:** if the client has real security/compliance requirements (insurance-industry data handling, PII rules for insureds/brokers), drop those docs into `.rapidx/inputs/` and re-run `node scripts/learn-codebase.js --all`.

---

## Not a risk, but worth knowing

The heuristic knowledge-graph builder (regex-based, no real parser) misfired on a few non-code strings inside its own extractor logic and picked up artifacts like `) && content.includes(` as a "top external dependency." This is a cosmetic quirk of the lightweight graph builder, not a real dependency — ignore those entries in `GRAPH_REPORT.md`.

---
*Re-scan after material changes: `node scripts/build-knowledge-graph.js` + `node scripts/learn-codebase.js --all`.*
