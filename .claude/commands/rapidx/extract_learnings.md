---
name: rapidx:extract-learnings
description: "[RapidX] Extract decisions, lessons, patterns, and surprises from completed phase artifacts"
argument-hint: <phase-number>
allowed-tools:
  - Read
  - Write
  - Bash
  - Grep
  - Glob
  - Agent
---
<objective>
Extract structured learnings from completed phase artifacts (PLAN.md, SUMMARY.md, VERIFICATION.md, UAT.md, STATE.md) into a LEARNINGS.md file that captures decisions, lessons learned, patterns discovered, and surprises encountered.
</objective>

<execution_context>
@~/.claude/get-things-done/workflows/extract_learnings.md
</execution_context>

<process>
Execute the extract-learnings workflow from @~/.claude/commands/rapidx/extract-learnings.md end-to-end.
Preserve all workflow gates.
</process>
