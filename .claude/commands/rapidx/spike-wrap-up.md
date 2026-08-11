---
name: rapidx:spike-wrap-up
description: "[RapidX] Package spike findings into a persistent project skill for future build conversations"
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
Curate spike experiment findings and package them into a persistent project skill that Claude
auto-loads in future build conversations. Also writes a summary to `.planning/spikes/` for
project history. Output skill goes to `./.claude/skills/spike-findings-[project]/` (project-local).
</objective>

<execution_context>
@~/.claude/get-things-done/workflows/spike-wrap-up.md
@~/.claude/get-things-done/references/ui-brand.md
</execution_context>

<process>
Execute the spike-wrap-up workflow from @~/.claude/get-things-done/workflows/spike-wrap-up.md end-to-end.
Preserve all curation gates (per-spike review, grouping approval, CLAUDE.md routing line).
</process>
