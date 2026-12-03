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

## 2026-11-27 — non-destructive authoring and rate/contact ownership

- Symptoms: graph migration discarded removed/type-changed bindings;
  inspector actions used stale serialized selections and reference
  equality for duplicate detection; ray and trigger rates differed by
  sampling frequency; one proxy/host could clear another's hit state.
- Cause: graph enumeration was used as a replacement array without a
  preservation plan, display labels were used as binding keys, and
  independent contact receivers owned shared target state.
- Resolution: shared schema and non-mutating migration plan; explicit
  refusal of destructive schema changes; graph-aware inspector choices,
  Undo/dirty/prefab recording; canonical identity and target graph
  guard. Preserve legacy PerSample and add opt-in PerSecond. Integrate
  integer fractions, keep numeric and discrete output paths separate,
  and aggregate trait contacts and controller event hosts.
- Actual verification: scoped sequential no-emit Roslyn diagnostics
  and Python package source contract check. Nine additional NUnit cases
  are authored but not executed; no live editor/serialization/visual or
  physics test was run.
- Caution: the continuous path uses scaled frame time, not fixed-step
  contact duration, and discrete threshold integration; do not claim
  perfect nonlinear frame-rate invariance. Old authored lists are not
  automatically deduplicated or retuned. New nozzles default to rate
  mode through editor Reset; old serialized data keeps PerSample.
- Prevention: treat graph schema migration as a non-destructive
  transaction, record the true target identity, coalesce contacts at the
  shared target, and reserve execution/performance conclusions for
  actual isolated consumer tests.
- Rollback: F:/Git/_snapshots/VR_VFXProject-20261127-vfx-authoring-rate.

## 2026-11-27 — captured playback/run ownership and consumer preflight

- Symptoms: stopping a trait used its current mutable effect/controller
  references rather than its started playback; controller disable
  stopped only the main effect. Duplicate scenario registrations could
  multiply the catch-up allowance. Editing the scenario array during
  playback redirected both advancement and stop cleanup.
- Cause: mutable authoring configuration substituted for runtime
  ownership; the previous run did not retain its scenario set.
- Resolution: controller-local captured playback registry, trait owner
  reference, captured timer and unique owned scenario snapshot.
  Disabled or foreign timers cannot start/end another run. Preserve
  explicit restart and no automatic graph baseline rewind.
- Consumer readiness: copy only committed package paths, validate
  complete source metadata and assembly declarations, pin compatible
  observed reference versions, prepare a separate project and record
  exact hashes. Reject changed files, private dependencies and
  unexpected directories; never overwrite or copy Library.
- Actual verification: 7/7 standard-library Python preflight cases and
  50 scoped C# source diagnostics passed; 58 package sources, five
  assembly definitions and 75 unique GUIDs checked. Three new NUnit
  tests authored but not executed.
- Caution: a prepared consumer is not an imported project or resolved
  package graph; playback ownership is controller-local, and the
  prefab/Undo and actual rendering behavior require execution. Do not
  fabricate Unity-generated settings or claim runtime parity.
- Prevention: capture execution identity separately from editor fields,
  bound work per distinct scenario, stage a revision-pinned source-only
  consumer and reserve expensive verification for its runtime gate.
- Rollback: F:/Git/_snapshots/VR_VFXProject-20261127-consumer-readiness.

## 2026-11-27 — actual graph smoke fixture and reference coverage

- Gap: source-only checks and direct proxy callbacks cannot prove graph
  import, actual physics queries, typed graph writes or rendered
  lifecycle behavior.
- Resolution: prepare an explicit editor action and three real-API
  integration tests in the existing editor test assembly. The action
  is limited to the isolated prepared consumer; no automatic asset
  creation or private asset copying. Use installed Unity templates at
  execution time and a separately authored typed graph.
- Verification failure: CS0103 for JsonUtility in the no-emit check.
  Cause: the scoped metadata filter omitted the installed
  UnityEngine.JSONSerializeModule, present in the reference csproj.
  Resolution: add that required reference. Actual final VFX diagnostic
  result is 51/51 sources; package check 59 sources, 5 asmdefs and
  76 unique GUIDs. No NUnit or editor action executed.
- Limit: stock loop has no exposed typed properties; the authored
  graph contract must be completed and validated in the consumer.
  Explicit callback invocations in EditMode are not actual PlayMode
  lifecycle evidence. Inconclusive results must remain blocked gates.
- Prevention: keep editor setup explicit and isolated, record real
  resolved dependencies and test XML, preserve generated assets on
  failure, and distinguish source validation from rendering and
  performance measurements.
- Rollback: F:/Git/_snapshots/VR_VFXProject-20261127-consumer-smoke.

## 2026-11-27 — runtime evidence acceptance boundary

- Gap: a prepared package and a reported test count do not establish
  that the actual package resolved or every authored case executed.
  Partial, skipped or unrelated test results can have misleading counts.
- Resolution: evaluate exact committed package bytes, actual resolved
  dependency data, and NUnit full case identities derived from the
  pinned test sources; reject inconsistent summary counts and
  unsupported test conventions. Keep synthetic parser fixtures
  separate from Unity evidence.
- Actual verification: 8/8 Python checker regressions passed. Existing
  consumer package identity 144/144 passed; resolved dependencies
  and NUnit XML remain blocked (exit 2). No Unity execution or
  runtime/performance claim.
- Prevention: preserve the actual revision receipt and execution logs,
  reject missing evidence, and use the real consumer for the remaining
  runtime gates rather than repeatedly preparing more snapshots.
- Rollback/evidence: F:/Git/_snapshots/VR_VFXProject-20261127-consumer-evidence.

## 2026-12-03 R23 ? leaf PASS did not imply enclosing suite PASS

- Root cause: the earlier checker rejected failed suites only and accepted an empty expected set, orphan cases, and a contradictory testcasecount.
- Correction: require a nonempty pinned denominator, a single run, suite-owned case nodes, canonical root count when supplied, and Passed results on every suite as well as every expected case. Never infer actual execution from XML structure alone.
- Verification: seven failing synthetic subcases reproduced; 18/18 checker and preflight regression tests passed after correction. Actual Unity execution and visible effects remain separate gates.
