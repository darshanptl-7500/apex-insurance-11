# Tasks: Persist Advanced Search Criteria Server-Side

**Feature**: 001-saved-searches-profiles (Story 1 scope only)
**Spec**: [spec.md](spec.md)
**Plan**: [plan.md](plan.md)
**Generated**: 2026-08-11

---

## Phase 0 — Research & Setup

## Task: T0.0a — Confirm no EF Core Migrations convention

**Phase**: Phase 0
**Feature**: 001-saved-searches-profiles
**Spec**: specs/001-saved-searches-profiles/plan.md#technical-context
**Status**: done
**Priority**: P1
**Agent**: general
**Depends on**: none

### Description
Verified during planning — no `Migrations/` folder under `src/ApexInsurance.Data`; schema changes are hand-authored numbered SQL scripts under `database/`.

### Acceptance
N/A — research confirmed, no code change.

---

## Task: T0.0b — Confirm generic-repository convention

**Phase**: Phase 0
**Status**: done
**Priority**: P1
**Agent**: general
**Depends on**: none

### Description
Verified `IUnitOfWork` gives dedicated repos to only 8 entities; everything else uses generic `IRepository<T>`. `SavedView` will follow the generic pattern.

### Acceptance
N/A — research confirmed, no code change.

---

## Task: T0.0c — Confirm DTO/namespace convention

**Phase**: Phase 0
**Status**: done
**Priority**: P1
**Agent**: general
**Depends on**: none

### Description
Verified DTOs live physically in `src/ApexInsurance.Dto/*.cs` but declare `namespace ApexInsurance.Services.Dto`; per-module service interface/impl pairs share one namespace across projects (e.g. `ApexInsurance.Services.Pipeline`).

### Acceptance
N/A — research confirmed, no code change.

---

## Task: T0.1 — Confirm target working branch with the user

**Phase**: Phase 0
**Feature**: 001-saved-searches-profiles
**Spec**: specs/001-saved-searches-profiles/plan.md#phase-0--research--setup
**Status**: pending
**Priority**: P1 (blocking — human decision required)
**Agent**: none (requires user confirmation, not an executable agent task)
**Depends on**: none

### Description
The spec's nominal branch slug is `001-saved-searches-profiles`, but the repo's actual current branch is `feat-darshan-jira0001`. Before any code lands, confirm with the user whether this work continues on the current branch or a new one is cut. **Do not create or switch branches without explicit confirmation** — this is a durable-instruction gap, not something `/rapidx:execute-phase` should decide unilaterally.

### Acceptance
User has explicitly stated which branch to use. Recorded in `.planning/config.json` (`working_branch`) once known.

### Tech Notes
N/A — process/coordination task, no code.

### Tests
- [ ] N/A

---

## Task: T0.2 — Spot-check DI registration convention before Phase 2

**Phase**: Phase 0
**Feature**: 001-saved-searches-profiles
**Spec**: specs/001-saved-searches-profiles/plan.md#phase-0--research--setup
**Status**: pending
**Priority**: P1
**Agent**: general
**Depends on**: none

### Description
Immediately before starting Phase 2, re-check `src/ApexInsurance.Api/Program.cs:65-94` to confirm `AddScoped<IUnitOfWork, UnitOfWork>()` (line 68) and the `AddScoped<I*Service, *Service>()` block (lines 74-90) are still structured as observed during planning, so T2.5's registration lands in the right place/style.

### Acceptance
Confirmed (or corrected) understanding of `Program.cs`'s current DI block before T2.5 executes.

### Tests
- [ ] N/A (verification, not code)

---

## Phase 1 — Foundation (Data Layer)

## Task: T1.1 — Add `database/06_SavedViews.sql`

**Phase**: Phase 1
**Feature**: 001-saved-searches-profiles
**Spec**: specs/001-saved-searches-profiles/spec.md#33-data-model-changes
**Status**: pending
**Priority**: P1
**Agent**: database-reviewer
**Depends on**: none

### Description
Create `database/06_SavedViews.sql` with `CREATE TABLE dbo.SavedViews` exactly per spec §3.3 (`Id`, `UserId`, `ViewType`, `Name`, `CriteriaJson`, `IsShared`, `IsDefault`, `CreatedDate`, `LastUsedDate`, `RowVersion`, `UQ_SavedViews_User_Type_Name`, `FK_SavedViews_Users`). Guard the whole block with `IF OBJECT_ID(N'dbo.SavedViews', N'U') IS NULL BEGIN ... END`, mirroring the idempotent pattern in `database/05_WorkbenchDepth.sql:51-61` for `TaskComments`. Follow existing naming: `dbo.` prefix, `INT IDENTITY` PK, named `DF_`/`FK_`/`UQ_` constraints (see `database/01_CreateSchema.sql:32-48` for the `Users` table as the reference example).

### Acceptance
Running the script twice against a dev SQL Server instance is a no-op the second time (idempotent) and creates the table correctly the first time.

### Tech Notes
SQL Server via EF Core 10 — this script is plain T-SQL, no EF tooling involved (this repo has no `Migrations/` folder; do not run `dotnet ef migrations add`).

### Tests
- [ ] Manual: run script twice against dev DB, confirm no error and correct schema (`sp_help dbo.SavedViews`)

---

## Task: T1.2 — Add `SavedView` domain entity

**Phase**: Phase 1
**Feature**: 001-saved-searches-profiles
**Spec**: specs/001-saved-searches-profiles/spec.md#33-data-model-changes
**Status**: pending
**Priority**: P1
**Agent**: csharp-reviewer
**Depends on**: none

### Description
Add `src/ApexInsurance.Domain/Entities/SavedView.cs`, extending `BaseEntity`. Fields: `UserId (int)`, `ViewType (string)`, `Name (string)`, `CriteriaJson (string)`, `IsShared (bool)`, `IsDefault (bool)`, `CreatedDate (DateTime)`, `LastUsedDate (DateTime?)`, plus `virtual User User { get; set; }` nav property. Constructor defaults `CreatedDate = DateTime.UtcNow` — mirror the shape of `src/ApexInsurance.Domain/Entities/TaskComment.cs`.

### Acceptance
Entity compiles; shape matches spec §3.3's table columns 1:1 (minus `RowVersion`/`Id`, which `BaseEntity`/EF Core handle).

### Tech Notes
C#/.NET 10 — plain POCO, no newer C# feature needed beyond what `TaskComment.cs`/`User.cs` already use.

### Tests
- [ ] Covered indirectly by T1.5 smoke test

---

## Task: T1.3 — Map `SavedView` in `ApexInsuranceDbContext`

**Phase**: Phase 1
**Feature**: 001-saved-searches-profiles
**Spec**: specs/001-saved-searches-profiles/plan.md#architecture-decisions
**Status**: pending
**Priority**: P1
**Agent**: csharp-reviewer
**Depends on**: T1.2

### Description
In `src/ApexInsurance.Data/ApexInsuranceDbContext.cs`: add `public DbSet<SavedView> SavedViews { get; set; }` to the property block (after line 41). In `OnModelCreating`, add: `ToTable("SavedViews")`, `HasKey(x => x.Id)`, `Property(x => x.Name).IsRequired().HasMaxLength(200)`, `Property(x => x.ViewType).IsRequired().HasMaxLength(30)`, `Property(x => x.CriteriaJson).IsRequired()`, `HasIndex(x => new { x.UserId, x.ViewType, x.Name }).IsUnique()`, `HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId)` — mirror the `TaskComment` mapping block at lines 487-492.

### Acceptance
`dotnet build` succeeds; EF Core model matches `database/06_SavedViews.sql`'s shape (columns, unique index, FK).

### Tech Notes
EF Core 10, fluent mapping only (this codebase maps every entity explicitly rather than via convention/attributes).

### Tests
- [ ] Covered by T1.5 smoke test

---

## Task: T1.4 — Wire `SavedView` into `IUnitOfWork`

**Phase**: Phase 1
**Feature**: 001-saved-searches-profiles
**Spec**: specs/001-saved-searches-profiles/plan.md#architecture-decisions
**Status**: pending
**Priority**: P1
**Agent**: csharp-reviewer
**Depends on**: T1.3

### Description
Add `IRepository<SavedView> SavedViews { get; }` to `src/ApexInsurance.Data/IUnitOfWork.cs`. In `src/ApexInsurance.Data/UnitOfWork.cs`, add the backing field (`private IRepository<SavedView> _savedViews;`) and lazy getter `public IRepository<SavedView> SavedViews => _savedViews ?? (_savedViews = new Repository<SavedView>(_context));` — mirror the `Teams` property at line 58 exactly. **Do not** add a bespoke `ISavedViewRepository` — this deviates from the corrected spec §3.5.

### Acceptance
`dotnet build` succeeds; `IUnitOfWork.SavedViews` is usable from a service the same way `IUnitOfWork.Teams` is.

### Tests
- [ ] Covered by T1.5 smoke test

---

## Task: T1.5 — Data-layer smoke test

**Phase**: Phase 1
**Feature**: 001-saved-searches-profiles
**Spec**: specs/001-saved-searches-profiles/plan.md#phase-1--foundation-data-layer
**Status**: pending
**Priority**: P1
**Agent**: tdd-guide
**Depends on**: T1.4

### Description
Add a smoke test (new or existing file under `tests/ApexInsurance.Services.Tests/`) that constructs a `SavedView`, adds it via `IUnitOfWork.SavedViews.Add(...)`, and calls `SaveChanges()` against the test DB context setup already used by existing smoke tests (`SecurityAndSharedSmokeTests.cs` / `UwStructureSmokeTests.cs`) — confirms the mapping and constraints (unique index, FK) don't throw unexpectedly.

### Acceptance
Test passes; a duplicate `(UserId, ViewType, Name)` insert throws (proves the unique constraint round-trips through EF Core, not just in raw SQL).

### Tests
- [ ] Unit/smoke: insert + duplicate-insert-throws, per description above

---

## Phase 2 — Core Implementation (Service + API)

## Task: T2.1 — Add `SavedViewDto` and request DTOs

**Phase**: Phase 2
**Feature**: 001-saved-searches-profiles
**Spec**: specs/001-saved-searches-profiles/spec.md#34-api-design
**Status**: pending
**Priority**: P1
**Agent**: csharp-reviewer
**Depends on**: T1.4

### Description
Add `src/ApexInsurance.Dto/SavedViewDto.cs` — **must** declare `namespace ApexInsurance.Services.Dto` (matches every other file in this project, e.g. `WorkbenchDto.cs`, `PolicyDto.cs` — do not use a namespace matching the project/folder name). Define `SavedViewDto { Id, ViewType, Name, CriteriaJson, IsShared, IsDefault, CreatedDate, LastUsedDate }`, `SavedViewCreateRequest { ViewType, Name, CriteriaJson }`, `SavedViewUpdateRequest { Name, CriteriaJson }`.

### Acceptance
Compiles; naming/shape consistent with sibling DTO files in the same project.

### Tests
- [ ] N/A directly — exercised by T2.2/T2.7

---

## Task: T2.2 — Write `SavedViewService` tests FIRST (TDD)

**Phase**: Phase 2
**Feature**: 001-saved-searches-profiles
**Spec**: specs/001-saved-searches-profiles/spec.md#2-user-scenarios--acceptance-criteria (Story 1, Scenarios 1-4)
**Status**: pending
**Priority**: P1
**Agent**: tdd-guide
**Depends on**: T2.1

### Description
**Write these tests before `SavedViewService` exists** — this module has zero coverage today (`.planning/RISKS.md` #3), and this is the chance to not repeat that pattern. Add `tests/ApexInsurance.Services.Tests/SavedViewServiceTests.cs` covering:
- Create → `List(userId, 'AdvancedSearch')` returns it
- Create with duplicate `(UserId, ViewType, Name)` → conflict result, not a silent overwrite or unhandled exception
- Update by the owning user succeeds; update by a different `userId` is rejected (not found/forbidden, not silently allowed)
- Delete by owner succeeds; delete by non-owner is rejected
- `CriteriaJson` over 32KB is rejected (spec §4 NFR)
- Malformed (non-JSON) `CriteriaJson` is rejected

### Acceptance
All listed test cases exist and initially fail (red) before T2.4 implements the service (green).

### Tech Notes
xUnit, matching the style of existing `tests/ApexInsurance.Services.Tests/*.cs` files.

### Tests
- [ ] Unit: all 6 cases above

---

## Task: T2.3 — Add `ISavedViewService` contract

**Phase**: Phase 2
**Feature**: 001-saved-searches-profiles
**Spec**: specs/001-saved-searches-profiles/spec.md#35-component--module-design
**Status**: pending
**Priority**: P1
**Agent**: csharp-reviewer
**Depends on**: T2.2

### Description
Add `src/ApexInsurance.Services.Contracts/SavedViews/ISavedViewService.cs` — **must** declare `namespace ApexInsurance.Services.SavedViews` (matches the cross-project namespace convention used by `IPipelineService`/`PipelineService`, not a namespace tied to the `.Contracts` folder name). Methods: `List(int userId, string viewType)`, `Create(int userId, SavedViewCreateRequest request)`, `Update(int userId, int id, SavedViewUpdateRequest request)`, `Delete(int userId, int id)`, `Apply(int userId, int id)`.

### Acceptance
Compiles; signatures match what T2.2's tests call and what T2.4 will implement.

### Tests
- [ ] N/A — interface only

---

## Task: T2.4 — Implement `SavedViewService`

**Phase**: Phase 2
**Feature**: 001-saved-searches-profiles
**Spec**: specs/001-saved-searches-profiles/spec.md#34-api-design
**Status**: pending
**Priority**: P1
**Agent**: tdd-guide
**Depends on**: T2.3

### Description
Implement `src/ApexInsurance.Services/SavedViews/SavedViewService.cs` (`namespace ApexInsurance.Services.SavedViews`) to make T2.2's tests pass:
- Every read/write scoped by `userId` via `IUnitOfWork.SavedViews.Query().Where(x => x.UserId == userId && ...)` — never trust a caller-supplied owner id
- `Create`: validate `CriteriaJson` is well-formed JSON (`JsonDocument.Parse`, catch `JsonException`) and ≤ 32KB before persisting; surface a duplicate-name violation (unique index / pre-check) as a typed conflict result, not an unhandled `DbUpdateException`
- `Update`/`Delete`: `FirstOrDefault(x => x.Id == id && x.UserId == userId)` — if null, return a typed "not found or not owned" result (the controller maps this to `404`, never leaking whether the id exists for another user)
- `Apply`: bump `LastUsedDate = DateTime.UtcNow`, return the `CriteriaJson`

### Acceptance
All T2.2 tests pass (green).

### Tests
- [ ] Same 6 cases as T2.2, now passing

---

## Task: T2.5 — Register `SavedViewService` in DI

**Phase**: Phase 2
**Feature**: 001-saved-searches-profiles
**Spec**: specs/001-saved-searches-profiles/plan.md#phase-2--core-implementation-service--api
**Status**: pending
**Priority**: P1
**Agent**: general
**Depends on**: T2.4, T0.2

### Description
In `src/ApexInsurance.Api/Program.cs`, add `builder.Services.AddScoped<ISavedViewService, SavedViewService>();` alongside the existing `AddScoped<I*Service, *Service>()` block (around lines 74-90).

### Acceptance
App starts; `ISavedViewService` resolves via DI in the controller.

### Tests
- [ ] Covered by T2.7 (controller tests exercising the resolved service)

---

## Task: T2.6 — Add `SavedViewsController`

**Phase**: Phase 2
**Feature**: 001-saved-searches-profiles
**Spec**: specs/001-saved-searches-profiles/spec.md#34-api-design
**Status**: pending
**Priority**: P1
**Agent**: csharp-reviewer
**Depends on**: T2.5

### Description
Add `src/ApexInsurance.Api/Controllers/SavedViewsController.cs` — `[Route("api/saved-views")]`, `[AuthorizeRole]` (no role restriction, any authenticated user — matches `PipelineController`), extends `ApexApiControllerBase`. Endpoints, all using `CurrentUserId` (never a client-supplied user id, per NFR in spec §4):
- `GET ?viewType={type}` → `Ok(_service.List(CurrentUserId, viewType))`
- `POST` → `Ok(_service.Create(CurrentUserId, request))`, `Conflict()` on duplicate name, `BadRequest()` on oversized/malformed `CriteriaJson`
- `PUT {id}` → same error mapping; `NotFound()` if not owned/doesn't exist
- `DELETE {id}` → `NotFound()` if not owned/doesn't exist, else `204`/`Ok()`
- `POST {id}/apply` → `NotFound()` if not owned/doesn't exist, else `Ok(criteriaJson)`

This is the first controller in the codebase to return `409 Conflict` — confirmed no existing controller does today, but it's a standard `ControllerBase.Conflict()` helper, not a new dependency.

### Acceptance
Manual `curl`/Postman round-trip: create → list → apply → update → delete all behave per spec §3.4's table; a request with a different user's token cannot see/mutate the first user's records.

### Tests
- [ ] Covered by T2.7

---

## Task: T2.7 — API-level ownership/auth boundary tests

**Phase**: Phase 2
**Feature**: 001-saved-searches-profiles
**Spec**: specs/001-saved-searches-profiles/spec.md#4-non-functional-requirements
**Status**: pending
**Priority**: P1
**Agent**: security-reviewer
**Depends on**: T2.6

### Description
Add tests under `tests/ApexInsurance.Api.Tests/` proving a request authenticated as User A cannot read, update, or delete User B's saved view by guessing/iterating an `{id}` — this is the NFR security requirement from spec §4 and deserves explicit, dedicated coverage, not just inference from the service-layer tests in T2.2.

### Acceptance
Test(s) exist and pass, explicitly asserting `404` (not `403`, to avoid existence leakage) for cross-user access attempts.

### Tests
- [ ] Integration: cross-user GET/PUT/DELETE/apply all rejected

---

## Phase 3 — Frontend Integration

## Task: T3.1 — Add `savedViews` namespace to `ApiService`

**Phase**: Phase 3
**Feature**: 001-saved-searches-profiles
**Spec**: specs/001-saved-searches-profiles/spec.md#35-component--module-design
**Status**: pending
**Priority**: P1
**Agent**: general
**Depends on**: T2.6

### Description
In `web/apex-shell/app/services/api.service.js`, add a `savedViews` namespace: `list(viewType)`, `create({viewType, name, criteriaJson})`, `update(id, {name, criteriaJson})`, `remove(id)`, `apply(id)` — matching the existing `get/post/put/remove` wrapper style already used elsewhere in that file for other modules.

### Acceptance
Each method resolves against the corresponding `SavedViewsController` route; manually verified via browser devtools network tab against a running API.

### Tests
- [ ] Covered by T3.4 (e2e)

---

## Task: T3.2 — Rewire `search.controller.js` off `localStorage`

**Phase**: Phase 3
**Feature**: 001-saved-searches-profiles
**Spec**: specs/001-saved-searches-profiles/spec.md#2-user-scenarios--acceptance-criteria (Story 1, Scenarios 1-4)
**Status**: pending
**Priority**: P1
**Agent**: general
**Depends on**: T3.1

### Description
In `web/apex-shell/app/controllers/search.controller.js`:
- Remove `SAVED_KEY` (line 8) and the `localStorage` calls in `loadSaved()`/`persistSaved()` (168–178)
- `vm.savedSearches = loadSaved()` (line 88) becomes an async load via `ApiService.savedViews.list('AdvancedSearch')` on controller init, resolving into `vm.savedSearches`
- `vm.saveSearch(andRun)` (180–193): keep the `window.prompt` for the name; on a `409` response, show an inline rename/overwrite prompt (Story 1, Scenario 4) instead of the current unconditional `unshift` + `persistSaved()`
- `vm.loadSaved(s)` (195–199): call `ApiService.savedViews.apply(s.id)`, `angular.copy` the returned `criteriaJson` into `vm.criteria`, keep `vm.mode = 'policy'` and `vm.search()` unchanged
- `vm.deleteSaved(idx)` (201–204): call `ApiService.savedViews.remove(s.id)`, splice from `vm.savedSearches` only on success

### Acceptance
Story 1's 4 acceptance scenarios pass manually: cross-device save/load, load-restores-and-searches, delete-removes-everywhere, duplicate-name is caught (not silently duplicated).

### Tech Notes
AngularJS 1.6.9 only — no Angular 8/TypeScript in this file.

### Tests
- [ ] Covered by T3.4 (e2e)

---

## Task: T3.3 — Confirm `search.html` bindings need no changes

**Phase**: Phase 3
**Feature**: 001-saved-searches-profiles
**Spec**: specs/001-saved-searches-profiles/spec.md#35-component--module-design
**Status**: pending
**Priority**: P1
**Agent**: general
**Depends on**: T3.2

### Description
Confirm during implementation that `web/apex-shell/app/views/search.html`'s existing bindings — Save/Save-and-Search buttons (lines 67–69) and the Saved Searches table (135–147) — still work unchanged now that `vm.savedSearches` is populated asynchronously rather than synchronously from `localStorage`. No structural markup change is expected; this is a verification task, not a rewrite.

### Acceptance
Manual check: Saved Searches tab renders correctly on first load (handles the async-empty-then-populated transition without a flash of incorrect empty-state, or an acceptable brief loading state).

### Tests
- [ ] Manual/visual check; folded into T3.4's e2e assertions where feasible

---

## Task: T3.4 — Extend Playwright coverage for save → reload → apply

**Phase**: Phase 3
**Feature**: 001-saved-searches-profiles
**Spec**: specs/001-saved-searches-profiles/spec.md#2-user-scenarios--acceptance-criteria (Story 1 Independent Test)
**Status**: pending
**Priority**: P1
**Agent**: e2e-runner
**Depends on**: T3.3

### Description
Extend `tests/e2e/specs/search.spec.js` — which today only asserts page-load/no-crash (per spec §4 NFR row) — with a save → reload-as-same-session → apply flow, and, if `tests/e2e/fixtures.js` supports multiple logged-in contexts, a cross-session visibility check mirroring Story 1's own Independent Test (save in one browser context, confirm visible in another).

### Acceptance
New Playwright test(s) pass; existing `search.spec.js` assertions still pass (no regression).

### Tests
- [ ] E2E: save → reload → apply (same session)
- [ ] E2E (if fixtures support it): save in session A, visible in session B

---

## Phase 4 — Review & Ship Prep

## Task: T4.1 — Security review pass

**Phase**: Phase 4
**Feature**: 001-saved-searches-profiles
**Spec**: specs/001-saved-searches-profiles/spec.md#4-non-functional-requirements
**Status**: pending
**Priority**: P1
**Agent**: security-reviewer
**Depends on**: T3.4, T2.7

### Description
Run the `security-reviewer` agent over all new/changed files, focused on: IDOR risk on `SavedViewsController`'s `{id}` routes, `CriteriaJson` injection/size handling, and confirming `CurrentUserId` (not a client-supplied value) gates every mutating call.

### Acceptance
No open findings, or findings triaged and either fixed or explicitly accepted with rationale.

### Tests
- [ ] N/A — review gate

---

## Task: T4.2 — Code review pass

**Phase**: Phase 4
**Feature**: 001-saved-searches-profiles
**Spec**: specs/001-saved-searches-profiles/plan.md#phase-4--review--ship-prep
**Status**: pending
**Priority**: P1
**Agent**: code-reviewer
**Depends on**: T4.1

### Description
Run `csharp-reviewer` and `code-reviewer` agents on all new/changed backend and frontend files from Phases 1–3.

### Acceptance
No open findings, or findings triaged and either fixed or explicitly accepted with rationale.

### Tests
- [ ] N/A — review gate

---

## Task: T4.3 — Confirm no new/touched secrets

**Phase**: Phase 4
**Feature**: 001-saved-searches-profiles
**Spec**: .planning/RISKS.md#1
**Status**: pending
**Priority**: P1
**Agent**: security-reviewer
**Depends on**: T4.2

### Description
Confirm `src/ApexInsurance.Api/appsettings.json` (already flagged in `.planning/RISKS.md` #1 for its existing committed credentials) is untouched by this feature, and no new hardcoded secrets were introduced anywhere in Phases 1–3.

### Acceptance
Diff review confirms `appsettings.json` unchanged; secret-scanner hook clean.

### Tests
- [ ] N/A — review gate

---

## Task: T4.4 — Update spec history and docs

**Phase**: Phase 4
**Feature**: 001-saved-searches-profiles
**Spec**: specs/001-saved-searches-profiles/spec.md#7-spec-history
**Status**: pending
**Priority**: P1
**Agent**: doc-updater
**Depends on**: T4.3

### Description
Update `specs/001-saved-searches-profiles/spec.md` §7 history to record Story 1's implementation, and mark its acceptance scenarios as implemented/verified once T4.5 confirms tests pass.

### Acceptance
Spec history entry added; acceptance scenario checkboxes (if tracked) updated.

### Tests
- [ ] N/A — documentation

---

## Task: T4.5 — Full regression run

**Phase**: Phase 4
**Feature**: 001-saved-searches-profiles
**Spec**: specs/001-saved-searches-profiles/plan.md#definition-of-done
**Status**: pending
**Priority**: P1
**Agent**: build-error-resolver
**Depends on**: T4.4

### Description
Run `dotnet test` (full solution) and `npx playwright test` (full e2e suite) — confirm no regressions anywhere, not just in the new tests added during this feature.

### Acceptance
Both suites green.

### Tests
- [ ] Full `dotnet test` run
- [ ] Full `npx playwright test` run

---

## Open Item Carried From Plan (not a task — needs a decision)

**Risk #5 (spec §6)**: existing `localStorage` saved searches become invisible once this ships, unless a one-time client-side import is added. The plan (§"Risk Mitigations") proposes a non-destructive import in T3.2 but this is **not committed** — confirm with the user/product before Phase 3 starts whether that import is in scope for this pass, or whether the loss is acceptable and should be communicated instead. If approved, it becomes an additional subtask of T3.2; if not, note the decision in spec §6's Open Questions table (row 5) and proceed without it.
