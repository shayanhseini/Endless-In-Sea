# Graph Report - Scripts  (2026-12-20)

## Corpus Check
- 71 files · ~43,491 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 91 file(s) not represented in the graph (top: .meta 91)
- WARNING: 91 of 162 files seen (56%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 966 nodes · 2304 edges · 51 communities (22 shown, 29 thin omitted)
- Extraction: 95% EXTRACTED · 5% INFERRED · 0% AMBIGUOUS · INFERRED: 119 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `5a8dc56a`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- SeaUIController
- Transform
- GameAudioController
- CameraTransitionController
- SeaWebcamWheelTracker
- UIManager
- ShieldController
- SeaDynamicAudioController
- SeaCombatHUDFeedback
- RectTransform
- SeaWaveField
- CameraWaterSplashController
- DifficultyManager
- GameManager
- PooledObject
- Missile
- WorldMovementManager
- PlaneController
- ChunkManager
- SeaWorldCurvatureController
- SpeedPowerUpController
- SeaSteerButton
- AirDefenseController
- SeaBoatSprayVFX
- WorldChunk
- WebGLAdaptiveQuality
- MonoBehaviour
- WorldChunk.ResetContent
- CinematicProgressSceneBuilder
- ChunkContent
- GameEvents
- SeaSurfaceScroller
- FadeController
- ContentGenerator
- Coin
- DroneLightFader
- PlaneController.Awake
- PersianGulfHorizonManager
- GameOverController
- GroundDefenceHolder.ResetMissile
- PlaneDeathController
- SpeedLineController
- GameDifficulty
- GameState
- PauseController
- PropellerController

## God Nodes (most connected - your core abstractions)
1. `SeaUIController` - 84 edges
2. `GameManager` - 67 edges
3. `SeaWebcamWheelTracker` - 51 edges
4. `PlaneController` - 50 edges
5. `SeaCombatHUDFeedback` - 42 edges
6. `UIManager` - 42 edges
7. `DifficultyManager` - 42 edges
8. `WorldMovementManager` - 42 edges
9. `CameraTransitionController` - 41 edges
10. `ShieldController` - 39 edges

## Surprising Connections (you probably didn't know these)
- `AirDefenseController` --references--> `Missile`  [EXTRACTED]
  Assets/Scripts/Air Defence/AirDefenseController.cs → Assets/Scripts/Air Defence/Missile.cs
- `GroundDefenceHolder` --references--> `Missile`  [EXTRACTED]
  Assets/Scripts/Air Defence/GroundDefenceHolder.cs → Assets/Scripts/Air Defence/Missile.cs
- `GroundDefenceHolder` --references--> `Radar`  [EXTRACTED]
  Assets/Scripts/Air Defence/GroundDefenceHolder.cs → Assets/Scripts/Air Defence/Radar.cs
- `CameraTransitionController` --references--> `GameManager`  [EXTRACTED]
  Assets/Scripts/Camera/CameraTransitionController.cs → Assets/Scripts/World/Manager/GameManager.cs
- `SeaUIController` --references--> `CameraTransitionController`  [EXTRACTED]
  Assets/Scripts/Sea/SeaUIController.cs → Assets/Scripts/Camera/CameraTransitionController.cs

## Import Cycles
- None detected.

## Communities (51 total, 29 thin omitted)

### Community 0 - "SeaUIController"
Cohesion: 0.06
Nodes (4): SeaLeaderboardManager, RecordWrapper, TimeRecordEntry, SeaUIController

### Community 1 - "Transform"
Cohesion: 0.06
Nodes (12): CinematicCameraFollow, PlaneInteraction, IsInvulnerable, ShieldPickup, SpeedPowerUpPickup, StartChunkEnvironment, FinalGroundTrigger, FinallTarget (+4 more)

### Community 2 - "GameAudioController"
Cohesion: 0.07
Nodes (11): VesselType, Speedboat, USV, VesselSelectionManager, CurrentVessel, HasLoadedSelection, Instance, SelectedVessel (+3 more)

### Community 3 - "CameraTransitionController"
Cohesion: 0.09
Nodes (8): CameraTransitionController, IsTransitioning, PendingTopVisionArrival, PendingTopVisionRestartArrival, PlaneCameraController, DroneHover, DroneTargetMover, BasePosition

### Community 5 - "SeaWebcamWheelTracker"
Cohesion: 0.10
Nodes (4): SeaWebcamWheelTracker, HasWebcamHardware, IsCameraRunning, TrackingEnabled

### Community 7 - "ShieldController"
Cohesion: 0.11
Nodes (3): ShieldController, IsActive, RemainingTime

### Community 8 - "SeaDynamicAudioController"
Cohesion: 0.14
Nodes (3): SeaDynamicAudioController, Instance, GameMusicController

### Community 11 - "SeaWaveField"
Cohesion: 0.09
Nodes (6): SeaFloatingItem, SeaWaveField, Instance, ScrolledDistance, SeaLevel, FinalSequenceController

### Community 12 - "CameraWaterSplashController"
Cohesion: 0.15
Nodes (4): CameraWaterSplashController, Instance, LensDroplet, MistPuff

### Community 13 - "DifficultyManager"
Cohesion: 0.10
Nodes (17): DifficultyManager, CoinCount, CurrentDifficulty, CurrentProgress, EasyBaseSpeed, EasyMaxSpeed, HardBaseSpeed, HardMaxSpeed (+9 more)

### Community 14 - "GameManager"
Cohesion: 0.09
Nodes (15): GameManager, AutoRestartNextRound, CourseProgress, CurrentGroundType, Distance, ElapsedTime, GameDuration, Instance (+7 more)

### Community 15 - "PooledObject"
Cohesion: 0.15
Nodes (9): ObjectPool, PooledObject, PoolType, PoolManager, InitialChunkCount, PoolConfig, PoolType, Coin (+1 more)

### Community 17 - "WorldMovementManager"
Cohesion: 0.11
Nodes (8): WorldMovingEffect, WorldMovementManager, BaseWorldSpeed, IsMovementEnabled, RealSpeed, SpeedMultiplier, VesselSpeedMultiplier, WorldSpeed

### Community 18 - "PlaneController"
Cohesion: 0.12
Nodes (7): PlaneController, ActiveProfile, ActiveVesselType, CurrentLateralNormalized, CurrentRollDeg, Input, SeaIslandDeflector

### Community 19 - "ChunkManager"
Cohesion: 0.14
Nodes (3): ChunkManager, InitialChunkCount, Instance

### Community 20 - "SeaWorldCurvatureController"
Cohesion: 0.17
Nodes (6): SeaWorldCurvatureController, CurrentCurvature, CurrentHeadingDeg, Instance, NormalizedCurve, TravelDistance

### Community 21 - "SpeedPowerUpController"
Cohesion: 0.20
Nodes (4): SpeedPowerUpController, Duration, IsActive, RemainingTime

### Community 25 - "WorldChunk"
Cohesion: 0.23
Nodes (3): WorldChunk, FinalTarget, Length

### Community 27 - "MonoBehaviour"
Cohesion: 0.20
Nodes (3): DroneEngine, SelfRotate, FinalTargetMissedTrigger

### Community 28 - "WorldChunk.ResetContent"
Cohesion: 0.24
Nodes (4): GroundType, Desert, Dirt, Sea

### Community 45 - "GameDifficulty"
Cohesion: 0.40
Nodes (4): GameDifficulty, Easy, Hard, Normal

### Community 47 - "GameState"
Cohesion: 0.40
Nodes (5): GameState, GameOver, Playing, Victory, Waiting

## Knowledge Gaps
- **93 isolated node(s):** `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival`, `IsTransitioning`, `BasePosition` (+88 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 231 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **29 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `SeaUIController` connect `SeaUIController` to `Color`, `GameAudioController`, `CameraTransitionController`, `unityengine`, `FadeController`, `UIManager`, `Transform`, `ShieldController`, `RectTransform`, `DifficultyManager`, `GameManager`, `WorldMovementManager`, `PlaneController`, `SpeedPowerUpController`, `MonoBehaviour`?**
  _High betweenness centrality (0.149) - this node is a cross-community bridge._
- **What connects `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival` to the rest of the system?**
  _93 weakly-connected nodes found - possible missing edges._
- **Should `SeaUIController` be split into smaller, more focused modules?**
  _Cohesion score 0.06022408963585434 - nodes in this community are weakly interconnected._
- **Why does `GameManager` connect `GameManager` to `SeaUIController`, `Transform`, `GameAudioController`, `CameraTransitionController`, `unityengine`, `UIManager`, `SeaCombatHUDFeedback`, `RectTransform`, `WorldMovementManager`, `ChunkManager`, `SeaWorldCurvatureController`, `SpeedPowerUpController`, `MonoBehaviour`, `WorldChunk.ResetContent`, `GameEvents`, `FadeController`, `Coin`, `GameManager.GameOver`, `GameManager.RestartGame`, `GameState`?**
  _High betweenness centrality (0.122) - this node is a cross-community bridge._
- **Should `Transform` be split into smaller, more focused modules?**
  _Cohesion score 0.05654761904761905 - nodes in this community are weakly interconnected._
- **Why does `PlaneController` connect `PlaneController` to `SeaUIController`, `Transform`, `GameAudioController`, `CameraTransitionController`, `unityengine`, `PlaneController.Awake`, `SeaDynamicAudioController`, `SeaWaveField`, `CameraWaterSplashController`, `PlaneController.UpdateBuoyancyAndAttitude`, `WorldMovementManager`, `SeaWorldCurvatureController`, `SpeedPowerUpController`, `SeaSteerButton`, `SeaBoatSprayVFX`, `MonoBehaviour`?**
  _High betweenness centrality (0.078) - this node is a cross-community bridge._
- **Should `GameAudioController` be split into smaller, more focused modules?**
  _Cohesion score 0.06693877551020408 - nodes in this community are weakly interconnected._