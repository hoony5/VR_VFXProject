# VR_VFXProject checkpoint — 2026-11-27

## Scope

Standalone VFX/coroutine library (MPL-2.0). Keep the private VR template,
its DCT/Obi assets, its runtime and old snapshots unchanged. Firefighting
Public Starter is a separate consumer candidate, not the current repo.
The upstream base is `3dd4c76b22c567555fb1701c22c9898012660cb4`
(2026-07-31). No licensed third-party assets copied.

## Completed

- CustomCoroutine: valid iterator ordering, nested wait state, stable
  token ownership and compaction, indexed completion, deferred cancellation,
  disposal, task waiting, bounded immediate work, bounded per-instance pool.
- WaitSeconds: monotonic clock; invalid non-finite inputs rejected.
- WaitEvent: reused predicates do not inherit the previous wait's extra tick.
- Updater: reusable registration snapshot prevents collection mutation
  during callbacks.
- Editor-only NUnit assembly, 13 declared test cases; low-resource CLI
  checker. Actual no-emit syntax/semantic diagnostics passed for seven
  coroutine sources and one test source. Tests not executed.

Design choices: next-tick null/phase waits; KeepGoing abandons and disposes
suspended nested work rather than scheduling it in the background; opaque
values suspend when KeepWaiting is set. 256 immediate transitions per
routine per tick, 64 nested frames, 64 pooled entries per scheduler.
The full behavior and actual runtime allocation profile require execution.

## VFX contract batch (after 914418e)

- Timeline: main VFX owns monotonic elapsed time; one authored item per
  distinct enabled timestamp, zero-based progression, bounded catch-up
  of 64 items per scenario/update, final-item execution, stop/reset flags.
  Timeline numeric steps apply their configured signed coefficient once.
- Contact: replace single immediately-completed job with nearest-hit
  Physics.Raycast; exit on miss/switch/disable; proxy keeps exact source
  and interactor ownership, coalesces duplicate interactor contacts, and
  clears state on last exit. Trigger stay throttle retained.
- Values: type-checked graph reads/writes, exclusive live effect binding,
  duplicate-name rejection, refreshed indexes, stable event aliases,
  migration preserving compatible entries, Bool baseline capture,
  per-axis clamps, safe signed integer/finite float arithmetic.
- Dependency: replaced NaughtyAttributes buttons with built-in context
  menus; corrected ExposedProperty string conversion for the installed
  VFX Graph API; supplied missing assembly GUID metadata.
- Package: com.salmeun.vfx 0.1.0, Unity 6000.7 / VFX Graph 17.7.0, MPL-2.0.

Actual checks: VFX runtime 45 sources, editor 1 source, tests 1 source
passed sequential no-emit diagnostics against existing Unity 6000.7.0a5
metadata. An initial CS0266 at VFXCustomScaleBinder.Property was fixed
and rechecked. Package CLI passes for 55 C# sources, five asmdefs and
72 unique GUIDs. Nine VFX NUnit cases added (not executed); the earlier
13 coroutine cases remain unexecuted. No coroutine source was edited in
this batch. No private source or licensed assets copied.

## Authoring and continuous interaction batch (after ab92ad4)

- Shared property schema for cache migration and interaction authoring.
  Migration plans retain all compatible objects/labels/order and append
  new supported graph properties. Missing/type-changed bindings, invalid
  names and event alias collisions block destructive migration. No source
  graph or existing asset was edited.
- Inspector selection refreshes on graph replacement and before adding;
  unsupported properties are excluded; duplicate additions and ambiguous
  scenario keys are refused. Serialized fields commit before actions;
  Undo, dirty tracking and prefab modification recording are explicit.
  Bulk removal requires confirmation.
- Binding identity follows the actual exposed property (event aliases
  remain names); validate wrapper/type/axis and retain graph identity
  until an explicit baseline recapture. Inspector edits invalidate cache.
- Explicit PerSecond mode integrates signed scalar numeric values using
  scaled elapsed time; integer remainder is retained over a contact
  session, and discrete outputs respond to scale/step transitions.
  PerSample remains the serialized zero/default for existing content;
  editor Reset defaults new nozzles to PerSecond.
- Shared trait contact ownership and controller event-host aggregation
  prevent one overlapping proxy from clearing another. Rate samples
  are coalesced by active interactor and target; legacy per-frame samples
  are also coalesced. Existing trigger callback throttle is retained.
- Nine new VFX NUnit cases cover planning, duplicate protection,
  managed-reference editor edits, rate quantization at three frequencies,
  signed scale and multiple event-host contact ownership. They are
  authored, not executed.

CLI scope: VFX runtime 47 sources, editor 2 sources, test 1 source;
source package 58 C# sources / 5 asmdefs / 75 GUIDs. No actual graph
migration, Undo playback, prefab import, physics, or performance
measurement. Existing private template and its metadata are read-only.

## Consumer readiness batch (after 823c0a3)

- Track actual effects started by each controller, reject duplicate
  effect ownership inside that controller, and stop captured effects
  on explicit stop or controller disable (including secondary effects).
  Traits stop through their captured playback controller. External
  playback and other controllers' registries are outside this ownership.
  Explicit restart is required after disable; no automatic replay.
- Timer captures distinct controller-owned scenarios at run start.
  Duplicate array entries cannot exceed the per-scenario 64-step
  catch-up bound, foreign controllers cannot terminate the run, and
  later serialized array changes do not redirect cleanup. Inactive or
  differently bound timers refuse to start.
- Three additional NUnit cases: deterministic timer ownership/catch-up,
  prefab managed-reference round trip including legacy nozzle mode,
  and Undo/Redo typed binding round trip. Authored, not executed.
- Package checker now also requires directory metadata and exact
  editor/test assembly dependency contracts.
- Source-only consumer generator creates a separate bundle from a Git
  commit, a compatible reference project's version and public package
  metadata, and a relative local package dependency. The reference's
  dependency closure is evidence, not a newly resolved lockfile.
  Fingerprint verification rejects modified payloads, path escapes,
  private dependencies, existing destinations and unexpected trees
  without scanning a Library cache.

Actual CLI checks: 7/7 Python consumer preflight tests passed. Scoped
Roslyn diagnostics passed for 47 VFX runtime, 2 editor and 1 test
sources; package check passed for 58 C# sources / 5 asmdefs / 75 GUIDs.
The coroutine assembly was unchanged and was not re-diagnosed in this
batch. Total authored NUnit cases: 34 (not executed).
The consumer contains no configured URP pipeline asset or VFX graph.

## Consumer smoke fixtures (after cf87604)

- Added a test-only, opt-in editor setup action restricted to the
  isolated preflight bundle and its resolved local package. It clones
  installed URP pipeline configuration, imports two local stock loop
  templates and saves a two-effect smoke scene. No generation occurs
  automatically; this action is authored, not executed.
- Added real VisualEffect graph playback ownership, actual nearest-hit
  physics/occlusion, and typed-graph migration/write NUnit cases.
  The typed graph still requires explicitly authored exposed float,
  int, bool and Vector3 properties. Missing prerequisites are
  inconclusive, not successful tests. See docs/consumer-smoke.md.
- Initial static check failed with CS0103 for JsonUtility; the CLI
  reference filter lacked the existing UnityEngine.JSONSerializeModule.
  Added that actual reference and rechecked successfully.
- Actual scoped diagnostics: 47 runtime + 2 editor + 2 test source
  files passed. Package check: 59 C# sources, 5 asmdefs, 76 GUIDs.
  37 NUnit cases are authored, not executed. Production runtime was
  unchanged; no coroutine re-diagnosis or Unity launch.

## Consumer evidence checker (after c141098)

- Added a read-only post-import evidence checker with exact package
  fingerprint, resolved dependency and NUnit identity validation.
  The 37-case denominator is derived from the pinned fixture sources,
  including all five parameterized cases. Missing, skipped,
  inconclusive, duplicate and unexpected tests cannot pass the gate.
- Actual regression checks: 8/8 new Python cases passed. The existing
  c141098 consumer's 144 package files match the source commit.
  Actual evidence report exits 2: missing Unity-generated lockfile
  and NUnit XML. No tests were executed by Unity.
- Keep the existing consumer snapshot. No production C# or package
  payload edits, no new consumer copy, and no redundant C# diagnostics.
  See docs/consumer-results.md for evidence usage. The output is not
  authentication of a run or a replacement for visual/physics proof.

## Next priority

The new revision-pinned consumer is the handoff for actual Unity
validation. The exact setup, typed graph contract and acceptance
gates are in docs/consumer-smoke.md. Import and configure only after
execution is authorized. Record the real lockfile, NUnit XML,
visible lifecycle results and performance evidence. The new smoke
setup/test source does not establish imported assets, GPU behavior
or actual test success. Do not repeatedly regenerate the same source
snapshot or retune existing PerSample data without evidence.

No standalone Unity project or runtime performance evidence exists in
this checkout. The previously reviewed private VR template remains
frozen. No editor, build, full-repository diagnostics or push performed.

Local rollback checkpoints:
F:/Git/_snapshots/VR_VFXProject-20261127-coroutine and
F:/Git/_snapshots/VR_VFXProject-20261127-vfx-contract and
F:/Git/_snapshots/VR_VFXProject-20261127-vfx-authoring-rate and
F:/Git/_snapshots/VR_VFXProject-20261127-consumer-readiness and
F:/Git/_snapshots/VR_VFXProject-20261127-consumer-smoke and
F:/Git/_snapshots/VR_VFXProject-20261127-consumer-evidence
(includes actual current-evidence.json).
