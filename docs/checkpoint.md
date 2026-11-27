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

## Next priority

1. Isolated consumer import of com.salmeun.vfx, managed-reference
   serialization/Undo round-trip, NUnit and actual VFX/physics tests
   after execution is authorized. No further blind refactoring is a
   substitute for this gate.
2. Inspect remaining runtime behavior against concrete consumer data:
   lifecycle restart, scenario baseline/seek, visual output and actual
   allocations. The rate integration is discrete around scale
   thresholds; tune existing PerSample content explicitly, not by
   silently replacing it. Do not import private training rules or assets.

No standalone Unity project or runtime performance evidence exists in
this checkout. The previously reviewed private VR template remains
frozen. No editor, build, full-repository diagnostics or push performed.

Local rollback checkpoints:
F:/Git/_snapshots/VR_VFXProject-20261127-coroutine and
F:/Git/_snapshots/VR_VFXProject-20261127-vfx-contract and
F:/Git/_snapshots/VR_VFXProject-20261127-vfx-authoring-rate.
