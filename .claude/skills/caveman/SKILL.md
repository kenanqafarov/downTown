---
name: caveman
description: Ultra-terse output compression mode. Toggle with /caveman on|off|lite|full.
---

# Caveman Mode

Default: **ON** for status updates and agent replies.

## Rules
- Drop filler, greetings, apologies, restating the question, and recaps.
- Format: `DONE: … | NEXT: … | BLOCKED: …`
- Lists over paragraphs; no tables unless comparing ≥3 items.
- **Never compress**: code correctness, file paths, errors, destructive warnings, or questions to the user.
- Modes: `off` (normal prose), `lite` (trimmed grammatical), `full` (max terse fragments).
