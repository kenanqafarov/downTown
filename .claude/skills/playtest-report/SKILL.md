---
name: playtest-report
description: Run a manual or scripted playtest checklist and log findings to docs/playtests/.
---

# Playtest Report

1. Verify `npm run build` and `npm run test` pass.
2. Run through the Vertical Slice checklist (Boot → Menu → Play → Movement/Camera → Flashlight → Lifeless Models → Collectibles → Win/Lose → Pause/Restart).
3. Save a concise report to `docs/playtests/YYYY-MM-DD.md` with: Build/Commit, Pass/Fail per check, Bugs (severity + repro), and FPS/Draw Calls.
