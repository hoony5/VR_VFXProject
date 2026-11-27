# Lessons learned

## 2026-11-27 — coroutine state and ownership

- Symptom: a routine can read Current before MoveNext, remain suspended
  indefinitely on null, lose a nested routine, retain a completed token
  in indexed Update, or use an outdated index to stop another entry.
- Cause: shared frame toggle and recursive processing without explicit
  iterator state; removal and token identity were not coordinated.
- Resolution: explicit frame stack with retained pending yields, exclusive
  token-to-entry ownership, deferred cancellation and one compaction pass,
  deterministic iterator disposal, bounded immediate work and reuse.
  Use a monotonic wait clock and reset predicate reuse state.
- Actual verification: no-emit semantic diagnostics pass for seven
  runtime/demo source files and the new NUnit source. Thirteen test cases
  are defined, not executed; no allocation or runtime performance claim.
- Caution: custom scheduler ticks are not Unity's exact phase waits.
  KeepGoing is explicitly nonblocking abandonment of suspended nested work,
  not parallel scheduling. Preserve the default sequential nested contract.
- Prevention: regress iterator order, nested wait, task/pause, cancellation,
  reentry, token identity, immediate-work bound and reused wait state.
  Avoid repeated expensive Unity validation while the host is busy.
- Rollback: the original commit and local snapshot are retained.

## 2026-11-27 — VFX timeline, contacts, property bindings

- Symptoms: clock never started in the ordinary play path and used
  TimeSpan.Seconds; timetable was not initialized; same-second frames
  repeatedly advanced or skipped the last step. Single-ray flags lost
  receiver identity; miss did not dispatch exit. Vector multi-axis
  limits only applied if every selected axis crossed its bound;
  Bool start values were not captured, mutable event keys drifted and
  migrated arrays could retain an obsolete index.
- Cause: independent timing flags, per-frame scenario mutation, one
  shared interactor field, implicit type/name assumptions and missing
  index/target ownership. Existing Unity 6.7 VFX API also rejects the
  implicit ExposedProperty-to-string conversion.
- Resolution: authoritative main clock and one-shot authored steps,
  per-contact identity and last-contact teardown, typed property index
  and single-effect ownership, independent bounded arithmetic, Bool
  snapshot, stable event aliases, migration preserving compatible
  entries, explicit string conversion. Replace unnecessary inspector
  package dependency with ContextMenu. Preserve old serialized numeric
  limits; newly constructed values use full finite ranges.
- Actual verification: initial no-emit diagnostics failed on CS0266
  in VFXCustomScaleBinder; corrected and reran successfully. Final
  45 runtime + 1 editor + 1 test source diagnostics pass. Source package
  check passes 55 sources / 5 asmdefs / 72 GUIDs. Nine new NUnit cases
  are authored, not executed. No runtime allocation/performance claim.
- Adaptation: each timestamp represents a discrete step, not a
  continuous per-frame rate; duplicate enabled times coalesce; catch-up
  is bounded per scenario. Ray stay remains per-frame and trigger stay
  retains its old throttle; revisit continuous damage separately.
- Prevention: check elapsed total seconds and crossed thresholds,
  preserve hit identity through enter/stay/exit, validate actual graph
  property types before mutating cache, reject ambiguous keys and
  cross-effect ownership, preserve GUID metadata and test package
  contracts without running costly full Unity verification.
- Rollback: F:/Git/_snapshots/VR_VFXProject-20261127-vfx-contract.
