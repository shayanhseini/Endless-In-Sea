# Graph Report - Scripts  (2026-12-20)

## Corpus Check
- 73 files · ~46,062 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 93 file(s) not represented in the graph (top: .meta 93)
- WARNING: 93 of 166 files seen (56%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 1005 nodes · 2456 edges · 49 communities (22 shown, 27 thin omitted)
- Extraction: 95% EXTRACTED · 5% INFERRED · 0% AMBIGUOUS · INFERRED: 126 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `918d0e09`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- SeaUIController
- UIManager
- unityengine
- GameAudioController
- Missile
- SeaWebcamWheelTracker
- ShieldController
- SeaDynamicAudioController
- DifficultyManager
- SeaCombatHUDFeedback
- SeaWaveField
- SeaBurnableWreck
- MonoBehaviour
- PooledObject
- CameraWaterSplashController
- WorldMovementManager
- GameManager
- GameDurationProgress
- ChunkManager
- GameObject
- PlaneController
- SeaWorldCurvatureController
- SpeedPowerUpController
- Transform
- SeaSteerButton
- PersianGulfHorizonManager
- RectTransform
- SeaBoatSprayVFX
- WorldChunk
- Camera
- Collider
- GameManager.GameOver
- WorldChunk.ResetContent
- PlaneCameraController
- ChunkContent
- FadeController
- SeaIslandDeflector.TriggerNonLethalScrapeFeedback
- ContentGenerator
- Coin
- PlaneController.Awake
- SpeedLineController
- GameOverController
- CinematicCameraFollow
- DroneLightFader
- PlaneDeathController
- FloatingObject
- GameState

## God Nodes (most connected - your core abstractions)
1. `SeaUIController` - 86 edges
2. `GameManager` - 67 edges
3. `PlaneController` - 51 edges
4. `SeaWebcamWheelTracker` - 51 edges
5. `SeaCombatHUDFeedback` - 43 edges
6. `UIManager` - 42 edges
7. `DifficultyManager` - 42 edges
8. `WorldMovementManager` - 42 edges
9. `CameraTransitionController` - 41 edges
10. `ShieldController` - 40 edges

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

## Communities (49 total, 27 thin omitted)

### Community 0 - "SeaUIController"
Cohesion: 0.06
Nodes (4): SeaLeaderboardManager, RecordWrapper, TimeRecordEntry, SeaUIController

### Community 1 - "UIManager"
Cohesion: 0.06
Nodes (6): CameraTransitionController, IsTransitioning, PendingTopVisionArrival, PendingTopVisionRestartArrival, UIManager, SaveManager

### Community 3 - "GameAudioController"
Cohesion: 0.07
Nodes (11): VesselType, Speedboat, USV, VesselSelectionManager, CurrentVessel, HasLoadedSelection, Instance, SelectedVessel (+3 more)

### Community 4 - "Missile"
Cohesion: 0.09
Nodes (5): AirDefenseController, GroundDefenceHolder, Missile, IsActivelyHoming, Radar

### Community 5 - "SeaWebcamWheelTracker"
Cohesion: 0.10
Nodes (4): SeaWebcamWheelTracker, HasWebcamHardware, IsCameraRunning, TrackingEnabled

### Community 6 - "ShieldController"
Cohesion: 0.09
Nodes (5): ShieldController, Duration, IsActive, RemainingTime, GameEvents

### Community 7 - "SeaDynamicAudioController"
Cohesion: 0.12
Nodes (3): SeaDynamicAudioController, Instance, GameMusicController

### Community 8 - "DifficultyManager"
Cohesion: 0.08
Nodes (21): DifficultyManager, CoinCount, CurrentDifficulty, CurrentProgress, EasyBaseSpeed, EasyMaxSpeed, HardBaseSpeed, HardMaxSpeed (+13 more)

### Community 10 - "SeaWaveField"
Cohesion: 0.09
Nodes (6): SeaFloatingItem, SeaWaveField, Instance, ScrolledDistance, SeaLevel, FinalSequenceController

### Community 11 - "SeaBurnableWreck"
Cohesion: 0.11
Nodes (7): PlaneInteraction, IsInvulnerable, SeaBurnableWreck, IsBurnt, FinallTarget, ActiveTargetTransform, Obstacle

### Community 12 - "MonoBehaviour"
Cohesion: 0.09
Nodes (8): DroneEngine, DroneHover, DroneTargetMover, BasePosition, PauseController, PropellerController, StartChunkEnvironment, SelfRotate

### Community 13 - "PooledObject"
Cohesion: 0.15
Nodes (9): ObjectPool, PooledObject, PoolType, PoolManager, InitialChunkCount, PoolConfig, PoolType, Coin (+1 more)

### Community 15 - "WorldMovementManager"
Cohesion: 0.11
Nodes (8): WorldMovingEffect, WorldMovementManager, BaseWorldSpeed, IsMovementEnabled, RealSpeed, SpeedMultiplier, VesselSpeedMultiplier, WorldSpeed

### Community 16 - "GameManager"
Cohesion: 0.09
Nodes (15): GameManager, AutoRestartNextRound, CourseProgress, CurrentGroundType, Distance, ElapsedTime, GameDuration, Instance (+7 more)

### Community 18 - "ChunkManager"
Cohesion: 0.14
Nodes (3): ChunkManager, InitialChunkCount, Instance

### Community 20 - "PlaneController"
Cohesion: 0.14
Nodes (6): PlaneController, ActiveProfile, ActiveVesselType, CurrentLateralNormalized, CurrentRollDeg, Input

### Community 21 - "SeaWorldCurvatureController"
Cohesion: 0.17
Nodes (6): SeaWorldCurvatureController, CurrentCurvature, CurrentHeadingDeg, Instance, NormalizedCurve, TravelDistance

### Community 22 - "SpeedPowerUpController"
Cohesion: 0.16
Nodes (4): SpeedPowerUpController, Duration, IsActive, RemainingTime

### Community 26 - "RectTransform"
Cohesion: 0.33
Nodes (3): LensDroplet, MistPuff, WetStreak

### Community 28 - "WorldChunk"
Cohesion: 0.23
Nodes (3): WorldChunk, FinalTarget, Length

### Community 33 - "WorldChunk.ResetContent"
Cohesion: 0.24
Nodes (4): GroundType, Desert, Dirt, Sea

### Community 48 - "GameState"
Cohesion: 0.40
Nodes (5): GameState, GameOver, Playing, Victory, Waiting

## Knowledge Gaps
- **96 isolated node(s):** `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival`, `IsTransitioning`, `BasePosition` (+91 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 232 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **27 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `SeaUIController` connect `SeaUIController` to `UIManager`, `unityengine`, `GameAudioController`, `FadeController`, `ShieldController`, `DifficultyManager`, `MonoBehaviour`, `WorldMovementManager`, `GameManager`, `GameObject`, `PlaneController`, `SpeedPowerUpController`, `RectTransform`, `Color`?**
  _High betweenness centrality (0.143) - this node is a cross-community bridge._
- **What connects `IsActivelyHoming`, `PendingTopVisionArrival`, `PendingTopVisionRestartArrival` to the rest of the system?**
  _96 weakly-connected nodes found - possible missing edges._
- **Should `SeaUIController` be split into smaller, more focused modules?**
  _Cohesion score 0.05994397759103642 - nodes in this community are weakly interconnected._
- **Why does `GameManager` connect `GameManager` to `SeaUIController`, `UIManager`, `unityengine`, `GameAudioController`, `GameManager.GameOver`, `FadeController`, `GameManager.RestartGame`, `WorldChunk.ResetContent`, `Coin`, `SeaCombatHUDFeedback`, `SeaBurnableWreck`, `MonoBehaviour`, `WorldMovementManager`, `GameState`, `GameDurationProgress`, `ChunkManager`, `SeaWorldCurvatureController`, `SpeedPowerUpController`?**
  _High betweenness centrality (0.113) - this node is a cross-community bridge._
- **Should `UIManager` be split into smaller, more focused modules?**
  _Cohesion score 0.0649692712906058 - nodes in this community are weakly interconnected._
- **Why does `PlaneController` connect `PlaneController` to `SeaUIController`, `UIManager`, `PlaneCameraController`, `unityengine`, `GameAudioController`, `SeaIslandDeflector.TriggerNonLethalScrapeFeedback`, `SeaDynamicAudioController`, `PlaneController.Awake`, `SeaWaveField`, `MonoBehaviour`, `CameraWaterSplashController`, `WorldMovementManager`, `GameObject`, `SeaWorldCurvatureController`, `SpeedPowerUpController`, `Transform`, `SeaSteerButton`, `SeaBoatSprayVFX`?**
  _High betweenness centrality (0.080) - this node is a cross-community bridge._
- **Should `unityengine` be split into smaller, more focused modules?**
  _Cohesion score 0.07205387205387205 - nodes in this community are weakly interconnected._