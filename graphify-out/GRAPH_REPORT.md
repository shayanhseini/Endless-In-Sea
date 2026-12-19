# Graph Report - Scripts  (2026-12-19)

## Corpus Check
- 68 files · ~33,849 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 87 file(s) not represented in the graph (top: .meta 87)
- WARNING: 87 of 155 files seen (56%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 869 nodes · 1989 edges · 46 communities (20 shown, 26 thin omitted)
- Extraction: 94% EXTRACTED · 6% INFERRED · 0% AMBIGUOUS · INFERRED: 111 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `92cb837d`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- SeaUIController
- Transform
- PlaneController
- WorldChunk
- CameraTransitionController
- Missile
- UIManager
- SeaWebcamWheelTracker
- PooledObject
- VesselType
- GameDurationProgress
- GameManager
- WebGLAdaptiveQuality
- CameraWaterSplashController
- WorldMovementManager
- DifficultyManager
- SeaLeaderboardManager
- MonoBehaviour
- SeaWorldCurvatureController
- ShieldController
- SpeedPowerUpController
- PlaneInteraction
- Collider
- GameMusicController
- Vector2
- CinematicProgressSceneBuilder
- SeaSurfaceScroller
- GameEvents
- DroneLightFader
- SpeedPowerUpPickup
- FadeController
- SpeedLineController
- GameOverController
- PlaneDeathController
- Coin
- FloatingObject
- GameDifficulty
- GameState
- DroneEngine
- WorldMovingEffect

## God Nodes (most connected - your core abstractions)
1. `SeaUIController` - 81 edges
2. `GameManager` - 64 edges
3. `SeaWebcamWheelTracker` - 51 edges
4. `PlaneController` - 44 edges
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
- `PlaneInteraction` --references--> `PlaneCameraController`  [EXTRACTED]
  Assets/Scripts/Plane/PlaneInteraction.cs → Assets/Scripts/Camera/PlaneCameraController.cs

## Import Cycles
- None detected.

## Communities (46 total, 26 thin omitted)

### Community 1 - "Transform"
Cohesion: 0.06
Nodes (6): CinematicCameraFollow, DifficultyUIController, FinalGroundTrigger, FinalSequenceMissile, FinalSequenceController, GameAudioController

### Community 2 - "PlaneController"
Cohesion: 0.05
Nodes (13): PlaneController, ActiveProfile, ActiveVesselType, CurrentLateralNormalized, CurrentRollDeg, Input, SeaFloatingItem, SeaSteerButton (+5 more)

### Community 3 - "WorldChunk"
Cohesion: 0.07
Nodes (11): ChunkContent, ChunkManager, InitialChunkCount, Instance, WorldChunk, FinalTarget, Length, GroundType (+3 more)

### Community 4 - "CameraTransitionController"
Cohesion: 0.09
Nodes (8): CameraTransitionController, IsTransitioning, PendingTopVisionArrival, PendingTopVisionRestartArrival, PlaneCameraController, DroneHover, DroneTargetMover, BasePosition

### Community 5 - "Missile"
Cohesion: 0.09
Nodes (4): AirDefenseController, GroundDefenceHolder, Missile, Radar

### Community 7 - "SeaWebcamWheelTracker"
Cohesion: 0.11
Nodes (4): SeaWebcamWheelTracker, HasWebcamHardware, IsCameraRunning, TrackingEnabled

### Community 8 - "PooledObject"
Cohesion: 0.12
Nodes (10): ContentGenerator, ObjectPool, PooledObject, PoolType, PoolManager, InitialChunkCount, PoolConfig, PoolType (+2 more)

### Community 9 - "VesselType"
Cohesion: 0.12
Nodes (10): SeaVesselProfile, VesselType, Speedboat, USV, VesselSelectionManager, CurrentVessel, HasLoadedSelection, Instance (+2 more)

### Community 11 - "GameManager"
Cohesion: 0.09
Nodes (15): GameManager, AutoRestartNextRound, CourseProgress, CurrentGroundType, Distance, ElapsedTime, GameDuration, Instance (+7 more)

### Community 12 - "WebGLAdaptiveQuality"
Cohesion: 0.12
Nodes (3): WebGLAdaptiveQuality, Level, PersianGulfHorizonManager

### Community 15 - "WorldMovementManager"
Cohesion: 0.13
Nodes (7): WorldMovementManager, BaseWorldSpeed, IsMovementEnabled, RealSpeed, SpeedMultiplier, VesselSpeedMultiplier, WorldSpeed

### Community 16 - "DifficultyManager"
Cohesion: 0.10
Nodes (17): DifficultyManager, CoinCount, CurrentDifficulty, CurrentProgress, EasyBaseSpeed, EasyMaxSpeed, HardBaseSpeed, HardMaxSpeed (+9 more)

### Community 17 - "SeaLeaderboardManager"
Cohesion: 0.21
Nodes (3): SeaLeaderboardManager, RecordWrapper, TimeRecordEntry

### Community 18 - "MonoBehaviour"
Cohesion: 0.11
Nodes (6): PauseController, PropellerController, SeaIslandDeflector, StartChunkEnvironment, SelfRotate, FinalTargetMissedTrigger

### Community 19 - "SeaWorldCurvatureController"
Cohesion: 0.17
Nodes (6): SeaWorldCurvatureController, CurrentCurvature, CurrentHeadingDeg, Instance, NormalizedCurve, TravelDistance

### Community 20 - "ShieldController"
Cohesion: 0.18
Nodes (3): ShieldController, IsActive, RemainingTime

### Community 22 - "SpeedPowerUpController"
Cohesion: 0.23
Nodes (4): SpeedPowerUpController, Duration, IsActive, RemainingTime

### Community 23 - "PlaneInteraction"
Cohesion: 0.19
Nodes (3): PlaneInteraction, IsInvulnerable, Obstacle

### Community 42 - "GameDifficulty"
Cohesion: 0.40
Nodes (4): GameDifficulty, Easy, Hard, Normal

### Community 43 - "GameState"
Cohesion: 0.40
Nodes (5): GameState, GameOver, Playing, Victory, Waiting

## Knowledge Gaps
- **89 isolated node(s):** `PendingTopVisionArrival`, `PendingTopVisionRestartArrival`, `IsTransitioning`, `BasePosition`, `Level` (+84 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 215 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **26 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `SeaUIController` connect `SeaUIController` to `Transform`, `PlaneController`, `CameraTransitionController`, `UIManager`, `SeaWebcamWheelTracker`, `GameDurationProgress`, `GameManager`, `SeaWebcamWheelTracker.cs`, `WorldMovementManager`, `DifficultyManager`, `MonoBehaviour`, `ShieldController`, `SpeedPowerUpController`, `GameMusicController`, `Vector2`?**
  _High betweenness centrality (0.167) - this node is a cross-community bridge._
- **What connects `PendingTopVisionArrival`, `PendingTopVisionRestartArrival`, `IsTransitioning` to the rest of the system?**
  _89 weakly-connected nodes found - possible missing edges._
- **Should `SeaUIController` be split into smaller, more focused modules?**
  _Cohesion score 0.08028846153846154 - nodes in this community are weakly interconnected._
- **Why does `GameManager` connect `GameManager` to `SeaUIController`, `Transform`, `WorldChunk`, `CameraTransitionController`, `UIManager`, `VesselType`, `GameDurationProgress`, `WorldMovementManager`, `MonoBehaviour`, `SeaWorldCurvatureController`, `unityengine`, `SpeedPowerUpController`, `PlaneInteraction`, `GameMusicController`, `GameManager.GameOver`, `GameEvents`, `GameManager.RestartGame`, `FadeController`, `Coin`, `GameState`?**
  _High betweenness centrality (0.130) - this node is a cross-community bridge._
- **Should `Transform` be split into smaller, more focused modules?**
  _Cohesion score 0.06078316773816481 - nodes in this community are weakly interconnected._
- **Why does `SeaWebcamWheelTracker` connect `SeaWebcamWheelTracker` to `SeaUIController`, `Transform`, `GameDurationProgress`, `SeaWebcamWheelTracker.cs`, `MonoBehaviour`, `Vector2`, `SeaWebcamWheelTracker.BuildOverlayUI`?**
  _High betweenness centrality (0.088) - this node is a cross-community bridge._
- **Should `PlaneController` be split into smaller, more focused modules?**
  _Cohesion score 0.05075187969924812 - nodes in this community are weakly interconnected._