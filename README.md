# VR_VFXProject

Data-driven VFX controller for Unity VR projects, built on Visual Effect Graph.

## Modules

### CustomCoroutine

MonoBehaviour-independent coroutine system. Runs coroutines via a custom updater without relying on Unity's `StartCoroutine`.

- **Pause / Stop / KeepGoing** control per-coroutine via `CustomCoroutineToken`
- **Async bridging** — `yield return Task` support (`awaitTask` flag)
- **Nested coroutines** — recursive `IEnumerator` execution
- **Custom yield instructions** — `WaitSeconds` (DateTime-based), `WaitEvent` (predicate-based, allocation-free reuse)
- **Update timing** — `Update`, `FixedUpdate`, `LateUpdate`, or manual callback via `CustomCoroutineUpdater`

### VFX Controller

Data-driven VFX playback and interaction system.

| Component | Role |
|---|---|
| `VFXController` | Central controller — binds VisualEffectAsset properties to data model values |
| `VFXModel` | ScriptableObject-based VFX data model |
| `VFXInteractValueContainer` | Holds interactable values exposed to external systems |
| `VFXTimeTable` / `VFXTimer` | Timeline-based VFX event scheduling |
| `VFXProgressScenario` / `VFXProgressItem` | Step-by-step VFX progression (fire, extinguish, etc.) |
| `VFXRayCast` / `VFXColliderProxy` | Physics interaction layer |
| `VFXFire` | Fire-specific VFX implementation (nozzle, scale, traits) |
| `DataModel/Value/*` | Serializable value wrappers (`VFXFloat`, `VFXInt`, `VFXBool`, `VFXGradient`, `VFXCurve`, etc.) |

## Dependencies

- Unity 2021+ (Visual Effect Graph)
- [NaughtyAttributes](https://github.com/dbrizov/NaughtyAttributes) (editor inspector)

## Project Structure

```
├── CustomCoroutine/          # Custom coroutine runtime
│   ├── CustomCoroutine.asmdef
│   ├── CustomCoroutine.cs        # Core coroutine processor
│   ├── CustomCoroutineInternal.cs
│   ├── CustomCoroutineToken.cs   # Per-coroutine control flags
│   ├── CustomCoroutineUpdater.cs # MonoBehaviour update driver
│   ├── WaitSeconds.cs
│   └── WaitEvent.cs
├── VFX/
│   └── VFXController/
│       ├── VFXController.cs      # Main controller
│       ├── VFXModel.cs           # Data model
│       ├── DataModel/Value/      # Serializable value types
│       ├── InteractValue/        # Value info descriptors
│       ├── Enums/                # Shared enumerations
│       ├── VFXFire/              # Fire VFX specialization
│       └── Editor/               # Custom inspectors
└── LICENCE                   # MPL 2.0
```

## License

[Mozilla Public License 2.0](https://mozilla.org/MPL/2.0/)

Copyright (c) 2026 hoony5 (삶은계란) — https://block.salmeun.com
