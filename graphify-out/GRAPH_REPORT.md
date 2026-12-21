# Graph Report - Scripts  (2026-12-21)

## Corpus Check
- 74 files · ~50,501 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 94 file(s) not represented in the graph (top: .meta 94)
- WARNING: 94 of 168 files seen (56%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 1051 nodes · 2584 edges · 42 communities (23 shown, 19 thin omitted)
- Extraction: 95% EXTRACTED · 5% INFERRED · 0% AMBIGUOUS · INFERRED: 133 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `8463b541`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- SeaUIController
- unityengine
- PlaneController
- GameObject
- Missile
- GameAudioController
- ShieldController
- SeaWebcamWheelTracker
- SeaDynamicAudioController
- UIManager
- SeaCombatHUDFeedback
- PlaneCameraController
- PooledObject
- CameraWaterSplashController
- CameraTransitionController
- GameManager
- RectTransform
- DifficultyManager
- MonoBehaviour
- SeaWorldCurvatureController
- Vector3
- SeaWaveField
- SpeedPowerUpController
- WorldMovementManager
- Transform
- GameEvents
- CinematicCameraFollow
- CinematicProgressSceneBuilder
- DroneTargetMover
- FinalSequenceController
- FadeController
- Renderer
- DroneLightFader
- SpeedLineController
- GameOverController
- PlaneDeathController
- GameDifficulty
- GameState

## God Nodes (most connected - your core abstractions)
1. `SeaUIController` - 90 edges
2. `GameManager` - 69 edges
3. `PlaneController` - 52 edges
4. `SeaWebcamWheelTracker` - 51 edges
5. `SeaCombatHUDFeedback` - 48 edges
6. `WorldMovementManager` - 47 edges
7. `SeaDynamicAudioController` - 45 edges
8. `ShieldController` - 43 edges
9. `UIManager` - 42 edges
10. `DifficultyManager` - 42 edges

## Surprising Connections (you probably didn't know these)
- `SeaNearMissDetector` --references--> `Missile`  [EXTRACTED]
  Assets/Scripts/Sea/SeaNearMissDetector.cs → Assets/Scripts/Air Defence/Missile.cs
- `CameraTransitionController` --references--> `PlaneCameraController`  [EXTRACTED]
  Assets/Scripts/Camera/CameraTransitionController.cs → Assets/Scripts/Camera/PlaneCameraController.cs
- `CameraTransitionController` --references--> `GameManager`  [EXTRACTED]
  Assets/Scripts/Camera/CameraTransitionController.cs → Assets/Scripts/World/Manager/GameManager.cs
- `SeaUIController` --references--> `CameraTransitionController`  [EXTRACTED]
  Assets/Scripts/Sea/SeaUIController.cs → Assets/Scripts/Camera/CameraTransitionController.cs
- `UIManager` --references--> `CameraTransitionController`  [EXTRACTED]
  Assets/Scripts/UI/UIManager.cs → Assets/Scripts/Camera/CameraTransitionController.cs

## Import Cycles
- None detected.

## Communities (42 total, 19 thin omitted)

### Community 0 - "SeaUIController"
Cohesion: 0.06
Nodes (4): SeaLeaderboardManager, RecordWrapper, TimeRecordEntry, SeaUIController

### Community 1 - "unityengine"
Cohesion: 0.06
Nodes (5): ShieldPickup, SpeedPowerUpPickup, FinallTarget, ActiveTargetTransform, Obstacle

### Community 2 - "PlaneController"
Cohesion: 0.05
Nodes (11): PlaneController, ActiveProfile, ActiveVesselType, CurrentLateralNormalized, CurrentRollDeg, Input, SeaBoatSprayVFX, SeaIslandDeflector (+3 more)

### Community 3 - "GameObject"
Cohesion: 0.06
Nodes (12): SeaMovingObstacle, ChunkContent, ChunkManager, InitialChunkCount, Instance, WorldChunk, FinalTarget, Length (+4 more)

### Community 4 - "Missile"
Cohesion: 0.06
Nodes (6): AirDefenseController, GroundDefenceHolder, Missile, IsActivelyHoming, Radar, GameMusicController

### Community 5 - "GameAudioController"
Cohesion: 0.07
Nodes (11): VesselType, Speedboat, USV, VesselSelectionManager, CurrentVessel, HasLoadedSelection, Instance, SelectedVessel (+3 more)

### Community 6 - "ShieldController"
Cohesion: 0.08
Nodes (6): ShieldController, Duration, EffectiveDuration, IsActive, RemainingTime, SeaForkGuideBeacon

### Community 7 - "SeaWebcamWheelTracker"
Cohesion: 0.10
Nodes (4): SeaWebcamWheelTracker, HasWebcamHardware, IsCameraRunning, TrackingEnabled

### Community 11 - "PlaneCameraController"
Cohesion: 0.08
Nodes (6): PlaneCameraController, WebGLAdaptiveQuality, Level, PlaneInteraction, IsInvulnerable, SeaNearMissDetector

### Community 12 - "PooledObject"
Cohesion: 0.12
Nodes (10): ContentGenerator, ObjectPool, PooledObject, PoolType, PoolManager, InitialChunkCount, PoolConfig, PoolType (+2 more)

### Community 13 - "CameraWaterSplashController"
Cohesion: 0.12
Nodes (5): CameraWaterSplashController, Instance, LensDroplet, MistPuff, WetStreak

### Community 14 - "CameraTransitionController"
Cohesion: 0.15
Nodes (4): CameraTransitionController, IsTransitioning, PendingTopVisionArrival, PendingTopVisionRestartArrival

### Community 15 - "GameManager"
Cohesion: 0.08
Nodes (16): GameManager, AutoRestartNextRound, CourseProgress, CurrentGroundType, Distance, ElapsedTime, GameDuration, Instance (+8 more)

### Community 17 - "DifficultyManager"
Cohesion: 0.09
Nodes (17): DifficultyManager, CoinCount, CurrentDifficulty, CurrentProgress, EasyBaseSpeed, EasyMaxSpeed, HardBaseSpeed, HardMaxSpeed (+9 more)

### Community 18 - "MonoBehaviour"
Cohesion: 0.11
Nodes (6): DroneEngine, PauseController, PropellerController, StartChunkEnvironment, SelfRotate, FinalTargetMissedTrigger

### Community 19 - "SeaWorldCurvatureController"
Cohesion: 0.17
Nodes (6): SeaWorldCurvatureController, CurrentCurvature, CurrentHeadingDeg, Instance, NormalizedCurve, TravelDistance

### Community 20 - "Vector3"
Cohesion: 0.22
Nodes (3): PersianGulfHorizonManager, LighthouseBeaconUnit, SeagullUnit

### Community 21 - "SeaWaveField"
Cohesion: 0.13
Nodes (5): SeaFloatingItem, SeaWaveField, Instance, ScrolledDistance, SeaLevel

### Community 22 - "SpeedPowerUpController"
Cohesion: 0.18
Nodes (5): SpeedPowerUpController, Duration, EffectiveDuration, IsActive, RemainingTime

### Community 23 - "WorldMovementManager"
Cohesion: 0.12
Nodes (9): WorldMovingEffect, WorldMovementManager, BaseWorldSpeed, IsMovementEnabled, IsNearMissSurgeActive, RealSpeed, SpeedMultiplier, VesselSpeedMultiplier (+1 more)

### Community 29 - "DroneTargetMover"
Cohesion: 0.25
Nodes (3): DroneHover, DroneTargetMover, BasePosition

### Community 40 - "GameDifficulty"
Cohesion: 0.40
Nodes (4): GameDifficulty, Easy, Hard, Normal

### Community 41 - "GameState"
Cohesion: 0.40
Nodes (5): GameState, GameOver, Playing, Victory, Waiting

## Knowledge Gaps
- **98 isolated node(s):** `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival`, `IsTransitioning`, `BasePosition` (+93 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 245 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **19 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `SeaUIController` connect `SeaUIController` to `FadeController`, `unityengine`, `PlaneController`, `GameObject`, `GameAudioController`, `ShieldController`, `UIManager`, `CameraWaterSplashController`, `CameraTransitionController`, `GameManager`, `RectTransform`, `DifficultyManager`, `MonoBehaviour`, `SpeedPowerUpController`, `WorldMovementManager`, `Color`?**
  _High betweenness centrality (0.149) - this node is a cross-community bridge._
- **What connects `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival` to the rest of the system?**
  _98 weakly-connected nodes found - possible missing edges._
- **Should `SeaUIController` be split into smaller, more focused modules?**
  _Cohesion score 0.058426966292134834 - nodes in this community are weakly interconnected._
- **Why does `GameManager` connect `GameManager` to `SeaUIController`, `unityengine`, `FadeController`, `GameObject`, `GameAudioController`, `SeaDynamicAudioController`, `UIManager`, `SeaCombatHUDFeedback`, `PlaneCameraController`, `GameState`, `CameraTransitionController`, `RectTransform`, `MonoBehaviour`, `SeaWorldCurvatureController`, `SpeedPowerUpController`, `WorldMovementManager`, `IEnumerator`, `GameEvents`?**
  _High betweenness centrality (0.123) - this node is a cross-community bridge._
- **Should `unityengine` be split into smaller, more focused modules?**
  _Cohesion score 0.05593561368209256 - nodes in this community are weakly interconnected._
- **Why does `SeaWebcamWheelTracker` connect `SeaWebcamWheelTracker` to `SeaUIController`, `unityengine`, `GameObject`, `SeaCombatHUDFeedback`, `CameraWaterSplashController`, `RectTransform`, `MonoBehaviour`, `Color`?**
  _High betweenness centrality (0.080) - this node is a cross-community bridge._
- **Should `PlaneController` be split into smaller, more focused modules?**
  _Cohesion score 0.052403846153846155 - nodes in this community are weakly interconnected._