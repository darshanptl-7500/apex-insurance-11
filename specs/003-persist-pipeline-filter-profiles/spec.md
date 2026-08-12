# Feature Specification: Persist Pipeline Filter Profiles Server-Side

**Branch**: `003-persist-pipeline-filter-profiles`
**Created**: 2026-08-12
**Status**: Implemented (Option A) — pending live UAT (see §8)
**Author**: RapidX Spec-Driven Development
**Stack**: AngularJS 1.6.9 (UI, unchanged) · ASP.NET Core .NET 10 · EF Core 10 · SQL Server
**Ticket**: JIRA-0002
**Related**: `specs/001-saved-searches-profiles/spec.md` (epic — Story 2) · `specs/002-persist-advanced-search-criteria/spec.md` (JIRA-0001, shipped — reference implementation for this ticket's backend, already in `main` as of `f21ff25` / PR #2)

---

## 1. Problem Statement

Pipeline toolbar filters (Business Areas, Expiring Live Renewals, Show Non Renewable, column visibility, page size — FR-02.9) are saved only to browser `localStorage` today (`PROFILE_KEY = 'apex_pipeline_profile'` in `web/apex-shell/app/controllers/pipeline.controller.js`, `loadProfile()`/`vm.saveProfile()`). The UI even says so directly: `pipeline.html:94` shows *"Filter profile saved locally."* after clicking **Save Profile**. Same underlying gap as Advanced Search (JIRA-0001): no cross-device sync, lost on cache clear. JIRA-0001 already built the generic, `ViewType`-agnostic backend (`dbo.SavedViews`, `SavedViewsController`, `ISavedViewService`, `ApiService.savedViews` in `web/apex-shell/app/services/api.service.js`) intended to cover this case too — this ticket wires Pipeline into that existing infrastructure. **No new backend module is expected; this is primarily a frontend change**, unless Scope Decision A below is resolved toward the fuller option.

## 2. Scope Decision Required Before Implementation

**This is not a like-for-like migration the way JIRA-0001 was**, and must not be treated as one by default. Advanced Search already had a name-prompt + list + delete UI (`Saved Searches` tab) before JIRA-0001 — that ticket only swapped the storage backing. Pipeline's current UI has **none of that**: one anonymous profile, one **Save Profile** button (`pipeline.html:73`), no name, no list, no selector, no delete. Verified directly in code — `pipeline.controller.js` has exactly one `PROFILE_KEY`, `loadProfile()` always loads that single blob, `vm.saveProfile()` always overwrites it.

The epic spec's Story 2 (drafted before this code-level check) assumed a profile *selector* and a *default* profile concept. Neither exists today, and the already-shipped backend (`ISavedViewService`, confirmed by reading `src/ApexInsurance.Services.Contracts/SavedViews/ISavedViewService.cs`) has **no way to set `IsDefault` via the API at all** — the column exists in `dbo.SavedViews` and is read back in `SavedViewDto`, but `Create`/`Update` never accept or set it. "Default profile pre-applied on login" is not just missing UI — it's missing backend support too.

| Option | Scope | New UI work | New backend work |
|---|---|---|---|
| **A — Minimal (recommended default for this ticket)** | Migrate the existing single anonymous profile to `dbo.SavedViews` (`ViewType='PipelineProfile'`, fixed `Name` e.g. `"default"`), same UX as today — one Save Profile button, no name prompt, no list | None — same as today | None |
| **B — Full epic vision** | Multiple named, selectable profiles + a default-profile concept that auto-applies on login | Name prompt, profile list/selector, delete control (new — Pipeline has never had this) | New `IsDefault`-set endpoint/logic in `ISavedViewService`/`SavedViewsController` |

**This spec is written for Option A.** If Option B is actually what's wanted for JIRA-0002, this spec needs a rewrite before planning — Option B is a materially larger ticket, closer in size to JIRA-0001, not a quick follow-on. Confirm before proceeding (see Open Question #1).

## 3. User Scenarios & Acceptance Criteria (Option A scope)

### Story — Persist the Pipeline filter profile server-side (Priority: P1)

An underwriter configures Pipeline toolbar filters and column visibility, clicks **Save Profile** exactly as they do today, and that profile is now available from any device/browser instead of only the one it was saved on.

**Why P1**: Same cross-device gap as JIRA-0001, on the highest-traffic daily screen (`UI-PIPE` §1.1).

**Independent Test**: Save a profile with non-default filters in Browser A, open Browser B logged in as the same user, load Pipeline, confirm the same filters/columns apply without any manual step.

**Acceptance Scenarios**:
1. **Given** an underwriter has configured Pipeline filters and column visibility, **When** they click **Save Profile** (`pipeline.html:73`), **Then** the current `{filters, columnVisibility, pageSize}` blob is persisted server-side via `ApiService.savedViews.create('PipelineProfile', 'default', criteriaJson)` (or `.update(...)` if one already exists for this user — see Scenario 4), replacing the `localStorage.setItem(PROFILE_KEY, ...)` call.
2. **Given** a server-side Pipeline profile exists for a user, **When** that user opens Pipeline (`loadProfile()` at controller init, `pipeline.controller.js:571`) from any browser/device, **Then** the saved filters/columns/page size are applied — replacing the current `localStorage.getItem(PROFILE_KEY)` read.
3. **Given** no server-side profile exists yet for a user (first run after this ships), **When** they open Pipeline, **Then** system defaults apply, exactly as today when `PROFILE_KEY` is absent.
4. **Given** a user already has a saved profile and clicks **Save Profile** again after changing filters, **When** the save runs, **Then** the existing `ViewType='PipelineProfile'` record for that user is updated in place (via `ApiService.savedViews.update`), not duplicated — there is exactly one Pipeline profile per user in this scope, so the client must look up any existing one first (`ApiService.savedViews.list('PipelineProfile')`) rather than blindly calling `create`.
5. **Given** the UI copy at `pipeline.html:94` currently reads *"Filter profile saved locally,"* **When** this ships, **Then** that copy is updated to no longer say "locally" (e.g. *"Filter profile saved."*) since it becomes false otherwise.

**Explicitly out of scope for this ticket** (would be Option B): naming a profile, saving more than one profile per user, a profile selector/switcher UI, deleting a saved profile, and any "default profile" / auto-apply-on-login concept beyond "the one profile you have IS what loads."

## 4. Technical Design

### 4.1 Tech Stack Context

Same as JIRA-0001 — AngularJS 1.6.9 `apex-shell` (no framework change), ASP.NET Core .NET 10 / EF Core 10 backend (no schema or API change needed for Option A — reuses `dbo.SavedViews` / `SavedViewsController` as-is).

### 4.2 Architecture Fit

No new backend module. `ISavedViewService.List/Create/Update/Delete/Apply` (`src/ApexInsurance.Services.Contracts/SavedViews/ISavedViewService.cs`) already handles arbitrary `viewType` strings; `'PipelineProfile'` is simply a new value passed through, exactly as `'AdvancedSearch'` is used today. The `UQ_SavedViews_User_Type_Name` constraint (`database/06_SavedViews.sql`) already guarantees at most one row per `(UserId, ViewType, Name)` — using a fixed `Name` (e.g. `"default"`) for the Pipeline profile is what keeps this to "exactly one profile per user" without needing a new constraint.

### 4.3 Data Model Changes

None. `dbo.SavedViews` already supports this via `ViewType='PipelineProfile'`.

### 4.4 API Design

None new. Reuses:
- `GET /api/saved-views?viewType=PipelineProfile`
- `POST /api/saved-views` `{viewType: 'PipelineProfile', name: 'default', criteriaJson}`
- `PUT /api/saved-views/{id}` `{name: 'default', criteriaJson}`

### 4.5 Component / Module Design

**Frontend only** (edit existing files, no new files needed):
- `web/apex-shell/app/controllers/pipeline.controller.js`:
  - Replace `loadProfile()` (lines ~331–345): call `ApiService.savedViews.list('PipelineProfile')`, take the single result if present, `JSON.parse` its `criteriaJson`, apply exactly as the current `localStorage`-parsed object is applied today (same `angular.extend(vm.filters, ...)` / `columnVisibility` / `pageSize` logic — do not change that logic, only its source).
  - Replace `vm.saveProfile()` (lines ~349–354): look up the existing `'PipelineProfile'` view (from the same list call, cached from init, or a fresh list call), then `create` or `update` accordingly per Scenario 4. Keep setting `vm.profileSaved = true` for the existing confirmation banner.
  - Remove the now-unused `PROFILE_KEY` constant and `$window.localStorage` calls once migrated.
- `web/apex-shell/app/views/pipeline.html:94` — update the "saved locally" copy per Scenario 5.
- No changes to `web/apex-shell/app/services/api.service.js` — `service.savedViews` already exists and needs nothing new for Option A.

**One-time local-data handling**: mirror the pattern already shipped for Advanced Search in `search.controller.js` (`LEGACY_SAVED_KEY` one-time import, confirmed present at `search.controller.js:192-204`) — on first load, if `localStorage['apex_pipeline_profile']` exists and no server-side `'PipelineProfile'` record exists yet for the user, import it once, then clear the local key. Follow that existing function's shape rather than inventing a new pattern.

## 5. Non-Functional Requirements

| Requirement | Target | Measurement |
|------------|--------|-------------|
| Performance | `GET /api/saved-views?viewType=PipelineProfile` p95 < 200ms | Already covered by JIRA-0001's endpoint; no new load expected (at most 1 row per user for this `viewType`) |
| Security | A user's Pipeline profile is only readable/writable by that user — already enforced by `CurrentUserId` scoping in `SavedViewsController`/`SavedViewService` (verified, no change needed) | Existing xUnit coverage from JIRA-0001, if any — confirm it isn't `viewType`-specific and already generic |
| Test Coverage | Extend `tests/e2e/specs/pipeline-and-risk.spec.js` (or add a new spec) covering: save profile → reload as same user → filters/columns restored; and first-run-with-no-profile → system defaults apply | `npx playwright test` |

## 6. Constitution Check

- [x] No new hardcoded secrets, no schema change, no new architectural pattern — reuses JIRA-0001's module as designed.
- [x] Per-user isolation already enforced server-side (inherited from JIRA-0001, not re-implemented).
- [ ] TDD: acceptance scenarios above → Playwright test cases before implementation — not yet done.
- [ ] Scope Decision A vs. B (§2) must be confirmed before planning starts — this is the primary gate for this ticket, more so than for JIRA-0001 which had no such ambiguity.

## 7. Open Questions & Risks

| # | Question / Risk | Owner | Status |
|---|----------------|-------|--------|
| 1 | **Blocking**: Confirm Option A (minimal, same UX as today) vs. Option B (named multi-profile + default, matching the epic's original Story 2 draft) before planning. | Product / Eng lead | Open — blocks planning |
| 2 | If Option A ships now, is Option B (naming, multiple profiles, delete, default) expected as a near-term follow-up ticket, or deferred indefinitely? Affects whether to use a fixed `Name='default'` (cheap now, needs a migration later if Option B ships) vs. designing the fixed-name convention to be forward-compatible. | Product | Open |
| 3 | Same local-data question as JIRA-0001 Open Question #3, mirrored here: is a one-time silent import of the existing `apex_pipeline_profile` `localStorage` blob acceptable, or should the user be notified? | Product | Open |

## 8. Spec History

| Date | Change | Author |
|------|--------|--------|
| 2026-08-12 | Initial draft, scoped to JIRA-0002 as the ticket-level slice of the `001-saved-searches-profiles` epic's Story 2 — narrowed to Option A after discovering the epic draft assumed profile-selector/default-profile UI that doesn't exist in `pipeline.controller.js` today | RapidX SDD |
| 2026-08-12 | Option A confirmed with user (Open Question #1 resolved). Planned and tasked (`plan.md`, `tasks.md`). Implemented across 4 phases: `pipeline.controller.js`'s `loadProfile()`/`vm.saveProfile()` rewired from `localStorage` to `ApiService.savedViews('PipelineProfile')` (commits `9de4f07`, `5ed3c51`), `pipeline.html:94` copy fixed (`a30be85`), one-time silent legacy-import added per Architecture Decision 4 (`2d42401`), Playwright coverage `TC-PIPE-07`–`12` added (`c557817` + follow-up). Security review clean (no backend changes, existing `CurrentUserId` scoping and server-side `CriteriaJson` validation from JIRA-0001 unweakened). Code review found and fixed 3 issues: `vm.saveProfile()` failure was wrongly overloading `vm.error` (also gates grid visibility) — split into a dedicated `vm.profileError`; added `vm.profileLoading` to guard the Save Profile button against a pre-load-race that could 409 (`34fb5b7`). All 5 acceptance scenarios covered by tests; live execution blocked in this environment by a pre-existing Azure SQL credential issue (`.planning/RISKS.md` #1, confirmed directly via `dotnet run` + `curl`, same blocker JIRA-0001 also could not fully clear) — correctness verified by code tracing against each test instead. Manual live UAT (Independent Test) still outstanding, pending an environment with a working DB connection. | RapidX execute-phase |
