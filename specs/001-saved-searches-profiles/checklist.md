# Implementation Checklist: Saved Searches & Pipeline Profiles

**Active scope for this checklist**: Story 1 only (Persist Advanced Search criteria server-side). Stories 2–3 are listed for tracking but have no plan/tasks yet.

## Constitution Gates

- [x] No `.rapidx/CONSTITUTION.md` / `docs/CONSTITUTION.md` exists in this repo — gate checked against `CLAUDE.md` + `.planning/RISKS.md` instead (per spec §5 and plan.md), consistent both times this feature has passed through a gate so far.
- [ ] Re-run this check if a `CONSTITUTION.md` is added before Phase 4 ships.

## Per-Story Completion

### Story 1 — Persist Advanced Search criteria server-side (P1 — active)

- [x] Tests written (failing): T2.2 written and confirmed red (missing-type build errors) before T2.3/T2.4 existed
- [x] Implementation complete: T1.1–T1.5, T2.1–T2.7, T3.1–T3.4 all done
- [x] Tests passing: `dotnet test` green (33/33 — 22 Services.Tests + 11 Api.Tests, after review-driven fixes added 4 regression tests). `npx playwright test` **not run** — no `appsettings.json`/live SQL Server in this environment, so the API can't start here; specs T3.4 added are written but unexecuted.
- [x] Code review passed: T4.1 (security-reviewer) and T4.2 (csharp-reviewer) both ran — no critical/high findings. One real bug caught and fixed (Update's duplicate check missing self-exclusion); ViewType allow-list, Name length validation, and a defensive DbUpdateException catch added per both reviewers' low-severity findings. Not fixed (out of scope, pre-existing): forgeable demo-token identity, repo-wide unmapped RowVersion.
- [x] Acceptance scenario verified — **live-verified 2026-08-11** against the real committed Azure SQL demo DB (the one flagged in `.planning/RISKS.md` #1) with the actual API (`dotnet run`) and actual AngularJS UI (`npm start`, port 4200), logged in as `uw1` in a real browser session:
  - [x] Scenario 1 — Saved "Acme Browser Test"; confirmed row in `dbo.SavedViews` via `sqlcmd`; survived a genuine full-page reload (`window.location.reload()`) and still appeared in Saved Searches — proves server persistence, not in-memory SPA state
  - [x] Scenario 2 — Clicking **Open** restored the criteria into Policy Search and ran a live search, returning 8 real "Acme Office Ltd" rows from the DB
  - [x] Scenario 3 — Clicking **Delete** removed it from the UI; confirmed `0 rows` in `dbo.SavedViews` via direct DB query afterward (not just an optimistic UI removal)
  - [x] Scenario 4 — Saving under a name that already existed triggered the `409` → `window.confirm` overwrite path; confirming overwrite updated the existing row in place (`count` stayed at 1, `info` said "Updated", not "Saved") — this also live-confirms the code-review-caught self-exclusion bug fix, since a false conflict here would have surfaced as the overwrite path firing on every re-save
  - Also verified live via `curl`: cross-user `apply`/`update`/`delete` on another user's saved view all return `404` (tested as `admin` against `uw1`'s row)
  - Note: this environment's browser sandbox doesn't support blocking `window.prompt`/`window.confirm` dialogs, so the name-entry step was driven via direct Angular-scope calls (`vm.saveSearch(false)` after stubbing `window.prompt`/`window.confirm`) rather than literal keyboard input into a native dialog — the same technique the new Playwright specs (T3.4) use, and the underlying code path exercised is identical either way.

**Blocking decisions before this story can be marked done**:
- [x] T0.1 — working branch confirmed with user: `feat-darshan-jira0001` (no new branch cut)
- [x] Risk #5 — localStorage migration: user confirmed **build the non-destructive import**; implemented in `maybeImportLegacySavedSearches()`

**Story 1 is now fully done** — implemented, unit-tested, reviewed (2 findings fixed), and live-verified end-to-end against a real database and real browser session. Test data created during verification was deleted; DB confirmed at 0 rows in `dbo.SavedViews` afterward. `npx playwright test` itself was still not run as an automated suite (no CI here to run it), but the same flows it covers were manually exercised and passed.

### Story 2 — Persist named Pipeline filter profiles server-side (P1 — not yet planned)

- [ ] Not started — no `plan.md`/`tasks.md` scoped to this story yet. Run `/rapidx:plan-spec 001-saved-searches-profiles` again (scoped to Story 2) when ready to pick this up. The shared `SavedViews` backend module built for Story 1 should need no schema change to support it (`ViewType = 'PipelineProfile'`, `IsDefault` column already present).

### Story 3 — Persisted "Day File" view configuration (P3 — blocked)

- [ ] Blocked on spec Open Question #3 (what a persisted "Day File view" concretely means) — do not plan or task this story until Product resolves that question.

## Quality Gates

- [ ] Security review: T4.1/T4.3 clean (IDOR, `CriteriaJson` validation, no new secrets touching `appsettings.json`)
- [ ] Test coverage: `SavedViewService` and `SavedViewsController` have explicit new coverage (this module had zero before Story 1 — see `.planning/RISKS.md` #3); no numeric threshold set in the spec, so "meaningfully covered per T2.2/T2.7's scenarios" is the bar, not a percentage
- [ ] No linting errors — note: this repo has no ESLint/Prettier/`.editorconfig`/Roslyn analyzers configured (`.planning/RISKS.md` #7), so this gate is currently a no-op; don't claim "lint clean" as if a linter ran
- [ ] Documentation updated: T4.4 (spec §7 history)
- [ ] CHANGELOG entry added — **note**: no `CHANGELOG.md` was found in this repo during planning; confirm with the user whether to create one or skip this line item

## Ship Gate

- [ ] PR opened (against `main`, per repo's git status — confirm target branch per T0.1's resolution)
- [ ] All checks green (`dotnet test`, `npx playwright test` — no CI pipeline exists per `.planning/RISKS.md` #2, so "green" means these were run locally and reported, not that a CI badge passed)
- [ ] Spec marked as: Implemented (Story 1 only — update spec.md status line, keep Stories 2–3 as Draft)
