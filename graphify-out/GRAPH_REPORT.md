# Graph Report - Scripts  (2026-12-24)

## Corpus Check
- 77 files · ~60,993 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 97 file(s) not represented in the graph (top: .meta 97)
- WARNING: 97 of 174 files seen (56%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 1137 nodes · 2895 edges · 48 communities (26 shown, 22 thin omitted)
- Extraction: 95% EXTRACTED · 5% INFERRED · 0% AMBIGUOUS · INFERRED: 146 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `2334079b`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- SeaUIController
- GameAudioController
- UIManager
- unityengine
- GameObject
- Missile
- Collider
- SeaWebcamWheelTracker
- SeaCombatHUDFeedback
- StormRunAtmosphereController
- ShieldController
- DifficultyManager
- PooledObject
- WorldMovementManager
- SeaDynamicAudioController
- PersianGulfHorizonManager
- WorldChunk
- GameDurationProgress
- GameManager
- Transform
- CameraWaterSplashController
- Vector3
- SpeedPowerUpController
- SeaWorldCurvatureController
- SeaBoatSprayVFX
- SeaMineExplosionVFX
- SeaWaveField
- ChunkManager
- PlaneCameraController
- SeaSteerButton
- PlaneController
- RectTransform
- MonoBehaviour
- SeaNearMissDetector
- GameManager.GameOver
- CinematicProgressSceneBuilder
- WebGLAdaptiveQuality
- SeaRocketStrikeController.TriggerVictorySalvo
- GameEvents
- FadeController
- SeaFloatingItem
- Coin
- FloatingObject
- GameState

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

## Communities (48 total, 22 thin omitted)

### Community 0 - "SeaUIController"
Cohesion: 0.06
Nodes (4): SeaLeaderboardManager, RecordWrapper, TimeRecordEntry, SeaUIController

### Community 1 - "GameAudioController"
Cohesion: 0.05
Nodes (17): EffectiveDuration, SeaVesselProfile, VesselType, Almohandes, Azarakhsh, Heydar110, Speedboat, Taregh (+9 more)

### Community 2 - "UIManager"
Cohesion: 0.06
Nodes (6): CameraTransitionController, IsTransitioning, PendingTopVisionArrival, PendingTopVisionRestartArrival, UIManager, SaveManager

### Community 3 - "unityengine"
Cohesion: 0.06
Nodes (6): DroneEngine, DroneHover, DroneTargetMover, BasePosition, PauseController, PlaneDeathController

### Community 4 - "GameObject"
Cohesion: 0.08
Nodes (6): SeaForkGuideBeacon, SeaMovingObstacle, ChunkContent, StartChunkEnvironment, SpeedLineController, GameOverController

### Community 5 - "Missile"
Cohesion: 0.09
Nodes (4): AirDefenseController, Missile, IsActivelyHoming, Radar

### Community 6 - "Collider"
Cohesion: 0.08
Nodes (6): ShieldPickup, SpeedPowerUpPickup, SeaIslandDeflector, FinallTarget, ActiveTargetTransform, Obstacle

### Community 7 - "SeaWebcamWheelTracker"
Cohesion: 0.10
Nodes (4): SeaWebcamWheelTracker, HasWebcamHardware, IsCameraRunning, TrackingEnabled

### Community 9 - "StormRunAtmosphereController"
Cohesion: 0.10
Nodes (5): DroneLightFader, StormRunAtmosphereController, Instance, IsStormActive, GameMusicController

### Community 10 - "ShieldController"
Cohesion: 0.12
Nodes (4): ShieldController, Duration, IsActive, RemainingTime

### Community 11 - "DifficultyManager"
Cohesion: 0.08
Nodes (21): DifficultyManager, CoinCount, CurrentDifficulty, CurrentProgress, EasyBaseSpeed, EasyMaxSpeed, HardBaseSpeed, HardMaxSpeed (+13 more)

### Community 12 - "PooledObject"
Cohesion: 0.13
Nodes (10): ContentGenerator, ObjectPool, PooledObject, PoolType, PoolManager, InitialChunkCount, PoolConfig, PoolType (+2 more)

### Community 13 - "WorldMovementManager"
Cohesion: 0.09
Nodes (10): SeaSurfaceScroller, WorldMovingEffect, WorldMovementManager, BaseWorldSpeed, IsMovementEnabled, IsNearMissSurgeActive, RealSpeed, SpeedMultiplier (+2 more)

### Community 15 - "PersianGulfHorizonManager"
Cohesion: 0.16
Nodes (4): PersianGulfHorizonManager, LighthouseBeaconUnit, SeagullUnit, ShippingLaneVessel

### Community 16 - "WorldChunk"
Cohesion: 0.14
Nodes (7): WorldChunk, FinalTarget, Length, GroundType, Desert, Dirt, Sea

### Community 18 - "GameManager"
Cohesion: 0.09
Nodes (16): GameManager, AutoRestartNextRound, CourseProgress, CurrentGroundType, Distance, ElapsedTime, GameDuration, Instance (+8 more)

### Community 19 - "Transform"
Cohesion: 0.18
Nodes (3): CinematicCameraFollow, FinalGroundTrigger, FinalSequenceMissile

### Community 22 - "SpeedPowerUpController"
Cohesion: 0.15
Nodes (5): SpeedPowerUpController, Duration, EffectiveDuration, IsActive, RemainingTime

### Community 23 - "SeaWorldCurvatureController"
Cohesion: 0.17
Nodes (6): SeaWorldCurvatureController, CurrentCurvature, CurrentHeadingDeg, Instance, NormalizedCurve, TravelDistance

### Community 26 - "SeaWaveField"
Cohesion: 0.15
Nodes (4): SeaWaveField, Instance, ScrolledDistance, SeaLevel

### Community 27 - "ChunkManager"
Cohesion: 0.15
Nodes (3): ChunkManager, InitialChunkCount, Instance

### Community 28 - "PlaneCameraController"
Cohesion: 0.19
Nodes (3): PlaneCameraController, PlaneInteraction, IsInvulnerable

### Community 30 - "PlaneController"
Cohesion: 0.17
Nodes (6): PlaneController, ActiveProfile, ActiveVesselType, CurrentLateralNormalized, CurrentRollDeg, Input

### Community 32 - "RectTransform"
Cohesion: 0.32
Nodes (3): LensDroplet, MistPuff, WetStreak

### Community 33 - "MonoBehaviour"
Cohesion: 0.17
Nodes (3): GroundDefenceHolder, PropellerController, SelfRotate

### Community 47 - "GameState"
Cohesion: 0.40
Nodes (5): GameState, GameOver, Playing, Victory, Waiting

## Knowledge Gaps
- **104 isolated node(s):** `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival`, `IsTransitioning`, `BasePosition` (+99 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 258 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **22 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `SeaUIController` connect `SeaUIController` to `RectTransform`, `GameAudioController`, `UIManager`, `unityengine`, `Color`, `GameObject`, `MonoBehaviour`, `StormRunAtmosphereController`, `ShieldController`, `DifficultyManager`, `WorldMovementManager`, `GameManager.StartGame`, `GameManager`, `SpeedPowerUpController`, `PlaneController`?**
  _High betweenness centrality (0.147) - this node is a cross-community bridge._
- **What connects `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival` to the rest of the system?**
  _104 weakly-connected nodes found - possible missing edges._
- **Should `SeaUIController` be split into smaller, more focused modules?**
  _Cohesion score 0.05877742946708464 - nodes in this community are weakly interconnected._
- **Why does `GameManager` connect `GameManager` to `SeaUIController`, `GameAudioController`, `UIManager`, `unityengine`, `GameObject`, `Collider`, `SeaCombatHUDFeedback`, `StormRunAtmosphereController`, `WorldMovementManager`, `WorldChunk`, `GameDurationProgress`, `SpeedPowerUpController`, `SeaWorldCurvatureController`, `ChunkManager`, `PlaneCameraController`, `PlaneInteraction.HitObstacle`, `MonoBehaviour`, `IEnumerator`, `GameManager.GameOver`, `SeaRocketStrikeController.TriggerVictorySalvo`, `GameEvents`, `FadeController`, `Coin`, `GameManager.StartGame`, `GameState`?**
  _High betweenness centrality (0.076) - this node is a cross-community bridge._
- **Should `GameAudioController` be split into smaller, more focused modules?**
  _Cohesion score 0.05029838022165388 - nodes in this community are weakly interconnected._
- **Why does `UIManager` connect `UIManager` to `RectTransform`, `GameAudioController`, `Color`, `unityengine`, `GameObject`, `MonoBehaviour`, `StormRunAtmosphereController`, `WorldMovementManager`, `GameManager`, `Transform`?**
  _High betweenness centrality (0.073) - this node is a cross-community bridge._
- **Should `UIManager` be split into smaller, more focused modules?**
  _Cohesion score 0.0642243328810493 - nodes in this community are weakly interconnected._