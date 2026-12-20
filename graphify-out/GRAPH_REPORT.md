# Graph Report - Scripts  (2026-12-20)

## Corpus Check
- 71 files · ~44,293 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 91 file(s) not represented in the graph (top: .meta 91)
- WARNING: 91 of 162 files seen (56%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 980 nodes · 2359 edges · 56 communities (25 shown, 31 thin omitted)
- Extraction: 95% EXTRACTED · 5% INFERRED · 0% AMBIGUOUS · INFERRED: 120 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `7204bce3`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- SeaUIController
- Missile
- SeaWebcamWheelTracker
- SeaDynamicAudioController
- UIManager
- ShieldController
- SeaCombatHUDFeedback
- PooledObject
- DifficultyManager
- SeaWaveField
- GameAudioController
- GameDurationProgress
- GameManager
- CameraWaterSplashController
- MonoBehaviour
- ChunkManager
- SeaWorldCurvatureController
- Transform
- SeaLeaderboardManager
- WorldMovementManager
- Vector3
- SpeedPowerUpController
- Collider
- SeaSteerButton
- PlaneController
- SeaBoatSprayVFX
- VesselType
- PlaneController.Awake
- PlaneInteraction
- VesselSelectionManager
- WorldChunk
- SeaIslandDeflector.TriggerNonLethalScrapeFeedback
- RectTransform
- DroneTargetMover
- ChunkContent
- WorldChunk.ResetContent
- CinematicProgressSceneBuilder
- WebGLAdaptiveQuality
- SeaSurfaceScroller
- GameEvents
- DroneLightFader
- FadeController
- SpeedLineController
- GameOverController
- PlaneDeathController
- Coin
- FloatingObject
- GameState
- StartChunkEnvironment
- WorldMovingEffect

## God Nodes (most connected - your core abstractions)
1. `SeaUIController` - 86 edges
2. `GameManager` - 67 edges
3. `PlaneController` - 51 edges
4. `SeaWebcamWheelTracker` - 51 edges
5. `SeaCombatHUDFeedback` - 43 edges
6. `UIManager` - 42 edges
7. `DifficultyManager` - 42 edges
8. `WorldMovementManager` - 42 edges
9. `CameraTransitionController` - 41 edges
10. `ShieldController` - 40 edges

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

## Communities (56 total, 31 thin omitted)

### Community 0 - "SeaUIController"
Cohesion: 0.06
Nodes (5): CameraTransitionController, IsTransitioning, PendingTopVisionArrival, PendingTopVisionRestartArrival, SeaUIController

### Community 1 - "Missile"
Cohesion: 0.09
Nodes (5): AirDefenseController, GroundDefenceHolder, Missile, IsActivelyHoming, Radar

### Community 2 - "SeaWebcamWheelTracker"
Cohesion: 0.10
Nodes (4): SeaWebcamWheelTracker, HasWebcamHardware, IsCameraRunning, TrackingEnabled

### Community 3 - "SeaDynamicAudioController"
Cohesion: 0.11
Nodes (3): SeaDynamicAudioController, Instance, GameMusicController

### Community 5 - "ShieldController"
Cohesion: 0.11
Nodes (4): ShieldController, Duration, IsActive, RemainingTime

### Community 7 - "PooledObject"
Cohesion: 0.13
Nodes (10): ContentGenerator, ObjectPool, PooledObject, PoolType, PoolManager, InitialChunkCount, PoolConfig, PoolType (+2 more)

### Community 8 - "DifficultyManager"
Cohesion: 0.08
Nodes (21): DifficultyManager, CoinCount, CurrentDifficulty, CurrentProgress, EasyBaseSpeed, EasyMaxSpeed, HardBaseSpeed, HardMaxSpeed (+13 more)

### Community 10 - "SeaWaveField"
Cohesion: 0.09
Nodes (6): SeaFloatingItem, SeaWaveField, Instance, ScrolledDistance, SeaLevel, FinalSequenceController

### Community 13 - "GameManager"
Cohesion: 0.09
Nodes (15): GameManager, AutoRestartNextRound, CourseProgress, CurrentGroundType, Distance, ElapsedTime, GameDuration, Instance (+7 more)

### Community 15 - "MonoBehaviour"
Cohesion: 0.10
Nodes (6): DroneEngine, PauseController, PropellerController, PersianGulfHorizonManager, SelfRotate, FinalTargetMissedTrigger

### Community 16 - "ChunkManager"
Cohesion: 0.14
Nodes (3): ChunkManager, InitialChunkCount, Instance

### Community 17 - "SeaWorldCurvatureController"
Cohesion: 0.17
Nodes (6): SeaWorldCurvatureController, CurrentCurvature, CurrentHeadingDeg, Instance, NormalizedCurve, TravelDistance

### Community 19 - "SeaLeaderboardManager"
Cohesion: 0.21
Nodes (3): SeaLeaderboardManager, RecordWrapper, TimeRecordEntry

### Community 20 - "WorldMovementManager"
Cohesion: 0.14
Nodes (7): WorldMovementManager, BaseWorldSpeed, IsMovementEnabled, RealSpeed, SpeedMultiplier, VesselSpeedMultiplier, WorldSpeed

### Community 22 - "SpeedPowerUpController"
Cohesion: 0.21
Nodes (4): SpeedPowerUpController, Duration, IsActive, RemainingTime

### Community 23 - "Collider"
Cohesion: 0.20
Nodes (3): ShieldPickup, SpeedPowerUpPickup, Obstacle

### Community 26 - "PlaneController"
Cohesion: 0.19
Nodes (6): PlaneController, ActiveProfile, ActiveVesselType, CurrentLateralNormalized, CurrentRollDeg, Input

### Community 28 - "VesselType"
Cohesion: 0.27
Nodes (4): VesselType, Speedboat, USV, VesselSelectionUIController

### Community 30 - "PlaneInteraction"
Cohesion: 0.17
Nodes (4): PlaneInteraction, IsInvulnerable, FinallTarget, ActiveTargetTransform

### Community 31 - "VesselSelectionManager"
Cohesion: 0.23
Nodes (5): VesselSelectionManager, CurrentVessel, HasLoadedSelection, Instance, SelectedVessel

### Community 32 - "WorldChunk"
Cohesion: 0.21
Nodes (3): WorldChunk, FinalTarget, Length

### Community 35 - "RectTransform"
Cohesion: 0.38
Nodes (3): LensDroplet, MistPuff, WetStreak

### Community 36 - "DroneTargetMover"
Cohesion: 0.22
Nodes (3): DroneHover, DroneTargetMover, BasePosition

### Community 38 - "WorldChunk.ResetContent"
Cohesion: 0.24
Nodes (4): GroundType, Desert, Dirt, Sea

### Community 52 - "GameState"
Cohesion: 0.40
Nodes (5): GameState, GameOver, Playing, Victory, Waiting

## Knowledge Gaps
- **94 isolated node(s):** `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival`, `IsTransitioning`, `BasePosition` (+89 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 232 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **31 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `SeaUIController` connect `SeaUIController` to `TMP_Text`, `RectTransform`, `UIManager`, `ShieldController`, `DifficultyManager`, `GameAudioController`, `GameManager`, `MonoBehaviour`, `Transform`, `WorldMovementManager`, `SpeedPowerUpController`, `SeaWebcamWheelTracker.cs`, `PlaneController`, `VesselType`?**
  _High betweenness centrality (0.151) - this node is a cross-community bridge._
- **What connects `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival` to the rest of the system?**
  _94 weakly-connected nodes found - possible missing edges._
- **Should `SeaUIController` be split into smaller, more focused modules?**
  _Cohesion score 0.05726975222066386 - nodes in this community are weakly interconnected._
- **Why does `GameManager` connect `GameManager` to `SeaUIController`, `UIManager`, `SeaCombatHUDFeedback`, `unityengine`, `GameAudioController`, `GameDurationProgress`, `MonoBehaviour`, `ChunkManager`, `SeaWorldCurvatureController`, `WorldMovementManager`, `SpeedPowerUpController`, `PlaneInteraction`, `VesselSelectionManager`, `WorldChunk.ResetContent`, `GameManager.GameOver`, `GameEvents`, `GameManager.RestartGame`, `FadeController`, `Coin`, `GameState`, `StartChunkEnvironment`?**
  _High betweenness centrality (0.120) - this node is a cross-community bridge._
- **Should `Missile` be split into smaller, more focused modules?**
  _Cohesion score 0.08536585365853659 - nodes in this community are weakly interconnected._
- **Why does `PlaneController` connect `PlaneController` to `SeaUIController`, `SeaIslandDeflector.TriggerNonLethalScrapeFeedback`, `SeaDynamicAudioController`, `DroneTargetMover`, `SeaWaveField`, `CameraWaterSplashController`, `MonoBehaviour`, `SeaWorldCurvatureController`, `Transform`, `WorldMovementManager`, `Vector3`, `SpeedPowerUpController`, `SeaSteerButton`, `SeaWebcamWheelTracker.cs`, `SeaBoatSprayVFX`, `VesselType`, `PlaneController.Awake`?**
  _High betweenness centrality (0.079) - this node is a cross-community bridge._
- **Should `SeaWebcamWheelTracker` be split into smaller, more focused modules?**
  _Cohesion score 0.09743589743589744 - nodes in this community are weakly interconnected._