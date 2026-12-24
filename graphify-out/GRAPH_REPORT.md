# Graph Report - Scripts  (2026-12-24)

## Corpus Check
- 77 files · ~61,253 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 97 file(s) not represented in the graph (top: .meta 97)
- WARNING: 97 of 174 files seen (56%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 1138 nodes · 2893 edges · 50 communities (25 shown, 25 thin omitted)
- Extraction: 95% EXTRACTED · 5% INFERRED · 0% AMBIGUOUS · INFERRED: 146 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `81813c9d`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- Transform
- SeaUIController
- UIManager
- ShieldController
- GameAudioController
- SeaWebcamWheelTracker
- Missile
- Collider
- SeaCombatHUDFeedback
- DifficultyManager
- PooledObject
- SeaDynamicAudioController
- MonoBehaviour
- GameManager
- PlaneController
- CameraWaterSplashController
- WorldMovementManager
- PlaneCameraController
- GameDurationProgress
- ChunkManager
- SeaWorldCurvatureController
- SeaWaveField
- SpeedPowerUpController
- SeaSteerButton
- StormRunAtmosphereController
- WorldChunk.ResetContent
- RectTransform
- PlaneInteraction
- WorldChunk
- GameObject
- CinematicProgressSceneBuilder
- DroneTargetMover
- WebGLAdaptiveQuality
- SeaForkGuideBeacon
- SeaMovingObstacle
- Renderer
- Coin
- FadeController
- SpeedLineController
- GameOverController
- SeaFloatingItem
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

## Communities (50 total, 25 thin omitted)

### Community 0 - "Transform"
Cohesion: 0.05
Nodes (10): CinematicCameraFollow, PersianGulfHorizonManager, LighthouseBeaconUnit, SeagullUnit, ShippingLaneVessel, SeaBoatSprayVFX, SeaMineExplosionVFX, SeaRocketStrikeController (+2 more)

### Community 1 - "SeaUIController"
Cohesion: 0.06
Nodes (4): SeaLeaderboardManager, RecordWrapper, TimeRecordEntry, SeaUIController

### Community 2 - "UIManager"
Cohesion: 0.05
Nodes (7): CameraTransitionController, IsTransitioning, PendingTopVisionArrival, PendingTopVisionRestartArrival, UIManager, GameMusicController, SaveManager

### Community 3 - "ShieldController"
Cohesion: 0.05
Nodes (19): ShieldController, Duration, EffectiveDuration, IsActive, RemainingTime, SeaVesselProfile, VesselType, Almohandes (+11 more)

### Community 4 - "GameAudioController"
Cohesion: 0.07
Nodes (5): VesselSelectionUIController, DifficultyUIController, FinalGroundTrigger, FinalSequenceMissile, GameAudioController

### Community 5 - "SeaWebcamWheelTracker"
Cohesion: 0.10
Nodes (4): SeaWebcamWheelTracker, HasWebcamHardware, IsCameraRunning, TrackingEnabled

### Community 6 - "Missile"
Cohesion: 0.09
Nodes (4): AirDefenseController, Missile, IsActivelyHoming, Radar

### Community 7 - "Collider"
Cohesion: 0.09
Nodes (6): ShieldPickup, SpeedPowerUpPickup, SeaIslandDeflector, FinallTarget, ActiveTargetTransform, Obstacle

### Community 10 - "DifficultyManager"
Cohesion: 0.08
Nodes (21): DifficultyManager, CoinCount, CurrentDifficulty, CurrentProgress, EasyBaseSpeed, EasyMaxSpeed, HardBaseSpeed, HardMaxSpeed (+13 more)

### Community 11 - "PooledObject"
Cohesion: 0.13
Nodes (10): ContentGenerator, ObjectPool, PooledObject, PoolType, PoolManager, InitialChunkCount, PoolConfig, PoolType (+2 more)

### Community 13 - "MonoBehaviour"
Cohesion: 0.08
Nodes (7): DroneEngine, DroneLightFader, PauseController, PlaneDeathController, PropellerController, SelfRotate, FinalTargetMissedTrigger

### Community 14 - "GameManager"
Cohesion: 0.09
Nodes (16): GameManager, AutoRestartNextRound, CourseProgress, CurrentGroundType, Distance, ElapsedTime, GameDuration, Instance (+8 more)

### Community 15 - "PlaneController"
Cohesion: 0.13
Nodes (6): PlaneController, ActiveProfile, ActiveVesselType, CurrentLateralNormalized, CurrentRollDeg, Input

### Community 17 - "WorldMovementManager"
Cohesion: 0.11
Nodes (9): WorldMovingEffect, WorldMovementManager, BaseWorldSpeed, IsMovementEnabled, IsNearMissSurgeActive, RealSpeed, SpeedMultiplier, VesselSpeedMultiplier (+1 more)

### Community 20 - "ChunkManager"
Cohesion: 0.14
Nodes (3): ChunkManager, InitialChunkCount, Instance

### Community 21 - "SeaWorldCurvatureController"
Cohesion: 0.17
Nodes (6): SeaWorldCurvatureController, CurrentCurvature, CurrentHeadingDeg, Instance, NormalizedCurve, TravelDistance

### Community 22 - "SeaWaveField"
Cohesion: 0.15
Nodes (4): SeaWaveField, Instance, ScrolledDistance, SeaLevel

### Community 24 - "SpeedPowerUpController"
Cohesion: 0.21
Nodes (5): SpeedPowerUpController, Duration, EffectiveDuration, IsActive, RemainingTime

### Community 26 - "StormRunAtmosphereController"
Cohesion: 0.23
Nodes (4): StormRunAtmosphereController, Instance, IsStormActive, StormTime

### Community 27 - "WorldChunk.ResetContent"
Cohesion: 0.17
Nodes (5): GroundDefenceHolder, GroundType, Desert, Dirt, Sea

### Community 28 - "RectTransform"
Cohesion: 0.31
Nodes (3): LensDroplet, MistPuff, WetStreak

### Community 30 - "PlaneInteraction"
Cohesion: 0.18
Nodes (3): PlaneInteraction, IsInvulnerable, FinalSequenceController

### Community 32 - "WorldChunk"
Cohesion: 0.21
Nodes (3): WorldChunk, FinalTarget, Length

### Community 35 - "DroneTargetMover"
Cohesion: 0.25
Nodes (3): DroneHover, DroneTargetMover, BasePosition

### Community 48 - "GameState"
Cohesion: 0.40
Nodes (5): GameState, GameOver, Playing, Victory, Waiting

## Knowledge Gaps
- **105 isolated node(s):** `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival`, `IsTransitioning`, `BasePosition` (+100 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 260 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **25 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `SeaUIController` connect `SeaUIController` to `GameObject`, `UIManager`, `ShieldController`, `GameAudioController`, `DifficultyManager`, `MonoBehaviour`, `GameManager`, `PlaneController`, `CameraWaterSplashController`, `WorldMovementManager`, `SpeedPowerUpController`, `RectTransform`, `SeaWebcamWheelTracker.cs`, `Color`?**
  _High betweenness centrality (0.143) - this node is a cross-community bridge._
- **What connects `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival` to the rest of the system?**
  _105 weakly-connected nodes found - possible missing edges._
- **Should `Transform` be split into smaller, more focused modules?**
  _Cohesion score 0.052795031055900624 - nodes in this community are weakly interconnected._
- **Why does `GameManager` connect `GameManager` to `SeaUIController`, `UIManager`, `ShieldController`, `GameAudioController`, `Collider`, `SeaCombatHUDFeedback`, `unityengine`, `MonoBehaviour`, `WorldMovementManager`, `PlaneCameraController`, `GameDurationProgress`, `ChunkManager`, `SeaWorldCurvatureController`, `PlaneInteraction.HitObstacle`, `SpeedPowerUpController`, `WorldChunk.ResetContent`, `PlaneInteraction`, `GameManager.RestartGame`, `GameManager.GameOver`, `Coin`, `FadeController`, `GameState`, `StartChunkEnvironment`?**
  _High betweenness centrality (0.076) - this node is a cross-community bridge._
- **Should `SeaUIController` be split into smaller, more focused modules?**
  _Cohesion score 0.0568986568986569 - nodes in this community are weakly interconnected._
- **Why does `UIManager` connect `UIManager` to `Transform`, `GameObject`, `GameAudioController`, `MonoBehaviour`, `GameManager`, `WorldMovementManager`, `RectTransform`, `SeaWebcamWheelTracker.cs`, `Color`?**
  _High betweenness centrality (0.069) - this node is a cross-community bridge._
- **Should `UIManager` be split into smaller, more focused modules?**
  _Cohesion score 0.05387861084063616 - nodes in this community are weakly interconnected._