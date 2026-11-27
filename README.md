# VR_VFXProject

Data-driven VFX controller for Unity VR projects, built on Visual Effect Graph.  
Targeting Unity 6. The initial UPM contract pins Unity **6000.7** and
Visual Effect Graph **17.7.0**; other versions are not yet validated.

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
| `VFXRayCast` | Single nearest-hit ray with receiver enter/stay/exit lifecycle |
| `VFXColliderProxy` / `VFXColliderEvent` | Physics interaction layer (trigger + raycast) |
| `DataModel/Value/*` | Serializable value wrappers (`VFXFloat`, `VFXInt`, `VFXBool`, `VFXGradient`, `VFXCurve`, etc.) |

Runtime contracts:

- Only the main VFX starts/stops the session clock. Time uses monotonic
  total seconds, not the seconds component of TimeSpan.
- Playback is owned by the controller that started the traits and by
  the captured VisualEffect instance, not a subsequently edited field.
  A controller rejects duplicate effect ownership within its own
  registry and stops both main and secondary effects on disable.
  StopPlay only stops registered playback; externally started effects
  remain outside the controller's ownership. Re-enabling a stopped
  controller or traits requires an explicit StartPlay.
- Each distinct enabled nonnegative timetable second applies the next
  item once, starting at index zero. Duplicate seconds are coalesced,
  and the first enabled entry is used. Independent active scenarios
  catch up at most 64 authored items per update. Restart begins a fresh
  schedule with current graph values as its baseline, not an automatic
  rewind of authored scene transforms. Disabling the timer ends that run.
  The timer snapshots distinct scenarios owned by its controller at
  run start; editing the serialized scenario array applies on the next
  run. A duplicate reference cannot multiply the catch-up budget, and
  a disabled or differently bound timer cannot start the run.
- Timeline numeric entries are signed authored coefficients multiplied
  by deltaSpeed once; they are no longer accumulated once per rendered
  frame or multiplied by their own value again. Existing authored
  content tuned to the old behavior must be checked.
- One ray selects its nearest collider and reports receiver changes.
  A proxy tracks physical contact identity and groups multiple contacts
  from the same interactor. Its first/last contact controls the reset
  state across all proxies owning the same traits. Enter/exit callbacks
  remain per distinct interactor per proxy; model hit state is aggregated
  across event hosts. Empty interactionTag means no tag filter.
- Existing nozzle configurations default to PerSample (legacy). New
  editor-added nozzles default to PerSecond. Legacy trigger stays retain
  the 0.1 s throttle and ray stays sample per frame; duplicate samples
  from the same interactor/traits pair within a frame are coalesced.
  PerSecond contacts instead integrate signed numeric rates once per
  active interactor/target in LateUpdate using scaled Time.deltaTime.
  Integer fractions survive across samples within the contact session;
  bool and event/curve/gradient outputs are driven by observed scale/step
  transitions rather than repeated per frame. The onInteract argument
  is the input amount integrated for that sample, not measured damage.
  Rate mode is opt-in for existing scenes and uses discrete integration
  at difficulty boundaries; exact cross-frame equivalence of nonlinear
  thresholds or contact entry/exit timing is not claimed.
- Each mutable value container is bound to one live VisualEffect.
  Duplicate names fail closed, event aliases do not change when their
  current event changes, and array replacement refreshes the typed
  index. Call RebuildIndex after in-place edits. Graph type checks
  precede writes; selected numeric axes clamp independently.
  Migration is a non-mutating plan followed by explicit application:
  retain existing ordering, references, labels and authored event aliases;
  append supported missing properties in stable order. Removed or
  type-changed bindings, duplicate names and alias collisions block
  migration instead of deleting authored data. Unsupported graph types
  are excluded. New numeric entries use the full finite type range, while
  existing serialized limits are unchanged. Changing a bound graph
  requires explicit baseline recapture before runtime writes. Configure
  an explicit finite positive maximum for a main fire-particle scale.
  The traits inspector provides check/cache actions; the interaction
  inspector refreshes graph choices and prevents duplicate additions,
  records Undo and prefab modifications, and confirms bulk removal.

## Dependencies and package

- Unity 6000.7 / Visual Effect Graph 17.7.0
- NaughtyAttributes is no longer required; property authoring uses
  built-in inspectors, and play/stop actions use Unity ContextMenu.

The source-only UPM package is `com.salmeun.vfx`, version `0.1.0`.
The manifest and metadata are checked, but package installation into a
consumer project has not been executed. No private VR/DCT/Obi assets
are included. For future consumer verification, use a local package
dependency pointing at this checkout; opt in to its tests with
`"testables": ["com.salmeun.vfx"]` in the consumer manifest.

```powershell
python -B tools/check_package_cli.py
pwsh -NoProfile -File tools/check_vfx_cli.ps1 -UnityReferenceProject "path/to/existing/TestAssembly.csproj" -VfxRuntimeAssembly "path/to/Unity.VisualEffectGraph.Runtime.dll"
```

The VFX checker runs only sequential, non-concurrent no-emit diagnostics
of the VFX runtime, editor, and test assemblies. It does not import,
build, install dependencies, run Unity, or execute NUnit tests.

### Isolated consumer preflight

Python 3.12+ and Git can prepare an isolated project without launching
Unity. Use an existing compatible project's version, package manifest,
and lockfile as **read-only version evidence**. The selected reference
must have VFX Graph, URP, Test Framework, NUnit, physics and IMGUI
dependencies declared at their resolved versions.

```powershell
python -B tools/prepare_consumer_cli.py --prepare "path/to/new/consumer-bundle" --reference-project "path/to/reference/project"
python -B tools/prepare_consumer_cli.py --verify "path/to/new/consumer-bundle" --reference-project "path/to/reference/project"
python -B -m unittest discover -s tools -p 'test_prepare_consumer_cli.py' -q
```

The bundle contains a committed package snapshot under
`package/com.salmeun.vfx`, a minimal `project` with a relative local
package dependency and testables, and `preflight.json` recording the
commit, fingerprints and observed reference dependency closure.
The destination must be new and separate from both repositories.
Existing projects, Library caches and licensed assets are not copied.
No Unity lockfile is fabricated. The verifier rejects changed or
unexpected files/directories (including an imported Library) before
descending into them. This is intentionally a **pre-import** check,
not proof of dependency resolution, configured URP rendering or VFX
execution. The pre-import consumer intentionally contains no generated
scene or graph. Its opt-in test assembly includes an isolated smoke
scene setup action, real graph/physics integration fixtures, and a
typed-graph contract. See [consumer smoke validation](docs/consumer-smoke.md)
before running the authorized editor/runtime gate. Nothing is generated
automatically on package import.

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
| `CustomCoroutine.Tests` | Editor tests | CustomCoroutine |
| `VFXController.Tests` | Editor tests | VFXController, Unity.VisualEffectGraph.Runtime |

## License

[Mozilla Public License 2.0](https://mozilla.org/MPL/2.0/)

Copyright (c) 2026 hoony5 (삶은계란) — https://block.salmeun.com
