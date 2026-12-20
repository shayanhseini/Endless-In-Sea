# Graph Report - Scripts  (2026-12-20)

## Corpus Check
- 71 files · ~42,702 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 91 file(s) not represented in the graph (top: .meta 91)
- WARNING: 91 of 162 files seen (56%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 965 nodes · 2299 edges · 43 communities (20 shown, 23 thin omitted)
- Extraction: 95% EXTRACTED · 5% INFERRED · 0% AMBIGUOUS · INFERRED: 119 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `97a4417f`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- SeaUIController
- ShieldController
- GameObject
- WorldChunk
- unityengine
- GameAudioController
- CameraTransitionController
- SeaWebcamWheelTracker
- UIManager
- SeaCombatHUDFeedback
- GameDurationProgress
- SeaWaveField
- CameraWaterSplashController
- DifficultyManager
- Missile
- WorldMovementManager
- GameManager
- PlaneController
- SeaWorldCurvatureController
- AirDefenseController
- SpeedPowerUpController
- SeaSteerButton
- MonoBehaviour
- SeaBoatSprayVFX
- WebGLAdaptiveQuality
- WorldChunk.ResetContent
- GameEvents
- SeaSurfaceScroller
- FadeController
- Coin
- DroneLightFader
- PlaneController.Awake
- PersianGulfHorizonManager
- CinematicCameraFollow
- PlaneDeathController
- FloatingObject
- GameDifficulty
- GameState
- PauseController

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
10. `ShieldController` - 39 edges

## Surprising Connections (you probably didn't know these)
- `AirDefenseController` --references--> `Missile`  [EXTRACTED]
  Assets/Scripts/Air Defence/AirDefenseController.cs → Assets/Scripts/Air Defence/Missile.cs
- `GroundDefenceHolder` --references--> `Missile`  [EXTRACTED]
  Assets/Scripts/Air Defence/GroundDefenceHolder.cs → Assets/Scripts/Air Defence/Missile.cs
- `CameraTransitionController` --references--> `GameManager`  [EXTRACTED]
  Assets/Scripts/Camera/CameraTransitionController.cs → Assets/Scripts/World/Manager/GameManager.cs
- `SeaUIController` --references--> `CameraTransitionController`  [EXTRACTED]
  Assets/Scripts/Sea/SeaUIController.cs → Assets/Scripts/Camera/CameraTransitionController.cs
- `UIManager` --references--> `CameraTransitionController`  [EXTRACTED]
  Assets/Scripts/UI/UIManager.cs → Assets/Scripts/Camera/CameraTransitionController.cs

## Import Cycles
- None detected.

## Communities (43 total, 23 thin omitted)

### Community 0 - "SeaUIController"
Cohesion: 0.06
Nodes (4): SeaLeaderboardManager, RecordWrapper, TimeRecordEntry, SeaUIController

### Community 1 - "ShieldController"
Cohesion: 0.06
Nodes (8): PlaneInteraction, IsInvulnerable, ShieldController, IsActive, RemainingTime, SeaDynamicAudioController, Instance, GameMusicController

### Community 2 - "GameObject"
Cohesion: 0.05
Nodes (11): ShieldPickup, SpeedPowerUpPickup, ChunkContent, StartChunkEnvironment, SpeedLineController, FinalGroundTrigger, FinallTarget, ActiveTargetTransform (+3 more)

### Community 3 - "WorldChunk"
Cohesion: 0.06
Nodes (16): ContentGenerator, ObjectPool, PooledObject, PoolType, PoolManager, InitialChunkCount, PoolConfig, PoolType (+8 more)

### Community 5 - "GameAudioController"
Cohesion: 0.07
Nodes (11): VesselType, Speedboat, USV, VesselSelectionManager, CurrentVessel, HasLoadedSelection, Instance, SelectedVessel (+3 more)

### Community 6 - "CameraTransitionController"
Cohesion: 0.09
Nodes (8): CameraTransitionController, IsTransitioning, PendingTopVisionArrival, PendingTopVisionRestartArrival, PlaneCameraController, DroneHover, DroneTargetMover, BasePosition

### Community 7 - "SeaWebcamWheelTracker"
Cohesion: 0.09
Nodes (4): SeaWebcamWheelTracker, HasWebcamHardware, IsCameraRunning, TrackingEnabled

### Community 11 - "SeaWaveField"
Cohesion: 0.09
Nodes (6): SeaFloatingItem, SeaWaveField, Instance, ScrolledDistance, SeaLevel, FinalSequenceController

### Community 12 - "CameraWaterSplashController"
Cohesion: 0.15
Nodes (4): CameraWaterSplashController, Instance, LensDroplet, MistPuff

### Community 13 - "DifficultyManager"
Cohesion: 0.10
Nodes (17): DifficultyManager, CoinCount, CurrentDifficulty, CurrentProgress, EasyBaseSpeed, EasyMaxSpeed, HardBaseSpeed, HardMaxSpeed (+9 more)

### Community 15 - "WorldMovementManager"
Cohesion: 0.11
Nodes (8): WorldMovingEffect, WorldMovementManager, BaseWorldSpeed, IsMovementEnabled, RealSpeed, SpeedMultiplier, VesselSpeedMultiplier, WorldSpeed

### Community 16 - "GameManager"
Cohesion: 0.09
Nodes (15): GameManager, AutoRestartNextRound, CourseProgress, CurrentGroundType, Distance, ElapsedTime, GameDuration, Instance (+7 more)

### Community 17 - "PlaneController"
Cohesion: 0.12
Nodes (7): PlaneController, ActiveProfile, ActiveVesselType, CurrentLateralNormalized, CurrentRollDeg, Input, SeaIslandDeflector

### Community 18 - "SeaWorldCurvatureController"
Cohesion: 0.17
Nodes (6): SeaWorldCurvatureController, CurrentCurvature, CurrentHeadingDeg, Instance, NormalizedCurve, TravelDistance

### Community 19 - "AirDefenseController"
Cohesion: 0.16
Nodes (3): AirDefenseController, GroundDefenceHolder, Radar

### Community 21 - "SpeedPowerUpController"
Cohesion: 0.21
Nodes (4): SpeedPowerUpController, Duration, IsActive, RemainingTime

### Community 23 - "MonoBehaviour"
Cohesion: 0.15
Nodes (4): DroneEngine, PropellerController, SelfRotate, FinalTargetMissedTrigger

### Community 26 - "WorldChunk.ResetContent"
Cohesion: 0.24
Nodes (4): GroundType, Desert, Dirt, Sea

### Community 38 - "GameDifficulty"
Cohesion: 0.40
Nodes (4): GameDifficulty, Easy, Hard, Normal

### Community 40 - "GameState"
Cohesion: 0.40
Nodes (5): GameState, GameOver, Playing, Victory, Waiting

## Knowledge Gaps
- **93 isolated node(s):** `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival`, `IsTransitioning`, `BasePosition` (+88 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 231 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **23 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `SeaUIController` connect `SeaUIController` to `ShieldController`, `GameObject`, `unityengine`, `GameAudioController`, `CameraTransitionController`, `SeaWebcamWheelTracker`, `UIManager`, `GameDurationProgress`, `DifficultyManager`, `WorldMovementManager`, `GameManager`, `PlaneController`, `Transform`, `SpeedPowerUpController`, `MonoBehaviour`, `FadeController`?**
  _High betweenness centrality (0.148) - this node is a cross-community bridge._
- **What connects `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival` to the rest of the system?**
  _93 weakly-connected nodes found - possible missing edges._
- **Should `SeaUIController` be split into smaller, more focused modules?**
  _Cohesion score 0.06329113924050633 - nodes in this community are weakly interconnected._
- **Why does `GameManager` connect `GameManager` to `SeaUIController`, `ShieldController`, `GameObject`, `WorldChunk`, `unityengine`, `GameAudioController`, `CameraTransitionController`, `UIManager`, `SeaCombatHUDFeedback`, `GameDurationProgress`, `WorldMovementManager`, `SeaWorldCurvatureController`, `SpeedPowerUpController`, `MonoBehaviour`, `WorldChunk.ResetContent`, `GameEvents`, `GameManager.GameOver`, `FadeController`, `Coin`, `GameManager.RestartGame`, `GameState`?**
  _High betweenness centrality (0.122) - this node is a cross-community bridge._
- **Should `ShieldController` be split into smaller, more focused modules?**
  _Cohesion score 0.05754475703324808 - nodes in this community are weakly interconnected._
- **Why does `PlaneController` connect `PlaneController` to `SeaUIController`, `PlaneController.Awake`, `GameObject`, `ShieldController`, `unityengine`, `GameAudioController`, `CameraTransitionController`, `PlaneController.UpdateBuoyancyAndAttitude`, `SeaWaveField`, `CameraWaterSplashController`, `WorldMovementManager`, `SeaWorldCurvatureController`, `Transform`, `SpeedPowerUpController`, `SeaSteerButton`, `MonoBehaviour`, `SeaBoatSprayVFX`?**
  _High betweenness centrality (0.078) - this node is a cross-community bridge._
- **Should `GameObject` be split into smaller, more focused modules?**
  _Cohesion score 0.051923076923076926 - nodes in this community are weakly interconnected._