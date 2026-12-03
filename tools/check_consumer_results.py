"""Read-only post-import evidence checks. Never starts Unity or tests."""
import argparse
import json
import os
from pathlib import Path, PurePosixPath
import re
import xml.etree.ElementTree as ET

from prepare_consumer_cli import (
    DIRECT_DEPENDENCIES, PACKAGE_DIR, PACKAGE_NAME, archive_package,
    canonical_json, fingerprint, load_bytes, require,
)

FIXTURES = {
    "Tests/Editor/CustomCoroutineTests.cs": "Salmeun.Coroutine.Tests.CustomCoroutineTests",
    "Tests/VFXEditor/VFXContractTests.cs": "Salmeun.VFX.Tests.VFXContractTests",
    "Tests/VFXEditor/VFXConsumerSmokeTests.cs": "Salmeun.VFX.Tests.VFXConsumerSmokeTests",
}

TEST_DECLARATION = re.compile(
    r"(?m)^((?:[ \t]*\[(?:Test|TestCase\([^\r\n()]*\))\][ \t]*\r?\n)+)"
    r"[ \t]*public void (\w+)\(")


def expected_cases(payload):
    """Deliberately limited to the current NUnit fixture conventions.

    Fail on new test sources/unsupported attributes instead of silently
    reducing the denominator. Read the pinned revision, not HEAD.
    """
    require(set(FIXTURES) == {p for p in payload if p.startswith("Tests/") and p.endswith(".cs")},
            "Update fixture catalog for new test source files")
    cases = set()
    for path, fixture in FIXTURES.items():
        source = payload[path].decode("utf-8-sig")
        namespace, _, name = fixture.rpartition(".")
        require(re.search(r"\bnamespace\s+" + re.escape(namespace) + r"\b", source) and
                re.search(r"\bclass\s+" + name + r"\b", source), "Fixture identity changed: " + path)
        annotations = re.findall(r"(?m)^\s*\[(?:Test\b|TestCase\b|UnityTest\b|TestCaseSource\b)[^\r\n]*", source)
        matched = 0
        for attrs, method in TEST_DECLARATION.findall(source):
            for arg in re.findall(r"\[Test(?:Case\(([^()]*)\))?\]", attrs):
                matched += 1
                require(not arg or re.fullmatch(r"(?:true|false|-?\d+)", arg),
                        "Unsupported test parameter in " + path + ": " + arg)
                case = fixture + "." + method + ("(" + arg + ")" if arg else "")
                require(case not in cases, "Duplicate declared case: " + case)
                cases.add(case)
        require(matched == len(annotations) and matched > 0, "Unsupported test declaration: " + path)
    return cases


def package_identity(bundle, receipt, payload):
    root = bundle / PACKAGE_DIR
    expected = {PACKAGE_DIR + "/" + name: fingerprint(data) for name, data in payload.items()}
    recorded = {k: v for k, v in receipt["files"].items() if k.startswith(PACKAGE_DIR + "/")}
    require(recorded == expected, "Receipt package fingerprints differ from Git revision")
    require(root.is_dir() and not root.is_symlink() and not root.is_junction(), "Missing or linked package")
    # Permit only metadata Unity may create for the root documentation or
    # package manifest. Source-tree metadata must remain exactly pinned.
    generated_meta = {name + ".meta" for name in payload
                      if "/" not in name and not name.endswith(".meta")}
    directories = {p.as_posix() for name in payload for p in PurePosixPath(name).parents
                   if p != PurePosixPath(".")}
    generated_meta |= {name + ".meta" for name in directories if name + ".meta" not in payload}
    generated_meta |= {name + ".meta" for name in payload if name.startswith("docs/")}
    found = set()
    for folder, children, files in os.walk(root, followlinks=False):
        for name in children:
            path = Path(folder) / name
            require(not path.is_symlink() and not path.is_junction() and
                    path.relative_to(root).as_posix() in directories, "Unexpected package directory: " + str(path))
        for name in files:
            path = Path(folder) / name
            rel = path.relative_to(root).as_posix()
            require(not path.is_symlink() and path.is_file(), "Linked or nonregular package file: " + rel)
            if rel in payload:
                require(path.read_bytes() == payload[rel], "Changed package file: " + rel)
                found.add(rel)
            else:
                require(rel in generated_meta, "Unexpected package file: " + rel)
    require(found == set(payload), "Missing package files: " + ", ".join(sorted(set(payload) - found)))
    return {"files": len(found)}


def resolved_dependencies(bundle, receipt, payload):
    project = bundle / "project"
    version = (project / "ProjectSettings/ProjectVersion.txt").read_text(encoding="utf-8-sig")
    match = re.search(r"^m_EditorVersion: (\S+)", version, re.M)
    require(match and match[1] == receipt["reference"]["editorVersion"], "Unity editor version mismatch")
    manifest = load_bytes((project / "Packages/manifest.json").read_bytes())
    observed = receipt["reference"]["observedClosure"]
    roots = {name: observed[name]["version"] for name in DIRECT_DEPENDENCIES}
    roots[PACKAGE_NAME] = "file:../../" + PACKAGE_DIR
    require(manifest["dependencies"] == roots and manifest.get("testables") == [PACKAGE_NAME],
            "Consumer manifest or testables changed")
    lock_path = project / "Packages/packages-lock.json"
    if not lock_path.is_file():
        raise FileNotFoundError("Unity-generated Packages/packages-lock.json is missing")
    raw = lock_path.read_bytes()
    resolved = load_bytes(raw)["dependencies"]
    for name, wanted in observed.items():
        actual = resolved.get(name)
        require(actual and all(actual.get(key) == wanted[key] for key in ("version", "source", "dependencies")),
                "Resolved dependency differs from observed reference: " + name)
    local = resolved.get(PACKAGE_NAME, {})
    require(local.get("source") == "local" and local.get("depth") == 0 and
            local.get("version") == roots[PACKAGE_NAME] and
            local.get("dependencies") == load_bytes(payload["package.json"])["dependencies"],
            "Resolved local package contract differs")
    extras = sorted(set(resolved) - set(observed) - {PACKAGE_NAME})
    for name in extras:
        require(resolved[name].get("source") in ("builtin", "registry"), "Unexpected private dependency: " + name)
    return {"observed": len(observed), "extraPublicDependencies": extras, "lock": fingerprint(raw)}


def nunit_results(path, expected):
    require(bool(expected), "Expected NUnit case set must not be empty")
    if not path.is_file():
        raise FileNotFoundError("NUnit XML is missing: " + str(path))
    require(path.stat().st_size <= 8 * 1024 * 1024, "NUnit report exceeds 8 MiB")
    raw = path.read_bytes()
    # Reject DTD/entity declarations even for UTF-16 XML.
    require(not re.search(rb"<!\s*(?:DOCTYPE|ENTITY)\b", raw.replace(b"\x00", b""), re.I),
            "DTD or entity declarations are forbidden")
    root = ET.fromstring(raw)
    require(root.tag == "test-run", "Expected NUnit 3 test-run XML")
    parents = {child: parent for parent in root.iter() for child in parent}
    suites = list(root.iter("test-suite"))
    require(suites and len(list(root.iter("test-run"))) == 1,
            "Expected a single NUnit run with test suites")
    require(all(parents[suite].tag in ("test-run", "test-suite") for suite in suites),
            "Invalid NUnit suite hierarchy")
    cases = {}
    for node in root.iter("test-case"):
        require(parents[node].tag == "test-suite", "NUnit case outside a test suite")
        name = node.get("fullname", "")
        name = re.sub(r"\((True|False)\)$", lambda m: "(" + m[1].lower() + ")", name)
        require(name and name not in cases, "Missing or duplicate NUnit case identity: " + name)
        cases[name] = node.get("result", "Unknown")
    missing = sorted(expected - cases.keys())
    unexpected = sorted(cases.keys() - expected)
    nonpassed = {name: cases[name] for name in sorted(expected & cases.keys()) if cases[name] != "Passed"}
    counts = {"total": len(cases), "passed": sum(result == "Passed" for result in cases.values()),
              "failed": sum(result == "Failed" for result in cases.values()),
              "inconclusive": sum(result == "Inconclusive" for result in cases.values()),
              "skipped": sum(result == "Skipped" for result in cases.values())}
    summary_ok = all(root.get(key) == str(value) for key, value in counts.items())
    if "testcasecount" in root.attrib:
        summary_ok = summary_ok and root.get("testcasecount") == str(counts["total"])
    suite_results_ok = all(s.get("result") == "Passed" for s in suites)
    passed = (not missing and not unexpected and not nonpassed and summary_ok and
              root.get("result") == "Passed" and suite_results_ok)
    return {"status": "passed" if passed else "failed", "expected": len(expected), **counts,
            "missing": missing, "unexpected": unexpected, "nonpassed": nonpassed,
            "summaryMatches": summary_ok, "suiteResultsMatch": suite_results_ok,
            "runResult": root.get("result"), "xml": fingerprint(raw)}


def gate(action):
    try:
        return {"status": "passed", **action()}
    except FileNotFoundError as error:
        return {"status": "blocked", "reason": str(error)}
    except (ValueError, AssertionError, KeyError, TypeError, OSError, ET.ParseError) as error:
        return {"status": "failed", "reason": str(error)}


def evaluate(bundle):
    receipt = load_bytes((bundle / "preflight.json").read_bytes())
    commit, payload = archive_package(receipt["sourceCommit"])
    require(receipt["sourceCommit"] == commit and receipt["package"] == PACKAGE_NAME and
            receipt["version"] == load_bytes(payload["package.json"])["version"], "Invalid revision receipt")
    cases = expected_cases(payload)
    identity = gate(lambda: package_identity(bundle, receipt, payload))
    gates = {"packageIdentity": identity}
    if identity["status"] == "passed":
        gates["resolvedDependencies"] = gate(lambda: resolved_dependencies(bundle, receipt, payload))
        gates["nunitReport"] = gate(lambda: nunit_results(bundle / "results/EditMode.xml", cases))
    else:
        for name in ("resolvedDependencies", "nunitReport"):
            gates[name] = {"status": "blocked", "reason": "Package identity not verified"}
    return {
        "sourceCommit": commit, "bundle": bundle.as_posix(), "expectedNUnitCases": len(cases),
        "automatedEvidence": gates,
        "manualGates": ["Actual editor import/compilation log and execution provenance",
                        "Visible PlayMode smoke and lifecycle", "Runtime performance baseline"],
        "scope": "Evidence content validation only; no Unity execution or complete runtime acceptance",
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--bundle", required=True, type=Path)
    parser.add_argument("--report", type=Path, help="Optional new JSON output; never overwrites")
    args = parser.parse_args()
    report = evaluate(args.bundle.resolve(strict=True))
    if args.report:
        with args.report.open("xb") as stream:
            stream.write(canonical_json(report))
    print(json.dumps(report, indent=2, ensure_ascii=True))
    states = {row["status"] for row in report["automatedEvidence"].values()}
    return 1 if "failed" in states else 2 if "blocked" in states else 0


if __name__ == "__main__":
    raise SystemExit(main())
