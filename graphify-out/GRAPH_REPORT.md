# Graph Report - Scripts  (2026-12-19)

## Corpus Check
- 61 files · ~19,411 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 81 file(s) not represented in the graph (top: .meta 81)
- WARNING: 81 of 142 files seen (57%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 684 nodes · 1484 edges · 29 communities (13 shown, 16 thin omitted)
- Extraction: 94% EXTRACTED · 6% INFERRED · 0% AMBIGUOUS · INFERRED: 95 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `b060a0cb`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- PlaneController
- SeaUIController
- Vector3
- GameAudioController
- GameManager
- PlaneCameraController
- WorldChunk
- unityengine
- Missile
- GameDurationProgress
- PooledObject
- UIManager
- DifficultyManager
- WorldMovementManager
- WebGLAdaptiveQuality
- MonoBehaviour
- GameObject
- Transform
- DroneTargetMover
- FinalSequenceController
- SeaSurfaceScroller
- FinalSequenceMissile
- GameOverController
- CinematicCameraFollow
- PlaneDeathController
- SpeedLineController
- GameDifficulty

## God Nodes (most connected - your core abstractions)
1. `SeaUIController` - 60 edges
2. `GameManager` - 53 edges
3. `UIManager` - 42 edges
4. `PlaneController` - 41 edges
5. `DifficultyManager` - 41 edges
6. `WorldMovementManager` - 33 edges
7. `GameAudioController` - 32 edges
8. `WorldChunk` - 31 edges
9. `GameDurationProgress` - 28 edges
10. `Missile` - 27 edges

## Surprising Connections (you probably didn't know these)
- `CameraTransitionController` --references--> `GameManager`  [EXTRACTED]
  Assets/Scripts/Camera/CameraTransitionController.cs → Assets/Scripts/World/Manager/GameManager.cs
- `SeaUIController` --references--> `CameraTransitionController`  [EXTRACTED]
  Assets/Scripts/Sea/SeaUIController.cs → Assets/Scripts/Camera/CameraTransitionController.cs
- `UIManager` --references--> `CameraTransitionController`  [EXTRACTED]
  Assets/Scripts/UI/UIManager.cs → Assets/Scripts/Camera/CameraTransitionController.cs
- `PlaneCameraController` --references--> `PlaneController`  [EXTRACTED]
  Assets/Scripts/Camera/PlaneCameraController.cs → Assets/Scripts/Plane/Control/PlaneController.cs
- `GameDurationProgress` --references--> `GameManager`  [EXTRACTED]
  Assets/Scripts/Nima/GameDurationProgress.cs → Assets/Scripts/World/Manager/GameManager.cs

## Import Cycles
- None detected.

## Communities (29 total, 16 thin omitted)

### Community 0 - "PlaneController"
Cohesion: 0.05
Nodes (14): PlaneController, ActiveProfile, ActiveVesselType, CurrentLateralNormalized, CurrentRollDeg, Input, SeaFloatingItem, SeaSteerButton (+6 more)

### Community 2 - "Vector3"
Cohesion: 0.06
Nodes (10): PlaneInteraction, IsInvulnerable, ShieldController, IsActive, RemainingTime, ShieldPickup, SpeedPowerUpPickup, FinallTarget (+2 more)

### Community 3 - "GameAudioController"
Cohesion: 0.07
Nodes (11): VesselType, Speedboat, USV, VesselSelectionManager, CurrentVessel, HasLoadedSelection, Instance, SelectedVessel (+3 more)

### Community 4 - "GameManager"
Cohesion: 0.06
Nodes (16): Coin, GameEvents, GameManager, AutoRestartNextRound, CurrentGroundType, Distance, GameDuration, Instance (+8 more)

### Community 5 - "PlaneCameraController"
Cohesion: 0.07
Nodes (6): CameraTransitionController, PlaneCameraController, SpeedPowerUpController, IsActive, FadeController, GameMusicController

### Community 6 - "WorldChunk"
Cohesion: 0.08
Nodes (10): ChunkManager, InitialChunkCount, Instance, WorldChunk, FinalTarget, Length, GroundType, Desert (+2 more)

### Community 8 - "Missile"
Cohesion: 0.09
Nodes (4): AirDefenseController, GroundDefenceHolder, Missile, Radar

### Community 10 - "PooledObject"
Cohesion: 0.13
Nodes (10): ContentGenerator, ObjectPool, PooledObject, PoolType, PoolManager, InitialChunkCount, PoolConfig, PoolType (+2 more)

### Community 12 - "DifficultyManager"
Cohesion: 0.10
Nodes (17): DifficultyManager, CoinCount, CurrentDifficulty, CurrentProgress, EasyBaseSpeed, EasyMaxSpeed, HardBaseSpeed, HardMaxSpeed (+9 more)

### Community 13 - "WorldMovementManager"
Cohesion: 0.13
Nodes (8): WorldMovingEffect, WorldMovementManager, BaseWorldSpeed, IsMovementEnabled, RealSpeed, SpeedMultiplier, VesselSpeedMultiplier, WorldSpeed

### Community 15 - "MonoBehaviour"
Cohesion: 0.15
Nodes (4): DroneEngine, PauseController, PropellerController, SelfRotate

### Community 18 - "DroneTargetMover"
Cohesion: 0.25
Nodes (3): DroneHover, DroneTargetMover, BasePosition

### Community 28 - "GameDifficulty"
Cohesion: 0.40
Nodes (4): GameDifficulty, Easy, Hard, Normal

## Knowledge Gaps
- **69 isolated node(s):** `BasePosition`, `Level`, `Input`, `ActiveVesselType`, `ActiveProfile` (+64 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 175 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **16 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `GameManager` connect `GameManager` to `SeaUIController`, `Vector3`, `GameAudioController`, `PlaneCameraController`, `WorldChunk`, `unityengine`, `GameDurationProgress`, `UIManager`, `WorldMovementManager`, `MonoBehaviour`, `GameObject`?**
  _High betweenness centrality (0.141) - this node is a cross-community bridge._
- **What connects `BasePosition`, `Level`, `Input` to the rest of the system?**
  _69 weakly-connected nodes found - possible missing edges._
- **Should `PlaneController` be split into smaller, more focused modules?**
  _Cohesion score 0.05136612021857923 - nodes in this community are weakly interconnected._
- **Why does `SeaUIController` connect `SeaUIController` to `PlaneController`, `GameAudioController`, `GameManager`, `PlaneCameraController`, `unityengine`, `GameDurationProgress`, `UIManager`, `DifficultyManager`, `WorldMovementManager`, `MonoBehaviour`, `GameObject`?**
  _High betweenness centrality (0.136) - this node is a cross-community bridge._
- **Should `SeaUIController` be split into smaller, more focused modules?**
  _Cohesion score 0.07987012987012987 - nodes in this community are weakly interconnected._
- **Why does `DifficultyManager` connect `DifficultyManager` to `SeaUIController`, `WorldChunk`, `Missile`, `GameDurationProgress`, `WorldMovementManager`, `MonoBehaviour`, `DifficultyManager.UpdateProgress`, `DifficultyManager.GetCurrentTargetBaseSpeed`, `GameDifficulty`?**
  _High betweenness centrality (0.100) - this node is a cross-community bridge._
- **Should `Vector3` be split into smaller, more focused modules?**
  _Cohesion score 0.06386066763425254 - nodes in this community are weakly interconnected._