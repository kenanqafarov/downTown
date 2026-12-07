---
name: clarify
description: Re-run the clarification gate before planning any new feature or task. Trigger whenever ≥1 material ambiguity exists.
---

# Clarify Gate

1. Check if the feature/task has any material ambiguity (scope, UX, edge cases, tuning, asset needs).
2. If ≥1 ambiguity exists, ask batched multiple-choice questions via `AskUserQuestion` (max 4 per call) in **Azerbaijani**. Do NOT assume.
3. Once resolved, output a **5-line confirmed spec** in English and proceed to planning.
