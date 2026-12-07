---
name: token-budget
description: Enforce token discipline rules from CLAUDE.md and suggest /compact or /clear when context grows heavy.
---

# Token Budget

1. Check if context is getting heavy (long session or multiple completed tasks).
2. Enforce `CLAUDE.md` token rules: Grep/Glob before Read, delegate search to `explorer`, no re-reading edited files, cap subagent summaries at ≤15 lines.
3. After each completed task, run `handoff` (`docs/STATE.md`) and suggest `/compact` or `/clear`.
4. Warn user before expensive operations (large refactors, many parallel agents).
