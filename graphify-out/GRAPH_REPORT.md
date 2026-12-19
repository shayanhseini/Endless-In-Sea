# Graph Report - Scripts  (2026-12-19)

## Corpus Check
- 61 files · ~19,495 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 81 file(s) not represented in the graph (top: .meta 81)
- WARNING: 81 of 142 files seen (57%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 684 nodes · 1484 edges · 30 communities (13 shown, 17 thin omitted)
- Extraction: 94% EXTRACTED · 6% INFERRED · 0% AMBIGUOUS · INFERRED: 95 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `985b1a16`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- PlaneController
- Vector3
- SeaUIController
- GameAudioController
- Missile
- GameManager
- unityengine
- PlaneCameraController
- WorldChunk
- UIManager
- GameDurationProgress
- PooledObject
- DifficultyManager
- MonoBehaviour
- WorldMovementManager
- Transform
- DroneTargetMover
- GameObject
- FinalSequenceController
- SeaSurfaceScroller
- FinalSequenceMissile
- GameOverController
- PlaneDeathController
- SeaFloatingItem
- SpeedLineController
- GameDifficulty
- StartChunkEnvironment
- PropellerController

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
- `CameraTransitionController` --references--> `PlaneCameraController`  [EXTRACTED]
  Assets/Scripts/Camera/CameraTransitionController.cs → Assets/Scripts/Camera/PlaneCameraController.cs
- `CameraTransitionController` --references--> `GameManager`  [EXTRACTED]
  Assets/Scripts/Camera/CameraTransitionController.cs → Assets/Scripts/World/Manager/GameManager.cs
- `UIManager` --references--> `CameraTransitionController`  [EXTRACTED]
  Assets/Scripts/UI/UIManager.cs → Assets/Scripts/Camera/CameraTransitionController.cs
- `PlaneCameraController` --references--> `PlaneController`  [EXTRACTED]
  Assets/Scripts/Camera/PlaneCameraController.cs → Assets/Scripts/Plane/Control/PlaneController.cs
- `GameDurationProgress` --references--> `GameManager`  [EXTRACTED]
  Assets/Scripts/Nima/GameDurationProgress.cs → Assets/Scripts/World/Manager/GameManager.cs

## Import Cycles
- None detected.

## Communities (30 total, 17 thin omitted)

### Community 0 - "PlaneController"
Cohesion: 0.06
Nodes (13): PlaneController, ActiveProfile, ActiveVesselType, CurrentLateralNormalized, CurrentRollDeg, Input, SeaSteerButton, IsHeld (+5 more)

### Community 1 - "Vector3"
Cohesion: 0.06
Nodes (10): PlaneInteraction, IsInvulnerable, ShieldController, IsActive, RemainingTime, ShieldPickup, SpeedPowerUpPickup, FinallTarget (+2 more)

### Community 3 - "GameAudioController"
Cohesion: 0.07
Nodes (11): VesselType, Speedboat, USV, VesselSelectionManager, CurrentVessel, HasLoadedSelection, Instance, SelectedVessel (+3 more)

### Community 4 - "Missile"
Cohesion: 0.07
Nodes (5): AirDefenseController, GroundDefenceHolder, Missile, Radar, GameMusicController

### Community 5 - "GameManager"
Cohesion: 0.06
Nodes (16): FadeController, Coin, GameManager, AutoRestartNextRound, CurrentGroundType, Distance, GameDuration, Instance (+8 more)

### Community 7 - "PlaneCameraController"
Cohesion: 0.07
Nodes (6): PlaneCameraController, WebGLAdaptiveQuality, Level, SpeedPowerUpController, IsActive, GameEvents

### Community 8 - "WorldChunk"
Cohesion: 0.09
Nodes (10): ChunkManager, InitialChunkCount, Instance, WorldChunk, FinalTarget, Length, GroundType, Desert (+2 more)

### Community 11 - "PooledObject"
Cohesion: 0.13
Nodes (10): ContentGenerator, ObjectPool, PooledObject, PoolType, PoolManager, InitialChunkCount, PoolConfig, PoolType (+2 more)

### Community 12 - "DifficultyManager"
Cohesion: 0.10
Nodes (17): DifficultyManager, CoinCount, CurrentDifficulty, CurrentProgress, EasyBaseSpeed, EasyMaxSpeed, HardBaseSpeed, HardMaxSpeed (+9 more)

### Community 13 - "MonoBehaviour"
Cohesion: 0.13
Nodes (4): CinematicCameraFollow, DroneEngine, PauseController, SelfRotate

### Community 14 - "WorldMovementManager"
Cohesion: 0.13
Nodes (8): WorldMovingEffect, WorldMovementManager, BaseWorldSpeed, IsMovementEnabled, RealSpeed, SpeedMultiplier, VesselSpeedMultiplier, WorldSpeed

### Community 16 - "DroneTargetMover"
Cohesion: 0.22
Nodes (3): DroneHover, DroneTargetMover, BasePosition

### Community 27 - "GameDifficulty"
Cohesion: 0.40
Nodes (4): GameDifficulty, Easy, Hard, Normal

## Knowledge Gaps
- **69 isolated node(s):** `BasePosition`, `Level`, `Input`, `ActiveVesselType`, `ActiveProfile` (+64 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 175 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **17 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `GameManager` connect `GameManager` to `Vector3`, `SeaUIController`, `GameAudioController`, `unityengine`, `PlaneCameraController`, `WorldChunk`, `UIManager`, `GameDurationProgress`, `MonoBehaviour`, `WorldMovementManager`, `StartChunkEnvironment`?**
  _High betweenness centrality (0.141) - this node is a cross-community bridge._
- **What connects `BasePosition`, `Level`, `Input` to the rest of the system?**
  _69 weakly-connected nodes found - possible missing edges._
- **Should `PlaneController` be split into smaller, more focused modules?**
  _Cohesion score 0.05649350649350649 - nodes in this community are weakly interconnected._
- **Why does `SeaUIController` connect `SeaUIController` to `PlaneController`, `GameAudioController`, `GameManager`, `unityengine`, `UIManager`, `GameDurationProgress`, `DifficultyManager`, `MonoBehaviour`, `WorldMovementManager`, `GameObject`?**
  _High betweenness centrality (0.136) - this node is a cross-community bridge._
- **Should `Vector3` be split into smaller, more focused modules?**
  _Cohesion score 0.06386066763425254 - nodes in this community are weakly interconnected._
- **Why does `DifficultyManager` connect `DifficultyManager` to `SeaUIController`, `Missile`, `WorldChunk`, `GameDurationProgress`, `MonoBehaviour`, `WorldMovementManager`, `DifficultyManager.UpdateProgress`, `DifficultyManager.GetCurrentTargetBaseSpeed`, `GameDifficulty`?**
  _High betweenness centrality (0.100) - this node is a cross-community bridge._
- **Should `SeaUIController` be split into smaller, more focused modules?**
  _Cohesion score 0.08853410740203194 - nodes in this community are weakly interconnected._