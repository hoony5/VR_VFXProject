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

## Next priority

1. Inspect editor authoring/migration UX and serialized data round-trip,
   especially unsupported property types, undo/dirty tracking, duplicate
   interaction entries and graph changes. Do not assume current editor
   buttons prove migration compatibility.
2. Separate continuous rates from discrete interaction events. Review
   ray/trigger timing and fire traits (frame-rate dependence, configured
   thresholds, event deduplication, aggregation across distinct event
   hosts). Do not import private training-specific rules.
3. Verify the local UPM package in an isolated consumer once Unity
   execution is authorized, then run authored NUnit and real VFX tests.
   The current source checks cannot establish visual, physics, runtime
   allocation or CPU/GPU parity.

No standalone Unity project or runtime performance evidence exists in
this checkout. The previously reviewed private VR template remains
frozen. No editor, build, full-repository diagnostics or push performed.

Local rollback checkpoints:
F:/Git/_snapshots/VR_VFXProject-20261127-coroutine and
F:/Git/_snapshots/VR_VFXProject-20261127-vfx-contract.
