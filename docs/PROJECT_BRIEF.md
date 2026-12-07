# PROJECT BRIEF — Distopia Games

## 1. Vision
- **Concept**: Realistic-atmosphere 3D Third-Person Horror game with a GTA-style free orbit/follow camera.
- **Core Loop**: Single-player — explore a dark environment, manage flashlight/resources, collect required keys/items to unlock the exit. **Signature Threat**: Unrigged lifeless human models (`FBX`, graybox placeholders initially) stand frozen in the environment and advance toward the player whenever the player moves (freezing when the player stops).
- **Win / Lose**:
  - **Win**: Collect all required items/keys and reach the exit (5–10 min session).
  - **Lose**: Health reaches zero or caught by a moving lifeless model.
- **Art Style & Assets**: Realistic style. User will supply `.fbx` models to replace graybox placeholders (`FBXLoader` + procedural/primitive fallback).

## 2. Scope (Vertical Slice)
- **Must-Have**:
  - GTA-style 3rd-person orbit/follow camera & player controller
  - Graybox placeholders for player, unrigged lifeless enemies, environment, items, and exit — hot-swappable with `.fbx` via `AssetLoader`
  - Motion-triggered lifeless enemy AI (advances when player moves, freezes when player stops)
  - Horror lighting (fog, shadows, flashlight)
  - Item collection + exit win/lose loop
  - HTML/CSS HUD & menus
  - WebAudio SFX hooks
- **Nice-to-Have**: Stamina/battery drain, simple push/evade, post-processing (vignette/grain).
- **Out-of-Scope**: Multiplayer, mobile/touch support, multiple levels, complex inventory/crafting, save system.

## 3. Technical Stack & Budget
- **Language & Bundler**: TypeScript + Vite + `three` + `vitest` + `eslint` + `prettier`.
- **Physics**: Lightweight custom AABB/raycast collision (Rapier-ready architecture).
- **Controls & Targets**: Desktop only (Keyboard + Mouse, PointerLock), 60 FPS target, no mobile support.
- **UI & Hosting**: HTML/CSS overlay; local dev (ready for Vercel/Netlify static deploy).
- **Performance Budget**: 60 FPS desktop, < 200 draw calls, initial load < 5 MB (excluding user `.fbx`).

## 4. Process
- **Autonomy**: `ask-at-phase-gates`
- **Token Budget**: `balanced`
- **Git**: Conventional commits per task (`main`/`dev` branching)
- **Enabled Agents**: Full studio (all 17 agents: Tier 1, Tier 2, Tier 3).
