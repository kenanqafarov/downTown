# Phase 1 — Project Audit

- **Unity Version**: `6000.6.7f1`
- **Render Pipeline**: **URP** (`com.unity.render-pipelines.universal` `17.6.0`)
- **Key Packages (44 total)**: `com.unity.render-pipelines.universal`, `com.unity.inputsystem`, `com.unity.cinemachine`, `com.unity.modules.ai`, `com.unity.modules.terrain`, `com.unity.modules.terrainphysics`, `com.unity.pipeline`
- **Scenes (2)**: `Scenes/SampleScene.unity`, `Scenes/StillnessSlice.unity`
- **Prefabs (1)** / **Models (5)**: `Models/aman.fbx`, `Models/cool_man.fbx`, `Models/project-texture.fbx`, `Models/Soldier.fbx`, `Models/tree.fbx`
- **Existing Scripts (19)**: `CharacterImportSetup`, `CoolManPlayerSetup`, `DistopiaSceneSetup`, `ExitGate`, `FlashlightController`, `GTACameraController`, `GameManager`, `HorrorHUD`, `KeyCollectible`, `LifelessMannequinAI`, `MotelAssetImporter`, `PerformanceOptimizer`, `PlayerController`, `PlayerModelSetup`, `ProceduralCharacterAnimator`, `Readme`, `ReadmeEditor`, `RuntimePerfConfig`, `SoldierPlayerSetup`
- **Materials (187 total)**:
  - Missing `_BaseMap` (**2**): `Aluminium 2 panel.mat`, `Tree_trunk.mat`
  - Meshes without UVs (from `Assets/AutoTextures/report.md`, **9** in `project-texture.fbx`): `car_front_bumper.002`, `BézierCurve.001`, `air filter`, `HOLD slider CUTTER.001`, `scatter_obj` helpers.

## Pipeline Recommendation
**Keep URP 17.6.0 (with volumetric-fog/reflection tricks) — do NOT migrate to HDRP:**
- **Pros**: Already configured (`187` URP materials, `StillnessVolumeProfile`, `GTX 1660 / RTX 3050` 60 FPS target easily met); Terrain, Cinemachine 3, and existing scene work out-of-the-box.
- **Cons**: No native HDRP volumetric fog/SSR; instead we use URP exponential + height-fog shader/planes, planar/probe reflections on wet asphalt, and additive light-shaft billboards/halos for identical mood at 60 FPS.
- **HDRP Alternative**: Better out-of-the-box volumetric fog & SSR, but breaks all `187` URP materials and pushes GTX 1660 below 60 FPS in dense snow/forest scenes.
