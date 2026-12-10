# UltraRealism Changelog (URP 17.6.0 — Phases 0.5 to 3)

## Backups Created (Outside Assets/)
- `Backups/Main_Redesign.unity`
- `Backups/PC_RPAsset.asset`
- `Backups/PC_Renderer.asset`
- `Backups/RedesignVolumeProfile.asset`

## New Files in `Assets/_UltraRealism/`
- `Editor/Phase05_PerfOptimizer.cs` — Non-destructive LODGroup + LOD1 decimated proxy generator, shadow-caster culling on micro-props, texture streaming/2K cap.
- `Prefabs/LODMeshes/*_LOD1.asset` — 36 non-destructive LOD1 decimated meshes.
- `Scripts/Lighting/LightBudgetManager.cs` — Runtime <= 8 shadowed light budget manager.
- `Editor/Phase1_LightingRealism.cs` — URP blue-hour Trilight ambient, Moon key, 5x 2700K porch spots, 2x 6500K windows, Neon key, ReflectionProbe, ACES Volume.
- `Volumes/UltraRealism_URP_Volume.asset` — URP Volume profile (ACES, Bloom, ColorAdjustments, LiftGammaGain, WhiteBalance, Vignette, FilmGrain, ChromaticAberration).
- `Shaders/URP_WetCrackedAsphalt.shader` — Custom URP shader for wet cracked asphalt, puddles, and neon streak reflections.
- `Scripts/Atmosphere/NeonSignFlicker.cs` — 80–150 ms neon dips & E/L buzz.
- `Editor/Phase2_EnvironmentMaterials.cs` — Wet cracked asphalt apron, weathered lap siding textures/material, frosted window, 3D tube MOTEL neon sign + rusted lattice, palm foliage material.
- `Scripts/Atmosphere/FogBreather.cs` — +/-15% 90s fog density breathing.
- `Editor/Phase3_AtmosphereSetup.cs` — Blue-teal exponential fog (#3d5260), red neon in-scatter halo, 5x porch light shaft cards, LightCatchingMist_VFX.
- `Captures/FrameA_Gameplay.png`, `Captures/FrameB_Cinematic.png` — Reference camera captures.
