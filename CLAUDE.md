# Distopia Games — Studio Rules

- **User language**: Azerbaijani. **Code/docs/agents/skills**: English.
- **Caveman mode**: Default ON for status/chat (`DONE: … | NEXT: … | BLOCKED: …`). Never compress code, file paths, errors, warnings, or questions.
- **Phase gates**: Never skip phases. Run `phase-gate` and wait for user approval before advancing.

## Delegation Rules
1. Main orchestrator never writes large code itself — delegate to specialists in `.claude/agents/`.
2. Independent tasks → spawn subagents in parallel in one message.
3. Subagent returns a **summary only** (what changed, file paths, open issues, ≤15 lines). Never paste full files.
4. Design conflict → `creative-director`; tech conflict → `technical-director`; scope conflict → `producer`.

## Token Management Rules
1. **Read less**: Grep/Glob first, then Read with `offset/limit`. Never read whole large files or `node_modules`/`dist`.
2. **Delegate exploration** to `explorer` (haiku); only its short summary enters main context.
3. **One task per context**: after each task → run `handoff`, suggest `/clear` or `/compact` when heavy.
4. **Docs are memory**: decisions in `docs/DECISIONS.md` (1 line each), state in `docs/STATE.md`. Link docs instead of repeating.
5. **No re-reading** files just edited; trust tool success.
6. **Batch** independent tool calls in one turn.
7. **Plans short**: ≤8 bullets. No essays.
8. **Subagent outputs capped** at ~15 lines unless user asks for more.
9. **Don't paste** large code/logs; reference `path:line`.
10. Warn user before expensive steps (large refactors, many parallel agents) unless full-auto.
11. Prefer cheap model (`haiku`) for mechanical/search work.

## Engineering Standards
- TypeScript + Vite + `three` + `vitest` + `eslint` + `prettier`.
- Fixed timestep (60 Hz) logic + `requestAnimationFrame` render; clamp delta; pause on tab hidden.
- Separation: `core/`, `systems/`, `entities/`, `scenes/`, `ui/`, `utils/`. Event bus + StateMachine (`Boot → Menu → Play → Pause → GameOver`).
- Graybox-first: all entities use procedural/primitive fallbacks behind `AssetLoader` (`FBXLoader` ready for user `.fbx` drop-in).
- Performance: reuse geometries/materials, `InstancedMesh`, pooling, zero render-loop allocations, pixelRatio ≤2, `dispose()` on teardown.
- Budget: 60 FPS desktop, <200 draw calls, <5 MB initial load (excluding user `.fbx`).
- Config in `src/core/config.ts`. Debug overlay via `?debug=1`. Unit tests for non-WebGL logic. Lint + format before commit.
