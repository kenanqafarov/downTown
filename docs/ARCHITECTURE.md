# Architecture v0 — Distopia Games

## 1. Module Boundaries
- `src/core/`
  - `config.ts`: Centralized tuning constants (player, camera, enemy, lighting, audio).
  - `events.ts`: Typed `EventBus` for decoupled communication (`player:move`, `key:collected`, `player:damaged`, `flashlight:toggle`, `game:win`, `game:lose`).
  - `stateMachine.ts`: `Boot -> Menu -> Play -> Pause -> GameOver`.
  - `gameLoop.ts`: Fixed `60 Hz` `fixedUpdate` + `requestAnimationFrame` `render`, delta clamp, tab-hidden pause.
  - `input.ts`: Action-mapped keyboard + PointerLock mouse delta.
  - `assetLoader.ts`: `FBXLoader` with caching + graybox fallback factory (`loadFBXOrFallback`).
- `src/entities/`
  - `grayboxFactory.ts`: Shared geometries/materials for graybox Player, LifelessModel, Key, ExitGate, and Level walls/floor.
  - `player.ts`: Player mesh/group, health, stamina, velocity, `isMoving` flag.
  - `lifelessModel.ts`: Unrigged enemy entity (procedural stiff step/tilt, freeze/advance state).
  - `worldProps.ts`: Collectibles (keys) and ExitGate state.
- `src/systems/`
  - `cameraSystem.ts`: GTA-style 3rd-person orbit/follow camera + wall-clip clamp.
  - `collisionSystem.ts`: Lightweight 2D/3D AABB static wall collision & sliding resolution.
  - `enemyAISystem.ts`: Updates all `LifelessModel` entities based on `player.isMoving` and distance.
  - `audioSystem.ts`: WebAudio procedural horror ambience, footsteps, mannequin scrape, flashlight click, pickup, win/lose stings.
- `src/scenes/`
  - `gameScene.ts`: Owns Three.js `Scene`, `PerspectiveCamera`, `WebGLRenderer`, horror lighting/fog/flashlight, level blockout, entity lifecycle, and full `dispose()`.
- `src/ui/`
  - `hud.ts`: HTML/CSS overlay (Health bar, Stamina bar, Battery, Keys `0/3`, Crosshair/Prompt).
  - `menus.ts`: Start Menu, Pause Menu (`Esc`), Win/Lose GameOver screen with Restart.
  - `debugOverlay.ts`: FPS + Draw Calls (`?debug=1` or toggle).

## 2. Graybox-to-FBX Swap Contract
- Every visual entity attaches its mesh/model under a root `THREE.Group` with pivot at ground `y = 0`.
- `AssetLoader.loadFBXOrFallback('/assets/player.fbx', createGrayboxPlayer)` returns a normalized `THREE.Group` (auto-scaled to target height, `castShadow = true`, `receiveShadow = true`).
- Dropping `player.fbx`, `mannequin.fbx`, or `key.fbx` into `public/assets/` automatically replaces the graybox primitive with zero gameplay code changes.

## 3. Performance & Disposal Rules
- Share `BufferGeometry` and `Material` instances across walls, floors, and repeated props (or `InstancedMesh` for wall segments).
- Pre-allocate scratch `THREE.Vector3` objects at module/class level; **zero** `new THREE.Vector3()` inside `fixedUpdate()` or `render()`.
- Cap `renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2))`, shadow map `1024x1024`.
- `GameScene.dispose()` disposes all geometries, materials, textures, and detaches DOM/event listeners.
