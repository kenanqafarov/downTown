# Architectural & Design Decisions

- ADR-001: TypeScript + Vite + Three.js + Vitest + ESLint + Prettier selected for desktop 60 FPS prototype.
- ADR-002: Custom lightweight AABB/raycast collision used first; Rapier-ready interface if needed later.
- ADR-003: Graybox primitives used for all entities behind AssetLoader, hot-swappable with user `.fbx` models.
- ADR-004: Unrigged static `.fbx` models used for enemies, driven procedurally like lifeless mannequins on player movement.
