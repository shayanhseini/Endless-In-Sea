# Graph Report - Scripts  (2026-12-24)

## Corpus Check
- 77 files · ~61,739 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 97 file(s) not represented in the graph (top: .meta 97)
- WARNING: 97 of 174 files seen (56%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 1141 nodes · 2907 edges · 54 communities (25 shown, 29 thin omitted)
- Extraction: 95% EXTRACTED · 5% INFERRED · 0% AMBIGUOUS · INFERRED: 146 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `5102cb85`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- SeaUIController
- UIManager
- unityengine
- GameAudioController
- SeaWebcamWheelTracker
- DifficultyManager
- StormRunAtmosphereController
- SeaCombatHUDFeedback
- ShieldController
- PooledObject
- CameraWaterSplashController
- SeaDynamicAudioController
- PlaneCameraController
- SeaForkGuideBeacon
- SpeedPowerUpController
- RectTransform
- WorldChunk
- GameManager
- WorldMovementManager
- Missile
- PersianGulfHorizonManager
- PlaneController
- SeaWorldCurvatureController
- MonoBehaviour
- SeaWaveField
- SeaBoatSprayVFX
- ChunkManager
- Collider
- GameObject
- SeaSteerButton
- AirDefenseController
- SeaMineExplosionVFX
- SeaVesselProfile
- GameManager.GameOver
- FinallTarget
- CinematicProgressSceneBuilder
- DroneTargetMover
- WebGLAdaptiveQuality
- SeaRocketStrikeController
- Renderer
- SeaRocketStrikeController.TriggerVictorySalvo
- FadeController
- SeaIslandDeflector.TriggerNonLethalScrapeFeedback
- CinematicCameraFollow
- SeaFloatingItem
- Coin
- FloatingObject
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
- `AirDefenseController` --references--> `Missile`  [EXTRACTED]
  Assets/Scripts/Air Defence/AirDefenseController.cs → Assets/Scripts/Air Defence/Missile.cs
- `GroundDefenceHolder` --references--> `Missile`  [EXTRACTED]
  Assets/Scripts/Air Defence/GroundDefenceHolder.cs → Assets/Scripts/Air Defence/Missile.cs
- `GroundDefenceHolder` --references--> `Radar`  [EXTRACTED]
  Assets/Scripts/Air Defence/GroundDefenceHolder.cs → Assets/Scripts/Air Defence/Radar.cs
- `CameraTransitionController` --references--> `PlaneCameraController`  [EXTRACTED]
  Assets/Scripts/Camera/CameraTransitionController.cs → Assets/Scripts/Camera/PlaneCameraController.cs
- `CameraTransitionController` --references--> `GameManager`  [EXTRACTED]
  Assets/Scripts/Camera/CameraTransitionController.cs → Assets/Scripts/World/Manager/GameManager.cs

## Import Cycles
- None detected.

## Communities (54 total, 29 thin omitted)

### Community 0 - "SeaUIController"
Cohesion: 0.05
Nodes (4): SeaLeaderboardManager, RecordWrapper, TimeRecordEntry, SeaUIController

### Community 1 - "UIManager"
Cohesion: 0.06
Nodes (6): CameraTransitionController, IsTransitioning, PendingTopVisionArrival, PendingTopVisionRestartArrival, UIManager, SaveManager

### Community 2 - "unityengine"
Cohesion: 0.06
Nodes (3): PauseController, PlaneDeathController, PropellerController

### Community 3 - "GameAudioController"
Cohesion: 0.06
Nodes (15): VesselType, Almohandes, Azarakhsh, Heydar110, Speedboat, Taregh, USV, VesselSelectionManager (+7 more)

### Community 4 - "SeaWebcamWheelTracker"
Cohesion: 0.10
Nodes (4): SeaWebcamWheelTracker, HasWebcamHardware, IsCameraRunning, TrackingEnabled

### Community 5 - "DifficultyManager"
Cohesion: 0.07
Nodes (22): GroundDefenceHolder, DifficultyManager, CoinCount, CurrentDifficulty, CurrentProgress, EasyBaseSpeed, EasyMaxSpeed, HardBaseSpeed (+14 more)

### Community 6 - "StormRunAtmosphereController"
Cohesion: 0.10
Nodes (6): DroneLightFader, StormRunAtmosphereController, Instance, IsStormActive, StormTime, GameMusicController

### Community 8 - "ShieldController"
Cohesion: 0.12
Nodes (4): ShieldController, Duration, IsActive, RemainingTime

### Community 9 - "PooledObject"
Cohesion: 0.13
Nodes (10): ContentGenerator, ObjectPool, PooledObject, PoolType, PoolManager, InitialChunkCount, PoolConfig, PoolType (+2 more)

### Community 10 - "CameraWaterSplashController"
Cohesion: 0.15
Nodes (5): CameraWaterSplashController, Instance, LensDroplet, MistPuff, WetStreak

### Community 12 - "PlaneCameraController"
Cohesion: 0.11
Nodes (4): PlaneCameraController, PlaneInteraction, IsInvulnerable, SeaNearMissDetector

### Community 13 - "SeaForkGuideBeacon"
Cohesion: 0.15
Nodes (3): SeaForkGuideBeacon, SeaMovingObstacle, ChunkContent

### Community 14 - "SpeedPowerUpController"
Cohesion: 0.12
Nodes (6): SpeedPowerUpController, Duration, EffectiveDuration, IsActive, RemainingTime, GameEvents

### Community 16 - "WorldChunk"
Cohesion: 0.14
Nodes (7): WorldChunk, FinalTarget, Length, GroundType, Desert, Dirt, Sea

### Community 17 - "GameManager"
Cohesion: 0.09
Nodes (16): GameManager, AutoRestartNextRound, CourseProgress, CurrentGroundType, Distance, ElapsedTime, GameDuration, Instance (+8 more)

### Community 18 - "WorldMovementManager"
Cohesion: 0.11
Nodes (9): WorldMovingEffect, WorldMovementManager, BaseWorldSpeed, IsMovementEnabled, IsNearMissSurgeActive, RealSpeed, SpeedMultiplier, VesselSpeedMultiplier (+1 more)

### Community 20 - "PersianGulfHorizonManager"
Cohesion: 0.17
Nodes (4): PersianGulfHorizonManager, LighthouseBeaconUnit, SeagullUnit, ShippingLaneVessel

### Community 21 - "PlaneController"
Cohesion: 0.15
Nodes (6): PlaneController, ActiveProfile, ActiveVesselType, CurrentLateralNormalized, CurrentRollDeg, Input

### Community 22 - "SeaWorldCurvatureController"
Cohesion: 0.17
Nodes (6): SeaWorldCurvatureController, CurrentCurvature, CurrentHeadingDeg, Instance, NormalizedCurve, TravelDistance

### Community 23 - "MonoBehaviour"
Cohesion: 0.12
Nodes (4): DroneEngine, SelfRotate, SpeedLineController, GameOverController

### Community 24 - "SeaWaveField"
Cohesion: 0.15
Nodes (4): SeaWaveField, Instance, ScrolledDistance, SeaLevel

### Community 26 - "ChunkManager"
Cohesion: 0.15
Nodes (3): ChunkManager, InitialChunkCount, Instance

### Community 27 - "Collider"
Cohesion: 0.18
Nodes (3): ShieldPickup, SpeedPowerUpPickup, Obstacle

### Community 40 - "DroneTargetMover"
Cohesion: 0.25
Nodes (3): DroneHover, DroneTargetMover, BasePosition

### Community 52 - "GameState"
Cohesion: 0.40
Nodes (5): GameState, GameOver, Playing, Victory, Waiting

## Knowledge Gaps
- **105 isolated node(s):** `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival`, `IsTransitioning`, `BasePosition` (+100 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 258 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **29 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `SeaUIController` connect `SeaUIController` to `UIManager`, `unityengine`, `GameAudioController`, `Color`, `DifficultyManager`, `ShieldController`, `CameraWaterSplashController`, `FadeController`, `SpeedPowerUpController`, `RectTransform`, `GameManager`, `WorldMovementManager`, `PlaneController`, `MonoBehaviour`, `GameObject`?**
  _High betweenness centrality (0.141) - this node is a cross-community bridge._
- **What connects `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival` to the rest of the system?**
  _105 weakly-connected nodes found - possible missing edges._
- **Should `SeaUIController` be split into smaller, more focused modules?**
  _Cohesion score 0.05422100205902539 - nodes in this community are weakly interconnected._
- **Why does `GameManager` connect `GameManager` to `SeaUIController`, `UIManager`, `unityengine`, `GameAudioController`, `SeaCombatHUDFeedback`, `PlaneCameraController`, `SpeedPowerUpController`, `RectTransform`, `WorldChunk`, `WorldMovementManager`, `SeaWorldCurvatureController`, `MonoBehaviour`, `ChunkManager`, `PlaneInteraction.HitObstacle`, `IEnumerator`, `GameManager.GameOver`, `FinallTarget`, `SeaRocketStrikeController.TriggerVictorySalvo`, `FadeController`, `Coin`, `GameState`, `StartChunkEnvironment`?**
  _High betweenness centrality (0.084) - this node is a cross-community bridge._
- **Should `UIManager` be split into smaller, more focused modules?**
  _Cohesion score 0.0642243328810493 - nodes in this community are weakly interconnected._
- **Why does `UIManager` connect `UIManager` to `Transform`, `Color`, `unityengine`, `GameAudioController`, `CameraWaterSplashController`, `FadeController`, `GameManager`, `WorldMovementManager`, `MonoBehaviour`, `GameObject`?**
  _High betweenness centrality (0.071) - this node is a cross-community bridge._
- **Should `unityengine` be split into smaller, more focused modules?**
  _Cohesion score 0.06013986013986014 - nodes in this community are weakly interconnected._