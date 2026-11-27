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

## Next priority

1. VFX timer and timetable: no in-repo Init call for VFXTimeTable,
   elapsed component Seconds wraps at 60, previous-second processing,
   repeated advancement on the same second, skipped final item and
   early return between independent scenarios. Recover an explicit
   per-cue/track contract before changing serialized data.
2. VFXRayCast and collider proxy: immediate completion of a one-ray job,
   repeated enter flags, missing exit on miss/target switch, unguarded
   disposal and unbound start transform. Verify receiver identity and
   lifecycle rather than importing the private project's training domain.
3. Typed VFX property bindings, value container ownership, assembly
   dependency/metadata and Unity package-consumer readiness.

No standalone Unity project or runtime performance evidence exists in
this checkout. The previously reviewed private VR template remains
frozen. No editor, build, full-repository diagnostics or push performed.

Local rollback checkpoint: F:/Git/_snapshots/VR_VFXProject-20261127-coroutine.
