# Graph Report - Scripts  (2026-12-19)

## Corpus Check
- 67 files · ~30,717 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 87 file(s) not represented in the graph (top: .meta 87)
- WARNING: 87 of 154 files seen (56%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 836 nodes · 1895 edges · 43 communities (19 shown, 24 thin omitted)
- Extraction: 94% EXTRACTED · 6% INFERRED · 0% AMBIGUOUS · INFERRED: 106 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `934e35a1`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- SeaWebcamWheelTracker
- SeaUIController
- Missile
- Transform
- CameraTransitionController
- WorldChunk
- UIManager
- PooledObject
- VesselType
- MonoBehaviour
- GameManager
- ShieldController
- DifficultyManager
- SeaWorldCurvatureController
- PlaneController
- SeaSteerButton
- SeaWaveField
- WebGLAdaptiveQuality
- WorldMovementManager
- CinematicProgressSceneBuilder
- DroneTargetMover
- FinalSequenceController
- FadeController
- SeaSurfaceScroller
- Coin
- DroneLightFader
- PlaneController.ApplyVessel
- SpeedLineController
- GameOverController
- PlaneDeathController
- SeaFloatingItem
- GameDifficulty
- GameState
- PersianGulfHorizonManager
- StartChunkEnvironment
- PauseController

## God Nodes (most connected - your core abstractions)
1. `SeaUIController` - 77 edges
2. `GameManager` - 64 edges
3. `SeaWebcamWheelTracker` - 51 edges
4. `PlaneController` - 42 edges
5. `UIManager` - 42 edges
6. `DifficultyManager` - 42 edges
7. `CameraTransitionController` - 41 edges
8. `WorldMovementManager` - 36 edges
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
- `GameDurationProgress` --references--> `GameManager`  [EXTRACTED]
  Assets/Scripts/Nima/GameDurationProgress.cs → Assets/Scripts/World/Manager/GameManager.cs

## Import Cycles
- None detected.

## Communities (43 total, 24 thin omitted)

### Community 0 - "SeaWebcamWheelTracker"
Cohesion: 0.06
Nodes (5): GameDurationProgress, SeaWebcamWheelTracker, HasWebcamHardware, IsCameraRunning, TrackingEnabled

### Community 1 - "SeaUIController"
Cohesion: 0.07
Nodes (4): SeaLeaderboardManager, RecordWrapper, TimeRecordEntry, SeaUIController

### Community 2 - "Missile"
Cohesion: 0.05
Nodes (8): AirDefenseController, GroundDefenceHolder, Missile, Radar, ShieldPickup, SpeedPowerUpPickup, FinallTarget, GameMusicController

### Community 3 - "Transform"
Cohesion: 0.06
Nodes (8): CinematicCameraFollow, PlaneInteraction, IsInvulnerable, DifficultyUIController, FinalGroundTrigger, FinalSequenceMissile, GameAudioController, Obstacle

### Community 4 - "CameraTransitionController"
Cohesion: 0.08
Nodes (9): CameraTransitionController, IsTransitioning, PendingTopVisionArrival, PendingTopVisionRestartArrival, PlaneCameraController, SpeedPowerUpController, Duration, IsActive (+1 more)

### Community 5 - "WorldChunk"
Cohesion: 0.07
Nodes (11): ChunkContent, ChunkManager, InitialChunkCount, Instance, WorldChunk, FinalTarget, Length, GroundType (+3 more)

### Community 7 - "PooledObject"
Cohesion: 0.13
Nodes (10): ContentGenerator, ObjectPool, PooledObject, PoolType, PoolManager, InitialChunkCount, PoolConfig, PoolType (+2 more)

### Community 8 - "VesselType"
Cohesion: 0.13
Nodes (9): VesselType, Speedboat, USV, VesselSelectionManager, CurrentVessel, HasLoadedSelection, Instance, SelectedVessel (+1 more)

### Community 9 - "MonoBehaviour"
Cohesion: 0.09
Nodes (7): DroneEngine, PropellerController, SeaIslandDeflector, SelfRotate, WorldMovingEffect, FinalTargetMissedTrigger, FloatingObject

### Community 10 - "GameManager"
Cohesion: 0.09
Nodes (15): GameManager, AutoRestartNextRound, CourseProgress, CurrentGroundType, Distance, ElapsedTime, GameDuration, Instance (+7 more)

### Community 12 - "ShieldController"
Cohesion: 0.15
Nodes (4): ShieldController, IsActive, RemainingTime, GameEvents

### Community 13 - "DifficultyManager"
Cohesion: 0.10
Nodes (17): DifficultyManager, CoinCount, CurrentDifficulty, CurrentProgress, EasyBaseSpeed, EasyMaxSpeed, HardBaseSpeed, HardMaxSpeed (+9 more)

### Community 15 - "SeaWorldCurvatureController"
Cohesion: 0.17
Nodes (6): SeaWorldCurvatureController, CurrentCurvature, CurrentHeadingDeg, Instance, NormalizedCurve, TravelDistance

### Community 16 - "PlaneController"
Cohesion: 0.16
Nodes (6): PlaneController, ActiveProfile, ActiveVesselType, CurrentLateralNormalized, CurrentRollDeg, Input

### Community 18 - "SeaWaveField"
Cohesion: 0.16
Nodes (4): SeaWaveField, Instance, ScrolledDistance, SeaLevel

### Community 20 - "WorldMovementManager"
Cohesion: 0.17
Nodes (7): WorldMovementManager, BaseWorldSpeed, IsMovementEnabled, RealSpeed, SpeedMultiplier, VesselSpeedMultiplier, WorldSpeed

### Community 22 - "DroneTargetMover"
Cohesion: 0.25
Nodes (3): DroneHover, DroneTargetMover, BasePosition

### Community 37 - "GameDifficulty"
Cohesion: 0.40
Nodes (4): GameDifficulty, Easy, Hard, Normal

### Community 38 - "GameState"
Cohesion: 0.40
Nodes (5): GameState, GameOver, Playing, Victory, Waiting

## Knowledge Gaps
- **88 isolated node(s):** `PendingTopVisionArrival`, `PendingTopVisionRestartArrival`, `IsTransitioning`, `BasePosition`, `Level` (+83 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 210 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **24 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `SeaUIController` connect `SeaUIController` to `SeaWebcamWheelTracker`, `Transform`, `CameraTransitionController`, `UIManager`, `VesselType`, `MonoBehaviour`, `GameManager`, `ShieldController`, `DifficultyManager`, `SeaWebcamWheelTracker.cs`, `PlaneController`, `WorldMovementManager`, `FadeController`?**
  _High betweenness centrality (0.166) - this node is a cross-community bridge._
- **What connects `PendingTopVisionArrival`, `PendingTopVisionRestartArrival`, `IsTransitioning` to the rest of the system?**
  _88 weakly-connected nodes found - possible missing edges._
- **Should `SeaWebcamWheelTracker` be split into smaller, more focused modules?**
  _Cohesion score 0.06160506160506161 - nodes in this community are weakly interconnected._
- **Why does `GameManager` connect `GameManager` to `SeaWebcamWheelTracker`, `SeaUIController`, `Transform`, `CameraTransitionController`, `WorldChunk`, `UIManager`, `GameState`, `VesselType`, `StartChunkEnvironment`, `MonoBehaviour`, `unityengine`, `SeaWorldCurvatureController`, `WorldMovementManager`, `GameManager.GameOver`, `GameManager.RestartGame`, `FadeController`, `Coin`?**
  _High betweenness centrality (0.137) - this node is a cross-community bridge._
- **Should `SeaUIController` be split into smaller, more focused modules?**
  _Cohesion score 0.06561859193438141 - nodes in this community are weakly interconnected._
- **Why does `SeaWebcamWheelTracker` connect `SeaWebcamWheelTracker` to `MonoBehaviour`, `Transform`, `SeaWebcamWheelTracker.cs`, `SeaUIController`?**
  _High betweenness centrality (0.092) - this node is a cross-community bridge._
- **Should `Missile` be split into smaller, more focused modules?**
  _Cohesion score 0.05406746031746032 - nodes in this community are weakly interconnected._