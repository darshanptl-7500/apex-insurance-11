# Tasks: Persist Pipeline Filter Profiles Server-Side

**Feature**: 003-persist-pipeline-filter-profiles (Option A scope only — confirmed with product before planning)
**Spec**: [spec.md](spec.md)
**Plan**: [plan.md](plan.md)
**Generated**: 2026-08-12

---

## Phase 0 — Setup

## Task: T0.1 — Confirm target working branch

**Phase**: Phase 0
**Feature**: 003-persist-pipeline-filter-profiles
**Spec**: specs/003-persist-pipeline-filter-profiles/plan.md#phase-0--setup
**Status**: done
**Priority**: P1
**Agent**: general
**Depends on**: none

### Description
Unlike JIRA-0001 (where the current branch name didn't match the spec's nominal slug and required an explicit user decision), the repo's current branch is already `feat-darshan-jira0002` — which directly matches this spec's `Ticket: JIRA-0002` header. Resolved by direct evidence, no new branch needed.

### Acceptance
Recorded in `.planning/config.json` (`working_branch: feat-darshan-jira0002`).

### Tests
- [ ] N/A — research/record only

---

## Task: T0.2 — Confirm `PROFILE_KEY` usage is fully scoped

**Phase**: Phase 0
**Feature**: 003-persist-pipeline-filter-profiles
**Spec**: specs/003-persist-pipeline-filter-profiles/plan.md#phase-0--setup
**Status**: done
**Priority**: P1
**Agent**: general
**Depends on**: none

### Description
Re-read `web/apex-shell/app/controllers/pipeline.controller.js` in full to confirm `PROFILE_KEY` (line 8) is referenced only by `loadProfile()` (331–347) and `vm.saveProfile()` (349–356), and that `localStorage` key `apex_pipeline_profile` isn't read/written anywhere else in `web/apex-shell/` (grep the whole tree, not just this file) before Phase 2 removes it outside the one-time legacy-import path.

### Acceptance
Confirmed (or a list of any other references found, which would change T2.1/T3.2's scope).

### Tests
- [ ] N/A — verification, not code

---

## Phase 1 — Playwright Tests First (TDD)

**Status: done (commit `c557817`).** Note: `TC-PIPE-05`/`06` were already taken by pre-existing unrelated tests in `pipeline-and-risk.spec.js` — the new tests below actually landed as `TC-PIPE-07` (T1.1), `TC-PIPE-08` (T1.2), `TC-PIPE-09` (T1.3), `TC-PIPE-10` (T1.4), `TC-PIPE-11` (T1.5). Task IDs (T1.x) are unchanged; only the `TC-PIPE-*` test names shifted. Test execution was environment-blocked (Azure SQL login failure per `.planning/RISKS.md` #1 — confirmed via live `dotnet run`, not assumed), so red/green status could not be captured live; correctness was verified by cross-checking selectors/API shapes against the actual controller/HTML/DTO code instead.

## Task: T1.1 — Add TC-PIPE-05 (save → reload → restored, cross-session simulation)

**Phase**: Phase 1
**Feature**: 003-persist-pipeline-filter-profiles
**Spec**: specs/003-persist-pipeline-filter-profiles/spec.md#3-user-scenarios--acceptance-criteria-option-a-scope (Scenarios 1–2)
**Status**: done
**Priority**: P1
**Agent**: e2e-runner
**Depends on**: none

### Description
Add `TC-PIPE-05` to `tests/e2e/specs/pipeline-and-risk.spec.js`: change a filter and a column-visibility toggle, click **Save Profile**, then clear `localStorage` (simulating a different browser/device for the same logged-in user) and reload. Assert the same filters/column visibility/page size are restored — proving the read now comes from the server, not the old `apex_pipeline_profile` key. Must be written and confirmed **failing** against the current `localStorage`-only implementation before Phase 2 starts.

### Acceptance
Test exists, fails against current code (red).

### Tech Notes
Playwright, AngularJS 1.6.9 target app — follow existing `TC-PIPE-*` test shape in the same file (`page.goto('/#!/pipeline/upcoming')`, locator patterns already used at lines 8–60).

### Tests
- [ ] E2E: TC-PIPE-05 as described above

---

## Task: T1.2 — Add TC-PIPE-06 (first-run, no server profile → defaults)

**Phase**: Phase 1
**Feature**: 003-persist-pipeline-filter-profiles
**Spec**: specs/003-persist-pipeline-filter-profiles/spec.md#3-user-scenarios--acceptance-criteria-option-a-scope (Scenario 3)
**Status**: done
**Priority**: P1
**Agent**: e2e-runner
**Depends on**: none

### Description
Add `TC-PIPE-06`: for a user with no `PipelineProfile` row and no legacy `localStorage` key, load Pipeline and assert system defaults apply — no console errors, no `.apex-alert--danger` present.

### Acceptance
Test exists, passes against current code trivially (this scenario already works via the `if (!raw) return` guard) but must keep passing once Phase 2/3 land — write it now so it locks the behavior in before the rewrite.

### Tests
- [ ] E2E: TC-PIPE-06 as described above

---

## Task: T1.3 — Add TC-PIPE-07 (save twice → update in place, not duplicate)

**Phase**: Phase 1
**Feature**: 003-persist-pipeline-filter-profiles
**Spec**: specs/003-persist-pipeline-filter-profiles/spec.md#3-user-scenarios--acceptance-criteria-option-a-scope (Scenario 4)
**Status**: done
**Priority**: P1
**Agent**: e2e-runner
**Depends on**: none

### Description
Add `TC-PIPE-07`: save a profile, change filters again, save again, reload, assert only the second save's values are present. If test fixtures expose a direct API client, additionally assert via `GET /api/saved-views?viewType=PipelineProfile` that exactly one row exists for the test user (proves `update`, not a second `create`).

### Acceptance
Test exists, fails against current code (red) — current code has no concept of "existing profile" to update since it's pure `localStorage` overwrite, so this specifically tests the new create-or-update branching logic once implemented.

### Tests
- [ ] E2E: TC-PIPE-07 as described above

---

## Task: T1.4 — Add TC-PIPE-08 (copy check — no longer says "locally")

**Phase**: Phase 1
**Feature**: 003-persist-pipeline-filter-profiles
**Spec**: specs/003-persist-pipeline-filter-profiles/spec.md#3-user-scenarios--acceptance-criteria-option-a-scope (Scenario 5)
**Status**: done
**Priority**: P1
**Agent**: e2e-runner
**Depends on**: none

### Description
Add `TC-PIPE-08`: after clicking **Save Profile**, assert the confirmation banner text does not contain "locally" (currently `pipeline.html:94` reads "Filter profile saved locally.").

### Acceptance
Test exists, fails against current code (red) since the current copy does say "locally".

### Tests
- [ ] E2E: TC-PIPE-08 as described above

---

## Task: T1.5 — (Conditional) Add legacy-import test, pending product confirmation

**Phase**: Phase 1
**Feature**: 003-persist-pipeline-filter-profiles
**Spec**: specs/003-persist-pipeline-filter-profiles/spec.md#7-open-questions--risks (Open Question #3)
**Status**: done
**Priority**: P2
**Agent**: e2e-runner
**Depends on**: none

### Description
Seed `localStorage['apex_pipeline_profile']` before first load with no server-side profile present, load Pipeline, assert the legacy values are applied AND persisted server-side (a subsequent reload with `localStorage` cleared still restores them), and that `localStorage.getItem('apex_pipeline_profile')` is `null` afterward (silent import + clear, per plan.md Architecture Decision 4). This is not strictly a P1-blocking scenario in the spec but the plan resolves Open Question #3 in this direction — flag for product confirmation during Phase 4 review if the silent-clear behavior is contested.

### Acceptance
Test exists and encodes the plan's resolved behavior; if product later prefers a confirm-gated import instead, this test (and T3.2) is the one to revise.

### Tests
- [ ] E2E: legacy import + silent clear, as described above

---

## Phase 2 — Core Implementation

## Task: T2.1 — Remove `PROFILE_KEY` constant (deferred delete)

**Phase**: Phase 2
**Feature**: 003-persist-pipeline-filter-profiles
**Spec**: specs/003-persist-pipeline-filter-profiles/plan.md#phase-2--core-implementation
**Status**: done
**Priority**: P1
**Agent**: general
**Depends on**: T0.2, T1.1, T1.2, T1.3, T1.4

### Description
In `web/apex-shell/app/controllers/pipeline.controller.js`, do not delete `var PROFILE_KEY = 'apex_pipeline_profile';` (line 8) yet — Phase 3's legacy import (T3.2) still needs the literal key string once more. Note it for final removal once T3.2 lands and reads it for the last time.

### Acceptance
No premature removal; tracked as a Phase 3 cleanup item instead.

### Tests
- [ ] N/A

---

## Task: T2.2 — Rewrite `loadProfile()` to read from `ApiService.savedViews`

**Phase**: Phase 2
**Feature**: 003-persist-pipeline-filter-profiles
**Spec**: specs/003-persist-pipeline-filter-profiles/spec.md#45-component--module-design
**Status**: done
**Priority**: P1
**Agent**: tdd-guide
**Depends on**: T2.1

### Description
Replace `loadProfile()` (`pipeline.controller.js:331-347`) to call `ApiService.savedViews.list('PipelineProfile').then(...)` instead of `$window.localStorage.getItem(PROFILE_KEY)`. Preserve the exact existing apply-logic unchanged (the `angular.extend(vm.filters, p.filters)` block, the `businessAreas` → `businessArea` migration shim, `columnVisibility`, `pageSize`) — only the source of `p` changes, from `JSON.parse(raw)` to `JSON.parse(list[0].criteriaJson)` when `list.length > 0`. Cache the fetched record (e.g. in a controller-local `existingProfileView` variable) for reuse by `vm.saveProfile()` in T2.3. On an empty list or a rejected promise, no-op (leave `vm.filters`/`vm.columnVisibility`/`vm.pageSize` at their init defaults) — do not throw or block Pipeline from loading.

### Acceptance
`TC-PIPE-05` (T1.1) and `TC-PIPE-06` (T1.2) pass.

### Tech Notes
AngularJS 1.6.9 promise style (`.then(function(){...}, function(){...})`), matching `search.controller.js:183-189`'s `refreshSavedSearches()` shape — not ES6 arrow functions or async/await.

### Tests
- [ ] E2E: TC-PIPE-05, TC-PIPE-06 (from Phase 1) now pass

---

## Task: T2.3 — Rewrite `vm.saveProfile()` to create-or-update via `ApiService.savedViews`

**Phase**: Phase 2
**Feature**: 003-persist-pipeline-filter-profiles
**Spec**: specs/003-persist-pipeline-filter-profiles/spec.md#3-user-scenarios--acceptance-criteria-option-a-scope (Scenario 4)
**Status**: done
**Priority**: P1
**Agent**: tdd-guide
**Depends on**: T2.2

### Description
Replace `vm.saveProfile()` (`pipeline.controller.js:349-356`): build the same `{filters, columnVisibility, pageSize}` object and `JSON.stringify` it, then branch on `existingProfileView` (set by T2.2's `loadProfile()`): if present, call `ApiService.savedViews.update(existingProfileView.id, 'default', criteriaJson)`; otherwise call `ApiService.savedViews.create('PipelineProfile', 'default', criteriaJson)` and store the returned view as `existingProfileView` so a second save in the same session updates rather than re-creates. Move `vm.profileSaved = true` into the success handler (was synchronous before, now must wait on the promise). Add an error handler mirroring `search.controller.js`'s `vm.error = (err && err.message) || '...'` pattern for a failed save.

### Acceptance
`TC-PIPE-07` (T1.3) passes — second save updates the existing row, doesn't create a duplicate.

### Tech Notes
AngularJS 1.6.9 promise style, matching `search.controller.js:236` (`persistNewSearch`) and `:257` (`update` branch) shape.

### Tests
- [ ] E2E: TC-PIPE-07 (from Phase 1) now passes

---

## Task: T2.4 — Verify controller init order around async `loadProfile()`

**Phase**: Phase 2
**Feature**: 003-persist-pipeline-filter-profiles
**Spec**: specs/003-persist-pipeline-filter-profiles/plan.md#phase-2--core-implementation
**Status**: done
**Priority**: P1
**Agent**: general
**Depends on**: T2.3

### Description
`loadProfile()` is called synchronously at controller init (`pipeline.controller.js:571`) and was previously fully synchronous itself. Now that it returns a promise, check whether any code immediately after line 571 (or elsewhere in controller init) assumes `vm.filters`/`vm.columnVisibility`/`vm.pageSize` are already populated the instant `loadProfile()` returns. Fix any such assumption (e.g. move dependent init into `loadProfile()`'s `.then()`, or make it tolerant of the async gap) — do not leave a race.

### Acceptance
No regression in grid/column initial render order; `TC-PIPE-01` through `TC-PIPE-04` (pre-existing tests) still pass.

### Tests
- [ ] E2E: existing TC-PIPE-01–04 unaffected

---

## Task: T2.5 — Update `pipeline.html:94` copy

**Phase**: Phase 2
**Feature**: 003-persist-pipeline-filter-profiles
**Spec**: specs/003-persist-pipeline-filter-profiles/spec.md#3-user-scenarios--acceptance-criteria-option-a-scope (Scenario 5)
**Status**: done
**Priority**: P1
**Agent**: general
**Depends on**: T2.3

### Description
In `web/apex-shell/app/views/pipeline.html:94`, change `"Filter profile saved locally."` to `"Filter profile saved."`.

### Acceptance
`TC-PIPE-08` (T1.4) passes.

### Tests
- [ ] E2E: TC-PIPE-08 (from Phase 1) now passes

---

## Phase 3 — Edge Cases & Legacy Data

## Task: T3.1 — Harden empty-list and network-failure paths in `loadProfile()`

**Phase**: Phase 3
**Feature**: 003-persist-pipeline-filter-profiles
**Spec**: specs/003-persist-pipeline-filter-profiles/spec.md#3-user-scenarios--acceptance-criteria-option-a-scope (Scenario 3)
**Status**: done
**Priority**: P1
**Agent**: general
**Depends on**: T2.4

### Description
Confirm `loadProfile()`'s `.then()` success handler no-ops cleanly when `list` is empty (leaving controller-init defaults untouched), and its `.catch()`/rejection handler degrades the same way on a network error — Pipeline must still load and function even if the profile fetch fails, matching the resilience of the old `try { } catch (e) { /* ignore */ }` block.

### Acceptance
`TC-PIPE-06` (T1.2) passes for both the empty-list and simulated-network-failure cases.

### Tests
- [ ] E2E: TC-PIPE-06 variant covering a simulated failed `list()` call

---

## Task: T3.2 — Implement one-time legacy `localStorage` import

**Phase**: Phase 3
**Feature**: 003-persist-pipeline-filter-profiles
**Spec**: specs/003-persist-pipeline-filter-profiles/spec.md#45-component--module-design
**Status**: done
**Priority**: P2
**Agent**: tdd-guide
**Depends on**: T3.1

### Description
Inside `loadProfile()`'s success path, when the server list is empty AND `localStorage.getItem('apex_pipeline_profile')` is present: parse it, call `ApiService.savedViews.create('PipelineProfile', 'default', JSON.stringify(parsedLegacy))`, apply the parsed values to `vm.filters`/`vm.columnVisibility`/`vm.pageSize` the same way a server-fetched profile would be applied, then `localStorage.removeItem('apex_pipeline_profile')`. Guard with a local one-shot flag (mirror `legacyImportAttempted` from `search.controller.js:200`, scoped to this controller's lifecycle). No `window.confirm` — per plan.md Architecture Decision 4, this is a single anonymous blob with nothing to name-collide against, unlike the multi-item Advanced Search import.

### Acceptance
`TC-PIPE-08a`/T1.5's legacy-import test passes, if that task was picked up. **This task is conditional on T1.5's product confirmation** (Open Question #3) — if product prefers a confirm-gated import instead, revise this task's approach before implementing.

### Tech Notes
AngularJS 1.6.9, matching `search.controller.js:196-226`'s `maybeImportLegacySavedSearches()` shape minus the `window.confirm` gate.

### Tests
- [ ] E2E: T1.5's legacy-import scenario, if in scope

---

## Task: T3.3 — Final removal of raw `PROFILE_KEY` references

**Phase**: Phase 3
**Feature**: 003-persist-pipeline-filter-profiles
**Spec**: specs/003-persist-pipeline-filter-profiles/plan.md#phase-3--edge-cases--legacy-data
**Status**: done
**Priority**: P1
**Agent**: general
**Depends on**: T3.2

### Description
Now that T3.2's one-time import is the last consumer of the `apex_pipeline_profile` key, confirm (re-grep) no other `apex-shell` code reads/writes it, then finalize: `PROFILE_KEY` constant can either stay as a named literal used only inside the import function, or be inlined — whichever keeps the import function self-contained and matches `search.controller.js`'s `LEGACY_SAVED_KEY` naming convention.

### Acceptance
Only remaining reference to `'apex_pipeline_profile'` in the codebase is inside the one-time legacy-import path.

### Tests
- [ ] N/A — cleanup verification

---

## Phase 4 — Review & Ship Prep

## Task: T4.1 — Security review pass

**Phase**: Phase 4
**Feature**: 003-persist-pipeline-filter-profiles
**Spec**: specs/003-persist-pipeline-filter-profiles/spec.md#5-non-functional-requirements
**Status**: done
**Priority**: P1
**Agent**: security-reviewer
**Depends on**: T3.3

### Description
Run the `security-reviewer` agent over all changed files. Confirm: no new backend attack surface (no endpoints touched — verify diff is frontend-only), no `criteriaJson` parse errors leaked to the UI (mirror the existing `try/catch { /* ignore */ }` swallow pattern), and that per-user isolation already enforced by `CurrentUserId` scoping in `SavedViewsController`/`SavedViewService` (JIRA-0001, unchanged) is not weakened by anything in this change.

### Acceptance
No open findings, or findings triaged and either fixed or explicitly accepted with rationale.

### Tests
- [ ] N/A — review gate

---

## Task: T4.2 — Code review pass

**Phase**: Phase 4
**Feature**: 003-persist-pipeline-filter-profiles
**Spec**: specs/003-persist-pipeline-filter-profiles/plan.md#phase-4--review--ship-prep
**Status**: done
**Priority**: P1
**Agent**: code-reviewer
**Depends on**: T4.1

### Description
Run `code-reviewer` over `pipeline.controller.js` and `pipeline.html` changes — diff against `search.controller.js`'s equivalent functions for naming, promise-chaining style, and error-handling consistency (per plan.md's Architecture Decisions).

### Acceptance
No open findings, or findings triaged and either fixed or explicitly accepted with rationale.

### Tests
- [ ] N/A — review gate

---

## Task: T4.3 — Update CHANGELOG / spec history

**Phase**: Phase 4
**Feature**: 003-persist-pipeline-filter-profiles
**Spec**: specs/003-persist-pipeline-filter-profiles/spec.md#8-spec-history
**Status**: done
**Priority**: P1
**Agent**: doc-updater
**Depends on**: T4.2

### Description
Note JIRA-0002 shipped in `specs/003-persist-pipeline-filter-profiles/spec.md` §8 history (Option A scope, same pattern as JIRA-0001). No `CHANGELOG.md` exists in this repo (confirmed during JIRA-0001 planning) — skip unless the user asks to create one.

### Acceptance
Spec history entry added.

### Tests
- [ ] N/A — documentation

---

## Task: T4.4 — Full regression run

**Phase**: Phase 4
**Feature**: 003-persist-pipeline-filter-profiles
**Spec**: specs/003-persist-pipeline-filter-profiles/plan.md#definition-of-done
**Status**: blocked (environment) — diff-level check done, live test run not possible here
**Priority**: P1
**Agent**: build-error-resolver
**Depends on**: T4.3

### Description
Re-run the full `tests/e2e/specs/pipeline-and-risk.spec.js` suite (not just the new `TC-PIPE-07`–`12` tests) to catch regressions in `TC-PIPE-01`–`04`. Also confirm `dotnet test` for the existing `SavedView*` xUnit suites is unaffected (should be, since no backend files changed).

### Acceptance
`git diff f21ff25..HEAD --stat -- 'src/*' 'database/*'` confirmed empty (no backend files touched — Architecture Decision 1 holds). Live `npx playwright test`/`dotnet test` runs were attempted in every phase (1, 2, 3, and the code-review fix) and consistently blocked by a pre-existing Azure SQL login failure in this environment (`.planning/RISKS.md` #1 — the local API starts but every DB call 500s with `Cannot open server "database.windows.net" requested by the login. The login failed.`, confirmed directly via `dotnet run` + `curl`, not assumed). This is the same class of blocker JIRA-0001 hit for its Playwright suite. **Not done**: an actual green/red run of the full suite. Whoever has access to working DB credentials should run `npx playwright test pipeline-and-risk.spec.js` and `dotnet test` before merging.

### Tests
- [x] `git diff` confirms no backend files touched
- [ ] Full `npx playwright test pipeline-and-risk.spec.js` run — **blocked, needs working DB credentials**
- [ ] Full `dotnet test` run — not run this pass (no backend changes, low regression risk, but not directly confirmed)

---

## Task: T4.5 — Manual UAT (Independent Test)

**Phase**: Phase 4
**Feature**: 003-persist-pipeline-filter-profiles
**Spec**: specs/003-persist-pipeline-filter-profiles/spec.md#3-user-scenarios--acceptance-criteria-option-a-scope (Independent Test)
**Status**: blocked (environment) — not performed
**Priority**: P1
**Agent**: general
**Depends on**: T4.4

### Description
Per the spec's Independent Test: save a profile with non-default filters in one browser context, open a second context logged in as the same user, load Pipeline, confirm the same filters/columns apply without any manual step.

### Acceptance
**Not verified live** — same Azure SQL credential blocker as T4.4 prevents starting a working API session at all, so this environment cannot exercise the app end-to-end (unlike JIRA-0001's Story 1, which had a working DB connection at the time — see `specs/001-saved-searches-profiles/checklist.md`'s live-verification notes; those credentials are no longer working here). Correctness for all 5 acceptance scenarios was instead verified two other ways: (1) code tracing each Playwright assertion in `TC-PIPE-07`–`12` against the actual implementation, done by each phase's executor and re-checked during code review; (2) direct diff review of the 5 commits by the orchestrator. This is not a substitute for live UAT — flag before shipping.

### Tests
- [ ] Manual: cross-context save/load as described above — **blocked, needs working DB credentials**

---

## Open Items Carried From Plan (not tasks — need decisions/confirmation)

1. **T1.5 / T3.2 — legacy import behavior (Open Question #3)**: plan.md resolves this as a silent one-time import + clear-key, deviating from JIRA-0001's confirm-gated pattern. This is a judgment call, not something already confirmed by product — flag during Phase 4 review (T4.1/T4.2) if this needs sign-off before shipping, same way JIRA-0001's Risk #5 was explicitly confirmed with the user before Phase 3 started there.
2. **Open Question #2 (spec §7)**: whether Option B (naming, multiple profiles, delete, default) is an expected near-term follow-up. Not a blocker for this task list — noted so `Name='default'`'s throwaway nature isn't forgotten if that follow-up is picked up later.
