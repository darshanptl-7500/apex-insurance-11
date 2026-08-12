# Implementation Checklist: Persist Pipeline Filter Profiles Server-Side

**Active scope**: Option A only (minimal — confirmed with product before planning). Option B (named multi-profile + default) is explicitly out of scope; see spec §2/§7 Q1.

## Constitution Gates

- [x] No `.rapidx/CONSTITUTION.md` exists in this repo (same as JIRA-0001) — gate checked against `CLAUDE.md` + `.planning/RISKS.md` instead. No violations found: no schema change, no new architectural pattern, reuses JIRA-0001's module as-is.

## Per-Story Completion

### Story — Persist the Pipeline filter profile server-side (P1 — active)

- [x] Tests written (failing): `TC-PIPE-07`–`11` added in commit `c557817` (renumbered from the planned `05`–`08`/`08a` since `TC-PIPE-05`/`06` were already taken by pre-existing unrelated tests). `TC-PIPE-12` (failed-save case) added later during the code-review fix pass. Could not be run live to confirm red/green (see below) — correctness verified by code tracing against the pre-change implementation instead.
- [x] Implementation complete: T2.1–T2.5 (commits `9de4f07`, `5ed3c51`, `a30be85`), T3.1–T3.3 (commit `2d42401`), plus a code-review-driven fix (commit `34fb5b7`)
- [ ] Tests passing — **not confirmed live**. This environment's local API cannot authenticate to its configured Azure SQL server (`.planning/RISKS.md` #1: `Cannot open server "database.windows.net" requested by the login. The login failed.`, confirmed directly via `dotnet run` + `curl` in three separate phases, not assumed). Every attempt to run `npx playwright test pipeline-and-risk.spec.js` failed at the login fixture — including the pre-existing `TC-PIPE-01`–`06`/`TC-RISK-*` baseline tests, proving this is an environment issue, not a defect introduced by this change. `dotnet test` was not re-run (no backend files touched, so regression risk is low, but this is not directly confirmed either). **Someone with working DB credentials must run both suites before merging.**
- [x] Code review passed: security-reviewer found no issues (backend untouched, existing `CurrentUserId`/`CriteriaJson` server-side controls unweakened). code-reviewer found 3 real issues — `vm.saveProfile()`'s failure handler was overloading `vm.error`, which also gates the AG Grid/empty-state visibility (would hide an already-loaded grid on a failed profile save); no separation from `vm.queryError`'s established pattern; Save Profile button had no guard against a race with the initial profile load that could 409. All 3 fixed in `34fb5b7` (dedicated `vm.profileError`, `vm.profileLoading` guarding the button) plus a new `TC-PIPE-12` test for the failed-save case.
- [ ] Acceptance scenario verified — all 5 scenarios from spec §3 are covered by tests and were traced correct by hand against the implementation, but **live UAT (the Independent Test) was not performed** — same DB-credential blocker as above prevents running the app end-to-end in this environment.

**Blocking/confirmed decisions**:
- [x] Scope: Option A confirmed with user before planning (this session)
- [x] T0.1 — working branch: `feat-darshan-jira0002` (already matches ticket, no new branch needed)
- [x] Legacy import behavior (Open Question #3): implemented per plan.md's silent import + clear-key design (commit `2d42401`) — **still not explicitly signed off by product**, only resolved as an engineering judgment call during planning. Flag before shipping if product wants a confirm dialog instead (would mean revisiting `maybeImportLegacyProfile()` and `TC-PIPE-11`).

### Out of scope (Option B, deferred)

- [ ] Not started — named/multiple profiles, selector UI, delete control, `IsDefault` backend support. Would need a spec rewrite (per spec §2) before planning, not an extension of this task list.

## Quality Gates

- [x] Security review: clean (no new endpoints; `CurrentUserId` scoping and 32KB/JSON validation from JIRA-0001 unweakened; no secrets touched; no XSS surface — `criteriaJson` never rendered as markup)
- [x] Test coverage: `TC-PIPE-07`–`12` cover all 5 acceptance scenarios plus the failed-save edge case surfaced by code review. No new xUnit coverage needed (no backend changes).
- [ ] No linting errors — repo has no ESLint/Prettier/`.editorconfig` (same caveat as JIRA-0001); not a real gate here
- [x] Documentation updated: spec §8 history entry added, this checklist and `tasks.md` reflect final state
- [ ] CHANGELOG entry — no `CHANGELOG.md` exists in this repo; skipped, consistent with JIRA-0001

## Ship Gate

- [ ] PR opened (against `main`, from `feat-darshan-jira0002`) — not yet requested by user
- [ ] All checks green — **blocked**: live `npx playwright test`/`dotnet test` runs could not be completed in this environment due to the Azure SQL credential issue; diff-level checks (no backend files touched) and manual code tracing were done instead. Must be run for real before merge.
- [x] Spec marked as: Implemented (Option A) — pending live UAT, per spec.md status line

**Summary**: All 20 planned tasks (T0.1–T4.5) executed across 4 phases plus one code-review fix round, producing 6 commits on `feat-darshan-jira0002` (`c557817`, `9de4f07`, `5ed3c51`, `a30be85`, `2d42401`, `34fb5b7`). Security and code review both ran; code review's 3 findings were fixed and verified in the diff. The one open gap across this entire pass is environmental, not implementation: this sandbox's Azure SQL credentials don't authenticate, so no test suite could be run live and no manual UAT was possible — every phase confirmed this independently rather than assuming it. Do not merge without running `npx playwright test` and `dotnet test` against a working database first.
