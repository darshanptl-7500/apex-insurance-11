# Implementation Plan: Persist Advanced Search Criteria Server-Side

**Branch**: `001-saved-searches-profiles` (spec's nominal slug — actual work will land on the current feature branch, `feat-darshan-jira0001`, unless told otherwise)
**Date**: 2026-08-11
**Spec**: `specs/001-saved-searches-profiles/spec.md`
**Scope**: **Story 1 only** — "Persist Advanced Search criteria server-side." Stories 2 (Pipeline profiles) and 3 (Day File views) are explicitly deferred; the shared `SavedViews` table/module is designed to support them later without a breaking schema change (see spec §3.2), but no Pipeline/Day File frontend wiring is planned here.
**Status**: Ready for execution

---

## Technical Context

**Language/Runtime**: C# on .NET 10 (`net10.0`)
**Framework**: ASP.NET Core (.NET 10), EF Core 10, SQL Server
**Frontend**: AngularJS 1.6.9 (`web/apex-shell`) — this story stays entirely inside the legacy shell; no Angular 8 island work
**Database**: SQL Server, schema changes via hand-authored numbered scripts under `database/` (no EF Core `Migrations/` folder exists in this repo — confirmed)
**Testing**: xUnit (`tests/ApexInsurance.Services.Tests`, `tests/ApexInsurance.Api.Tests`) + Playwright (`tests/e2e/specs`)
**Version constraint**: Use only C# 13/.NET 10 and AngularJS 1.6.9 APIs already in use elsewhere in this repo. Do not introduce Angular 8/TypeScript into `apex-shell`, and do not use EF Core Migrations tooling — follow the existing raw-SQL-script convention.

## Architecture Decisions

Decisions below follow directly from spec §3.2–§3.5 (already verified against live code during spec tightening) plus additional convention checks done during planning:

1. **New `SavedViews` module**, not an extension of `PipelineService`/`AuthService`/etc. — matches spec's rationale (saved searches and saved pipeline profiles are structurally identical: user + name + typed criteria blob; no `SearchService` exists today to extend).
2. **Generic repository, not a bespoke one.** `src/ApexInsurance.Data/IUnitOfWork.cs` gives dedicated repository interfaces only to `Submissions, Policies, Quotes, Claims, Documents, Brokers, Users, Dashboard` (8 entities); every other entity — `Teams`, `Insureds`, `WorkflowTasks`, `TaskComments`, `AuditLogs`, etc. — rides the generic `IRepository<T>` (`src/ApexInsurance.Data/Repositories/IRepository.cs`), instantiated lazily in `src/ApexInsurance.Data/UnitOfWork.cs` (pattern: `public IRepository<Team> Teams => _teams ?? (_teams = new Repository<Team>(_context));`, line 58). `SavedView` follows this majority pattern.
3. **Namespace convention confirmed**: DTOs physically live under `src/ApexInsurance.Dto/*.cs` but all declare `namespace ApexInsurance.Services.Dto` (verified in `WorkbenchDto.cs`, `PolicyDto.cs`, `AdminDto.cs`) — not a namespace matching the project name. Per-module service interface/implementation pairs share one namespace across both projects regardless of folder (e.g. `IPipelineService.cs` under `ApexInsurance.Services.Contracts/Pipeline/` and `PipelineService.cs` under `ApexInsurance.Services/Pipeline/` both declare `namespace ApexInsurance.Services.Pipeline`). New files follow this exactly: `SavedViewDto.cs` → `namespace ApexInsurance.Services.Dto`; `ISavedViewService.cs` / `SavedViewService.cs` → `namespace ApexInsurance.Services.SavedViews`.
4. **Schema delivery**: new file `database/06_SavedViews.sql`, idempotent (`IF OBJECT_ID(...) IS NULL BEGIN ... END`), matching the guard pattern already used in `database/05_WorkbenchDepth.sql:51-61` for `TaskComments`.
5. **API surface trimmed to Story 1's needs.** Spec §3.4 defines 6 endpoints for the full 3-story spec, including `POST /api/saved-views/{id}/default` (explicitly "Pipeline/Day File only" per the spec's own table) and `isShared` (blocked on Open Question #1). This plan builds only: `GET /api/saved-views?viewType=AdvancedSearch`, `POST`, `PUT /{id}`, `DELETE /{id}`, `POST /{id}/apply`. The `SavedView` entity and table still include `IsShared`/`IsDefault` columns (per spec §3.3) so Story 2/3 don't require a schema change later, but no code path sets or reads them in this plan — they default to `0`/`false` and stay dormant.
6. **Auth**: `[AuthorizeRole]` with no role list (any authenticated user) — matches `PipelineController`'s pattern; ownership enforced via `CurrentUserId` (`ApexApiControllerBase.cs:16`), never a client-supplied user id.
7. **Duplicate-name handling is new behavior** (spec Story 1, Scenario 4) — enforced by the `UQ_SavedViews_User_Type_Name` unique constraint server-side; the API returns `409 Conflict` on violation (first use of `Conflict()` in this codebase — verified no existing controller returns 409 today, but it's a standard `ControllerBase` helper, not a new dependency).

## Implementation Phases

### Phase 0 — Research & Setup

Already substantially complete via the spec-tightening pass (two independent verification rounds — see spec §7 history). Remaining setup:

- [x] Verify no EF Core Migrations convention exists (confirmed — raw SQL scripts only)
- [x] Verify repository convention (generic `IRepository<T>` vs. bespoke — confirmed generic)
- [x] Verify DTO/namespace convention (confirmed: physical path ≠ namespace)
- [ ] T0.1: Confirm target working branch with the user before starting (`feat-darshan-jira0001` vs. cutting a new `001-saved-searches-profiles` branch) — **do not create/switch branches without confirmation**
- [ ] T0.2: Spot-check DI registration convention in `src/ApexInsurance.Api/Program.cs:65-94` immediately before Phase 2 (confirm `AddScoped<IUnitOfWork, UnitOfWork>()` at line 68 is still the pattern; add `AddScoped<ISavedViewService, SavedViewService>()` alongside the other `AddScoped<I*Service, *Service>()` lines)

### Phase 1 — Foundation (Data layer)

**Goal**: `SavedView` persists to SQL Server and is reachable through `IUnitOfWork`, with no application code yet.
**Tests first**: none needed at this layer beyond a smoke test that the table/mapping round-trips (T1.5) — there's no business logic here to unit-test ahead of writing it.

Tasks:
- [ ] T1.1: Add `database/06_SavedViews.sql` — `CREATE TABLE dbo.SavedViews` per spec §3.3, guarded with `IF OBJECT_ID(N'dbo.SavedViews', N'U') IS NULL BEGIN ... END` (mirror `database/05_WorkbenchDepth.sql:51-61`)
- [ ] T1.2: Add `src/ApexInsurance.Domain/Entities/SavedView.cs` — extends `BaseEntity`; fields `UserId (int)`, `ViewType (string)`, `Name (string)`, `CriteriaJson (string)`, `IsShared (bool)`, `IsDefault (bool)`, `CreatedDate (DateTime)`, `LastUsedDate (DateTime?)`; `virtual User User { get; set; }` nav property; constructor defaults `CreatedDate = DateTime.UtcNow` (mirror `TaskComment.cs` shape)
- [ ] T1.3: Add mapping to `src/ApexInsurance.Data/ApexInsuranceDbContext.cs` — new `DbSet<SavedView> SavedViews { get; set; }` in the property block (after line 41), plus `OnModelCreating` block: `ToTable("SavedViews")`, `HasKey`, `Property(x => x.Name).IsRequired().HasMaxLength(200)`, `Property(x => x.ViewType).IsRequired().HasMaxLength(30)`, `Property(x => x.CriteriaJson).IsRequired()`, `HasIndex(x => new { x.UserId, x.ViewType, x.Name }).IsUnique()`, `HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId)` (mirror the `TaskComment` block at lines 487-492)
- [ ] T1.4: Wire into `IUnitOfWork`/`UnitOfWork` — add `IRepository<SavedView> SavedViews { get; }` to `src/ApexInsurance.Data/IUnitOfWork.cs`; add the backing field + lazy getter to `src/ApexInsurance.Data/UnitOfWork.cs` (mirror the `Teams` property, line 58)
- [ ] T1.5: Smoke test in `tests/ApexInsurance.Services.Tests/` (new or existing smoke-test file) — construct a `SavedView`, confirm the mapping/constraints don't throw on `SaveChanges()` against the test context setup already used by existing smoke tests

Verification: `dotnet build` succeeds; running `database/06_SavedViews.sql` against a dev SQL Server instance creates the table without error; existing smoke tests still pass.

### Phase 2 — Core Implementation (Service + API)

**Goal**: Story 1's acceptance scenarios 1–4 are satisfiable end-to-end via the API (frontend not yet wired).
**Tests first**: write the xUnit tests below against the service interface before implementing `SavedViewService` — this module has zero existing coverage today (per `.planning/RISKS.md` #3), so this is a chance to not repeat the thin-coverage pattern.

Tasks:
- [ ] T2.1: Add `src/ApexInsurance.Dto/SavedViewDto.cs` (`namespace ApexInsurance.Services.Dto`) — `SavedViewDto { Id, ViewType, Name, CriteriaJson, IsShared, IsDefault, CreatedDate, LastUsedDate }` and a `SavedViewCreateRequest { ViewType, Name, CriteriaJson }` / `SavedViewUpdateRequest { Name, CriteriaJson }`
- [ ] T2.2 *(test-first)*: Add `tests/ApexInsurance.Services.Tests/SavedViewServiceTests.cs` covering: create → list returns it scoped to `viewType`; create with duplicate `(UserId, ViewType, Name)` throws/returns a conflict result; update by owner succeeds; update by non-owner is rejected; delete by non-owner is rejected; `CriteriaJson` over the size cap (see NFR, spec §4 — 32KB) is rejected; malformed (non-JSON) `CriteriaJson` is rejected
- [ ] T2.3: Add `src/ApexInsurance.Services.Contracts/SavedViews/ISavedViewService.cs` (`namespace ApexInsurance.Services.SavedViews`) — `List(int userId, string viewType)`, `Create(int userId, SavedViewCreateRequest)`, `Update(int userId, int id, SavedViewUpdateRequest)`, `Delete(int userId, int id)`, `Apply(int userId, int id)` (bumps `LastUsedDate`, returns the `CriteriaJson`)
- [ ] T2.4: Implement `src/ApexInsurance.Services/SavedViews/SavedViewService.cs` — enforce ownership (`Query().FirstOrDefault(x => x.Id == id && x.UserId == userId)`, never trust a passed-in owner), enforce the 32KB `CriteriaJson` cap and `JsonDocument.Parse` validation before persisting, surface duplicate-name violations as a typed result the controller maps to `409`
- [ ] T2.5: Register `AddScoped<ISavedViewService, SavedViewService>()` in `src/ApexInsurance.Api/Program.cs` alongside the existing `AddScoped<I*Service, *Service>()` block (lines 74-90)
- [ ] T2.6: Add `src/ApexInsurance.Api/Controllers/SavedViewsController.cs` — `[Route("api/saved-views")]`, `[AuthorizeRole]`, extends `ApexApiControllerBase`; `GET ?viewType=`, `POST`, `PUT {id}`, `DELETE {id}`, `POST {id}/apply`; `NotFound()` when the record doesn't exist or isn't owned by `CurrentUserId` (don't leak existence of other users' records via a different status code), `Conflict()` on duplicate name, `BadRequest()` on oversized/malformed `CriteriaJson`
- [ ] T2.7: Add `tests/ApexInsurance.Api.Tests/` coverage for the controller's auth/ownership boundary (a request with another user's `CurrentUserId` context cannot see/mutate the first user's saved view) — this is the NFR security requirement from spec §4 and deserves its own explicit test, not just service-layer coverage

Verification: `dotnet test` passes for all of Phase 2's new tests; manual `curl`/Postman round-trip of create → list → apply → update → delete against a running API confirms the contract.

### Phase 3 — Frontend Integration

**Goal**: Story 1's UI (Policy Search's Save / Save and Search / Saved Searches tab) reads and writes through the new API instead of `localStorage`, with no visible behavior change except cross-device persistence and the new duplicate-name prompt.
**Tests first**: extend the existing Playwright spec's assertions before changing the controller, per `tdd-workflow`/`e2e-testing` — the existing `tests/e2e/specs/search.spec.js` only checks page-load/no-crash today (see spec §4 NFR row), so this is also new coverage, not a rewrite of existing assertions.

Tasks:
- [ ] T3.1: Add a `savedViews` namespace to `web/apex-shell/app/services/api.service.js` — `list(viewType)`, `create({viewType, name, criteriaJson})`, `update(id, {name, criteriaJson})`, `remove(id)`, `apply(id)` — matching the existing `get/post/put/remove` wrapper style already in that file
- [ ] T3.2: In `web/apex-shell/app/controllers/search.controller.js`:
  - Remove `SAVED_KEY` (line 8) and `localStorage` calls in `loadSaved()`/`persistSaved()` (168–178)
  - `vm.savedSearches = loadSaved()` (line 88) becomes an async load via `ApiService.savedViews.list('AdvancedSearch')` on controller init (resolve into `vm.savedSearches`)
  - `vm.saveSearch(andRun)` (180–193): keep the `window.prompt` for the name, but on `POST` failure with `409` show an inline rename/overwrite prompt (Story 1 Scenario 4) instead of the current unconditional `unshift` + `persistSaved()`
  - `vm.loadSaved(s)` (195–199): call `ApiService.savedViews.apply(s.id)` to get `criteriaJson`, `angular.copy` it into `vm.criteria`, keep `vm.mode = 'policy'` and `vm.search()` as-is
  - `vm.deleteSaved(idx)` (201–204): call `ApiService.savedViews.remove(s.id)`, then splice from `vm.savedSearches` on success
- [ ] T3.3: No changes expected to `web/apex-shell/app/views/search.html` — confirm during implementation that the existing bindings (Save/Save-and-Search at lines 67–69, Saved Searches table at 135–147) still work unchanged against the new async-backed `vm.savedSearches`
- [ ] T3.4 *(test-first per above)*: extend `tests/e2e/specs/search.spec.js` with a save → reload-as-same-session → apply flow, and (if the fixtures support multiple logged-in contexts) a cross-session visibility check per the spec's own Independent Test for Story 1

Verification: `npx playwright test search.spec.js` passes; manual check in two different browser profiles (per spec's Independent Test) confirms a saved search appears on both.

### Phase 4 — Review & Ship Prep

- [ ] T4.1: Run `security-reviewer` agent — focus on ownership-bypass (IDOR on `{id}` routes) and `CriteriaJson` injection/size handling, per spec §4 NFR row
- [ ] T4.2: Run `csharp-reviewer` and `code-reviewer` agents on all new/changed files
- [ ] T4.3: Confirm no changes to `src/ApexInsurance.Api/appsettings.json` or any other credential-bearing file (per `.planning/RISKS.md` #1 — this feature must not add to the existing secrets problem, and should not touch that file at all)
- [ ] T4.4: Update spec §7 history and mark Story 1 acceptance scenarios as implemented/verified
- [ ] T4.5: `dotnet test` + `npx playwright test` full run, no regressions

## Dependency Map

```
T1.1 (SQL script) ─┐
T1.2 (entity)       ├─→ T1.3 (DbContext mapping) → T1.4 (IUnitOfWork wiring) → T1.5 (smoke test)
                    │                                                              │
                    ▼                                                              ▼
T2.1 (DTOs) → T2.2 (tests, written first) → T2.3 (contract) → T2.4 (service impl) → T2.5 (DI) → T2.6 (controller) → T2.7 (api tests)
                                                                                                        │
                                                                                                        ▼
T3.1 (api.service.js) → T3.2 (search.controller.js) → T3.3 (view check) → T3.4 (e2e test)
                                                                                                        │
                                                                                                        ▼
                                                                                        T4.1 → T4.2 → T4.3 → T4.4 → T4.5
```

## Risk Mitigations

Mapped from spec §6 (Open Questions & Risks) where they bear on Story 1 specifically:

| Spec Risk | Relevance to this plan | Mitigation |
|---|---|---|
| #1 Cross-user sharing (`IsShared`) scope unresolved | Story 1 doesn't need sharing | Column exists in schema (dormant), no code path uses it — no rework needed if Product later says yes/no |
| #4 Cap on saved searches per user? | Unbounded today = same as current `localStorage` behavior (already unbounded) | Not blocking Story 1; note as a fast-follow if Product wants a cap later — no schema impact either way |
| #5 Migration of existing `localStorage` saved searches | Real UX gap: shipping this feature makes existing local saves invisible unless addressed | **Recommend addressing before/at ship, not deferring silently**: T3.2 should include a one-time client-side check — if `localStorage['apex_bud_saved_searches']` is non-empty and the user's server-side list is empty, offer to import them via the new `create` calls, then leave the local copy alone (non-destructive). Flagging this as a planning gap the spec left open — needs a go/no-go decision before Phase 3 ships. |
| New: `CriteriaJson` size/validation (spec §4 NFR) | Untrusted client input persisted server-side | T2.4's 32KB cap + JSON-parse validation before `SaveChanges()`, tested in T2.2 |
| New: IDOR on `{id}` routes | Any per-user resource with an integer id is a guessable-id risk | `CurrentUserId`-scoped queries only (T2.4), explicit test in T2.7, `security-reviewer` pass in T4.1 |

**Unresolved planning gap surfaced above**: risk #5's mitigation is a recommendation, not something the spec committed to — confirm with the user/product before Phase 3 whether the one-time local-storage import is in scope for this pass, or whether existing saved searches are acceptably lost.

## Definition of Done

- [ ] All 4 acceptance scenarios in spec Story 1 pass manually and (where feasible) via Playwright
- [ ] `SavedViewService` has xUnit coverage for create/list/update/delete/apply, ownership enforcement, duplicate-name conflict, and `CriteriaJson` validation (T2.2) — new coverage, not a regression check, since this module has none today
- [ ] `dotnet test` and `npx playwright test` both green, no regressions in existing suites
- [ ] `security-reviewer` pass clean on IDOR/ownership and input-validation concerns
- [ ] No new hardcoded secrets; `appsettings.json` untouched
- [ ] Decision made (not silently defaulted) on the risk #5 local-storage migration question
- [ ] Spec §7 history updated to reflect implementation
