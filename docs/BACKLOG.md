# Backlog — Distopia Games

| ID | Task | Owner | Files Touched | Acceptance Test | Status |
|---|---|---|---|---|---|
| T-001 | Studio scaffold & empty Three.js scene | `engine-programmer` | `src/core/*`, `src/scenes/scaffoldScene.ts` | Rotating cube + FPS overlay, build/test pass | `done` |
| T-002 | Tuning config, graybox factory & AABB collision | `systems-designer`, `gameplay-programmer` | `src/core/config.ts`, `src/entities/grayboxFactory.ts`, `src/systems/collisionSystem.ts`, `tests/collision.test.ts` | AABB slide tests pass in Vitest | `todo` |
| T-003 | Player controller & GTA-style orbit camera | `gameplay-programmer` | `src/entities/player.ts`, `src/systems/cameraSystem.ts` | WASD camera-relative move + Shift sprint + PointerLock orbit | `todo` |
| T-004 | Dark level blockout, horror lighting, fog & flashlight | `level-designer`, `graphics-programmer` | `src/scenes/gameScene.ts`, `src/core/config.ts` | 48x48m alley blockout, `F` toggles SpotLight, <200 draw calls | `todo` |
| T-005 | Motion-triggered lifeless model AI & damage | `gameplay-programmer`, `technical-artist` | `src/entities/lifelessModel.ts`, `src/systems/enemyAISystem.ts`, `tests/enemyAI.test.ts` | Enemies advance only when player moves, freeze on stop; Vitest pass | `todo` |
| T-006 | Collectibles (3 Keys), Exit Gate & Win/Lose loop | `gameplay-programmer` | `src/entities/worldProps.ts`, `src/scenes/gameScene.ts`, `tests/progression.test.ts` | 3 keys unlock exit; exit=Win, 0 HP=Lose | `todo` |
| T-007 | HTML/CSS HUD, Start/Pause/GameOver menus & debug toggle | `ui-programmer` | `src/ui/hud.ts`, `src/ui/menus.ts`, `src/main.ts`, `index.html` | All state transitions work, HUD reflects HP/stamina/keys | `todo` |
| T-008 | WebAudio procedural horror SFX & ambience | `audio-designer` | `src/systems/audioSystem.ts`, `src/scenes/gameScene.ts` | Ambience, click, footsteps, mannequin scrape, win/lose stings | `todo` |
| T-009 | Vertical slice QA playtest & Three.js perf audit | `qa-tester`, `perf-analyst` | `docs/playtests/*` | 60 FPS desktop, <200 draw calls, zero leaks on restart | `todo` |
