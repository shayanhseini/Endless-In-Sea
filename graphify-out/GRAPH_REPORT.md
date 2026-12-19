# Graph Report - Scripts  (2026-12-19)

## Corpus Check
- 66 files · ~24,368 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 86 file(s) not represented in the graph (top: .meta 86)
- WARNING: 86 of 152 files seen (57%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 789 nodes · 1757 edges · 39 communities (17 shown, 22 thin omitted)
- Extraction: 94% EXTRACTED · 6% INFERRED · 0% AMBIGUOUS · INFERRED: 106 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `3dd090cd`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- SeaUIController
- GameAudioController
- CameraTransitionController
- Transform
- WorldChunk
- unityengine
- IEnumerator
- Collider
- UIManager
- GameDurationProgress
- PooledObject
- DifficultyManager
- GameManager
- PlaneController
- Missile
- SeaWorldCurvatureController
- WorldMovementManager
- SeaSteerButton
- SeaWaveField
- AirDefenseController
- WebGLAdaptiveQuality
- MonoBehaviour
- GameEvents
- SeaSurfaceScroller
- PlaneController.ApplyVessel
- Coin
- DroneLightFader
- GameOverController
- GroundDefenceHolder.ResetMissile
- SeaFloatingItem
- GameDifficulty
- GameState
- StartChunkEnvironment
- WorldMovingEffect

## God Nodes (most connected - your core abstractions)
1. `SeaUIController` - 77 edges
2. `GameManager` - 64 edges
3. `PlaneController` - 42 edges
4. `UIManager` - 42 edges
5. `DifficultyManager` - 42 edges
6. `CameraTransitionController` - 41 edges
7. `WorldMovementManager` - 36 edges
8. `GameAudioController` - 32 edges
9. `WorldChunk` - 31 edges
10. `GameDurationProgress` - 28 edges

## Surprising Connections (you probably didn't know these)
- `AirDefenseController` --references--> `Missile`  [EXTRACTED]
  Assets/Scripts/Air Defence/AirDefenseController.cs → Assets/Scripts/Air Defence/Missile.cs
- `GroundDefenceHolder` --references--> `Missile`  [EXTRACTED]
  Assets/Scripts/Air Defence/GroundDefenceHolder.cs → Assets/Scripts/Air Defence/Missile.cs
- `GroundDefenceHolder` --references--> `Radar`  [EXTRACTED]
  Assets/Scripts/Air Defence/GroundDefenceHolder.cs → Assets/Scripts/Air Defence/Radar.cs
- `CameraTransitionController` --references--> `GameManager`  [EXTRACTED]
  Assets/Scripts/Camera/CameraTransitionController.cs → Assets/Scripts/World/Manager/GameManager.cs
- `SeaUIController` --references--> `CameraTransitionController`  [EXTRACTED]
  Assets/Scripts/Sea/SeaUIController.cs → Assets/Scripts/Camera/CameraTransitionController.cs

## Import Cycles
- None detected.

## Communities (39 total, 22 thin omitted)

### Community 0 - "SeaUIController"
Cohesion: 0.06
Nodes (4): SeaLeaderboardManager, RecordWrapper, TimeRecordEntry, SeaUIController

### Community 1 - "GameAudioController"
Cohesion: 0.07
Nodes (11): VesselType, Speedboat, USV, VesselSelectionManager, CurrentVessel, HasLoadedSelection, Instance, SelectedVessel (+3 more)

### Community 2 - "CameraTransitionController"
Cohesion: 0.09
Nodes (8): CameraTransitionController, IsTransitioning, PendingTopVisionArrival, PendingTopVisionRestartArrival, PlaneCameraController, DroneHover, DroneTargetMover, BasePosition

### Community 3 - "Transform"
Cohesion: 0.06
Nodes (9): CinematicCameraFollow, DroneEngine, PropellerController, PersianGulfHorizonManager, SelfRotate, FinalGroundTrigger, FinalSequenceMissile, FloatingObject (+1 more)

### Community 4 - "WorldChunk"
Cohesion: 0.09
Nodes (11): ChunkContent, ChunkManager, InitialChunkCount, Instance, WorldChunk, FinalTarget, Length, GroundType (+3 more)

### Community 6 - "IEnumerator"
Cohesion: 0.08
Nodes (7): SpeedPowerUpController, Duration, IsActive, RemainingTime, SpeedPowerUpPickup, FadeController, GameMusicController

### Community 7 - "Collider"
Cohesion: 0.09
Nodes (8): PlaneInteraction, IsInvulnerable, ShieldController, IsActive, RemainingTime, ShieldPickup, FinallTarget, Obstacle

### Community 10 - "PooledObject"
Cohesion: 0.13
Nodes (10): ContentGenerator, ObjectPool, PooledObject, PoolType, PoolManager, InitialChunkCount, PoolConfig, PoolType (+2 more)

### Community 11 - "DifficultyManager"
Cohesion: 0.09
Nodes (17): DifficultyManager, CoinCount, CurrentDifficulty, CurrentProgress, EasyBaseSpeed, EasyMaxSpeed, HardBaseSpeed, HardMaxSpeed (+9 more)

### Community 12 - "GameManager"
Cohesion: 0.10
Nodes (15): GameManager, AutoRestartNextRound, CourseProgress, CurrentGroundType, Distance, ElapsedTime, GameDuration, Instance (+7 more)

### Community 13 - "PlaneController"
Cohesion: 0.14
Nodes (6): PlaneController, ActiveProfile, ActiveVesselType, CurrentLateralNormalized, CurrentRollDeg, Input

### Community 15 - "SeaWorldCurvatureController"
Cohesion: 0.17
Nodes (6): SeaWorldCurvatureController, CurrentCurvature, CurrentHeadingDeg, Instance, NormalizedCurve, TravelDistance

### Community 16 - "WorldMovementManager"
Cohesion: 0.14
Nodes (7): WorldMovementManager, BaseWorldSpeed, IsMovementEnabled, RealSpeed, SpeedMultiplier, VesselSpeedMultiplier, WorldSpeed

### Community 18 - "SeaWaveField"
Cohesion: 0.16
Nodes (4): SeaWaveField, Instance, ScrolledDistance, SeaLevel

### Community 21 - "MonoBehaviour"
Cohesion: 0.14
Nodes (4): PauseController, PlaneDeathController, SeaIslandDeflector, FinalTargetMissedTrigger

### Community 33 - "GameDifficulty"
Cohesion: 0.40
Nodes (4): GameDifficulty, Easy, Hard, Normal

### Community 34 - "GameState"
Cohesion: 0.40
Nodes (5): GameState, GameOver, Playing, Victory, Waiting

## Knowledge Gaps
- **85 isolated node(s):** `PendingTopVisionArrival`, `PendingTopVisionRestartArrival`, `IsTransitioning`, `BasePosition`, `Level` (+80 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 205 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **22 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `SeaUIController` connect `SeaUIController` to `GameAudioController`, `CameraTransitionController`, `WorldChunk`, `unityengine`, `IEnumerator`, `Collider`, `UIManager`, `GameDurationProgress`, `DifficultyManager`, `GameManager`, `PlaneController`, `WorldMovementManager`, `MonoBehaviour`, `GameEvents`?**
  _High betweenness centrality (0.180) - this node is a cross-community bridge._
- **What connects `PendingTopVisionArrival`, `PendingTopVisionRestartArrival`, `IsTransitioning` to the rest of the system?**
  _85 weakly-connected nodes found - possible missing edges._
- **Should `SeaUIController` be split into smaller, more focused modules?**
  _Cohesion score 0.06327006327006326 - nodes in this community are weakly interconnected._
- **Why does `GameManager` connect `GameManager` to `SeaUIController`, `GameAudioController`, `CameraTransitionController`, `GameState`, `WorldChunk`, `StartChunkEnvironment`, `IEnumerator`, `Collider`, `UIManager`, `GameDurationProgress`, `unityengine`, `SeaWorldCurvatureController`, `WorldMovementManager`, `MonoBehaviour`, `GameEvents`, `GameManager.GameOver`, `GameManager.RestartGame`, `Coin`?**
  _High betweenness centrality (0.146) - this node is a cross-community bridge._
- **Should `GameAudioController` be split into smaller, more focused modules?**
  _Cohesion score 0.06509803921568627 - nodes in this community are weakly interconnected._
- **Why does `DifficultyManager` connect `DifficultyManager` to `SeaUIController`, `GameDifficulty`, `WorldChunk`, `UIManager`, `GameDurationProgress`, `WorldMovementManager`, `MonoBehaviour`, `DifficultyManager.UpdateProgress`, `GroundDefenceHolder.ResetMissile`?**
  _High betweenness centrality (0.091) - this node is a cross-community bridge._
- **Should `CameraTransitionController` be split into smaller, more focused modules?**
  _Cohesion score 0.0858843537414966 - nodes in this community are weakly interconnected._