# Graph Report - Scripts  (2026-12-20)

## Corpus Check
- 71 files · ~43,470 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 91 file(s) not represented in the graph (top: .meta 91)
- WARNING: 91 of 162 files seen (56%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 966 nodes · 2306 edges · 49 communities (22 shown, 27 thin omitted)
- Extraction: 95% EXTRACTED · 5% INFERRED · 0% AMBIGUOUS · INFERRED: 119 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `df1e9564`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- SeaUIController
- Missile
- GameAudioController
- CameraTransitionController
- SeaWebcamWheelTracker
- UIManager
- SeaDynamicAudioController
- ShieldController
- PooledObject
- DifficultyManager
- SeaCombatHUDFeedback
- RectTransform
- CameraWaterSplashController
- GameManager
- PlaneController
- WorldMovementManager
- ChunkManager
- SeaWorldCurvatureController
- SpeedPowerUpController
- Transform
- MonoBehaviour
- SeaSteerButton
- SeaWaveField
- ChunkContent
- SeaBoatSprayVFX
- WorldChunk
- GroundDefenceHolder.ResetMissile
- WebGLAdaptiveQuality
- GameEvents
- CinematicProgressSceneBuilder
- DroneTargetMover
- SeaSurfaceScroller
- FinalSequenceController
- FadeController
- Coin
- DroneLightFader
- PlaneController.Awake
- PersianGulfHorizonManager
- SpeedLineController
- GameOverController
- CinematicCameraFollow
- PlaneDeathController
- SeaFloatingItem
- FloatingObject
- GameState
- StartChunkEnvironment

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
- `GroundDefenceHolder` --references--> `Missile`  [EXTRACTED]
  Assets/Scripts/Air Defence/GroundDefenceHolder.cs → Assets/Scripts/Air Defence/Missile.cs
- `GroundDefenceHolder` --references--> `Radar`  [EXTRACTED]
  Assets/Scripts/Air Defence/GroundDefenceHolder.cs → Assets/Scripts/Air Defence/Radar.cs
- `CameraTransitionController` --references--> `GameManager`  [EXTRACTED]
  Assets/Scripts/Camera/CameraTransitionController.cs → Assets/Scripts/World/Manager/GameManager.cs
- `SeaUIController` --references--> `CameraTransitionController`  [EXTRACTED]
  Assets/Scripts/Sea/SeaUIController.cs → Assets/Scripts/Camera/CameraTransitionController.cs
- `UIManager` --references--> `CameraTransitionController`  [EXTRACTED]
  Assets/Scripts/UI/UIManager.cs → Assets/Scripts/Camera/CameraTransitionController.cs

## Import Cycles
- None detected.

## Communities (49 total, 27 thin omitted)

### Community 0 - "SeaUIController"
Cohesion: 0.06
Nodes (4): SeaLeaderboardManager, RecordWrapper, TimeRecordEntry, SeaUIController

### Community 1 - "Missile"
Cohesion: 0.05
Nodes (11): AirDefenseController, Missile, IsActivelyHoming, Radar, PlaneInteraction, IsInvulnerable, ShieldPickup, SpeedPowerUpPickup (+3 more)

### Community 3 - "GameAudioController"
Cohesion: 0.07
Nodes (8): VesselSelectionManager, CurrentVessel, HasLoadedSelection, Instance, SelectedVessel, VesselSelectionUIController, DifficultyUIController, GameAudioController

### Community 4 - "CameraTransitionController"
Cohesion: 0.12
Nodes (5): CameraTransitionController, IsTransitioning, PendingTopVisionArrival, PendingTopVisionRestartArrival, PlaneCameraController

### Community 5 - "SeaWebcamWheelTracker"
Cohesion: 0.10
Nodes (4): SeaWebcamWheelTracker, HasWebcamHardware, IsCameraRunning, TrackingEnabled

### Community 7 - "SeaDynamicAudioController"
Cohesion: 0.12
Nodes (6): SeaDynamicAudioController, Instance, VesselType, Speedboat, USV, GameMusicController

### Community 8 - "ShieldController"
Cohesion: 0.11
Nodes (3): ShieldController, IsActive, RemainingTime

### Community 9 - "PooledObject"
Cohesion: 0.13
Nodes (10): ContentGenerator, ObjectPool, PooledObject, PoolType, PoolManager, InitialChunkCount, PoolConfig, PoolType (+2 more)

### Community 10 - "DifficultyManager"
Cohesion: 0.08
Nodes (21): DifficultyManager, CoinCount, CurrentDifficulty, CurrentProgress, EasyBaseSpeed, EasyMaxSpeed, HardBaseSpeed, HardMaxSpeed (+13 more)

### Community 13 - "CameraWaterSplashController"
Cohesion: 0.15
Nodes (4): CameraWaterSplashController, Instance, LensDroplet, MistPuff

### Community 14 - "GameManager"
Cohesion: 0.09
Nodes (15): GameManager, AutoRestartNextRound, CourseProgress, CurrentGroundType, Distance, ElapsedTime, GameDuration, Instance (+7 more)

### Community 15 - "PlaneController"
Cohesion: 0.12
Nodes (6): PlaneController, ActiveProfile, ActiveVesselType, CurrentLateralNormalized, CurrentRollDeg, Input

### Community 16 - "WorldMovementManager"
Cohesion: 0.11
Nodes (8): WorldMovingEffect, WorldMovementManager, BaseWorldSpeed, IsMovementEnabled, RealSpeed, SpeedMultiplier, VesselSpeedMultiplier, WorldSpeed

### Community 17 - "ChunkManager"
Cohesion: 0.14
Nodes (3): ChunkManager, InitialChunkCount, Instance

### Community 18 - "SeaWorldCurvatureController"
Cohesion: 0.17
Nodes (6): SeaWorldCurvatureController, CurrentCurvature, CurrentHeadingDeg, Instance, NormalizedCurve, TravelDistance

### Community 19 - "SpeedPowerUpController"
Cohesion: 0.18
Nodes (4): SpeedPowerUpController, Duration, IsActive, RemainingTime

### Community 21 - "MonoBehaviour"
Cohesion: 0.11
Nodes (6): DroneEngine, PauseController, PropellerController, SeaIslandDeflector, SelfRotate, FinalTargetMissedTrigger

### Community 23 - "SeaWaveField"
Cohesion: 0.18
Nodes (4): SeaWaveField, Instance, ScrolledDistance, SeaLevel

### Community 26 - "WorldChunk"
Cohesion: 0.21
Nodes (3): WorldChunk, FinalTarget, Length

### Community 27 - "GroundDefenceHolder.ResetMissile"
Cohesion: 0.24
Nodes (5): GroundDefenceHolder, GroundType, Desert, Dirt, Sea

### Community 31 - "DroneTargetMover"
Cohesion: 0.25
Nodes (3): DroneHover, DroneTargetMover, BasePosition

### Community 47 - "GameState"
Cohesion: 0.40
Nodes (5): GameState, GameOver, Playing, Victory, Waiting

## Knowledge Gaps
- **93 isolated node(s):** `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival`, `IsTransitioning`, `BasePosition` (+88 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 228 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **27 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `SeaUIController` connect `SeaUIController` to `unityengine`, `Color`, `GameAudioController`, `CameraTransitionController`, `UIManager`, `FadeController`, `ShieldController`, `DifficultyManager`, `RectTransform`, `GameManager`, `PlaneController`, `WorldMovementManager`, `SpeedPowerUpController`, `Transform`, `MonoBehaviour`?**
  _High betweenness centrality (0.149) - this node is a cross-community bridge._
- **What connects `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival` to the rest of the system?**
  _93 weakly-connected nodes found - possible missing edges._
- **Should `SeaUIController` be split into smaller, more focused modules?**
  _Cohesion score 0.06022408963585434 - nodes in this community are weakly interconnected._
- **Why does `GameManager` connect `GameManager` to `SeaUIController`, `Missile`, `unityengine`, `GameAudioController`, `CameraTransitionController`, `UIManager`, `SeaCombatHUDFeedback`, `RectTransform`, `WorldMovementManager`, `ChunkManager`, `SeaWorldCurvatureController`, `SpeedPowerUpController`, `MonoBehaviour`, `GroundDefenceHolder.ResetMissile`, `GameEvents`, `GameManager.RestartGame`, `FadeController`, `Coin`, `GameState`, `StartChunkEnvironment`?**
  _High betweenness centrality (0.122) - this node is a cross-community bridge._
- **Should `Missile` be split into smaller, more focused modules?**
  _Cohesion score 0.05144230769230769 - nodes in this community are weakly interconnected._
- **Why does `PlaneController` connect `PlaneController` to `SeaUIController`, `unityengine`, `CameraTransitionController`, `PlaneController.Awake`, `SeaDynamicAudioController`, `CameraWaterSplashController`, `WorldMovementManager`, `SeaWorldCurvatureController`, `SpeedPowerUpController`, `Transform`, `MonoBehaviour`, `SeaSteerButton`, `SeaWaveField`, `SeaBoatSprayVFX`?**
  _High betweenness centrality (0.078) - this node is a cross-community bridge._
- **Should `unityengine` be split into smaller, more focused modules?**
  _Cohesion score 0.09250693802035152 - nodes in this community are weakly interconnected._