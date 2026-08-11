---
name: rapidx:spike
description: "[RapidX] Rapidly spike an idea with throwaway experiments to validate feasibility before planning"
argument-hint: <idea to validate> [--quick]
allowed-tools:
  - Read
  - Write
  - Edit
  - Bash
  - Grep
  - Glob
  - AskUserQuestion
---
<objective>
Rapid feasibility validation through focused, throwaway experiments. Each spike answers one
specific question with observable evidence. Spikes live in `.planning/spikes/` and integrate
with RapidX commit patterns, state tracking, and handoff workflows.

Does not require `/rapidx:new-project` — auto-creates `.planning/spikes/` if needed.
</objective>

<execution_context>
@~/.claude/get-things-done/workflows/spike.md
@~/.claude/get-things-done/references/ui-brand.md
</execution_context>

<context>
Idea: $ARGUMENTS

**Available flags:**
- `--quick` — Skip decomposition/alignment, jump straight to building. Use when you already know what to spike.
</context>

<process>
Execute the spike workflow from @~/.claude/get-things-done/workflows/spike.md end-to-end.
Preserve all workflow gates (decomposition, risk ordering, verification, MANIFEST updates, commit patterns).
</process>
