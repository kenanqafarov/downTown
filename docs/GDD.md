# Game Design Document (GDD) v0 — Distopia Games

## 1. High Concept & Pillars
- **Genre**: 3D Third-Person Psychological Horror (Desktop, Web/Three.js).
- **Core Loop**: Explore a dark, fog-shrouded urban/indoor-courtyard sector using a GTA-style third-person orbit camera and flashlight; collect **3 Keys** to unlock the **Exit Gate** while surviving **Lifeless Models** that advance only when you move.
- **Pillars**:
  1. **Motion-Triggered Dread**: Moving is required to progress, but every step wakes the lifeless figures.
  2. **GTA-Style Spatial Awareness**: Free orbit camera lets the player peek behind and around corners while stopped.
  3. **Graybox-to-FBX Parity**: All entities work with graybox primitives and swap seamlessly to user-supplied `.fbx` models.

## 2. Mechanic Specs

### 2.1 Player Movement & Stamina
- **Intent**: Responsive grounded movement with risk/reward sprinting.
- **Rules**:
  - `WASD` / Arrow keys move relative to camera yaw.
  - `Shift` sprints (faster movement, drains stamina; regenerates when standing or walking).
  - Player is considered **moving** when horizontal speed `> 0.1 m/s`.
- **Edge Cases**: Tab hidden pauses loop; hitting walls slides along AABB collision normal.
- **Tuning (`config.ts`)**: `walkSpeed = 4.2`, `sprintSpeed = 7.0`, `staminaMax = 100`, `staminaDrainPerSec = 28`, `staminaRegenPerSec = 18`.
- **Acceptance**: Player moves smoothly relative to camera yaw, collides with walls, and emits `player:moving` state.

### 2.2 GTA-Style Third-Person Camera
- **Intent**: Smooth over-the-shoulder / behind-character orbit camera with mouse look.
- **Rules**:
  - Click canvas locks pointer (`PointerLock`).
  - Mouse `X/Y` orbits yaw (`360°`) and clamped pitch (`-35°` to `+60°`).
  - Camera follows player position with smooth damping and basic wall-clip pull-in ray/clamp.
- **Edge Cases**: Unlocking pointer (`Esc`) pauses or releases cursor without NaN angles.
- **Tuning (`config.ts`)**: `cameraDistance = 4.5`, `cameraHeight = 1.7`, `cameraSensitivity = 0.0022`, `cameraPitchMin = -0.6`, `cameraPitchMax = 1.05`.
- **Acceptance**: Camera orbits freely around stationary or moving player without jitter or clipping through outer walls.

### 2.3 Motion-Triggered Lifeless Models (Signature Threat)
- **Intent**: Uncanny, unrigged human figures that feel like dead statues until the player moves.
- **Rules**:
  - Enemies spawn in frozen poses at key sightlines and corridors.
  - **When player is moving**: Active enemies within `activationRadius` rotate jerkily toward the player and slide/step forward (`mannequinSpeed`), with subtle unnatural tilt/bobbing (no skeletal animation).
  - **When player stops**: Enemies immediately freeze in place.
  - **Contact / Catch**: If an enemy enters `catchRadius` (`0.85 m`), player takes damage (`100` instant or `34` per hit with brief knockback/invulnerability — **Vertical Slice default: 3 hits = 34 damage + 1.2s i-frames** so player feels panic before GameOver).
- **Edge Cases**: Enemies respect wall AABB collisions; frozen enemies do not deal damage while player is stationary outside `catchRadius`.
- **Tuning (`config.ts`)**: `enemyActivationRadius = 18`, `enemyMoveSpeed = 3.1`, `enemyCatchRadius = 0.85`, `enemyDamage = 34`, `playerInvulnSec = 1.2`.
- **Acceptance**: Moving player causes nearby enemies to advance; stopping freezes them immediately.

### 2.4 Flashlight & Horror Atmosphere
- **Intent**: Tight visibility cone in dark fog so the player must sweep the camera to spot frozen figures.
- **Rules**:
  - `F` toggles flashlight (`SpotLight` attached to camera/player aim direction).
  - Battery drains slowly while ON (`batteryMax = 100`, `batteryDrainPerSec = 2.0`), rechargeable/forgiving enough for a 5–10 min run (auto-flickers below 15%, dim fallback glow if 0%).
- **Tuning (`config.ts`)**: `fogDensity = 0.065`, `flashlightIntensity = 6.5`, `flashlightAngle = 0.52`, `flashlightDistance = 24`.
- **Acceptance**: `F` toggles light + audio click; dark scene has clear fog depth and cast shadows.

### 2.5 Collectibles, Exit & Win/Lose Loop
- **Intent**: Clear 5–10 minute vertical slice objective.
- **Rules**:
  - **3 Keys** placed in distinct map zones; walking within `1.4 m` (or pressing `E`) collects key and updates HUD (`Keys: X / 3`).
  - **Exit Gate** unlocks when `keys === 3`; entering Exit Zone triggers `Win`.
  - **Health <= 0** triggers `GameOver (Lose)`.
- **Acceptance**: Collecting 3 keys unlocks exit; reaching unlocked exit shows Win screen with Restart; 0 HP shows Lose screen with Restart.

## 3. Level Layout (Vertical Slice — 1 Map)
- **Size**: `48m x 48m` enclosed dark courtyard/corridor blockout (`downTown` alleyways + central plaza + 3 side wings).
- **Entities**: 1 Player spawn, 3 Key pickups (one per wing), 1 Locked Exit Gate, 6–8 Lifeless Model placements along sightlines and return paths.
