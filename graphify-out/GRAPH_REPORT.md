# Graph Report - Scripts  (2026-12-19)

## Corpus Check
- 67 files · ~32,232 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 87 file(s) not represented in the graph (top: .meta 87)
- WARNING: 87 of 154 files seen (56%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 847 nodes · 1932 edges · 48 communities (21 shown, 27 thin omitted)
- Extraction: 94% EXTRACTED · 6% INFERRED · 0% AMBIGUOUS · INFERRED: 108 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `283fffeb`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- SeaUIController
- SeaWebcamWheelTracker
- unityengine
- CameraTransitionController
- GameAudioController
- Missile
- UIManager
- DifficultyManager
- GameManager
- MonoBehaviour
- ChunkManager
- WorldMovementManager
- Collider
- PlaneController
- SeaWorldCurvatureController
- ShieldController
- WorldChunk
- SpeedPowerUpController
- SeaSteerButton
- WebGLAdaptiveQuality
- GameObject
- SeaWaveField
- Transform
- ChunkContent
- GameEvents
- PlaneInteraction
- CinematicProgressSceneBuilder
- GameManager.GameOver
- FinalSequenceController
- SeaSurfaceScroller
- ContentGenerator
- FinalSequenceMissile
- PlaneController.ApplyVessel
- SeaFloatingItem
- FadeController
- CinematicCameraFollow
- FloatingObject
- GameDifficulty
- GameState
- SeaIslandDeflector.OnTriggerStay
- PersianGulfHorizonManager
- StartChunkEnvironment
- DroneEngine
- PropellerController
- SelfRotate
- WorldMovingEffect

## God Nodes (most connected - your core abstractions)
1. `SeaUIController` - 83 edges
2. `GameManager` - 64 edges
3. `SeaWebcamWheelTracker` - 52 edges
4. `PlaneController` - 44 edges
5. `UIManager` - 42 edges
6. `DifficultyManager` - 42 edges
7. `CameraTransitionController` - 41 edges
8. `WorldMovementManager` - 39 edges
9. `GameAudioController` - 32 edges
10. `WorldChunk` - 31 edges

## Surprising Connections (you probably didn't know these)
- `CameraTransitionController` --references--> `GameManager`  [EXTRACTED]
  Assets/Scripts/Camera/CameraTransitionController.cs → Assets/Scripts/World/Manager/GameManager.cs
- `SeaUIController` --references--> `CameraTransitionController`  [EXTRACTED]
  Assets/Scripts/Sea/SeaUIController.cs → Assets/Scripts/Camera/CameraTransitionController.cs
- `UIManager` --references--> `CameraTransitionController`  [EXTRACTED]
  Assets/Scripts/UI/UIManager.cs → Assets/Scripts/Camera/CameraTransitionController.cs
- `PlaneCameraController` --references--> `PlaneController`  [EXTRACTED]
  Assets/Scripts/Camera/PlaneCameraController.cs → Assets/Scripts/Plane/Control/PlaneController.cs
- `SpeedPowerUpController` --references--> `PlaneCameraController`  [EXTRACTED]
  Assets/Scripts/Powers/SpeedUp/SpeedPowerUpController.cs → Assets/Scripts/Camera/PlaneCameraController.cs

## Import Cycles
- None detected.

## Communities (48 total, 27 thin omitted)

### Community 0 - "SeaUIController"
Cohesion: 0.06
Nodes (4): SeaLeaderboardManager, RecordWrapper, TimeRecordEntry, SeaUIController

### Community 1 - "SeaWebcamWheelTracker"
Cohesion: 0.06
Nodes (5): GameDurationProgress, SeaWebcamWheelTracker, HasWebcamHardware, IsCameraRunning, TrackingEnabled

### Community 2 - "unityengine"
Cohesion: 0.06
Nodes (3): DroneLightFader, PauseController, PlaneDeathController

### Community 3 - "CameraTransitionController"
Cohesion: 0.09
Nodes (8): CameraTransitionController, IsTransitioning, PendingTopVisionArrival, PendingTopVisionRestartArrival, PlaneCameraController, DroneHover, DroneTargetMover, BasePosition

### Community 4 - "GameAudioController"
Cohesion: 0.07
Nodes (11): VesselType, Speedboat, USV, VesselSelectionManager, CurrentVessel, HasLoadedSelection, Instance, SelectedVessel (+3 more)

### Community 5 - "Missile"
Cohesion: 0.08
Nodes (5): AirDefenseController, GroundDefenceHolder, Missile, Radar, GameMusicController

### Community 7 - "DifficultyManager"
Cohesion: 0.10
Nodes (17): DifficultyManager, CoinCount, CurrentDifficulty, CurrentProgress, EasyBaseSpeed, EasyMaxSpeed, HardBaseSpeed, HardMaxSpeed (+9 more)

### Community 8 - "GameManager"
Cohesion: 0.09
Nodes (15): GameManager, AutoRestartNextRound, CourseProgress, CurrentGroundType, Distance, ElapsedTime, GameDuration, Instance (+7 more)

### Community 9 - "MonoBehaviour"
Cohesion: 0.15
Nodes (9): ObjectPool, PooledObject, PoolType, PoolManager, InitialChunkCount, PoolConfig, PoolType, Coin (+1 more)

### Community 10 - "ChunkManager"
Cohesion: 0.14
Nodes (3): ChunkManager, InitialChunkCount, Instance

### Community 11 - "WorldMovementManager"
Cohesion: 0.13
Nodes (9): WorldMovementManager, BaseWorldSpeed, IsMovementEnabled, PlayerThrottleMultiplier, PlayerThrottleNormalized, RealSpeed, SpeedMultiplier, VesselSpeedMultiplier (+1 more)

### Community 12 - "Collider"
Cohesion: 0.15
Nodes (3): ShieldPickup, SpeedPowerUpPickup, FinallTarget

### Community 13 - "PlaneController"
Cohesion: 0.15
Nodes (7): PlaneController, ActiveProfile, ActiveVesselType, CurrentLateralNormalized, CurrentRollDeg, CurrentThrottle, Input

### Community 14 - "SeaWorldCurvatureController"
Cohesion: 0.17
Nodes (6): SeaWorldCurvatureController, CurrentCurvature, CurrentHeadingDeg, Instance, NormalizedCurve, TravelDistance

### Community 15 - "ShieldController"
Cohesion: 0.19
Nodes (3): ShieldController, IsActive, RemainingTime

### Community 16 - "WorldChunk"
Cohesion: 0.18
Nodes (7): WorldChunk, FinalTarget, Length, GroundType, Desert, Dirt, Sea

### Community 17 - "SpeedPowerUpController"
Cohesion: 0.21
Nodes (4): SpeedPowerUpController, Duration, IsActive, RemainingTime

### Community 21 - "SeaWaveField"
Cohesion: 0.21
Nodes (4): SeaWaveField, Instance, ScrolledDistance, SeaLevel

### Community 25 - "PlaneInteraction"
Cohesion: 0.25
Nodes (3): PlaneInteraction, IsInvulnerable, Obstacle

### Community 39 - "GameDifficulty"
Cohesion: 0.40
Nodes (4): GameDifficulty, Easy, Hard, Normal

### Community 40 - "GameState"
Cohesion: 0.40
Nodes (5): GameState, GameOver, Playing, Victory, Waiting

## Knowledge Gaps
- **91 isolated node(s):** `PendingTopVisionArrival`, `PendingTopVisionRestartArrival`, `IsTransitioning`, `BasePosition`, `Level` (+86 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 210 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **27 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `SeaUIController` connect `SeaUIController` to `SeaWebcamWheelTracker`, `unityengine`, `CameraTransitionController`, `GameAudioController`, `UIManager`, `DifficultyManager`, `GameManager`, `MonoBehaviour`, `WorldMovementManager`, `PlaneController`, `ShieldController`, `SpeedPowerUpController`, `GameObject`?**
  _High betweenness centrality (0.176) - this node is a cross-community bridge._
- **What connects `PendingTopVisionArrival`, `PendingTopVisionRestartArrival`, `IsTransitioning` to the rest of the system?**
  _91 weakly-connected nodes found - possible missing edges._
- **Should `SeaUIController` be split into smaller, more focused modules?**
  _Cohesion score 0.06233062330623306 - nodes in this community are weakly interconnected._
- **Why does `GameManager` connect `GameManager` to `SeaUIController`, `SeaWebcamWheelTracker`, `unityengine`, `CameraTransitionController`, `GameAudioController`, `UIManager`, `MonoBehaviour`, `ChunkManager`, `WorldMovementManager`, `SeaWorldCurvatureController`, `WorldChunk`, `SpeedPowerUpController`, `GameEvents`, `PlaneInteraction`, `GameManager.GameOver`, `GameManager.RestartGame`, `FadeController`, `GameState`, `StartChunkEnvironment`?**
  _High betweenness centrality (0.135) - this node is a cross-community bridge._
- **Should `SeaWebcamWheelTracker` be split into smaller, more focused modules?**
  _Cohesion score 0.06044303797468355 - nodes in this community are weakly interconnected._
- **Why does `SeaWebcamWheelTracker` connect `SeaWebcamWheelTracker` to `SeaUIController`, `MonoBehaviour`, `unityengine`, `GameObject`?**
  _High betweenness centrality (0.091) - this node is a cross-community bridge._
- **Should `unityengine` be split into smaller, more focused modules?**
  _Cohesion score 0.06453634085213032 - nodes in this community are weakly interconnected._