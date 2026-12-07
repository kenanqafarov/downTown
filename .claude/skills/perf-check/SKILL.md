---
name: perf-check
description: Audit Three.js code for draw calls, geometry/material reuse, instancing, shadows, textures, dispose(), and render-loop GC.
---

# Performance Check

Audit the Three.js scene and systems (delegate to `perf-analyst` for deep checks):
- Draw calls < 200 (use `InstancedMesh` for repeats).
- Geometries and materials shared/reused, not recreated per entity.
- Zero `new THREE.*` allocations inside `update()` or `render()`.
- `renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2))`.
- Shadow map sizes reasonable (e.g., 1024x1024).
- All geometries, materials, and textures disposed on scene teardown (`dispose()`).
