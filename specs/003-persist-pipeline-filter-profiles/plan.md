# Implementation Plan: Persist Pipeline Filter Profiles Server-Side

**Branch**: `003-persist-pipeline-filter-profiles`
**Date**: 2026-08-12
**Spec**: `specs/003-persist-pipeline-filter-profiles/spec.md`
**Scope**: Option A (minimal) — confirmed with product before planning; Option B (named multi-profile + default) is explicitly out of scope
**Status**: Ready for execution

---

## Technical Context

**Language/Runtime**: C# / .NET 10 (`net10.0`) — backend untouched this phase, no new/newer-version features introduced
**Frontend**: AngularJS 1.6.9 (`web/apex-shell`) — no framework change, no Angular 8 island involved
**Database**: SQL Server via EF Core 10 — no schema change (`dbo.SavedViews` already supports `ViewType='PipelineProfile'`, proven by `List_OnlyReturnsMatchingViewTypeForThatUser` in `tests/ApexInsurance.Services.Tests/SavedViewServiceTests.cs:205-210`)
**Testing**: xUnit (backend, unchanged — no backend code touched so no new xUnit tests required), Playwright (new E2E coverage required per spec §5)
**Version constraint**: AngularJS 1.6.9 patterns only (`angular.extend`, promise `.then`, no ES6 modules) — mirror `search.controller.js` exactly, do not modernize.

## Architecture Decisions

1. **No backend changes.** Verified `PipelineProfile` is already in `SavedViewService.ValidViewTypes` (`src/ApexInsurance.Services/SavedViews/SavedViewService.cs:18`) and already covered by a passing test using two view types for the same user. `SavedViewsController`/`ISavedViewService` need no modification. This is a frontend-only change, confirming spec §4.4/§4.5.
2. **Single-profile lookup via `list`, not a new "get one" endpoint.** Per spec Scenario 4, the client calls `ApiService.savedViews.list('PipelineProfile')` and takes `list[0]` if present — no new API surface, consistent with how `search.controller.js:183` already uses `list('AdvancedSearch')`.
3. **Fixed `Name = 'default'`.** Keeps exactly one row per user for this `ViewType` without a new DB constraint (relies on existing `UQ_SavedViews_User_Type_Name`). Acknowledged in spec Open Question #2 that this is a throwaway convention if Option B ships later — not addressed now, out of scope.
4. **Legacy `localStorage` import: silent, not confirm-gated.** `search.controller.js`'s `maybeImportLegacySavedSearches()` uses `window.confirm(...)` because it's importing a *list* of named items a user might not want duplicated. Pipeline has exactly one anonymous, unnamed blob — there is nothing to name-collide or duplicate against, so a confirm dialog adds friction with no decision for the user to actually make. Per spec §4.5's explicit instruction ("import it once, then clear the local key"), implement a silent one-time import that also clears `PROFILE_KEY` after success (this differs slightly from `search.controller.js`'s non-destructive behavior — deliberate, since spec text calls out clearing the key and there's no multi-item ambiguity to preserve a local fallback for). This resolves spec Open Question #3 in the direction the Technical Design section already specifies; flag to product if silent-clear is not acceptable.
5. **Copy change is a one-line string edit**, not a new i18n key — no i18n system exists in `apex-shell` today (verified: plain string literals throughout `pipeline.html`).

## Implementation Phases

### Phase 0 — Setup

- [ ] T0.1: Create feature branch `003-persist-pipeline-filter-profiles` off `main` (currently on `feat-darshan-jira0002` — confirm this *is* that branch or branch from `main`)
- [ ] T0.2: Re-read `web/apex-shell/app/controllers/pipeline.controller.js` in full (571+ lines) to confirm no other reads/writes of `PROFILE_KEY` exist beyond `loadProfile()`/`vm.saveProfile()` before removing the constant

Verification: branch exists; `grep -n PROFILE_KEY web/apex-shell/app/controllers/pipeline.controller.js` shows only the declaration + the two functions being replaced.

### Phase 1 — Playwright tests first (TDD)

**Goal**: Encode all 5 acceptance scenarios as failing/pending E2E assertions before touching controller code.
**Tests first**: per Constitution Check item in spec §6 ("TDD: acceptance scenarios → Playwright test cases before implementation — not yet done").

Tasks:
- [ ] T1.1: Add `TC-PIPE-05` block to `tests/e2e/specs/pipeline-and-risk.spec.js` — save profile (change a filter + a column visibility toggle, click **Save Profile**), reload the page (simulating a fresh browser/session for the same logged-in user), assert filters/column visibility/page size are restored from the server-persisted profile, not from `localStorage` (clear `localStorage` between save and reload in the test to prove it isn't reading the old key).
- [ ] T1.2: Add `TC-PIPE-06` — first-run case: for a user with no `PipelineProfile` row and no legacy `localStorage` key, load Pipeline, assert system defaults apply (no console errors, no `apex-alert--danger`).
- [ ] T1.3: Add `TC-PIPE-07` — save-twice case: save a profile, change filters again, save again, reload; assert only the second save's values are present (proves `update` path, not a duplicate `create` — Scenario 4). Optionally assert via API (`GET /api/saved-views?viewType=PipelineProfile`) that exactly one row exists for the test user, if the test fixtures expose an API client.
- [ ] T1.4: Add `TC-PIPE-08` — copy check: after saving, assert the confirmation banner text no longer contains "locally" (Scenario 5).
- [ ] T1.5 (optional, only if a legacy-import decision is confirmed with product per Open Question #3): Add a legacy-import test — seed `localStorage['apex_pipeline_profile']` before first load with no server-side profile, load Pipeline, assert the values are applied AND persisted server-side (a subsequent reload with `localStorage` cleared still restores them), and that `localStorage.getItem('apex_pipeline_profile')` is `null` afterward.

Verification: `npx playwright test pipeline-and-risk.spec.js` — new tests fail against current `localStorage`-only implementation (confirms they're testing the right thing), all pre-existing `TC-PIPE-*` tests still pass.

### Phase 2 — Core Implementation

**Goal**: Scenarios 1–4 satisfied — Pipeline profile persists server-side via existing `SavedViews` infrastructure.

Tasks:
- [ ] T2.1: In `pipeline.controller.js`, remove `var PROFILE_KEY = 'apex_pipeline_profile';` (line 8) — deferred until T2.4's legacy-import task reads it one last time, then delete.
- [ ] T2.2: Replace `loadProfile()` (`pipeline.controller.js:331-347`) — change from synchronous `$window.localStorage.getItem` to `ApiService.savedViews.list('PipelineProfile').then(...)`. Preserve the exact existing apply-logic (the `angular.extend(vm.filters, p.filters)` block, the `businessAreas` → `businessArea` migration shim, `columnVisibility`, `pageSize`) unchanged — only swap the source of `p` from `JSON.parse(raw)` to `JSON.parse(list[0].criteriaJson)` when `list.length > 0`. Cache the fetched list (or the single record) in a controller-local variable (e.g. `existingProfileView`) for reuse by `vm.saveProfile()` in T2.3, avoiding a second round-trip on every save.
- [ ] T2.3: Replace `vm.saveProfile()` (`pipeline.controller.js:349-356`) — build the same `{filters, columnVisibility, pageSize}` object, `JSON.stringify` it, then: if `existingProfileView` is set, call `ApiService.savedViews.update(existingProfileView.id, 'default', criteriaJson)`; otherwise call `ApiService.savedViews.create('PipelineProfile', 'default', criteriaJson)` and store the returned view as `existingProfileView` so a second save in the same session updates rather than re-creating. Keep `vm.profileSaved = true` inside the success handler (was synchronous before — now must move into the `.then()`), and add an error handler mirroring `search.controller.js`'s `vm.error = (err && err.message) || '...'` pattern for a failed save.
- [ ] T2.4: Wire `loadProfile()` into controller init (currently called synchronously at `pipeline.controller.js:571`) as an async call — ensure nothing downstream assumes filters are populated synchronously right after `loadProfile()` returns (check callers/init order around line 571).
- [ ] T2.5: Update `pipeline.html:94` — change `"Filter profile saved locally."` to `"Filter profile saved."` (Scenario 5).

Verification: `TC-PIPE-05`, `TC-PIPE-07`, `TC-PIPE-08` from Phase 1 pass. Manual smoke: save profile in one browser context, open a second Playwright context/incognito logged in as the same user, confirm filters apply.

### Phase 3 — Edge Cases & Legacy Data

**Goal**: Scenario 3 (first-run defaults) hardened; one-time legacy `localStorage` import per Architecture Decision 4.

Tasks:
- [ ] T3.1: Confirm Scenario 3 (first-run, no server profile) — `loadProfile()`'s `.then()` handler must no-op cleanly when `list` is empty, leaving `vm.filters`/`vm.columnVisibility`/`vm.pageSize` at their controller-init defaults. Confirm `.catch()` on the `list()` call degrades the same way (network hiccup ≠ crash) rather than blocking Pipeline from loading.
- [ ] T3.2: Implement one-time legacy import — inside `loadProfile()`'s success path, when `list` is empty AND `localStorage.getItem('apex_pipeline_profile')` is present: parse it, `create('PipelineProfile', 'default', JSON.stringify(parsedLegacy))`, apply it to `vm.filters`/etc. the same way a server-fetched profile would be, then `localStorage.removeItem('apex_pipeline_profile')`. Guard with a local flag so this only ever fires once per controller lifecycle (mirror `legacyImportAttempted` from `search.controller.js:200`, scoped per-Pipeline-load here since there's no repeated `refreshSavedSearches()` call pattern to guard against).
- [ ] T3.3: Confirm no other code path in `apex-shell` reads/writes `apex_pipeline_profile` (grep across `web/apex-shell/`) before finalizing removal of the raw key references outside the one-time import path.

Verification: `TC-PIPE-06` passes (first-run, no legacy data). `TC-PIPE-08a` (if added per T1.5) passes for the legacy-import path.

### Phase 4 — Review & Ship Prep

- [ ] T4.1: Run `security-reviewer` agent — confirm no new attack surface (no new endpoints; verify the frontend doesn't leak `criteriaJson` parse errors to the UI in a way that echoes raw input back — mirror the existing `try/catch { /* ignore */ }` pattern from `loadProfile()`)
- [ ] T4.2: Run `code-reviewer` agent — diff review against `search.controller.js`'s equivalent functions for consistency (naming, promise chaining style, error handling shape)
- [ ] T4.3: Update `CHANGELOG.md` (or equivalent) — note JIRA-0002 shipped, Pipeline profile now server-side, same pattern as JIRA-0001
- [ ] T4.4: Re-run full `tests/e2e/specs/pipeline-and-risk.spec.js` suite (not just new tests) to catch regressions in `TC-PIPE-01` through `TC-PIPE-04`
- [ ] T4.5: Manual UAT per spec's Independent Test: save in Browser A, load in Browser B as the same user, confirm filters/columns apply with no manual step

## Dependency Map

```
T0.1 → T0.2 → T1.1 ─┐
              T1.2 ─┤
              T1.3 ─┼→ T2.1 → T2.2 → T2.3 → T2.4 → T2.5 → T3.1 → T3.2 → T3.3 → T4.1 → T4.2 → T4.3 → T4.4 → T4.5
              T1.4 ─┤
              T1.5 ─┘
```

Note: T1.1–T1.5 are independent of each other and can be written in parallel; all must exist (and fail against current code) before Phase 2 starts, per TDD gate in spec §6.

## Risk Mitigations

| Risk (spec §7) | Mitigation |
|---|---|
| #1 Option A vs B ambiguity | Resolved before planning — Option A confirmed with product; this plan is Option-A-only. If Option B is later requested, treat as a new spec/plan, not an extension of these tasks. |
| #2 Fixed `Name='default'` may need migration if Option B ships later | Not mitigated in this phase (explicitly deferred per spec) — documented in Architecture Decision 3 for future reference. |
| #3 Silent vs. notified legacy import | Resolved per Architecture Decision 4 (silent import + clear key, per spec §4.5's explicit wording). Flag to product during review if this is wrong — cheap to add a `window.confirm` later since it's still pre-ship. |
| Async conversion of `loadProfile()`/`saveProfile()` introduces a race with other controller init logic (was sync, now promise-based) | Covered by T2.4 — explicit check of init order at `pipeline.controller.js:571` and surrounding code before/after `loadProfile()` is called. |

## Definition of Done

- [ ] All 5 acceptance scenarios from spec §3 pass via Playwright (`TC-PIPE-05` through `TC-PIPE-08`, plus optional `TC-PIPE-08a` for legacy import)
- [ ] No backend files modified (diff should be limited to `pipeline.controller.js`, `pipeline.html`, and the E2E spec file — confirms Architecture Decision 1)
- [ ] `PROFILE_KEY` constant and all direct `$window.localStorage` reads/writes for the profile removed from `pipeline.controller.js`, except the one-time legacy-import read/clear in Phase 3
- [ ] Security review clean (no new endpoints, no new secrets, existing `CurrentUserId` scoping untouched)
- [ ] No regressions in `TC-PIPE-01` through `TC-PIPE-04` or any xUnit `SavedView*` tests (should be unaffected since no backend change, but re-run to confirm)
- [ ] `pipeline.html:94` copy no longer says "locally"
- [ ] Constitution-equivalent checks from spec §6 all checked off

---

## Next Steps

```
/rapidx:tasks-from-spec 003-persist-pipeline-filter-profiles  → Break into RapidX tasks
/rapidx:execute-phase                                          → Start execution
/rapidx:spec-review 003-persist-pipeline-filter-profiles       → Final spec review before coding
```
