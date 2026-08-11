---
name: rapidx:sketch-wrap-up
description: "[RapidX] Package sketch design findings into a persistent project skill for future build conversations"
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
Curate sketch design findings and package them into a persistent project skill that Claude
auto-loads when building the real UI. Also writes a summary to `.planning/sketches/` for
project history. Output skill goes to `./.claude/skills/sketch-findings-[project]/` (project-local).
</objective>

<execution_context>
@~/.claude/get-things-done/workflows/sketch-wrap-up.md
@~/.claude/get-things-done/references/ui-brand.md
</execution_context>

<process>
Execute the sketch-wrap-up workflow from @~/.claude/get-things-done/workflows/sketch-wrap-up.md end-to-end.
Preserve all curation gates (per-sketch review, grouping approval, CLAUDE.md routing line).
</process>
