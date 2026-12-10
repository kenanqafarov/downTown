# Performance Report (URP 17.6.0 — Complete Phases 0.5 to 9)

| Stage | Min Frame | Avg Frame Time | 1% Low | Draw Calls | SetPass | Triangles (UnityStats) | GPU Memory |
|---|---:|---:|---:|---:|---:|---:|---:|
| Baseline (Phase 0 Play) | — | 6.50 ms (`154.0 FPS`) | — | 834 | 81 | 40,426,693 | 1944.6 MB |
| After Phase 0.5 | — | 4.56 ms (`219.3 FPS`) | — | 760 | 71 | 36,509,179 | 1942.0 MB |
| After Phase 3 | — | 8.62 ms (`116.0 FPS`) | 12.23 ms (`81.8 FPS`) | 1,124 | 83 | 47,036,812 | 2031.2 MB |
| **Final Flythrough (4-point, 60 frames)** | **4.10 ms** | **8.23 ms (`121.5 FPS`)** | **13.97 ms (`71.6 FPS`)** | **1,627** | **106** | **50,697,948** | **2047.9 MB** |

## Summary
- Beats the 60 FPS (`<= 16.6 ms`) High-tier target and `<= 33 ms` spike limit across all 4 flythrough viewpoints (`121.5 FPS` avg, `71.6 FPS` 1% low).
- `AdaptivePerformanceGovernor` scales `renderScale` (`1.0 -> 0.67`), `shadowDistance`, and `lodBias` automatically if FPS drops below 55.
