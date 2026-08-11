---
name: rapidx:remove-workspace
description: "[RapidX] Remove a RapidX workspace and clean up worktrees"
argument-hint: <workspace-name>
allowed-tools:
  - Bash
  - Read
  - AskUserQuestion
---
<objective>
Remove a workspace directory after confirmation. For worktree strategy, runs `git worktree remove` for each member repo first. Refuses if any repo has uncommitted changes.
</objective>

<execution_context>
@~/.claude/get-things-done/workflows/remove-workspace.md
@~/.claude/get-things-done/references/ui-brand.md
</execution_context>

<context>
**Arguments:**
- `<workspace-name>` (required) — Name of the workspace to remove
</context>

<process>
Execute the remove-workspace workflow from @~/.claude/get-things-done/workflows/remove-workspace.md end-to-end.
</process>
