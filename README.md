# VR_VFXProject

Data-driven VFX controller for Unity VR projects, built on Visual Effect Graph.  
Targeting **Unity 6 (6000.x)**.

## Modules

### CustomCoroutine (`Salmeun.Coroutine`)

MonoBehaviour-independent coroutine system. Runs coroutines via a custom updater without relying on Unity's `StartCoroutine`.

- **Pause / Stop / KeepGoing** control per-coroutine via `CustomCoroutineToken` (reference type — state shared between caller and runtime)
- **Async bridging** — `yield return Task` support (`AwaitTask` flag)
- **Nested coroutines** — explicit iterator stack; a parent waits for its child by default
- **Lifecycle** — exclusive tokens, deterministic completion/cancellation cleanup, bounded immediate steps, reusable per-scheduler state pool
- **Custom yield instructions**
  - `WaitSeconds` — monotonic `Stopwatch`-based real-time wait (unaffected by `Time.timeScale` or wall-clock changes), reusable via `Reuse()`
  - `WaitEvent` — predicate-based wait (`WaitUntil` / `WaitWhile`), allocation-free when reusing uncaptured predicates
- **Update timing** — `Update`, `FixedUpdate`, `LateUpdate`, or all via `CustomCoroutineUpdater`

Scheduler contract:

- A tick means one scheduler update, not necessarily one rendered frame.
  `null`, `WaitForEndOfFrame` and `WaitForFixedUpdate` suspend until
  the next scheduler tick; the latter two do not select Unity's actual phases.
- `KeepWaiting` also suspends on opaque yielded values. Other native
  `YieldInstruction` waits are not silently consumed; use `WaitSeconds`,
  custom yield instructions, or supported asynchronous operations.
- `KeepGoing` preserves the legacy nonblocking parent intent: when
  nested work suspends, it is disposed and the outer iterator continues.
  It does not launch a background coroutine. The default waits normally.
- `AwaitTask` waits for task completion and reports a fault/cancellation
  through `CustomCoroutineToken.Failure`. The scheduler is main-thread only;
  iterators and mutable wait instances are not shared between running routines.
- `IsRunning` reports token attachment. Stop requests made within a tick
  are finalized at its cleanup boundary. New work starts on the next tick.
- The updater registers/drives schedulers; removing a scheduler is not
  the same as cancelling its routines.

### CLI validation

This source library is not a standalone Unity project. With an existing
Unity-generated test project and installed SDK, run:

```powershell
pwsh -NoProfile -File tools/check_coroutine_cli.ps1 -UnityReferenceProject "path/to/existing/TestAssembly.csproj"
```

The script checks only the coroutine assembly and its NUnit test source,
uses non-concurrent Roslyn diagnostics against existing metadata, and
does not start Unity, emit an assembly or execute the tests. Import
`Tests/Editor` into a Unity test-enabled consumer to run the fixtures.

### VFX Controller (`Salmeun.VFX`)

Data-driven VFX playback and interaction system for VR fire-extinguishing scenarios.

| Component | Role |
|---|---|
| `VFXController` | Central controller — routes get/set/add to VisualEffect exposed properties via `VFXValueContainer` |
| `VFXModel` | Runtime state holder (play state, hit flags, stopwatch timer) |
| `VFXTraits` / `VFXFireTraits` | Per-VFX behavior config — gating, difficulty scaling, fire-scale classification |
| `VFXInteractor` / `VFXNozzleProxy` | Interaction sources (e.g., fire hose nozzle) |
| `VFXValueContainer` | Runtime dictionary of `VFXValueInfo[]` (`[SerializeReference]`) for clamped property access |
| `VFXInteractValueContainer` | Design-time configuration of interactable VFX properties |
| `VFXTimeTable` / `VFXTimer` | Timeline-based VFX event scheduling |
| `VFXProgressScenario` / `VFXProgressItem` | Step-by-step VFX progression |
| `VFXRayCast` | Job-system batch raycaster |
| `VFXColliderProxy` / `VFXColliderEvent` | Physics interaction layer (trigger + raycast) |
| `DataModel/Value/*` | Serializable value wrappers (`VFXFloat`, `VFXInt`, `VFXBool`, `VFXGradient`, `VFXCurve`, etc.) |

## Dependencies

- Unity 6 (6000.x) — Visual Effect Graph package
- [NaughtyAttributes](https://github.com/dbrizov/NaughtyAttributes) (editor inspector, VFX module only)

## Project Structure

```
├── CustomCoroutine/                  # Salmeun.Coroutine
│   ├── CustomCoroutine.asmdef
│   ├── CustomCoroutine.cs                # Core processor (deduplicated single-pass)
│   ├── CustomCoroutineInternal.cs        # Per-coroutine runtime state
│   ├── CustomCoroutineToken.cs           # Control flags (class — shared reference)
│   ├── CustomCoroutineUpdater.cs         # MonoBehaviour update driver
│   ├── CustomCoroutineTest.cs            # Usage demo (ContextMenu)
│   ├── WaitSeconds.cs                    # Real-time yield instruction
│   └── WaitEvent.cs                      # Predicate-based yield instruction
│
├── VFX/
│   └── VFXController/                # Salmeun.VFX
│       ├── VFXController.asmdef          # Runtime assembly
│       ├── VFXController.cs
│       ├── VFXModel.cs
│       ├── DataModel/Value/              # Serializable value types
│       ├── InteractValue/                # Runtime value wrappers
│       ├── Enums/                        # Shared enumerations
│       ├── VFXFire/                      # Salmeun.VFX.Fire — fire specialization
│       └── Editor/                       # Salmeun.VFX.Editor
│           ├── VFXController.Editor.asmdef   # Editor-only assembly
│           └── VFXInteractValueContainerEditor.cs
│
├── README.md
└── LICENCE                           # MPL 2.0
```

## Assembly Definitions

| Assembly | Scope | References |
|---|---|---|
| `CustomCoroutine` | Runtime | — |
| `VFXController` | Runtime | Unity.VisualEffectGraph.Runtime |
| `VFXController.Editor` | Editor only | VFXController, Unity.VisualEffectGraph.Runtime |

## License

[Mozilla Public License 2.0](https://mozilla.org/MPL/2.0/)

Copyright (c) 2026 hoony5 (삶은계란) — https://block.salmeun.com
