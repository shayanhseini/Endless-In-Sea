# Graph Report - Scripts  (2026-12-20)

## Corpus Check
- 71 files · ~43,753 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 91 file(s) not represented in the graph (top: .meta 91)
- WARNING: 91 of 162 files seen (56%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 970 nodes · 2320 edges · 48 communities (22 shown, 26 thin omitted)
- Extraction: 95% EXTRACTED · 5% INFERRED · 0% AMBIGUOUS · INFERRED: 119 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `bc086c6d`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- SeaUIController
- PlaneController
- unityengine
- CameraTransitionController
- GameAudioController
- ShieldController
- Missile
- UIManager
- SeaDynamicAudioController
- SeaWebcamWheelTracker
- Image
- DifficultyManager
- GameManager
- CameraWaterSplashController
- Collider
- PooledObject
- ChunkManager
- MonoBehaviour
- SeaWorldCurvatureController
- SeaCombatHUDFeedback
- Transform
- WorldMovementManager
- WorldChunk
- SpeedPowerUpController
- SeaWaveField
- ChunkContent
- WebGLAdaptiveQuality
- GameEvents
- ContentGenerator
- FinalSequenceController
- FadeController
- SeaSurfaceScroller
- Coin
- DroneLightFader
- SpeedLineController
- GameOverController
- CinematicCameraFollow
- PlaneDeathController
- SeaFloatingItem
- FloatingObject
- GameDifficulty
- GameState
- StartChunkEnvironment
- DroneEngine
- WorldMovingEffect

## God Nodes (most connected - your core abstractions)
1. `SeaUIController` - 86 edges
2. `GameManager` - 67 edges
3. `SeaWebcamWheelTracker` - 51 edges
4. `PlaneController` - 50 edges
5. `SeaCombatHUDFeedback` - 43 edges
6. `UIManager` - 42 edges
7. `DifficultyManager` - 42 edges
8. `WorldMovementManager` - 42 edges
9. `CameraTransitionController` - 41 edges
10. `ShieldController` - 40 edges

## Surprising Connections (you probably didn't know these)
- `CameraTransitionController` --references--> `GameManager`  [EXTRACTED]
  Assets/Scripts/Camera/CameraTransitionController.cs → Assets/Scripts/World/Manager/GameManager.cs
- `SeaUIController` --references--> `CameraTransitionController`  [EXTRACTED]
  Assets/Scripts/Sea/SeaUIController.cs → Assets/Scripts/Camera/CameraTransitionController.cs
- `UIManager` --references--> `CameraTransitionController`  [EXTRACTED]
  Assets/Scripts/UI/UIManager.cs → Assets/Scripts/Camera/CameraTransitionController.cs
- `PlaneCameraController` --references--> `PlaneController`  [EXTRACTED]
  Assets/Scripts/Camera/PlaneCameraController.cs → Assets/Scripts/Plane/Control/PlaneController.cs
- `PlaneInteraction` --references--> `PlaneCameraController`  [EXTRACTED]
  Assets/Scripts/Plane/PlaneInteraction.cs → Assets/Scripts/Camera/PlaneCameraController.cs

## Import Cycles
- None detected.

## Communities (48 total, 26 thin omitted)

### Community 0 - "SeaUIController"
Cohesion: 0.06
Nodes (4): SeaLeaderboardManager, RecordWrapper, TimeRecordEntry, SeaUIController

### Community 1 - "PlaneController"
Cohesion: 0.06
Nodes (11): PlaneController, ActiveProfile, ActiveVesselType, CurrentLateralNormalized, CurrentRollDeg, Input, SeaBoatSprayVFX, SeaIslandDeflector (+3 more)

### Community 3 - "CameraTransitionController"
Cohesion: 0.09
Nodes (8): CameraTransitionController, IsTransitioning, PendingTopVisionArrival, PendingTopVisionRestartArrival, PlaneCameraController, DroneHover, DroneTargetMover, BasePosition

### Community 4 - "GameAudioController"
Cohesion: 0.07
Nodes (8): VesselSelectionManager, CurrentVessel, HasLoadedSelection, Instance, SelectedVessel, VesselSelectionUIController, DifficultyUIController, GameAudioController

### Community 5 - "ShieldController"
Cohesion: 0.08
Nodes (6): PlaneInteraction, IsInvulnerable, ShieldController, Duration, IsActive, RemainingTime

### Community 6 - "Missile"
Cohesion: 0.09
Nodes (5): AirDefenseController, GroundDefenceHolder, Missile, IsActivelyHoming, Radar

### Community 8 - "SeaDynamicAudioController"
Cohesion: 0.11
Nodes (6): SeaDynamicAudioController, Instance, VesselType, Speedboat, USV, GameMusicController

### Community 9 - "SeaWebcamWheelTracker"
Cohesion: 0.12
Nodes (4): SeaWebcamWheelTracker, HasWebcamHardware, IsCameraRunning, TrackingEnabled

### Community 11 - "DifficultyManager"
Cohesion: 0.10
Nodes (17): DifficultyManager, CoinCount, CurrentDifficulty, CurrentProgress, EasyBaseSpeed, EasyMaxSpeed, HardBaseSpeed, HardMaxSpeed (+9 more)

### Community 12 - "GameManager"
Cohesion: 0.09
Nodes (15): GameManager, AutoRestartNextRound, CourseProgress, CurrentGroundType, Distance, ElapsedTime, GameDuration, Instance (+7 more)

### Community 13 - "CameraWaterSplashController"
Cohesion: 0.15
Nodes (4): CameraWaterSplashController, Instance, LensDroplet, MistPuff

### Community 14 - "Collider"
Cohesion: 0.13
Nodes (5): ShieldPickup, SpeedPowerUpPickup, FinallTarget, ActiveTargetTransform, Obstacle

### Community 15 - "PooledObject"
Cohesion: 0.15
Nodes (9): ObjectPool, PooledObject, PoolType, PoolManager, InitialChunkCount, PoolConfig, PoolType, Coin (+1 more)

### Community 16 - "ChunkManager"
Cohesion: 0.14
Nodes (3): ChunkManager, InitialChunkCount, Instance

### Community 17 - "MonoBehaviour"
Cohesion: 0.12
Nodes (5): PauseController, PropellerController, PersianGulfHorizonManager, SelfRotate, FinalTargetMissedTrigger

### Community 18 - "SeaWorldCurvatureController"
Cohesion: 0.17
Nodes (6): SeaWorldCurvatureController, CurrentCurvature, CurrentHeadingDeg, Instance, NormalizedCurve, TravelDistance

### Community 21 - "WorldMovementManager"
Cohesion: 0.14
Nodes (7): WorldMovementManager, BaseWorldSpeed, IsMovementEnabled, RealSpeed, SpeedMultiplier, VesselSpeedMultiplier, WorldSpeed

### Community 22 - "WorldChunk"
Cohesion: 0.18
Nodes (7): WorldChunk, FinalTarget, Length, GroundType, Desert, Dirt, Sea

### Community 23 - "SpeedPowerUpController"
Cohesion: 0.21
Nodes (4): SpeedPowerUpController, Duration, IsActive, RemainingTime

### Community 26 - "SeaWaveField"
Cohesion: 0.19
Nodes (4): SeaWaveField, Instance, ScrolledDistance, SeaLevel

### Community 43 - "GameDifficulty"
Cohesion: 0.40
Nodes (4): GameDifficulty, Easy, Hard, Normal

### Community 44 - "GameState"
Cohesion: 0.40
Nodes (5): GameState, GameOver, Playing, Victory, Waiting

## Knowledge Gaps
- **94 isolated node(s):** `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival`, `IsTransitioning`, `BasePosition` (+89 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 229 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **26 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `SeaUIController` connect `SeaUIController` to `FadeController`, `unityengine`, `CameraTransitionController`, `GameAudioController`, `PlaneController`, `ShieldController`, `UIManager`, `Image`, `DifficultyManager`, `GameManager`, `MonoBehaviour`, `Transform`, `WorldMovementManager`, `SpeedPowerUpController`, `RectTransform`?**
  _High betweenness centrality (0.152) - this node is a cross-community bridge._
- **What connects `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival` to the rest of the system?**
  _94 weakly-connected nodes found - possible missing edges._
- **Should `SeaUIController` be split into smaller, more focused modules?**
  _Cohesion score 0.060814687320711415 - nodes in this community are weakly interconnected._
- **Why does `GameManager` connect `GameManager` to `SeaUIController`, `unityengine`, `CameraTransitionController`, `GameAudioController`, `ShieldController`, `UIManager`, `Image`, `ChunkManager`, `MonoBehaviour`, `SeaWorldCurvatureController`, `SeaCombatHUDFeedback`, `WorldMovementManager`, `WorldChunk`, `SpeedPowerUpController`, `SeaCombatHUDFeedback.InitializeIfNeeded`, `GameManager.GameOver`, `GameEvents`, `FadeController`, `Coin`, `GameState`, `StartChunkEnvironment`?**
  _High betweenness centrality (0.121) - this node is a cross-community bridge._
- **Should `PlaneController` be split into smaller, more focused modules?**
  _Cohesion score 0.05593220338983051 - nodes in this community are weakly interconnected._
- **Why does `PlaneController` connect `PlaneController` to `SeaUIController`, `unityengine`, `CameraTransitionController`, `ShieldController`, `SeaDynamicAudioController`, `CameraWaterSplashController`, `MonoBehaviour`, `SeaWorldCurvatureController`, `Transform`, `WorldMovementManager`, `SpeedPowerUpController`?**
  _High betweenness centrality (0.078) - this node is a cross-community bridge._
- **Should `unityengine` be split into smaller, more focused modules?**
  _Cohesion score 0.06715063520871144 - nodes in this community are weakly interconnected._