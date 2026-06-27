# Subway Surfer — 3D Endless Runner (Unity 2023 LTS + URP)

A mobile endless runner with a Bitmoji-style avatar creator. This repository contains the
**C# gameplay & systems codebase**. Art, audio (FMOD), Firebase console setup, prefab wiring,
and device builds are produced inside the Unity Editor and are intentionally out of scope for
the scripts here — the code exposes clean interface seams for all of them.

## Architecture principles

- **Event-driven**: systems communicate through a typed `EventBus`. No manager holds a hard
  reference to another manager. See `Core/EventBus.cs`.
- **Data-driven**: all tuning lives in `ScriptableObject` configs (`Data/`), never hard-coded.
- **SOLID / testable**: gameplay logic is split from `MonoBehaviour` lifecycle where practical,
  and depends on interfaces (`IInputSource`, `IClock`, `ILeaderboardService`, …) so it can be
  unit-tested headlessly with mocks.
- **Pooled**: everything spawned at runtime (chunks, obstacles, coins, VFX) comes from a pool.

## Build order (matches the spec phases)

1. **Part 2 — Core gameplay** ✅ in progress (controller, track, camera, scoring)
2. **Part 1 — Avatar creator**
3. **Part 3 — Powerups & collectibles**
4. **Part 5 — HD UI (UI Toolkit)**
5. **Parts 4/6/7 — Progression, audio, backend, optimization seams**

## Folder layout

```
Assets/_Game/Scripts/
├── Core/      EventBus, GameManager, GameState, ServiceLocator, interfaces
├── Player/    PlayerController, InputService, CollisionHandler, AnimationDriver
├── Track/     ChunkSpawner, ChunkPool, ObstacleSpawner, ChunkDefinition
├── Avatar/    AvatarCreator, BlendshapeController, OutfitManager
├── Powerups/  PowerupBase + concrete powerups, PowerupManager
├── UI/        HUDController, MainMenuUI, AvatarCreatorUI, ShopUI
├── Audio/     AudioManager (FMOD seam), FMODEvents
├── Data/      *ConfigSO / *DataSO ScriptableObjects
└── Backend/   FirebaseManager, LeaderboardService, SaveSystem (seams + local impls)
```

## What an editor/Unity dev still needs to do

- Create the base avatar mesh with the named blendshapes (see `Avatar/BlendshapeController.cs`
  for the expected shape-key naming contract).
- Author chunk prefabs and tag obstacle spawn anchors (contract in `Track/ChunkDefinition.cs`).
- Wire FMOD events / Firebase config / Unity Ads & IAP product ids into the provided stubs.
- Author the `.uxml`/`.uss` for each UI controller (the controllers query elements by name).
