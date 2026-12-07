# Distopia Games — STILLNESS (Three.js Horror Prototype)

3D Third-Person Psychological Horror vertical slice built with TypeScript, Vite, and Three.js.

## Gameplay & Controls
- **Goal**: Collect **3 Keys** across the dark sector and reach the unlocked **Exit Gate** (green).
- **Threat**: Unrigged **Lifeless Models** stand frozen in the dark and advance toward you **only when you move**. Stop moving to freeze them.
- **Controls (Desktop)**:
  - `WASD` / `Arrow Keys`: Move
  - `Shift`: Sprint (uses Stamina)
  - `Mouse`: Orbit GTA-style 3rd-person camera (click **ENTER SECTOR** to lock pointer)
  - `F`: Toggle Flashlight
  - `F3` or `?debug=1`: Toggle FPS & Draw Calls overlay
  - `Esc`: Pause

## Replacing Graybox Models with `.fbx`
Drop your `.fbx` files into `public/assets/`:
- `public/assets/player.fbx` — main character model
- `public/assets/mannequin.fbx` — unrigged lifeless enemy model
- `public/assets/key.fbx` — collectible key model

`AssetLoader` automatically normalizes scale and shadows, falling back to graybox primitives if a file is absent.

## Development & Build
```bash
npm install
npm run dev          # Local dev server (http://localhost:5173)
npm run test         # Vitest unit tests
npm run lint         # ESLint check
npm run format:check # Prettier check
npm run build        # TypeScript check + production bundle in dist/
```

## Deploy (Vercel / Netlify)
- **Build Command**: `npm run build`
- **Output Directory**: `dist`
- Static SPA with zero backend dependencies.

## Known Issues
- Optional `/assets/*.fbx` probes log a browser 404 in DevTools until `.fbx` files are placed in `public/assets/`; graybox fallbacks activate automatically.
- Single vertical-slice level; no persistent save system or mobile touch controls (by design).
