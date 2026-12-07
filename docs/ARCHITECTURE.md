# Architecture — Distopia Games

> Status: v0 Skeleton (populated in Phase 3 Pre-Production)

## Directory Layout
- `src/core/` — `GameLoop` (fixed 60 Hz timestep), `InputManager`, `EventBus`, `StateMachine`, `AssetLoader` (`FBXLoader` + graybox fallback), `Config`
- `src/systems/` — Gameplay systems (player motion, lifeless AI, collision, audio, flashlight)
- `src/entities/` — Player, LifelessModel, Collectible, ExitZone
- `src/scenes/` — Three.js scene lifecycle + `dispose()` teardown
- `src/ui/` — HTML/CSS HUD, menus, debug FPS overlay (`?debug=1`)
- `src/utils/` — Math, pooling, disposal helpers
