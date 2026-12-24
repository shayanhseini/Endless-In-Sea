# Graph Report - Scripts  (2026-12-24)

## Corpus Check
- 77 files · ~63,112 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 97 file(s) not represented in the graph (top: .meta 97)
- WARNING: 97 of 174 files seen (56%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 1147 nodes · 2935 edges · 58 communities (24 shown, 34 thin omitted)
- Extraction: 95% EXTRACTED · 5% INFERRED · 0% AMBIGUOUS · INFERRED: 146 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `0b2e8748`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- SeaUIController
- GameObject
- UIManager
- Missile
- SeaWebcamWheelTracker
- SeaCombatHUDFeedback
- RectTransform
- Collider
- ShieldController
- PooledObject
- MonoBehaviour
- Transform
- GameManager
- SpeedPowerUpController
- CameraWaterSplashController
- DifficultyManager
- PlaneController
- VesselType
- PlaneCameraController
- SeaDynamicAudioController
- SeaWorldCurvatureController
- WorldMovementManager
- SeaWaveField
- StormRunAtmosphereController
- PersianGulfHorizonManager
- SeaBoatSprayVFX
- SeaSteerButton
- FinalGroundTrigger
- SeaVesselProfile
- PlaneInteraction
- SeaMineExplosionVFX
- DifficultyUIController
- GameAudioController
- Color
- GameMusicController
- VesselSelectionUIController
- CinematicProgressSceneBuilder
- DroneTargetMover
- WebGLAdaptiveQuality
- Renderer
- SeaRocketStrikeController
- FadeController
- SpeedLineController
- GameOverController
- DroneLightFader
- SeaFloatingItem
- Coin
- GameDifficulty
- GameState
- StartChunkEnvironment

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
- `CameraTransitionController` --references--> `PlaneCameraController`  [EXTRACTED]
  Assets/Scripts/Camera/CameraTransitionController.cs → Assets/Scripts/Camera/PlaneCameraController.cs
- `CameraTransitionController` --references--> `GameManager`  [EXTRACTED]
  Assets/Scripts/Camera/CameraTransitionController.cs → Assets/Scripts/World/Manager/GameManager.cs
- `SeaUIController` --references--> `CameraTransitionController`  [EXTRACTED]
  Assets/Scripts/Sea/SeaUIController.cs → Assets/Scripts/Camera/CameraTransitionController.cs
- `PlaneCameraController` --references--> `PlaneController`  [EXTRACTED]
  Assets/Scripts/Camera/PlaneCameraController.cs → Assets/Scripts/Plane/Control/PlaneController.cs
- `PlaneInteraction` --references--> `PlaneCameraController`  [EXTRACTED]
  Assets/Scripts/Plane/PlaneInteraction.cs → Assets/Scripts/Camera/PlaneCameraController.cs

## Import Cycles
- None detected.

## Communities (58 total, 34 thin omitted)

### Community 0 - "SeaUIController"
Cohesion: 0.06
Nodes (4): SeaLeaderboardManager, RecordWrapper, TimeRecordEntry, SeaUIController

### Community 1 - "GameObject"
Cohesion: 0.05
Nodes (13): SeaForkGuideBeacon, SeaMovingObstacle, ChunkContent, ChunkManager, InitialChunkCount, Instance, WorldChunk, FinalTarget (+5 more)

### Community 2 - "UIManager"
Cohesion: 0.06
Nodes (6): CameraTransitionController, IsTransitioning, PendingTopVisionArrival, PendingTopVisionRestartArrival, UIManager, SaveManager

### Community 3 - "Missile"
Cohesion: 0.09
Nodes (5): AirDefenseController, GroundDefenceHolder, Missile, IsActivelyHoming, Radar

### Community 4 - "SeaWebcamWheelTracker"
Cohesion: 0.10
Nodes (4): SeaWebcamWheelTracker, HasWebcamHardware, IsCameraRunning, TrackingEnabled

### Community 6 - "RectTransform"
Cohesion: 0.14
Nodes (4): GameDurationProgress, LensDroplet, MistPuff, WetStreak

### Community 7 - "Collider"
Cohesion: 0.09
Nodes (6): ShieldPickup, SpeedPowerUpPickup, SeaIslandDeflector, FinallTarget, ActiveTargetTransform, Obstacle

### Community 8 - "ShieldController"
Cohesion: 0.12
Nodes (4): ShieldController, Duration, IsActive, RemainingTime

### Community 9 - "PooledObject"
Cohesion: 0.13
Nodes (10): ContentGenerator, ObjectPool, PooledObject, PoolType, PoolManager, InitialChunkCount, PoolConfig, PoolType (+2 more)

### Community 11 - "MonoBehaviour"
Cohesion: 0.07
Nodes (8): DroneEngine, PauseController, PlaneDeathController, PropellerController, SelfRotate, WorldMovingEffect, FinalTargetMissedTrigger, FloatingObject

### Community 13 - "GameManager"
Cohesion: 0.08
Nodes (16): GameManager, AutoRestartNextRound, CourseProgress, CurrentGroundType, Distance, ElapsedTime, GameDuration, Instance (+8 more)

### Community 14 - "SpeedPowerUpController"
Cohesion: 0.12
Nodes (6): SpeedPowerUpController, Duration, EffectiveDuration, IsActive, RemainingTime, GameEvents

### Community 16 - "DifficultyManager"
Cohesion: 0.10
Nodes (17): DifficultyManager, CoinCount, CurrentDifficulty, CurrentProgress, EasyBaseSpeed, EasyMaxSpeed, HardBaseSpeed, HardMaxSpeed (+9 more)

### Community 17 - "PlaneController"
Cohesion: 0.13
Nodes (6): PlaneController, ActiveProfile, ActiveVesselType, CurrentLateralNormalized, CurrentRollDeg, Input

### Community 18 - "VesselType"
Cohesion: 0.14
Nodes (12): VesselType, Almohandes, Azarakhsh, Heydar110, Speedboat, Taregh, USV, VesselSelectionManager (+4 more)

### Community 22 - "SeaWorldCurvatureController"
Cohesion: 0.17
Nodes (6): SeaWorldCurvatureController, CurrentCurvature, CurrentHeadingDeg, Instance, NormalizedCurve, TravelDistance

### Community 23 - "WorldMovementManager"
Cohesion: 0.14
Nodes (8): WorldMovementManager, BaseWorldSpeed, IsMovementEnabled, IsNearMissSurgeActive, RealSpeed, SpeedMultiplier, VesselSpeedMultiplier, WorldSpeed

### Community 24 - "SeaWaveField"
Cohesion: 0.15
Nodes (4): SeaWaveField, Instance, ScrolledDistance, SeaLevel

### Community 25 - "StormRunAtmosphereController"
Cohesion: 0.20
Nodes (4): StormRunAtmosphereController, Instance, IsStormActive, StormTime

### Community 26 - "PersianGulfHorizonManager"
Cohesion: 0.18
Nodes (3): PersianGulfHorizonManager, SeagullUnit, ShippingLaneVessel

### Community 33 - "PlaneInteraction"
Cohesion: 0.18
Nodes (3): PlaneInteraction, IsInvulnerable, FinalSequenceController

### Community 43 - "DroneTargetMover"
Cohesion: 0.25
Nodes (3): DroneHover, DroneTargetMover, BasePosition

### Community 54 - "GameDifficulty"
Cohesion: 0.40
Nodes (4): GameDifficulty, Easy, Hard, Normal

### Community 55 - "GameState"
Cohesion: 0.40
Nodes (5): GameState, GameOver, Playing, Victory, Waiting

## Knowledge Gaps
- **105 isolated node(s):** `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival`, `IsTransitioning`, `BasePosition` (+100 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 257 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **34 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `SeaUIController` connect `SeaUIController` to `GameObject`, `UIManager`, `GameAudioController`, `Color`, `RectTransform`, `GameMusicController`, `ShieldController`, `VesselSelectionUIController`, `Vector2`, `MonoBehaviour`, `GameManager`, `SpeedPowerUpController`, `DifficultyManager`, `PlaneController`, `WorldMovementManager`, `SeaWebcamWheelTracker.cs`?**
  _High betweenness centrality (0.142) - this node is a cross-community bridge._
- **What connects `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival` to the rest of the system?**
  _105 weakly-connected nodes found - possible missing edges._
- **Should `SeaUIController` be split into smaller, more focused modules?**
  _Cohesion score 0.0568986568986569 - nodes in this community are weakly interconnected._
- **Why does `GameManager` connect `GameManager` to `SeaUIController`, `GameObject`, `UIManager`, `SeaCombatHUDFeedback`, `RectTransform`, `Collider`, `MonoBehaviour`, `SpeedPowerUpController`, `VesselType`, `SeaWorldCurvatureController`, `WorldMovementManager`, `IEnumerator`, `PlaneInteraction`, `DifficultyUIController`, `GameMusicController`, `system`, `FadeController`, `Coin`, `GameState`, `SeaRocketStrikeController.RunRocketSalvoRoutine`, `StartChunkEnvironment`?**
  _High betweenness centrality (0.080) - this node is a cross-community bridge._
- **Should `GameObject` be split into smaller, more focused modules?**
  _Cohesion score 0.05472837022132797 - nodes in this community are weakly interconnected._
- **Why does `UIManager` connect `UIManager` to `GameObject`, `Color`, `RectTransform`, `GameMusicController`, `Vector2`, `VesselSelectionUIController`, `MonoBehaviour`, `Transform`, `GameManager`, `WorldMovementManager`, `SeaWebcamWheelTracker.cs`?**
  _High betweenness centrality (0.073) - this node is a cross-community bridge._
- **Should `UIManager` be split into smaller, more focused modules?**
  _Cohesion score 0.0642243328810493 - nodes in this community are weakly interconnected._