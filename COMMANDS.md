# RapidX — Command Reference

> RapidX Agentic Engineering Platform

## Execution modes — choose your autonomy level

| Mode | Command | Autonomy | When to use |
|------|---------|----------|-------------|
| **1** | `do <task>` | Dispatcher | Not sure which command — routes automatically |
| **2** | `do-mode2 <task>` | Human-driven | Approve every gate: plan → diffs → commit |
| **3** | `do-mode3 <task>` | Orchestrated | Agents run parallel waves, you review per wave |
| **4** | `do-mode4 <task>` | Autonomous | Full autopilot, no checkpoints, audit log written |

## Core workflow

| Command | Description |
|---------|-------------|
| `do` | [RapidX] Route freeform text to the right RapidX command automatically `<description of what you want to do>` |
| `do-mode2` | Structured execution — human drives, AI co-pilots. Explicit approval required at every gate before any action. `<task or feature description>` |
| `do-mode3` | Orchestrated execution — subagents run tasks in parallel waves, human reviews at each wave boundary. `<task or feature description> [--waves N] [--resume]` |
| `do-mode4` | Autonomous execution — full autopilot. Plans, executes, resolves blockers, verifies, and commits without human checkpoints. `<task or feature description> [--dry-run] [--from-spec <id>] [--max-retries N]` |
| `new-project` | [RapidX] Initialize a new project with deep context gathering and PROJECT.md `[--auto]` |
| `plan-phase` | [RapidX] Create detailed phase plan (PLAN.md) with verification loop `[phase] [--auto] [--research] [--skip-research] [--gaps] [--skip-verify] [--prd <file>] [--reviews]` |
| `execute-phase` | [RapidX] Execute all plans in a phase with wave-based parallelization `<phase-number> [--wave N] [--gaps-only] [--interactive]` |
| `verify-work` | [RapidX] Validate built features through conversational UAT `[phase number, e.g., '4']` |
| `ship` | [RapidX] Create PR, run review, and prepare for merge after verification passes `[phase number or milestone, e.g., '4' or 'v1.0']` |
| `debug` | [RapidX] Systematic debugging with persistent state across context resets `[issue description]` |
| `next` | [RapidX] Automatically advance to the next logical step in the RapidX workflow |
| `review` | [RapidX] Request cross-AI peer review of phase plans from external AI CLIs `--phase N [--gemini] [--claude] [--codex] [--all]` |
| `progress` | [RapidX] Check project progress, show context, and route to next action (execute or plan) |

## All commands

| Command | Description |
|---------|-------------|
| `do` | [RapidX] Route freeform text to the right RapidX command automatically `<description of what you want to do>` |
| `do-mode2` | Structured execution — human drives, AI co-pilots. Explicit approval required at every gate before any action. `<task or feature description>` |
| `do-mode3` | Orchestrated execution — subagents run tasks in parallel waves, human reviews at each wave boundary. `<task or feature description> [--waves N] [--resume]` |
| `do-mode4` | Autonomous execution — full autopilot. Plans, executes, resolves blockers, verifies, and commits without human checkpoints. `<task or feature description> [--dry-run] [--from-spec <id>] [--max-retries N]` |
| `new-project` | [RapidX] Initialize a new project with deep context gathering and PROJECT.md `[--auto]` |
| `plan-phase` | [RapidX] Create detailed phase plan (PLAN.md) with verification loop `[phase] [--auto] [--research] [--skip-research] [--gaps] [--skip-verify] [--prd <file>] [--reviews]` |
| `execute-phase` | [RapidX] Execute all plans in a phase with wave-based parallelization `<phase-number> [--wave N] [--gaps-only] [--interactive]` |
| `verify-work` | [RapidX] Validate built features through conversational UAT `[phase number, e.g., '4']` |
| `ship` | [RapidX] Create PR, run review, and prepare for merge after verification passes `[phase number or milestone, e.g., '4' or 'v1.0']` |
| `debug` | [RapidX] Systematic debugging with persistent state across context resets `[issue description]` |
| `next` | [RapidX] Automatically advance to the next logical step in the RapidX workflow |
| `review` | [RapidX] Request cross-AI peer review of phase plans from external AI CLIs `--phase N [--gemini] [--claude] [--codex] [--all]` |
| `progress` | [RapidX] Check project progress, show context, and route to next action (execute or plan) |
| `add-backlog` | [RapidX] Add an idea to the backlog parking lot (999.x numbering) `<description>` |
| `add-phase` | [RapidX] Add phase to end of current milestone in roadmap `<description>` |
| `add-tech` | Add a technology or framework to the current RapidX stack configuration |
| `add-tests` | [RapidX] Generate tests for a completed phase based on UAT criteria and implementation `<phase> [additional instructions]` |
| `add-todo` | [RapidX] Capture idea or task as todo from current conversation context `[optional description]` |
| `adr` | Create, list, and check Architecture Decision Records |
| `ai-integration-phase` | [RapidX] Generate AI design contract (AI-SPEC.md) for phases that involve building AI systems — framework selection, implementation guidance from official docs, and evaluation strategy `[phase number]` |
| `analyze-dependencies` | [RapidX] Analyze phase dependencies and suggest Depends on entries for ROADMAP.md |
| `audit-fix` | [RapidX] Autonomous audit-to-fix pipeline — find issues, classify, fix, test, commit `--source <audit-uat> [--severity <medium|high|all>] [--max N] [--dry-run]` |
| `audit-milestone` | [RapidX] Audit milestone completion against original intent before archiving `[version]` |
| `audit-report` | Generate a governance audit trail report from RapidX session logs |
| `audit-uat` | [RapidX] Cross-phase audit of all outstanding UAT and verification items |
| `autonomous` | [RapidX] Run all remaining phases autonomously — discuss→plan→execute per phase `[--from N]` |
| `check-todos` | [RapidX] List pending todos and select one to work on `[area filter]` |
| `cleanup` | [RapidX] Archive accumulated phase directories from completed milestones |
| `code-review-fix` | [RapidX] Auto-fix issues found by code review in REVIEW.md. Spawns fixer agent, commits each fix atomically, produces REVIEW-FIX.md summary. `<phase-number> [--all] [--auto]` |
| `code-review` | [RapidX] Review source files changed during a phase for bugs, security issues, and code quality problems `<phase-number> [--depth=quick|standard|deep] [--files file1,file2,...]` |
| `complete-milestone` | [RapidX] Archive completed milestone and prepare for next version `<version>` |
| `constitution` | Create, view, or check the project constitution — the non-negotiable engineering principles |
| `discuss-phase` | [RapidX] Gather phase context through adaptive questioning before planning. Use --auto to skip interactive questions (Claude picks recommended defaults). `<phase> [--auto] [--batch] [--analyze] [--text]` |
| `docs-update` | [RapidX] Generate or update project documentation verified against the codebase `[--force] [--verify-only]` |
| `eval-review` | [RapidX] Retroactively audit an executed AI phase's evaluation coverage — scores each eval dimension as COVERED/PARTIAL/MISSING and produces an actionable EVAL-REVIEW.md with remediation plan `[phase number]` |
| `explore` | [RapidX] Socratic ideation and idea routing — think through ideas before committing to plans |
| `extract-learnings` | [RapidX] Extract decisions, lessons, patterns, and surprises from completed phase artifacts `<phase-number>` |
| `fast` | [RapidX] Execute a trivial task inline — no subagents, no planning overhead `[task description]` |
| `fine-tune` | Apply learned codebase knowledge to update skills, agents, rules, and platform configs |
| `forensics` | [RapidX] Post-mortem investigation for failed RapidX workflows — analyzes git history, artifacts, and state to diagnose what went wrong `[problem description]` |
| `governance-check` | Run a governance and compliance audit on the current project |
| `graphify` | [RapidX] Build, query, and inspect the project knowledge graph in .planning/graphs/ `[build|query <term>|status|diff]` |
| `health` | Check RapidX installation health and display current configuration |
| `help` | Show all RapidX Agentic Engineering Platform commands |
| `import` | [RapidX] Ingest external plans with conflict detection against project decisions before writing anything. `--from <filepath>` |
| `inbox` | [RapidX] Triage and review all open GitHub issues and PRs against project templates and contribution guidelines `[--issues] [--prs] [--label] [--close-incomplete] [--repo owner/repo]` |
| `ingest-docs` | [RapidX] Scan a repo for mixed ADRs, PRDs, SPECs, and DOCs and bootstrap or merge the full .planning/ setup from them. Classifies each doc in parallel, synthesizes a consolidated context with a conflicts report, and routes to new-project or merge-milestone depending on whether .planning/ already exists. `[path] [--mode new|merge] [--manifest <file>] [--resolve auto|interactive]` |
| `init-client` | Initialize or configure a RapidX client profile for this project |
| `insert-phase` | [RapidX] Insert urgent work as decimal phase (e.g., 72.1) between existing phases `<after> <description>` |
| `intel` | [RapidX] Query, inspect, or refresh codebase intelligence files in .planning/intel/ `[query <term>|status|diff|refresh]` |
| `invariant-catalog` | Create or extend the project invariant catalog through a guided Q&A, producing checks that run on every execute phase |
| `invariant-check` | Evaluate the project invariant catalog across the whole repository and report violations by severity |
| `knowledge-graph` | Build and query a code knowledge graph of the repository (GitNexus-style) for impact analysis and onboarding |
| `knowledge-sync` | Sync all RapidX knowledge and fine-tuning to every installed platform config |
| `learn-arch` | Deep architecture analysis — learn from ADRs, diagrams, ARCHITECTURE.md, and design docs |
| `learn` | Learn from the current codebase, documents, and guidelines to fine-tune skills, agents, and rules |
| `list-phase-assumptions` | [RapidX] Surface Claude's assumptions about a phase approach before planning `[phase]` |
| `list-workspaces` | [RapidX] List active RapidX workspaces and their status |
| `manager` | [RapidX] Interactive command center for managing multiple phases from one terminal |
| `map-codebase` | [RapidX] Analyze codebase with parallel mapper agents to produce .planning/codebase/ documents `[optional: specific area to map, e.g., 'api' or 'auth']` |
| `maturity-gate` | Check the current maturity gate status and requirements for progression |
| `milestone-summary` | [RapidX] Generate a comprehensive project summary from milestone artifacts for team onboarding and review `[version]` |
| `new-milestone` | [RapidX] Start a new milestone cycle — update PROJECT.md and route to requirements `[milestone name, e.g., 'v1.1 Notifications']` |
| `new-workspace` | [RapidX] Create an isolated workspace with repo copies and independent .planning/ `--name <name> [--repos repo1,repo2] [--path /target] [--strategy worktree|clone] [--branch name] [--auto]` |
| `note` | [RapidX] Zero-friction idea capture. Append, list, or promote notes to todos. `<text> | list | promote <N> [--global]` |
| `onboard-codebase` | Onboard an existing codebase to RapidX — analyze, document, and configure |
| `pause-work` | [RapidX] Create context handoff when pausing work mid-phase |
| `plan-milestone-gaps` | [RapidX] Create phases to close all gaps identified by milestone audit |
| `plan-spec` | RapidX: Generate a detailed implementation plan from a feature specification |
| `plant-seed` | [RapidX] Capture a forward-looking idea with trigger conditions — surfaces automatically at the right milestone `[idea summary]` |
| `plugin` | Install, list, and manage RapidX plugins — curated bundles of agents, skills, and workflows |
| `pr-branch` | [RapidX] Create a clean PR branch by filtering out .planning/ commits — ready for code review `[target branch, default: main]` |
| `profile-user` | [RapidX] Generate developer behavioral profile and create Claude-discoverable artifacts `[--questionnaire] [--refresh]` |
| `quick` | [RapidX] Execute a quick task with RapidX guarantees (atomic commits, state tracking) but skip optional agents `[--full] [--discuss] [--research]` |
| `remove-phase` | [RapidX] Remove a future phase from roadmap and renumber subsequent phases `<phase-number>` |
| `remove-workspace` | [RapidX] Remove a RapidX workspace and clean up worktrees `<workspace-name>` |
| `research-phase` | [RapidX] Research how to implement a phase (standalone - usually use /rapidx:plan-phase instead) `[phase]` |
| `resume-work` | [RapidX] Resume work from previous session with full context restoration |
| `review-backlog` | [RapidX] Review and promote backlog items to active milestone |
| `scan` | [RapidX] Rapid codebase assessment — lightweight alternative to /rapidx:map-codebase |
| `secure-phase` | [RapidX] Retroactively verify threat mitigations for a completed phase `[phase number]` |
| `session-report` | [RapidX] Generate a session report with token usage estimates, work summary, and outcomes |
| `set-profile` | [RapidX] Switch model profile for RapidX agents (quality/balanced/budget/inherit) `<profile (quality|balanced|budget|inherit)>` |
| `settings` | [RapidX] Configure RapidX workflow toggles and model profile |
| `sketch-wrap-up` | [RapidX] Package sketch design findings into a persistent project skill for future build conversations |
| `sketch` | [RapidX] Rapidly sketch UI/design ideas using throwaway HTML mockups with multi-variant exploration `<design idea to explore> [--quick]` |
| `spec-phase` | [RapidX] Socratic spec refinement — clarify WHAT a phase delivers with ambiguity scoring before discuss-phase. Produces a SPEC.md with falsifiable requirements locked before implementation decisions begin. `<phase> [--auto] [--text]` |
| `spec-review` | Review a feature spec for completeness, constitution compliance, and implementation readiness |
| `spec` | RapidX: Create a structured feature specification using Spec-Driven Development |
| `spike-wrap-up` | [RapidX] Package spike findings into a persistent project skill for future build conversations |
| `spike` | [RapidX] Rapidly spike an idea with throwaway experiments to validate feasibility before planning `<idea to validate> [--quick]` |
| `stats` | [RapidX] Display project statistics — phases, plans, requirements, git metrics, and timeline |
| `switch-client` | Switch the active RapidX client profile `[profile-id]` |
| `tasks-from-spec` | RapidX: Convert a spec plan into RapidX-compatible executable tasks |
| `thread` | [RapidX] Manage persistent context threads for cross-session work `[name | description]` |
| `ui-phase` | [RapidX] Generate UI design contract (UI-SPEC.md) for frontend phases `[phase]` |
| `ui-review` | [RapidX] Retroactive 6-pillar visual audit of implemented frontend code `[phase]` |
| `ultraplan-phase` | [RapidX] [BETA] Offload plan phase to Claude Code's ultraplan cloud — drafts remotely while terminal stays free, review in browser with inline comments, import back via /rapidx:import. Claude Code only. `[phase-number]` |
| `understand-anything-chat` | Ask questions about a codebase using its AI-generated knowledge graph `[query]` |
| `understand-anything-dashboard` | Launch the interactive web dashboard to visualize the knowledge graph `[project-path]` |
| `understand-anything-diff` | Analyze impact of current code changes using the knowledge graph |
| `understand-anything-domain` | Extract and visualize business domain knowledge and process flows from the codebase `[--full]` |
| `understand-anything-explain` | Deep-dive explanation of a specific file, function, or module using the knowledge graph `[file-path or file-path:FunctionName]` |
| `understand-anything-knowledge` | Analyze a Karpathy-pattern LLM wiki knowledge base and build a knowledge graph `[wiki-directory]` |
| `understand-anything-onboard` | Generate a comprehensive onboarding guide for new team members from the knowledge graph |
| `understand-anything` | Analyze codebase and build an interactive knowledge graph (powered by Understand-Anything) `[path] [--full|--auto-update|--no-auto-update|--review|--language <lang>]` |
| `undo` | [RapidX] Safe git revert. Roll back phase or plan commits using the phase manifest with dependency checks. `--last N | --phase NN | --plan NN-MM` |
| `update` | [RapidX] Update RapidX to latest version with changelog display |
| `validate-phase` | [RapidX] Retroactively audit and fill Nyquist validation gaps for a completed phase `[phase number]` |
| `workstreams` | [RapidX] Manage parallel workstreams — list, create, switch, status, progress, complete, and resume |

---

## How to use per platform

### Claude Code
Use `/rapidx:<command>` in the chat prompt:

```
/rapidx:new-project
/rapidx:plan-phase 2
/rapidx:execute-phase 2 --wave 1
/rapidx:verify-work 2
/rapidx:ship 2
/rapidx:debug login fails with 401
/rapidx:do describe what you want in plain text
```

### GitHub Copilot (VS Code)
Type `/rapidx-<command>` in Copilot Chat — prompts are auto-discovered from `.github/prompts/`.
Or open any `.prompt.md` file and click **Run in Copilot Chat**:

```
/rapidx-new-project
/rapidx-plan-phase    then describe the phase
/rapidx-fine-tune     apply codebase knowledge to all AI platforms
/rapidx-learn         learn patterns from your codebase
/rapidx-gtd           command router — describe what you want

Open file:  .github/prompts/rapidx-new-project.prompt.md  → click "Run"
```

All prompt files are in `.github/prompts/` and follow the VS Code prompt file standard.
See: https://code.visualstudio.com/docs/copilot/customization/prompt-files

### Cursor
Reference a command file with `@` in Composer:

```
@.cursor/commands/rapidx/new-project.md
@.cursor/commands/rapidx/execute-phase.md 2 --wave 1
@.cursor/commands/rapidx/debug.md login fails with 401
```

All command files are in `.cursor/commands/rapidx/`.
