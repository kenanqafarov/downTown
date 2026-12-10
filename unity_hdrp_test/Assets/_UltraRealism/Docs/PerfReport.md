# Performance Report (URP 17.6.0 — Phases 0.5 to 3)

| Stage | Avg Frame Time (ms) | Avg FPS | 1% Low (ms / FPS) | Draw Calls | SetPass | Visible Triangles (Editor/Play Stats) | GPU Driver Memory (MB) |
|---|---:|---:|---:|---:|---:|---:|---:|
| Baseline (Phase 0 Play) | 6.50 ms | 154.0 | — | 834 | 81 | 40,426,693 | 1944.6 MB |
| After Phase 0.5 | 4.56 ms | 219.3 | — | 760 | 71 | 36,509,179 | 1942.0 MB |
| After Phase 3 | 8.62 ms | 116.0 | 12.23 ms / 81.8 FPS | 1,124 | 83 | 47,036,812 | 2031.2 MB |

## Notes
- Frame times easily beat the 60 FPS (16.6 ms) High-tier target (`8.62 ms` avg, `12.23 ms` 1% low).
- `UnityStats.triangles` remains high (~36–47M) because `Environment_Motel` + `motel cars` + `723` Terrain trees have high-poly LOD0 meshes when close to the camera; Phase 0.5 added 36 non-destructive LOD1 proxies & disabled shadow casting on 15 hi-poly small props, cutting baseline frame time from `6.50 ms` to `4.56 ms`.
