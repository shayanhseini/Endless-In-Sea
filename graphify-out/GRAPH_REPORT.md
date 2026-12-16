# Graph Report - Scripts  (2026-12-16)

## Corpus Check
- 60 files · ~19,390 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 80 file(s) not represented in the graph (top: .meta 80)
- WARNING: 80 of 140 files seen (57%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 667 nodes · 1454 edges · 26 communities (13 shown, 13 thin omitted)
- Extraction: 94% EXTRACTED · 6% INFERRED · 0% AMBIGUOUS · INFERRED: 93 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Community Hubs (Navigation)
- MonoBehaviour
- GameAudioController
- SeaUIController
- Transform
- unityengine
- Vector3
- PlaneController
- GameDurationProgress
- Missile
- PlaneCameraController
- UIManager
- GameManager
- DifficultyManager
- WorldMovementManager
- GameMusicController
- IEnumerator
- GameEvents
- Coin
- DroneLightFader
- FadeController
- GameDifficulty
- GameState
- StartChunkEnvironment
- WorldMovingEffect

## God Nodes (most connected - your core abstractions)
1. `SeaUIController` - 62 edges
2. `GameManager` - 53 edges
3. `UIManager` - 42 edges
4. `DifficultyManager` - 41 edges
5. `PlaneController` - 37 edges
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
- `SpeedPowerUpController` --references--> `PlaneCameraController`  [EXTRACTED]
  Assets/Scripts/Powers/SpeedUp/SpeedPowerUpController.cs → Assets/Scripts/Camera/PlaneCameraController.cs

## Import Cycles
- None detected.

## Communities (26 total, 13 thin omitted)

### Community 0 - "MonoBehaviour"
Cohesion: 0.06
Nodes (20): ContentGenerator, ObjectPool, PooledObject, PoolType, PoolManager, InitialChunkCount, PoolConfig, PoolType (+12 more)

### Community 1 - "GameAudioController"
Cohesion: 0.06
Nodes (12): SeaVesselProfile, VesselType, Speedboat, USV, VesselSelectionManager, CurrentVessel, HasLoadedSelection, Instance (+4 more)

### Community 3 - "Transform"
Cohesion: 0.06
Nodes (11): CinematicCameraFollow, DroneEngine, DroneHover, DroneTargetMover, BasePosition, PropellerController, ChunkContent, SelfRotate (+3 more)

### Community 4 - "unityengine"
Cohesion: 0.06
Nodes (3): PauseController, PlaneDeathController, SpeedLineController

### Community 5 - "Vector3"
Cohesion: 0.07
Nodes (10): PlaneInteraction, IsInvulnerable, ShieldController, IsActive, RemainingTime, ShieldPickup, SpeedPowerUpPickup, FinallTarget (+2 more)

### Community 6 - "PlaneController"
Cohesion: 0.06
Nodes (12): PlaneController, ActiveProfile, ActiveVesselType, CurrentLateralNormalized, CurrentRollDeg, Input, SeaFloatingItem, SeaWaveField (+4 more)

### Community 8 - "Missile"
Cohesion: 0.09
Nodes (4): AirDefenseController, GroundDefenceHolder, Missile, Radar

### Community 9 - "PlaneCameraController"
Cohesion: 0.10
Nodes (4): CameraTransitionController, PlaneCameraController, WebGLAdaptiveQuality, Level

### Community 11 - "GameManager"
Cohesion: 0.12
Nodes (9): GameManager, AutoRestartNextRound, CurrentGroundType, Distance, GameDuration, Instance, RemainingTime, Score (+1 more)

### Community 12 - "DifficultyManager"
Cohesion: 0.10
Nodes (17): DifficultyManager, CoinCount, CurrentDifficulty, CurrentProgress, EasyBaseSpeed, EasyMaxSpeed, HardBaseSpeed, HardMaxSpeed (+9 more)

### Community 13 - "WorldMovementManager"
Cohesion: 0.13
Nodes (7): WorldMovementManager, BaseWorldSpeed, IsMovementEnabled, RealSpeed, SpeedMultiplier, VesselSpeedMultiplier, WorldSpeed

### Community 21 - "GameDifficulty"
Cohesion: 0.40
Nodes (4): GameDifficulty, Easy, Hard, Normal

### Community 22 - "GameState"
Cohesion: 0.40
Nodes (5): GameState, GameOver, Playing, Victory, Waiting

## Knowledge Gaps
- **68 isolated node(s):** `BasePosition`, `Level`, `Input`, `ActiveVesselType`, `ActiveProfile` (+63 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 169 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **13 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `SeaUIController` connect `SeaUIController` to `MonoBehaviour`, `GameAudioController`, `Transform`, `unityengine`, `Vector3`, `PlaneController`, `GameDurationProgress`, `PlaneCameraController`, `UIManager`, `GameManager`, `DifficultyManager`, `WorldMovementManager`, `IEnumerator`?**
  _High betweenness centrality (0.144) - this node is a cross-community bridge._
- **What connects `BasePosition`, `Level`, `Input` to the rest of the system?**
  _68 weakly-connected nodes found - possible missing edges._
- **Should `MonoBehaviour` be split into smaller, more focused modules?**
  _Cohesion score 0.057971014492753624 - nodes in this community are weakly interconnected._
- **Why does `GameManager` connect `GameManager` to `MonoBehaviour`, `GameAudioController`, `SeaUIController`, `unityengine`, `Vector3`, `GameDurationProgress`, `PlaneCameraController`, `UIManager`, `WorldMovementManager`, `IEnumerator`, `GameEvents`, `Coin`, `FadeController`, `GameState`, `StartChunkEnvironment`, `GameManager.Update`?**
  _High betweenness centrality (0.144) - this node is a cross-community bridge._
- **Should `GameAudioController` be split into smaller, more focused modules?**
  _Cohesion score 0.05989110707803993 - nodes in this community are weakly interconnected._
- **Why does `DifficultyManager` connect `DifficultyManager` to `MonoBehaviour`, `SeaUIController`, `GameDurationProgress`, `Missile`, `WorldMovementManager`, `DifficultyManager.UpdateProgress`, `GameDifficulty`?**
  _High betweenness centrality (0.103) - this node is a cross-community bridge._
- **Should `SeaUIController` be split into smaller, more focused modules?**
  _Cohesion score 0.07330827067669173 - nodes in this community are weakly interconnected._