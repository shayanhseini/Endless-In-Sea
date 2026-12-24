# Graph Report - Scripts  (2026-12-24)

## Corpus Check
- 76 files · ~60,529 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 96 file(s) not represented in the graph (top: .meta 96)
- WARNING: 96 of 172 files seen (56%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 1122 nodes · 2855 edges · 57 communities (24 shown, 33 thin omitted)
- Extraction: 95% EXTRACTED · 5% INFERRED · 0% AMBIGUOUS · INFERRED: 146 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `3103bf81`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- SeaUIController
- MonoBehaviour
- SeaDynamicAudioController
- UIManager
- GameObject
- Missile
- SeaWebcamWheelTracker
- SeaCombatHUDFeedback
- RectTransform
- ShieldController
- Transform
- VesselType
- GameManager
- PersianGulfHorizonManager
- CameraWaterSplashController
- DifficultyManager
- ChunkManager
- PlaneController
- Collider
- WorldMovementManager
- SeaWorldCurvatureController
- SeaWaveField
- SpeedPowerUpController
- SeaSteerButton
- SeaRocketStrikeController
- SeaBoatSprayVFX
- SeaMineExplosionVFX
- SeaVesselProfile
- FinallTarget
- SeaSurfaceScroller
- CinematicProgressSceneBuilder
- DroneTargetMover
- WebGLAdaptiveQuality
- GameManager.GameOver
- FadeController
- SeaIslandDeflector.TriggerNonLethalScrapeFeedback
- Coin
- DroneLightFader
- GameEvents
- GroundDefenceHolder.ResetMissile
- CinematicCameraFollow
- PlaneDeathController
- SeaFloatingItem
- GameDifficulty
- GameState
- DroneEngine
- PauseController
- PropellerController
- SelfRotate

## God Nodes (most connected - your core abstractions)
1. `SeaUIController` - 91 edges
2. `GameManager` - 73 edges
3. `PlaneController` - 57 edges
4. `WorldMovementManager` - 52 edges
5. `SeaWebcamWheelTracker` - 51 edges
6. `SeaCombatHUDFeedback` - 49 edges
7. `SeaDynamicAudioController` - 47 edges
8. `ShieldController` - 43 edges
9. `UIManager` - 42 edges
10. `DifficultyManager` - 42 edges

## Surprising Connections (you probably didn't know these)
- `GroundDefenceHolder` --references--> `Missile`  [EXTRACTED]
  Assets/Scripts/Air Defence/GroundDefenceHolder.cs → Assets/Scripts/Air Defence/Missile.cs
- `GroundDefenceHolder` --references--> `Radar`  [EXTRACTED]
  Assets/Scripts/Air Defence/GroundDefenceHolder.cs → Assets/Scripts/Air Defence/Radar.cs
- `CameraTransitionController` --references--> `PlaneCameraController`  [EXTRACTED]
  Assets/Scripts/Camera/CameraTransitionController.cs → Assets/Scripts/Camera/PlaneCameraController.cs
- `CameraTransitionController` --references--> `GameManager`  [EXTRACTED]
  Assets/Scripts/Camera/CameraTransitionController.cs → Assets/Scripts/World/Manager/GameManager.cs
- `SeaUIController` --references--> `CameraTransitionController`  [EXTRACTED]
  Assets/Scripts/Sea/SeaUIController.cs → Assets/Scripts/Camera/CameraTransitionController.cs

## Import Cycles
- None detected.

## Communities (57 total, 33 thin omitted)

### Community 0 - "SeaUIController"
Cohesion: 0.06
Nodes (4): SeaLeaderboardManager, RecordWrapper, TimeRecordEntry, SeaUIController

### Community 1 - "MonoBehaviour"
Cohesion: 0.06
Nodes (20): SeaForkGuideBeacon, SeaMovingObstacle, ContentGenerator, ObjectPool, PooledObject, PoolType, PoolManager, InitialChunkCount (+12 more)

### Community 2 - "SeaDynamicAudioController"
Cohesion: 0.06
Nodes (6): PlaneCameraController, PlaneInteraction, IsInvulnerable, SeaDynamicAudioController, Instance, SeaNearMissDetector

### Community 3 - "UIManager"
Cohesion: 0.06
Nodes (6): CameraTransitionController, IsTransitioning, PendingTopVisionArrival, PendingTopVisionRestartArrival, UIManager, SaveManager

### Community 4 - "GameObject"
Cohesion: 0.06
Nodes (7): DifficultyUIController, StartChunkEnvironment, SpeedLineController, FinalGroundTrigger, FinalSequenceMissile, GameAudioController, GameOverController

### Community 5 - "Missile"
Cohesion: 0.07
Nodes (5): AirDefenseController, Missile, IsActivelyHoming, Radar, GameMusicController

### Community 6 - "SeaWebcamWheelTracker"
Cohesion: 0.10
Nodes (4): SeaWebcamWheelTracker, HasWebcamHardware, IsCameraRunning, TrackingEnabled

### Community 8 - "RectTransform"
Cohesion: 0.14
Nodes (4): GameDurationProgress, LensDroplet, MistPuff, WetStreak

### Community 9 - "ShieldController"
Cohesion: 0.12
Nodes (4): ShieldController, Duration, IsActive, RemainingTime

### Community 11 - "VesselType"
Cohesion: 0.11
Nodes (13): VesselType, Almohandes, Azarakhsh, Heydar110, Speedboat, Taregh, USV, VesselSelectionManager (+5 more)

### Community 12 - "GameManager"
Cohesion: 0.08
Nodes (16): GameManager, AutoRestartNextRound, CourseProgress, CurrentGroundType, Distance, ElapsedTime, GameDuration, Instance (+8 more)

### Community 13 - "PersianGulfHorizonManager"
Cohesion: 0.14
Nodes (4): PersianGulfHorizonManager, LighthouseBeaconUnit, SeagullUnit, ShippingLaneVessel

### Community 15 - "DifficultyManager"
Cohesion: 0.09
Nodes (17): DifficultyManager, CoinCount, CurrentDifficulty, CurrentProgress, EasyBaseSpeed, EasyMaxSpeed, HardBaseSpeed, HardMaxSpeed (+9 more)

### Community 16 - "ChunkManager"
Cohesion: 0.13
Nodes (3): ChunkManager, InitialChunkCount, Instance

### Community 17 - "PlaneController"
Cohesion: 0.14
Nodes (6): PlaneController, ActiveProfile, ActiveVesselType, CurrentLateralNormalized, CurrentRollDeg, Input

### Community 18 - "Collider"
Cohesion: 0.14
Nodes (3): ShieldPickup, SpeedPowerUpPickup, Obstacle

### Community 19 - "WorldMovementManager"
Cohesion: 0.13
Nodes (8): WorldMovementManager, BaseWorldSpeed, IsMovementEnabled, IsNearMissSurgeActive, RealSpeed, SpeedMultiplier, VesselSpeedMultiplier, WorldSpeed

### Community 20 - "SeaWorldCurvatureController"
Cohesion: 0.17
Nodes (6): SeaWorldCurvatureController, CurrentCurvature, CurrentHeadingDeg, Instance, NormalizedCurve, TravelDistance

### Community 22 - "SeaWaveField"
Cohesion: 0.15
Nodes (4): SeaWaveField, Instance, ScrolledDistance, SeaLevel

### Community 23 - "SpeedPowerUpController"
Cohesion: 0.18
Nodes (5): SpeedPowerUpController, Duration, EffectiveDuration, IsActive, RemainingTime

### Community 25 - "SeaRocketStrikeController"
Cohesion: 0.18
Nodes (3): SeaRocketStrikeController, IsStrikeActive, FinalSequenceController

### Community 36 - "DroneTargetMover"
Cohesion: 0.25
Nodes (3): DroneHover, DroneTargetMover, BasePosition

### Community 50 - "GameDifficulty"
Cohesion: 0.40
Nodes (4): GameDifficulty, Easy, Hard, Normal

### Community 51 - "GameState"
Cohesion: 0.40
Nodes (5): GameState, GameOver, Playing, Victory, Waiting

## Knowledge Gaps
- **102 isolated node(s):** `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival`, `IsTransitioning`, `BasePosition` (+97 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 255 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **33 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `SeaUIController` connect `SeaUIController` to `MonoBehaviour`, `UIManager`, `GameObject`, `SeaWebcamWheelTracker`, `SeaCombatHUDFeedback`, `FadeController`, `RectTransform`, `ShieldController`, `GameManager`, `CameraWaterSplashController`, `DifficultyManager`, `PlaneController`, `WorldMovementManager`, `SpeedPowerUpController`, `system`, `TMP_Text`?**
  _High betweenness centrality (0.145) - this node is a cross-community bridge._
- **What connects `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival` to the rest of the system?**
  _102 weakly-connected nodes found - possible missing edges._
- **Should `SeaUIController` be split into smaller, more focused modules?**
  _Cohesion score 0.0568986568986569 - nodes in this community are weakly interconnected._
- **Why does `GameManager` connect `GameManager` to `SeaUIController`, `MonoBehaviour`, `SeaDynamicAudioController`, `UIManager`, `GameObject`, `SeaCombatHUDFeedback`, `RectTransform`, `VesselType`, `ChunkManager`, `WorldMovementManager`, `SeaWorldCurvatureController`, `SpeedPowerUpController`, `SeaRocketStrikeController`, `IEnumerator`, `unityengine_ui`, `FinallTarget`, `GameManager.GameOver`, `FadeController`, `Coin`, `GameState`?**
  _High betweenness centrality (0.092) - this node is a cross-community bridge._
- **Should `MonoBehaviour` be split into smaller, more focused modules?**
  _Cohesion score 0.05516475379489078 - nodes in this community are weakly interconnected._
- **Why does `SeaCombatHUDFeedback` connect `SeaCombatHUDFeedback` to `MonoBehaviour`, `UIManager`, `GameObject`, `RectTransform`, `Transform`, `GameManager`, `CameraWaterSplashController`, `SpeedPowerUpController`, `system`, `TMP_Text`?**
  _High betweenness centrality (0.073) - this node is a cross-community bridge._
- **Should `SeaDynamicAudioController` be split into smaller, more focused modules?**
  _Cohesion score 0.06409130816505706 - nodes in this community are weakly interconnected._