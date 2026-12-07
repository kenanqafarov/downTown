---
name: implement-task
description: Execute one task ID from docs/BACKLOG.md: delegate to owner agent, run tests, lint, format, and commit.
---

# Implement Task

1. Pick one `todo` task ID from `docs/BACKLOG.md`; mark `in_progress`.
2. Delegate implementation to the assigned specialist agent.
3. Run `npm run test`, `npm run lint`, and `npm run build`.
4. Run `code-review` (and `perf-check` if rendering/loop touched).
5. Mark task `done` in `docs/BACKLOG.md`, update `docs/STATE.md` (`handoff`), and commit with conventional commit message.
