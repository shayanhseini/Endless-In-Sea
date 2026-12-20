# Graph Report - Scripts  (2026-12-20)

## Corpus Check
- 71 files · ~40,712 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 91 file(s) not represented in the graph (top: .meta 91)
- WARNING: 91 of 162 files seen (56%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 948 nodes · 2247 edges · 46 communities (23 shown, 23 thin omitted)
- Extraction: 95% EXTRACTED · 5% INFERRED · 0% AMBIGUOUS · INFERRED: 119 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `5795e4b5`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- SeaUIController
- Transform
- GameAudioController
- Missile
- SeaWebcamWheelTracker
- UIManager
- SeaDynamicAudioController
- PooledObject
- DifficultyManager
- WebGLAdaptiveQuality
- GameDurationProgress
- SeaWaveField
- SeaCombatHUDFeedback
- CameraWaterSplashController
- GameManager
- MonoBehaviour
- ChunkManager
- WorldMovementManager
- SeaWorldCurvatureController
- PlaneController
- SeaLeaderboardManager
- SpeedPowerUpController
- SeaSteerButton
- PlaneCameraController
- SeaBoatSprayVFX
- WorldChunk
- ChunkContent
- WorldChunk.ResetContent
- CinematicProgressSceneBuilder
- DroneTargetMover
- Coin
- DroneLightFader
- PlaneController.Awake
- FadeController
- GameOverController
- PlaneDeathController
- SpeedLineController
- FloatingObject
- GameState
- SelfRotate

## God Nodes (most connected - your core abstractions)
1. `SeaUIController` - 83 edges
2. `GameManager` - 67 edges
3. `SeaWebcamWheelTracker` - 51 edges
4. `PlaneController` - 50 edges
5. `SeaCombatHUDFeedback` - 42 edges
6. `UIManager` - 42 edges
7. `DifficultyManager` - 42 edges
8. `WorldMovementManager` - 42 edges
9. `CameraTransitionController` - 41 edges
10. `GameAudioController` - 32 edges

## Surprising Connections (you probably didn't know these)
- `CameraTransitionController` --references--> `PlaneCameraController`  [EXTRACTED]
  Assets/Scripts/Camera/CameraTransitionController.cs → Assets/Scripts/Camera/PlaneCameraController.cs
- `CameraTransitionController` --references--> `GameManager`  [EXTRACTED]
  Assets/Scripts/Camera/CameraTransitionController.cs → Assets/Scripts/World/Manager/GameManager.cs
- `UIManager` --references--> `CameraTransitionController`  [EXTRACTED]
  Assets/Scripts/UI/UIManager.cs → Assets/Scripts/Camera/CameraTransitionController.cs
- `PlaneCameraController` --references--> `PlaneController`  [EXTRACTED]
  Assets/Scripts/Camera/PlaneCameraController.cs → Assets/Scripts/Plane/Control/PlaneController.cs
- `PlaneInteraction` --references--> `PlaneCameraController`  [EXTRACTED]
  Assets/Scripts/Plane/PlaneInteraction.cs → Assets/Scripts/Camera/PlaneCameraController.cs

## Import Cycles
- None detected.

## Communities (46 total, 23 thin omitted)

### Community 0 - "SeaUIController"
Cohesion: 0.06
Nodes (5): CameraTransitionController, IsTransitioning, PendingTopVisionArrival, PendingTopVisionRestartArrival, SeaUIController

### Community 1 - "Transform"
Cohesion: 0.05
Nodes (14): CinematicCameraFollow, PlaneInteraction, IsInvulnerable, ShieldController, IsActive, RemainingTime, ShieldPickup, SpeedPowerUpPickup (+6 more)

### Community 2 - "GameAudioController"
Cohesion: 0.07
Nodes (11): VesselType, Speedboat, USV, VesselSelectionManager, CurrentVessel, HasLoadedSelection, Instance, SelectedVessel (+3 more)

### Community 3 - "Missile"
Cohesion: 0.09
Nodes (5): AirDefenseController, GroundDefenceHolder, Missile, IsActivelyHoming, Radar

### Community 4 - "SeaWebcamWheelTracker"
Cohesion: 0.10
Nodes (4): SeaWebcamWheelTracker, HasWebcamHardware, IsCameraRunning, TrackingEnabled

### Community 6 - "SeaDynamicAudioController"
Cohesion: 0.13
Nodes (3): SeaDynamicAudioController, Instance, GameMusicController

### Community 7 - "PooledObject"
Cohesion: 0.13
Nodes (10): ContentGenerator, ObjectPool, PooledObject, PoolType, PoolManager, InitialChunkCount, PoolConfig, PoolType (+2 more)

### Community 8 - "DifficultyManager"
Cohesion: 0.08
Nodes (21): DifficultyManager, CoinCount, CurrentDifficulty, CurrentProgress, EasyBaseSpeed, EasyMaxSpeed, HardBaseSpeed, HardMaxSpeed (+13 more)

### Community 9 - "WebGLAdaptiveQuality"
Cohesion: 0.09
Nodes (4): WebGLAdaptiveQuality, Level, PersianGulfHorizonManager, SeaSurfaceScroller

### Community 10 - "GameDurationProgress"
Cohesion: 0.16
Nodes (3): GameDurationProgress, LensDroplet, MistPuff

### Community 11 - "SeaWaveField"
Cohesion: 0.09
Nodes (6): SeaFloatingItem, SeaWaveField, Instance, ScrolledDistance, SeaLevel, FinalSequenceController

### Community 15 - "GameManager"
Cohesion: 0.09
Nodes (15): GameManager, AutoRestartNextRound, CourseProgress, CurrentGroundType, Distance, ElapsedTime, GameDuration, Instance (+7 more)

### Community 16 - "MonoBehaviour"
Cohesion: 0.10
Nodes (7): DroneEngine, PauseController, PropellerController, SeaIslandDeflector, StartChunkEnvironment, WorldMovingEffect, FinalTargetMissedTrigger

### Community 17 - "ChunkManager"
Cohesion: 0.14
Nodes (3): ChunkManager, InitialChunkCount, Instance

### Community 18 - "WorldMovementManager"
Cohesion: 0.13
Nodes (7): WorldMovementManager, BaseWorldSpeed, IsMovementEnabled, RealSpeed, SpeedMultiplier, VesselSpeedMultiplier, WorldSpeed

### Community 19 - "SeaWorldCurvatureController"
Cohesion: 0.17
Nodes (6): SeaWorldCurvatureController, CurrentCurvature, CurrentHeadingDeg, Instance, NormalizedCurve, TravelDistance

### Community 20 - "PlaneController"
Cohesion: 0.15
Nodes (6): PlaneController, ActiveProfile, ActiveVesselType, CurrentLateralNormalized, CurrentRollDeg, Input

### Community 21 - "SeaLeaderboardManager"
Cohesion: 0.22
Nodes (3): SeaLeaderboardManager, RecordWrapper, TimeRecordEntry

### Community 22 - "SpeedPowerUpController"
Cohesion: 0.21
Nodes (4): SpeedPowerUpController, Duration, IsActive, RemainingTime

### Community 28 - "WorldChunk"
Cohesion: 0.21
Nodes (3): WorldChunk, FinalTarget, Length

### Community 30 - "WorldChunk.ResetContent"
Cohesion: 0.24
Nodes (4): GroundType, Desert, Dirt, Sea

### Community 32 - "DroneTargetMover"
Cohesion: 0.25
Nodes (3): DroneHover, DroneTargetMover, BasePosition

### Community 44 - "GameState"
Cohesion: 0.40
Nodes (5): GameState, GameOver, Playing, Victory, Waiting

## Knowledge Gaps
- **93 isolated node(s):** `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival`, `IsTransitioning`, `BasePosition` (+88 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 228 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **23 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `SeaUIController` connect `SeaUIController` to `Transform`, `GameAudioController`, `SeaWebcamWheelTracker`, `UIManager`, `DifficultyManager`, `GameDurationProgress`, `GameManager`, `MonoBehaviour`, `WorldMovementManager`, `PlaneController`, `SpeedPowerUpController`, `Vector2`, `SeaWebcamWheelTracker.cs`?**
  _High betweenness centrality (0.151) - this node is a cross-community bridge._
- **What connects `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival` to the rest of the system?**
  _93 weakly-connected nodes found - possible missing edges._
- **Should `SeaUIController` be split into smaller, more focused modules?**
  _Cohesion score 0.056802244039270686 - nodes in this community are weakly interconnected._
- **Why does `GameManager` connect `GameManager` to `SeaUIController`, `Transform`, `GameAudioController`, `GameManager.GameOver`, `Coin`, `UIManager`, `GameManager.RestartGame`, `FadeController`, `GameDurationProgress`, `SeaCombatHUDFeedback`, `GameState`, `unityengine`, `MonoBehaviour`, `ChunkManager`, `WorldMovementManager`, `SeaWorldCurvatureController`, `SpeedPowerUpController`, `WorldChunk.ResetContent`?**
  _High betweenness centrality (0.125) - this node is a cross-community bridge._
- **Should `Transform` be split into smaller, more focused modules?**
  _Cohesion score 0.05126452494873548 - nodes in this community are weakly interconnected._
- **Why does `PlaneController` connect `PlaneController` to `SeaUIController`, `Transform`, `GameAudioController`, `PlaneController.Awake`, `SeaDynamicAudioController`, `SeaWaveField`, `MonoBehaviour`, `WorldMovementManager`, `SeaWorldCurvatureController`, `SpeedPowerUpController`, `SeaSteerButton`, `Vector2`, `SeaWebcamWheelTracker.cs`, `PlaneCameraController`, `SeaBoatSprayVFX`?**
  _High betweenness centrality (0.080) - this node is a cross-community bridge._
- **Should `GameAudioController` be split into smaller, more focused modules?**
  _Cohesion score 0.06693877551020408 - nodes in this community are weakly interconnected._