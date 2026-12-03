# Consumer evidence acceptance

Use the existing isolated consumer snapshot from `c141098`.
The evidence checker does not launch Unity, run tests, write Unity
settings or traverse the consumer Library. It does not regenerate the
package snapshot. Preserve the original preflight receipt.

After authorized Unity execution, retain the actual
`project/Packages/packages-lock.json` and place the unedited NUnit 3
EditMode XML from the two package test assemblies at
`results/EditMode.xml` in the bundle. Run the complete package test
selection rather than an unrelated or partial test run.

```powershell
python -B tools/check_consumer_results.py --bundle "F:/Git/_qa/VR_VFXProject-consumer-20261127-c141098"
python -B -m unittest discover -s tools -p 'test_check_consumer_results.py' -q
```

An optional `--report` writes a new JSON report without overwriting
an existing file. Exit 0 means automated evidence content accepted,
1 means rejected evidence, and 2 means missing evidence. An invalid
receipt or unsupported fixture convention also stops with an error.

The checker independently reads the source commit and verifies every
package payload byte and recorded fingerprint. Unexpected code and
changed source files are rejected. Only Unity-generated metadata for
previously untracked root/documentation entries is tolerated. The
consumer's Unity version, manifest, testables, actual resolved local
package and observed dependency closure must match. Additional public
dependencies are reported; unexpected private ones are rejected.
This is intentionally a strict version gate, not proof that a different
dependency resolution could not work.

The NUnit denominator is derived from the three fixture sources at
the pinned revision, with the current supported Test/TestCase
declaration conventions (plain tests and bool/int parameter cases).
For c141098 this is 13 coroutine, 21 VFX contract and 3 consumer smoke
cases. Unknown fixture conventions must extend the catalog rather
than silently drop tests. Require exact case identities and report
counts, no missing/duplicate/unexpected cases, and no failed/skipped/
inconclusive results. Matching counts alone cannot establish coverage.
The synthetic Python fixtures verify parser behavior; they are not
Unity-generated evidence.

The checker validates evidence content, not who generated the XML
or whether the exact revision was loaded during execution. A passed
report does not establish complete runtime acceptance. Actual editor
import/compilation and test execution provenance, visible PlayMode
behavior and runtime performance measurements remain separate
manual gates in docs/consumer-smoke.md.

## Observed result on 2026-11-27

- Package identity: 144/144 files match c141098.
- Dependency evidence: blocked; no Unity-generated lockfile.
- NUnit evidence: blocked; no EditMode.xml.
- New checker regressions: 8/8 Python tests passed.
- Runtime: not executed. No consumer changes, no editor or build.

## 2026-12-03 R23 ? strict NUnit evidence hierarchy

The automated checker now rejects an empty expected case set, cases not directly contained in a test suite, malformed suite hierarchy, multiple test-run roots, inconsistent optional testcasecount and any suite result other than Passed. A passing leaf list and top-level summary cannot conceal a skipped, inconclusive, warning, unknown or missing suite result. The existing pinned source/lockfile/exact-case checks are unchanged.

Synthetic regression: 18/18 Python tool tests passed (11 checker and 7 preflight). The source package audit passed for 59 C# sources, five assembly definitions and 76 GUIDs. Seven failing subcases were reproduced before the correction. This is evidence-parser and source-only verification, not a Unity editor import, NUnit execution, GPU/PlayMode or performance result.
