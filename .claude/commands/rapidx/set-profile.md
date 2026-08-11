---
name: rapidx:set-profile
description: "[RapidX] Switch model profile for RapidX agents (quality/balanced/budget/inherit)"
argument-hint: <profile (quality|balanced|budget|inherit)>
allowed-tools:
  - Bash
---
<objective>
Switch model profile for RapidX agents (quality/balanced/budget/inherit)
</objective>

<process>
Show the following output to the user verbatim, with no extra commentary:

!`node "$HOME/.claude/get-things-done/bin/rapidx-tools.cjs" config-set-model-profile $ARGUMENTS --raw`
</process>
