"""Synthetic evidence fixtures only. These are not Unity execution results."""
import tempfile
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

from check_consumer_results import expected_cases, gate, nunit_results, package_identity, resolved_dependencies
from prepare_consumer_cli import (
    DIRECT_DEPENDENCIES, PACKAGE_DIR, PACKAGE_NAME, archive_package,
    canonical_json, expected_tree, stage_consumer,
)


class ConsumerEvidenceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.commit, cls.payload = archive_package("c141098")
        cls.expected = expected_cases(cls.payload)

    def setUp(self):
        temp = tempfile.TemporaryDirectory(prefix="salmeun-evidence-test-")
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        self.xml = self.root / "synthetic.xml"

    def write_xml(self, cases=None, run_result="Passed", **overrides):
        if cases is None:
            cases = [(name, "Passed") for name in sorted(self.expected)]
        counts = {"total": len(cases), "passed": sum(r == "Passed" for _, r in cases),
                  "failed": sum(r == "Failed" for _, r in cases),
                  "inconclusive": sum(r == "Inconclusive" for _, r in cases),
                  "skipped": sum(r == "Skipped" for _, r in cases)}
        counts.update(overrides)
        root = ET.Element("test-run", result=run_result, **{k: str(v) for k, v in counts.items()})
        suite = ET.SubElement(root, "test-suite", result=run_result)
        for name, result in cases:
            ET.SubElement(suite, "test-case", fullname=name, result=result)
        ET.ElementTree(root).write(self.xml, encoding="utf-8", xml_declaration=True)

    def make_bundle(self):
        reference = self.root / "reference"
        (reference / "ProjectSettings").mkdir(parents=True)
        (reference / "Packages").mkdir()
        (reference / "ProjectSettings/ProjectVersion.txt").write_text(
            "m_EditorVersion: 6000.7.0a5\n", encoding="utf-8")
        versions = {name: "1.0.0" for name in DIRECT_DEPENDENCIES}
        versions.update({"com.unity.visualeffectgraph": "17.7.0",
                         "com.unity.render-pipelines.universal": "17.7.0",
                         "com.unity.test-framework": "1.8.0",
                         "com.unity.ext.nunit": "2.1.1"})
        lock = {name: {"version": version, "source": "builtin", "dependencies": {}}
                for name, version in versions.items()}
        (reference / "Packages/manifest.json").write_bytes(canonical_json({"dependencies": versions}))
        (reference / "Packages/packages-lock.json").write_bytes(canonical_json({"dependencies": lock}))
        expected, receipt = expected_tree(self.commit, self.payload, reference)
        bundle = self.root / "consumer"
        stage_consumer(bundle, expected)
        lock[PACKAGE_NAME] = {"source": "local", "depth": 0, "version": "file:../../" + PACKAGE_DIR,
                              "dependencies": {"com.unity.visualeffectgraph": "17.7.0"}}
        return bundle, receipt, lock

    def test_pinned_catalog_includes_every_parameter_case(self):
        self.assertEqual(len(self.expected), 37)
        self.assertEqual(sum(name.startswith("Salmeun.Coroutine.") for name in self.expected), 13)
        self.assertEqual(sum(".VFXContractTests." in name for name in self.expected), 21)
        self.assertEqual(sum(".VFXConsumerSmokeTests." in name for name in self.expected), 3)
        self.assertTrue(any(name.endswith("(false)") for name in self.expected))
        self.assertTrue(any(name.endswith("(120)") for name in self.expected))
        altered = dict(self.payload, **{"Tests/Unexpected.cs": b"[Test] public void Extra() {}"})
        with self.assertRaisesRegex(ValueError, "Update fixture catalog"):
            expected_cases(altered)

    def test_exact_nunit_identity_and_boolean_spelling(self):
        cases = [(name.replace("(false)", "(False)").replace("(true)", "(True)"), "Passed")
                 for name in sorted(self.expected)]
        self.write_xml(cases)
        result = nunit_results(self.xml, self.expected)
        self.assertEqual(result["status"], "passed")
        self.assertEqual(result["passed"], 37)

    def test_equal_total_cannot_hide_missing_and_unexpected_case(self):
        cases = [(name, "Passed") for name in sorted(self.expected)]
        missing = cases[0][0]
        cases[0] = ("Unrelated.OtherTest", "Passed")
        self.write_xml(cases)
        result = nunit_results(self.xml, self.expected)
        self.assertEqual(result["status"], "failed")
        self.assertEqual(result["missing"], [missing])
        self.assertEqual(result["unexpected"], ["Unrelated.OtherTest"])

    def test_failure_skip_and_inconclusive_are_not_passes(self):
        for state in ("Failed", "Skipped", "Inconclusive"):
            with self.subTest(state=state):
                cases = [(name, "Passed") for name in sorted(self.expected)]
                name = cases[0][0]
                cases[0] = (name, state)
                self.write_xml(cases, run_result=state)
                result = nunit_results(self.xml, self.expected)
                self.assertEqual(result["status"], "failed")
                self.assertEqual(result["nonpassed"], {name: state})

    def test_duplicate_and_summary_mismatch_fail_closed(self):
        cases = [(name, "Passed") for name in sorted(self.expected)]
        cases[-1] = cases[0]
        self.write_xml(cases)
        self.assertEqual(gate(lambda: nunit_results(self.xml, self.expected))["status"], "failed")
        self.write_xml(passed=38)
        self.assertFalse(nunit_results(self.xml, self.expected)["summaryMatches"])
        self.write_xml(run_result="Failed")
        self.assertEqual(nunit_results(self.xml, self.expected)["status"], "failed")

    def test_nonpassing_or_missing_suite_result_cannot_be_hidden_by_passed_cases(self):
        for state in ("Skipped", "Inconclusive", "Warning", "Unknown", None):
            with self.subTest(state=state):
                self.write_xml()
                tree = ET.parse(self.xml)
                suite = tree.getroot().find("test-suite")
                if state is None:
                    suite.attrib.pop("result")
                else:
                    suite.set("result", state)
                tree.write(self.xml, encoding="utf-8")
                self.assertEqual(gate(lambda: nunit_results(self.xml, self.expected))["status"], "failed")

    def test_cases_must_belong_to_suite_and_declared_count_must_match(self):
        self.write_xml()
        tree = ET.parse(self.xml)
        root = tree.getroot()
        suite = root.find("test-suite")
        node = suite[0]
        suite.remove(node)
        root.append(node)
        tree.write(self.xml, encoding="utf-8")
        self.assertEqual(gate(lambda: nunit_results(self.xml, self.expected))["status"], "failed")
        self.write_xml(testcasecount=len(self.expected) + 1)
        self.assertEqual(gate(lambda: nunit_results(self.xml, self.expected))["status"], "failed")

    def test_empty_expected_set_never_becomes_success(self):
        self.write_xml([])
        self.assertEqual(gate(lambda: nunit_results(self.xml, set()))["status"], "failed")

    def test_missing_and_unsafe_xml_are_distinct(self):
        self.assertEqual(gate(lambda: nunit_results(self.xml, self.expected))["status"], "blocked")
        self.xml.write_bytes(b'<!DOCTYPE test-run [<!ENTITY a "data">]><test-run>&a;</test-run>')
        self.assertEqual(gate(lambda: nunit_results(self.xml, self.expected))["status"], "failed")
        self.xml.write_bytes(b"<test-run>")
        self.assertEqual(gate(lambda: nunit_results(self.xml, self.expected))["status"], "failed")

    def test_package_identity_refuses_changed_or_untracked_code(self):
        bundle, receipt, _ = self.make_bundle()
        self.assertEqual(package_identity(bundle, receipt, self.payload)["files"], len(self.payload))
        extra = bundle / PACKAGE_DIR / "Unexpected.cs"
        extra.write_text("class Unexpected {}", encoding="utf-8")
        self.assertEqual(gate(lambda: package_identity(bundle, receipt, self.payload))["status"], "failed")
        extra.unlink()
        (bundle / PACKAGE_DIR / "README.md").write_bytes(b"changed")
        self.assertEqual(gate(lambda: package_identity(bundle, receipt, self.payload))["status"], "failed")

    def test_resolved_lock_must_match_version_and_local_identity(self):
        bundle, receipt, lock = self.make_bundle()
        verify = lambda: resolved_dependencies(bundle, receipt, self.payload)
        self.assertEqual(gate(verify)["status"], "blocked")
        path = bundle / "project/Packages/packages-lock.json"
        path.write_bytes(canonical_json({"dependencies": lock}))
        self.assertEqual(gate(verify)["status"], "passed")
        lock["com.unity.visualeffectgraph"]["version"] = "17.6.0"
        path.write_bytes(canonical_json({"dependencies": lock}))
        self.assertEqual(gate(verify)["status"], "failed")
        lock["com.unity.visualeffectgraph"]["version"] = "17.7.0"
        lock[PACKAGE_NAME]["version"] = "file:elsewhere"
        path.write_bytes(canonical_json({"dependencies": lock}))
        self.assertEqual(gate(verify)["status"], "failed")


if __name__ == "__main__":
    unittest.main()
