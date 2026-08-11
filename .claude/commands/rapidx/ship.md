---
name: rapidx:ship
description: "[RapidX] Create PR, run review, and prepare for merge after verification passes"
argument-hint: [phase number or milestone, e.g., '4' or 'v1.0']
allowed-tools:
  - Read
  - Bash
  - Grep
  - Glob
  - Write
  - AskUserQuestion
---
<objective>
Bridge local completion → merged PR. After /rapidx:verify-work passes, ship the work: push branch, create PR with auto-generated body, optionally trigger review, and track the merge.

Closes the plan → execute → verify → ship loop.
</objective>

<execution_context>
@~/.claude/get-things-done/workflows/ship.md
</execution_context>

<process>
Execute the ship workflow from @~/.claude/commands/rapidx/ship.md end-to-end.
Preserve all workflow gates.
</process>
