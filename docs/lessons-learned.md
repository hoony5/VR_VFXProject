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
