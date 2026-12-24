# Graph Report - Scripts  (2026-12-24)

## Corpus Check
- 77 files · ~61,072 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 97 file(s) not represented in the graph (top: .meta 97)
- WARNING: 97 of 174 files seen (56%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 1135 nodes · 2888 edges · 61 communities (22 shown, 39 thin omitted)
- Extraction: 95% EXTRACTED · 5% INFERRED · 0% AMBIGUOUS · INFERRED: 146 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `d1e1f9ab`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- Transform
- SeaUIController
- GameAudioController
- UIManager
- PlaneController
- SeaWebcamWheelTracker
- SeaCombatHUDFeedback
- RectTransform
- ShieldController
- SeaDynamicAudioController
- PlaneCameraController
- MonoBehaviour
- GameManager
- CameraWaterSplashController
- Missile
- DifficultyManager
- ChunkManager
- SeaWorldCurvatureController
- StormRunAtmosphereController
- WorldMovementManager
- WorldChunk
- AirDefenseController
- SpeedPowerUpController
- Collider
- GameMusicController
- GameManager.GameOver
- GameEvents
- WorldChunk.ResetContent
- FinallTarget
- FinalGroundTrigger
- CinematicProgressSceneBuilder
- DroneTargetMover
- WebGLAdaptiveQuality
- SeaForkGuideBeacon
- SeaMovingObstacle
- ChunkContent
- SeaRocketStrikeController.TriggerVictorySalvo
- SeaIslandDeflector.TriggerNonLethalScrapeFeedback
- Coin
- GroundDefenceHolder.ResetMissile
- GameObject
- SpeedPowerUpPickup
- FadeController
- SpeedLineController
- GameOverController
- PlaneDeathController
- GameDifficulty
- GameState
- StartChunkEnvironment
- DroneEngine
- PauseController
- PropellerController
- SelfRotate
- WorldMovingEffect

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

## Communities (61 total, 39 thin omitted)

### Community 0 - "Transform"
Cohesion: 0.05
Nodes (10): CinematicCameraFollow, PersianGulfHorizonManager, LighthouseBeaconUnit, SeagullUnit, ShippingLaneVessel, SeaBoatSprayVFX, SeaMineExplosionVFX, SeaRocketStrikeController (+2 more)

### Community 1 - "SeaUIController"
Cohesion: 0.06
Nodes (4): SeaLeaderboardManager, RecordWrapper, TimeRecordEntry, SeaUIController

### Community 2 - "GameAudioController"
Cohesion: 0.05
Nodes (17): EffectiveDuration, SeaVesselProfile, VesselType, Almohandes, Azarakhsh, Heydar110, Speedboat, Taregh (+9 more)

### Community 3 - "UIManager"
Cohesion: 0.06
Nodes (6): CameraTransitionController, IsTransitioning, PendingTopVisionArrival, PendingTopVisionRestartArrival, UIManager, SaveManager

### Community 4 - "PlaneController"
Cohesion: 0.05
Nodes (13): PlaneController, ActiveProfile, ActiveVesselType, CurrentLateralNormalized, CurrentRollDeg, Input, SeaFloatingItem, SeaSteerButton (+5 more)

### Community 5 - "SeaWebcamWheelTracker"
Cohesion: 0.10
Nodes (4): SeaWebcamWheelTracker, HasWebcamHardware, IsCameraRunning, TrackingEnabled

### Community 7 - "RectTransform"
Cohesion: 0.14
Nodes (4): GameDurationProgress, LensDroplet, MistPuff, WetStreak

### Community 8 - "ShieldController"
Cohesion: 0.12
Nodes (4): ShieldController, Duration, IsActive, RemainingTime

### Community 10 - "PlaneCameraController"
Cohesion: 0.12
Nodes (4): PlaneCameraController, PlaneInteraction, IsInvulnerable, SeaNearMissDetector

### Community 11 - "MonoBehaviour"
Cohesion: 0.15
Nodes (9): ObjectPool, PooledObject, PoolType, PoolManager, InitialChunkCount, PoolConfig, PoolType, Coin (+1 more)

### Community 12 - "GameManager"
Cohesion: 0.09
Nodes (16): GameManager, AutoRestartNextRound, CourseProgress, CurrentGroundType, Distance, ElapsedTime, GameDuration, Instance (+8 more)

### Community 15 - "DifficultyManager"
Cohesion: 0.10
Nodes (17): DifficultyManager, CoinCount, CurrentDifficulty, CurrentProgress, EasyBaseSpeed, EasyMaxSpeed, HardBaseSpeed, HardMaxSpeed (+9 more)

### Community 17 - "ChunkManager"
Cohesion: 0.14
Nodes (3): ChunkManager, InitialChunkCount, Instance

### Community 18 - "SeaWorldCurvatureController"
Cohesion: 0.17
Nodes (6): SeaWorldCurvatureController, CurrentCurvature, CurrentHeadingDeg, Instance, NormalizedCurve, TravelDistance

### Community 19 - "StormRunAtmosphereController"
Cohesion: 0.18
Nodes (4): DroneLightFader, StormRunAtmosphereController, Instance, IsStormActive

### Community 20 - "WorldMovementManager"
Cohesion: 0.12
Nodes (9): SeaSurfaceScroller, WorldMovementManager, BaseWorldSpeed, IsMovementEnabled, IsNearMissSurgeActive, RealSpeed, SpeedMultiplier, VesselSpeedMultiplier (+1 more)

### Community 23 - "WorldChunk"
Cohesion: 0.23
Nodes (4): ContentGenerator, WorldChunk, FinalTarget, Length

### Community 25 - "SpeedPowerUpController"
Cohesion: 0.18
Nodes (5): SpeedPowerUpController, Duration, EffectiveDuration, IsActive, RemainingTime

### Community 33 - "WorldChunk.ResetContent"
Cohesion: 0.22
Nodes (4): GroundType, Desert, Dirt, Sea

### Community 37 - "DroneTargetMover"
Cohesion: 0.25
Nodes (3): DroneHover, DroneTargetMover, BasePosition

### Community 52 - "GameDifficulty"
Cohesion: 0.40
Nodes (4): GameDifficulty, Easy, Hard, Normal

### Community 54 - "GameState"
Cohesion: 0.40
Nodes (5): GameState, GameOver, Playing, Victory, Waiting

## Knowledge Gaps
- **104 isolated node(s):** `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival`, `IsTransitioning`, `BasePosition` (+99 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 258 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **39 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `SeaUIController` connect `SeaUIController` to `GameAudioController`, `UIManager`, `PlaneController`, `RectTransform`, `ShieldController`, `MonoBehaviour`, `GameManager`, `CameraWaterSplashController`, `GameObject`, `DifficultyManager`, `system`, `WorldMovementManager`, `SpeedPowerUpController`, `GameMusicController`, `Color`?**
  _High betweenness centrality (0.147) - this node is a cross-community bridge._
- **What connects `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival` to the rest of the system?**
  _104 weakly-connected nodes found - possible missing edges._
- **Should `Transform` be split into smaller, more focused modules?**
  _Cohesion score 0.05106382978723404 - nodes in this community are weakly interconnected._
- **Why does `GameManager` connect `GameManager` to `SeaUIController`, `GameAudioController`, `UIManager`, `SeaCombatHUDFeedback`, `RectTransform`, `PlaneCameraController`, `MonoBehaviour`, `ChunkManager`, `SeaWorldCurvatureController`, `WorldMovementManager`, `PlaneInteraction.HitObstacle`, `system_collections`, `SpeedPowerUpController`, `GameMusicController`, `GameManager.GameOver`, `GameEvents`, `WorldChunk.ResetContent`, `FinallTarget`, `SeaRocketStrikeController.TriggerVictorySalvo`, `Coin`, `FadeController`, `GameManager.RestartGame`, `GameState`, `StartChunkEnvironment`?**
  _High betweenness centrality (0.078) - this node is a cross-community bridge._
- **Should `SeaUIController` be split into smaller, more focused modules?**
  _Cohesion score 0.0568986568986569 - nodes in this community are weakly interconnected._
- **Why does `UIManager` connect `UIManager` to `Transform`, `GameAudioController`, `RectTransform`, `MonoBehaviour`, `GameManager`, `GameObject`, `WorldMovementManager`, `system_collections`, `GameMusicController`, `Color`?**
  _High betweenness centrality (0.071) - this node is a cross-community bridge._
- **Should `GameAudioController` be split into smaller, more focused modules?**
  _Cohesion score 0.05029838022165388 - nodes in this community are weakly interconnected._