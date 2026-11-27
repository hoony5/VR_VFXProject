# Isolated VFX consumer smoke validation

## Scope and prerequisites

The source-only package is revision-pinned by `prepare_consumer_cli.py`.
The prepared bundle contains its own `project` and
`package/com.salmeun.vfx`, plus `preflight.json`. Verify this snapshot
before the first import. Do not use the pre-import verifier on an
imported project; it deliberately rejects generated caches.

Use Unity 6000.7.0a5 and the manifest's VFX Graph/URP 17.7.0 dependencies.
Resolve packages normally and retain the actual generated lockfile.
The previously observed reference closure is not a resolved lockfile.
Do not copy the private VR template's Library, graphics settings,
DCT/Obi resources, or scenes. Use a graphics-capable editor for the
actual graph and visual gate; headless source diagnostics do not
establish GPU support.

## Explicit smoke setup

After editor execution is authorized, open the bundle's `project` and
wait for its normal import and script compilation. In that consumer only,
invoke **Tools > Salmeun VFX > Prepare isolated smoke scene**.
The action belongs to the editor test assembly. It checks the sibling
preflight receipt and resolved local package location, refuses an
existing fixture folder, and does not run on import or discovery.

It creates the following local test-only assets:

| Asset | Purpose |
| --- | --- |
| `Assets/SalmeunVfxSmoke/SmokeURP.asset` | Clone of installed URP default pipeline; retains its installed renderer dependency |
| `Assets/SalmeunVfxSmoke/Loop.vfx` | Installed Unity Simple Loop template, imported locally |
| `Assets/SalmeunVfxSmoke/Typed.vfx` | Separate local template for typed-property authoring |
| `Assets/SalmeunVfxSmoke/Smoke.unity` | Camera, main/secondary graph instances, controller, model and timer |

These are test fixtures, not original authored fire effects. The stock
Unity graph and renderer files are not committed or distributed with
the package. Pipeline selection is changed only in the isolated
consumer; its current quality override is cleared. On setup failure,
the previous pipeline selections are restored and partial assets are
preserved. Do not rerun over existing assets; use a new bundle.

## Typed graph contract

In the local `Typed.vfx` graph, use the VFX Graph blackboard to author
and expose the four exact properties below. Retain the independent
`Loop.vfx` graph without these bindings. The installed stock loop
template has no exposed properties, so cloning it is not sufficient.

| Property name | Exact type | Test initial value |
| --- | --- | --- |
| Power | Float | 4 |
| Count | Int (signed) | 7 |
| Gate | Bool | false |
| Direction | Vector3 | (2, 3, 4) |

Save and compile the graph. Use the exposed properties in graph inputs
as needed so the runtime graph publishes the expected types. The typed
fixture explicitly checks `GetExposedProperties` before writing.
Do not change existing production graphs or use undocumented graph
serialization edits merely to satisfy this test.

## Automated and manual acceptance gates

The package currently declares 37 NUnit cases: 13 coroutine cases,
21 existing VFX contract cases and 3 new `ConsumerSmoke` cases.
Run the test assemblies in the isolated consumer and retain NUnit XML.
Inconclusive, skipped or missing tests are not passed gates.

| Priority | Gate | Required evidence |
| --- | --- | --- |
| P0 | Package import | Actual resolved lockfile, exact Unity/package versions, no compilation errors |
| P0 | Existing NUnit contracts | 13 coroutine + 21 VFX cases executed and passed |
| P0 | Real graph playback | RealGraphPlaybackRetainsCapturedOwnership passed; two actual graph instances, duplicate rejection, captured stop, explicit restart and teardown |
| P0 | Actual physics query | PhysicsRaySelectsNearestTargetAndExitsAtOcclusion passed; nearest receiver, switch, solid obstruction and exit |
| P0 | Typed graph writes | AuthoredTypedGraphMigratesAndWritesActualProperties passed; graph schema, preserved authored reference, actual float/int/bool/vector writes, incompatible graph refusal |
| P0 | Real PlayMode smoke | Open Smoke.unity, enter Play Mode, observe both effects, stop/restart and disable their controller; record screenshots/logs and any error |
| P1 | Runtime performance baseline | Warm-up excluded; record test duration, device, graphics API, resolution, active effects, frame-time p95/p99 and GC allocation samples |

The three new NUnit tests exercise real Unity graph/physics APIs in
EditMode, but the playback teardown and ray callbacks are invoked
explicitly for deterministic testing. They do not substitute for the
actual PlayMode lifecycle or visible particle output. The visual gate
must observe new emission stopping (already emitted particles may
remain until their lifetime expires). No performance improvement is
claimed before a real measurement. No build is required for these
editor gates; standalone/device validation is separately authorized.
