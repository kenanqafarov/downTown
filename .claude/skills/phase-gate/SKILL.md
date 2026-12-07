---
name: phase-gate
description: Verify exit criteria of the current phase, show a 5-line status in Azerbaijani, and wait for user approval before moving on.
---

# Phase Gate

1. Check exit criteria for the current phase in `docs/STATE.md`.
2. Verify required docs/build/tests pass.
3. Show the user a **5-line status** in **Azerbaijani** summarizing:
   - Current phase & what was completed
   - Verification results (build/tests/lint)
   - Next phase summary
4. **Stop and wait** for explicit user approval before advancing.
