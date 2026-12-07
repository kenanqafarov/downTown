---
name: code-review
description: Review git diff against Distopia Games TypeScript and Three.js standards. Outputs only issues and severity.
---

# Code Review

1. Run `git diff` (staged/unstaged) and inspect changed files.
2. Check: TypeScript strictness, no magic numbers outside `config.ts`, no render-loop allocations, proper `dispose()`, unit tests present.
3. Output **only** issues with severity (`HIGH`, `MED`, `LOW`) and `path:line`, or `REVIEW: PASS (0 issues)`.
