# UltraRealism Changelog (URP 17.6.0 — Phases 0.5 to 9)

## Backups Created (Outside Assets/)
- `Backups/Main_Redesign.unity`, `Backups/PC_RPAsset.asset`, `Backups/PC_Renderer.asset`, `Backups/RedesignVolumeProfile.asset`

## Phases 0.5 – 3
- `Editor/Phase05_PerfOptimizer.cs`, `Prefabs/LODMeshes/*_LOD1.asset` (36 LOD1 meshes)
- `Scripts/Lighting/LightBudgetManager.cs`, `Editor/Phase1_LightingRealism.cs`, `Volumes/UltraRealism_URP_Volume.asset`
- `Shaders/URP_WetCrackedAsphalt.shader`, `Scripts/Atmosphere/NeonSignFlicker.cs`, `Editor/Phase2_EnvironmentMaterials.cs`
- `Scripts/Atmosphere/FogBreather.cs`, `Editor/Phase3_AtmosphereSetup.cs`

## Phases 4 – 9
- `Shaders/URP_WetCrackedAsphalt.shader` — Upgraded with global `_GlobalWetness`, `_GlobalRainIntensity` animated puddle ripples, and `_GlobalSnowAmount` + `_SnowDeformTex` deformation tracks.
- `Scripts/Weather/WeatherProfileSO.cs`, `WeatherManager.cs`, `SnowDeformationTracker.cs`, `Editor/Phase4_5_WeatherAndSnow.cs` — 5 weather profiles (`1–5`), 2-layer Rain VFX, 512x512 top-down snow deformation RT, player cold breath VFX.
- `Editor/Phase6_7_VehiclesAndCharacters.cs` — Cream clear-coat Gullwing (`#cfc89a`) + exhaust VFX, dark navy clear-coat sedan (`#0e1828`), royal-blue player jacket, NPC1 phone glow, duplicate neon cleanup.
- `Scripts/Camera/CinematicCameraDirector.cs`, `Scripts/Performance/AdaptivePerformanceGovernor.cs`, `Editor/Phase8_9_CameraAndPerf.cs` — Gameplay/Cinematic (`V`) & Photo Mode (`P`), Quality Tiers (`F6-F9`), Adaptive Governor, `F3` Debug HUD.
- `Captures/FrameA_Final_URP.png`, `FrameB_Final_URP.png`, `FrameA_Snowstorm_URP.png`.
