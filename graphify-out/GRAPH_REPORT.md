# Graph Report - Scripts  (2026-12-24)

## Corpus Check
- 77 files · ~61,093 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 97 file(s) not represented in the graph (top: .meta 97)
- WARNING: 97 of 174 files seen (56%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 1138 nodes · 2897 edges · 52 communities (27 shown, 25 thin omitted)
- Extraction: 95% EXTRACTED · 5% INFERRED · 0% AMBIGUOUS · INFERRED: 146 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `e51fc83a`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- SeaUIController
- UIManager
- GameAudioController
- SeaWebcamWheelTracker
- Missile
- Collider
- SeaCombatHUDFeedback
- GameObject
- ShieldController
- DifficultyManager
- PooledObject
- StormRunAtmosphereController
- SeaDynamicAudioController
- GameManager
- PlaneController
- PlaneCameraController
- MonoBehaviour
- CameraWaterSplashController
- Transform
- PersianGulfHorizonManager
- GameDurationProgress
- SeaMineExplosionVFX
- SeaWorldCurvatureController
- WorldMovementManager
- Vector3
- SeaBoatSprayVFX
- ChunkManager
- SpeedPowerUpController
- SeaWaveField
- SeaSteerButton
- WorldChunk.ResetContent
- RectTransform
- WorldChunk
- Camera
- GameEvents
- CinematicProgressSceneBuilder
- DroneTargetMover
- Renderer
- SeaRocketStrikeController.TriggerVictorySalvo
- Coin
- FadeController
- GameOverController
- DroneLightFader
- PlaneDeathController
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

## Communities (52 total, 25 thin omitted)

### Community 0 - "SeaUIController"
Cohesion: 0.06
Nodes (4): SeaLeaderboardManager, RecordWrapper, TimeRecordEntry, SeaUIController

### Community 1 - "UIManager"
Cohesion: 0.06
Nodes (6): CameraTransitionController, IsTransitioning, PendingTopVisionArrival, PendingTopVisionRestartArrival, UIManager, SaveManager

### Community 2 - "GameAudioController"
Cohesion: 0.05
Nodes (17): EffectiveDuration, SeaVesselProfile, VesselType, Almohandes, Azarakhsh, Heydar110, Speedboat, Taregh (+9 more)

### Community 3 - "SeaWebcamWheelTracker"
Cohesion: 0.10
Nodes (4): SeaWebcamWheelTracker, HasWebcamHardware, IsCameraRunning, TrackingEnabled

### Community 4 - "Missile"
Cohesion: 0.09
Nodes (4): AirDefenseController, Missile, IsActivelyHoming, Radar

### Community 6 - "Collider"
Cohesion: 0.09
Nodes (6): ShieldPickup, SpeedPowerUpPickup, SeaIslandDeflector, FinallTarget, ActiveTargetTransform, Obstacle

### Community 8 - "GameObject"
Cohesion: 0.11
Nodes (4): SeaForkGuideBeacon, SeaMovingObstacle, ChunkContent, SpeedLineController

### Community 9 - "ShieldController"
Cohesion: 0.12
Nodes (4): ShieldController, Duration, IsActive, RemainingTime

### Community 10 - "DifficultyManager"
Cohesion: 0.08
Nodes (21): DifficultyManager, CoinCount, CurrentDifficulty, CurrentProgress, EasyBaseSpeed, EasyMaxSpeed, HardBaseSpeed, HardMaxSpeed (+13 more)

### Community 11 - "PooledObject"
Cohesion: 0.13
Nodes (10): ContentGenerator, ObjectPool, PooledObject, PoolType, PoolManager, InitialChunkCount, PoolConfig, PoolType (+2 more)

### Community 12 - "StormRunAtmosphereController"
Cohesion: 0.12
Nodes (4): StormRunAtmosphereController, Instance, IsStormActive, GameMusicController

### Community 14 - "GameManager"
Cohesion: 0.08
Nodes (16): GameManager, AutoRestartNextRound, CourseProgress, CurrentGroundType, Distance, ElapsedTime, GameDuration, Instance (+8 more)

### Community 15 - "PlaneController"
Cohesion: 0.13
Nodes (6): PlaneController, ActiveProfile, ActiveVesselType, CurrentLateralNormalized, CurrentRollDeg, Input

### Community 16 - "PlaneCameraController"
Cohesion: 0.13
Nodes (4): PlaneCameraController, PlaneInteraction, IsInvulnerable, SeaNearMissDetector

### Community 17 - "MonoBehaviour"
Cohesion: 0.08
Nodes (7): DroneEngine, PauseController, PropellerController, SelfRotate, WorldMovingEffect, FinalTargetMissedTrigger, FloatingObject

### Community 19 - "Transform"
Cohesion: 0.18
Nodes (3): CinematicCameraFollow, FinalGroundTrigger, FinalSequenceMissile

### Community 20 - "PersianGulfHorizonManager"
Cohesion: 0.17
Nodes (4): PersianGulfHorizonManager, LighthouseBeaconUnit, SeagullUnit, ShippingLaneVessel

### Community 23 - "SeaWorldCurvatureController"
Cohesion: 0.17
Nodes (6): SeaWorldCurvatureController, CurrentCurvature, CurrentHeadingDeg, Instance, NormalizedCurve, TravelDistance

### Community 24 - "WorldMovementManager"
Cohesion: 0.14
Nodes (8): WorldMovementManager, BaseWorldSpeed, IsMovementEnabled, IsNearMissSurgeActive, RealSpeed, SpeedMultiplier, VesselSpeedMultiplier, WorldSpeed

### Community 27 - "ChunkManager"
Cohesion: 0.16
Nodes (3): ChunkManager, InitialChunkCount, Instance

### Community 28 - "SpeedPowerUpController"
Cohesion: 0.18
Nodes (5): SpeedPowerUpController, Duration, EffectiveDuration, IsActive, RemainingTime

### Community 29 - "SeaWaveField"
Cohesion: 0.16
Nodes (4): SeaWaveField, Instance, ScrolledDistance, SeaLevel

### Community 33 - "WorldChunk.ResetContent"
Cohesion: 0.17
Nodes (5): GroundDefenceHolder, GroundType, Desert, Dirt, Sea

### Community 34 - "RectTransform"
Cohesion: 0.31
Nodes (3): LensDroplet, MistPuff, WetStreak

### Community 35 - "WorldChunk"
Cohesion: 0.19
Nodes (3): WorldChunk, FinalTarget, Length

### Community 41 - "DroneTargetMover"
Cohesion: 0.25
Nodes (3): DroneHover, DroneTargetMover, BasePosition

### Community 50 - "GameState"
Cohesion: 0.40
Nodes (5): GameState, GameOver, Playing, Victory, Waiting

## Knowledge Gaps
- **104 isolated node(s):** `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival`, `IsTransitioning`, `BasePosition` (+99 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 258 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **25 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `SeaUIController` connect `SeaUIController` to `UIManager`, `GameAudioController`, `RectTransform`, `Color`, `GameObject`, `ShieldController`, `DifficultyManager`, `StormRunAtmosphereController`, `GameManager`, `PlaneController`, `MonoBehaviour`, `CameraWaterSplashController`, `WorldMovementManager`, `SpeedPowerUpController`, `SeaWebcamWheelTracker.cs`?**
  _High betweenness centrality (0.143) - this node is a cross-community bridge._
- **What connects `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival` to the rest of the system?**
  _104 weakly-connected nodes found - possible missing edges._
- **Should `SeaUIController` be split into smaller, more focused modules?**
  _Cohesion score 0.0568986568986569 - nodes in this community are weakly interconnected._
- **Why does `GameManager` connect `GameManager` to `SeaUIController`, `UIManager`, `GameAudioController`, `unityengine`, `Collider`, `SeaCombatHUDFeedback`, `StormRunAtmosphereController`, `PlaneCameraController`, `MonoBehaviour`, `GameDurationProgress`, `SeaWorldCurvatureController`, `WorldMovementManager`, `ChunkManager`, `SpeedPowerUpController`, `PlaneInteraction.HitObstacle`, `WorldChunk.ResetContent`, `GameManager.GameOver`, `GameEvents`, `SeaRocketStrikeController.TriggerVictorySalvo`, `Coin`, `FadeController`, `GameState`, `StartChunkEnvironment`?**
  _High betweenness centrality (0.076) - this node is a cross-community bridge._
- **Should `UIManager` be split into smaller, more focused modules?**
  _Cohesion score 0.0649692712906058 - nodes in this community are weakly interconnected._
- **Why does `UIManager` connect `UIManager` to `GameAudioController`, `RectTransform`, `Color`, `GameObject`, `StormRunAtmosphereController`, `GameManager`, `MonoBehaviour`, `Transform`, `WorldMovementManager`, `SeaWebcamWheelTracker.cs`?**
  _High betweenness centrality (0.069) - this node is a cross-community bridge._
- **Should `GameAudioController` be split into smaller, more focused modules?**
  _Cohesion score 0.05174825174825175 - nodes in this community are weakly interconnected._