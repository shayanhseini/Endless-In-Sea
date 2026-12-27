# Graph Report - Scripts  (2026-12-27)

## Corpus Check
- 77 files · ~61,671 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 97 file(s) not represented in the graph (top: .meta 97)
- WARNING: 97 of 174 files seen (56%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 1148 nodes · 2925 edges · 62 communities (25 shown, 37 thin omitted)
- Extraction: 95% EXTRACTED · 5% INFERRED · 0% AMBIGUOUS · INFERRED: 146 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `b6206ddc`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- SeaUIController
- UIManager
- SeaWebcamWheelTracker
- SeaCombatHUDFeedback
- DifficultyManager
- ShieldController
- StormRunAtmosphereController
- PlaneCameraController
- Transform
- SpeedPowerUpController
- WorldMovementManager
- MonoBehaviour
- SeaDynamicAudioController
- GameManager
- PlaneController
- SeaForkGuideBeacon
- SeaWaveField
- PlaneInteraction.HitObstacle
- CameraWaterSplashController
- PooledObject
- Missile
- ChunkManager
- Collider
- GameDurationProgress
- SeaWorldCurvatureController
- VesselType
- SeaSteerButton
- SeaBoatSprayVFX
- WorldChunk
- RectTransform
- VesselSelectionManager
- SeaVesselProfile
- DifficultyUIController
- GameAudioController
- GameMusicController
- GameObject
- SeaMineExplosionVFX
- FinallTarget
- WorldChunk.ResetContent
- Color
- CinematicProgressSceneBuilder
- DroneTargetMover
- WebGLAdaptiveQuality
- SeaRocketStrikeController
- Obstacle
- FadeController
- SpeedLineController
- GameOverController
- PlaneDeathController
- Coin
- FinalTargetMissedTrigger
- FloatingObject
- GameState
- StartChunkEnvironment
- DroneEngine
- PauseController

## God Nodes (most connected - your core abstractions)
1. `SeaUIController` - 92 edges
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
- `AirDefenseController` --references--> `Missile`  [EXTRACTED]
  Assets/Scripts/Air Defence/AirDefenseController.cs → Assets/Scripts/Air Defence/Missile.cs
- `GroundDefenceHolder` --references--> `Missile`  [EXTRACTED]
  Assets/Scripts/Air Defence/GroundDefenceHolder.cs → Assets/Scripts/Air Defence/Missile.cs
- `CameraTransitionController` --references--> `PlaneCameraController`  [EXTRACTED]
  Assets/Scripts/Camera/CameraTransitionController.cs → Assets/Scripts/Camera/PlaneCameraController.cs
- `CameraTransitionController` --references--> `GameManager`  [EXTRACTED]
  Assets/Scripts/Camera/CameraTransitionController.cs → Assets/Scripts/World/Manager/GameManager.cs
- `SeaUIController` --references--> `CameraTransitionController`  [EXTRACTED]
  Assets/Scripts/Sea/SeaUIController.cs → Assets/Scripts/Camera/CameraTransitionController.cs

## Import Cycles
- None detected.

## Communities (62 total, 37 thin omitted)

### Community 0 - "SeaUIController"
Cohesion: 0.06
Nodes (4): SeaLeaderboardManager, RecordWrapper, TimeRecordEntry, SeaUIController

### Community 1 - "UIManager"
Cohesion: 0.06
Nodes (6): CameraTransitionController, IsTransitioning, PendingTopVisionArrival, PendingTopVisionRestartArrival, UIManager, SaveManager

### Community 2 - "SeaWebcamWheelTracker"
Cohesion: 0.10
Nodes (4): SeaWebcamWheelTracker, HasWebcamHardware, IsCameraRunning, TrackingEnabled

### Community 4 - "DifficultyManager"
Cohesion: 0.08
Nodes (21): DifficultyManager, CoinCount, CurrentDifficulty, CurrentProgress, EasyBaseSpeed, EasyMaxSpeed, HardBaseSpeed, HardMaxSpeed (+13 more)

### Community 5 - "ShieldController"
Cohesion: 0.12
Nodes (4): ShieldController, Duration, IsActive, RemainingTime

### Community 6 - "StormRunAtmosphereController"
Cohesion: 0.12
Nodes (10): DroneLightFader, SeaWeatherMode, Stormy, SunnyDay, StormRunAtmosphereController, CurrentWeatherMode, Instance, IsStormActive (+2 more)

### Community 7 - "PlaneCameraController"
Cohesion: 0.11
Nodes (4): PlaneCameraController, PlaneInteraction, IsInvulnerable, SeaNearMissDetector

### Community 8 - "Transform"
Cohesion: 0.13
Nodes (4): CinematicCameraFollow, PersianGulfHorizonManager, SeagullUnit, ShippingLaneVessel

### Community 9 - "SpeedPowerUpController"
Cohesion: 0.10
Nodes (6): SpeedPowerUpController, Duration, EffectiveDuration, IsActive, RemainingTime, GameEvents

### Community 10 - "WorldMovementManager"
Cohesion: 0.09
Nodes (10): SeaSurfaceScroller, WorldMovingEffect, WorldMovementManager, BaseWorldSpeed, IsMovementEnabled, IsNearMissSurgeActive, RealSpeed, SpeedMultiplier (+2 more)

### Community 11 - "MonoBehaviour"
Cohesion: 0.10
Nodes (5): AirDefenseController, GroundDefenceHolder, Radar, PropellerController, SelfRotate

### Community 13 - "GameManager"
Cohesion: 0.08
Nodes (16): GameManager, AutoRestartNextRound, CourseProgress, CurrentGroundType, Distance, ElapsedTime, GameDuration, Instance (+8 more)

### Community 14 - "PlaneController"
Cohesion: 0.11
Nodes (7): PlaneController, ActiveProfile, ActiveVesselType, CurrentLateralNormalized, CurrentRollDeg, Input, SeaIslandDeflector

### Community 15 - "SeaForkGuideBeacon"
Cohesion: 0.15
Nodes (3): SeaForkGuideBeacon, SeaMovingObstacle, ChunkContent

### Community 16 - "SeaWaveField"
Cohesion: 0.12
Nodes (5): SeaFloatingItem, SeaWaveField, Instance, ScrolledDistance, SeaLevel

### Community 19 - "PooledObject"
Cohesion: 0.16
Nodes (9): ObjectPool, PooledObject, PoolType, PoolManager, InitialChunkCount, PoolConfig, PoolType, Coin (+1 more)

### Community 22 - "ChunkManager"
Cohesion: 0.14
Nodes (3): ChunkManager, InitialChunkCount, Instance

### Community 26 - "SeaWorldCurvatureController"
Cohesion: 0.17
Nodes (6): SeaWorldCurvatureController, CurrentCurvature, CurrentHeadingDeg, Instance, NormalizedCurve, TravelDistance

### Community 27 - "VesselType"
Cohesion: 0.18
Nodes (8): VesselType, Almohandes, Azarakhsh, Heydar110, Speedboat, Taregh, USV, VesselSelectionUIController

### Community 32 - "WorldChunk"
Cohesion: 0.25
Nodes (4): ContentGenerator, WorldChunk, FinalTarget, Length

### Community 33 - "RectTransform"
Cohesion: 0.31
Nodes (3): LensDroplet, MistPuff, WetStreak

### Community 34 - "VesselSelectionManager"
Cohesion: 0.22
Nodes (5): VesselSelectionManager, CurrentVessel, HasLoadedSelection, Instance, SelectedVessel

### Community 44 - "WorldChunk.ResetContent"
Cohesion: 0.24
Nodes (4): GroundType, Desert, Dirt, Sea

### Community 47 - "DroneTargetMover"
Cohesion: 0.25
Nodes (3): DroneHover, DroneTargetMover, BasePosition

### Community 58 - "GameState"
Cohesion: 0.40
Nodes (5): GameState, GameOver, Playing, Victory, Waiting

## Knowledge Gaps
- **109 isolated node(s):** `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival`, `IsTransitioning`, `BasePosition` (+104 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 264 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **37 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `SeaUIController` connect `SeaUIController` to `UIManager`, `RectTransform`, `DifficultyManager`, `ShieldController`, `GameMusicController`, `GameObject`, `GameAudioController`, `SpeedPowerUpController`, `TMP_Text`, `MonoBehaviour`, `WorldMovementManager`, `Color`, `PlaneController`, `GameManager`, `system`, `VesselType`?**
  _High betweenness centrality (0.141) - this node is a cross-community bridge._
- **What connects `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival` to the rest of the system?**
  _109 weakly-connected nodes found - possible missing edges._
- **Should `SeaUIController` be split into smaller, more focused modules?**
  _Cohesion score 0.057811753463927376 - nodes in this community are weakly interconnected._
- **Why does `GameManager` connect `GameManager` to `SeaUIController`, `UIManager`, `SeaCombatHUDFeedback`, `PlaneCameraController`, `SpeedPowerUpController`, `WorldMovementManager`, `MonoBehaviour`, `PlaneInteraction.HitObstacle`, `ChunkManager`, `GameDurationProgress`, `SeaWorldCurvatureController`, `IEnumerator`, `VesselSelectionManager`, `DifficultyUIController`, `GameMusicController`, `system_collections`, `FinallTarget`, `WorldChunk.ResetContent`, `FadeController`, `Coin`, `FinalTargetMissedTrigger`, `GameState`, `StartChunkEnvironment`?**
  _High betweenness centrality (0.086) - this node is a cross-community bridge._
- **Should `UIManager` be split into smaller, more focused modules?**
  _Cohesion score 0.0642243328810493 - nodes in this community are weakly interconnected._
- **Why does `UIManager` connect `UIManager` to `RectTransform`, `GameMusicController`, `GameObject`, `Transform`, `TMP_Text`, `system_collections`, `MonoBehaviour`, `WorldMovementManager`, `Color`, `GameManager`, `VesselType`?**
  _High betweenness centrality (0.074) - this node is a cross-community bridge._
- **Should `SeaWebcamWheelTracker` be split into smaller, more focused modules?**
  _Cohesion score 0.10384068278805121 - nodes in this community are weakly interconnected._