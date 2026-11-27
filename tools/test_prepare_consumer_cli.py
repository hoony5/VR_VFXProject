"""Fast standard-library regression tests; no Unity or subprocess builds."""
import io
import json
from pathlib import Path
import tempfile
import unittest
import zipfile

from prepare_consumer_cli import (
    DIRECT_DEPENDENCIES, PACKAGE_DIR, PACKAGE_NAME, archive_package, canonical_json,
    expected_tree, load_bytes, read_archive, stage_consumer, verify_tree,
)


class ConsumerPreflightTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.commit, cls.payload = archive_package("HEAD")

    def setUp(self):
        self.temporary = tempfile.TemporaryDirectory(prefix="salmeun-consumer-test-")
        self.addCleanup(self.temporary.cleanup)
        self.root = Path(self.temporary.name)
        self.reference = self.root / "reference"
        (self.reference / "ProjectSettings").mkdir(parents=True)
        (self.reference / "Packages").mkdir()
        (self.reference / "ProjectSettings/ProjectVersion.txt").write_text(
            "m_EditorVersion: 6000.7.0a5\n", encoding="utf-8")
        versions = {name: "1.0.0" for name in DIRECT_DEPENDENCIES}
        versions["com.unity.visualeffectgraph"] = "17.7.0"
        versions["com.unity.render-pipelines.universal"] = "17.7.0"
        versions["com.unity.test-framework"] = "1.8.0"
        versions["com.unity.ext.nunit"] = "2.1.1"
        self.manifest = {"dependencies": versions}
        self.lock = {"dependencies": {
            name: {"version": version, "source": "builtin", "dependencies": {}}
            for name, version in versions.items()
        }}
        self.write_reference()
        self.destination = self.root / "consumer"
        self.expected, self.receipt = expected_tree(self.commit, self.payload, self.reference)

    def write_reference(self):
        (self.reference / "Packages/manifest.json").write_bytes(canonical_json(self.manifest))
        (self.reference / "Packages/packages-lock.json").write_bytes(canonical_json(self.lock))

    def test_committed_payload_is_isolated_and_verifiable(self):
        counts = stage_consumer(self.destination, self.expected)
        self.assertEqual(counts, verify_tree(self.destination, self.expected))
        self.assertEqual(counts["assemblies"], 5)
        manifest = load_bytes((self.destination / "project/Packages/manifest.json").read_bytes())
        self.assertEqual(manifest["testables"], [PACKAGE_NAME])
        local_path = manifest["dependencies"][PACKAGE_NAME][5:]
        self.assertEqual((self.destination / "project/Packages" / local_path).resolve(),
                         (self.destination / PACKAGE_DIR).resolve())
        self.assertFalse((self.destination / "project/Packages/packages-lock.json").exists())
        self.assertFalse((self.destination / "project/Library").exists())
        self.assertEqual(self.receipt["sourceCommit"], self.commit)
        guide = self.destination / PACKAGE_DIR / "docs/consumer-smoke.md"
        self.assertEqual(guide.is_file(), "docs/consumer-smoke.md" in self.payload)
        if guide.is_file():
            self.assertEqual(guide.read_bytes(), self.payload["docs/consumer-smoke.md"])

    def test_existing_destination_is_never_overwritten(self):
        self.destination.mkdir()
        original = self.destination / "original.txt"
        original.write_bytes(b"preserve")
        with self.assertRaisesRegex(ValueError, "Destination exists"):
            stage_consumer(self.destination, self.expected)
        self.assertEqual(original.read_bytes(), b"preserve")

    def test_changed_snapshot_is_detected(self):
        stage_consumer(self.destination, self.expected)
        (self.destination / PACKAGE_DIR / "README.md").write_bytes(b"changed")
        with self.assertRaisesRegex(ValueError, "Changed pre-import file"):
            verify_tree(self.destination, self.expected)

    def test_imported_cache_is_rejected_before_traversal(self):
        stage_consumer(self.destination, self.expected)
        (self.destination / "project/Library").mkdir()
        with self.assertRaisesRegex(ValueError, "Unexpected pre-import directory"):
            verify_tree(self.destination, self.expected)

    def test_reference_mismatch_and_private_dependency_are_refused(self):
        row = self.lock["dependencies"]["com.unity.visualeffectgraph"]
        row["version"] = "17.6.0"
        self.write_reference()
        with self.assertRaisesRegex(ValueError, "Reference dependency mismatch"):
            expected_tree(self.commit, self.payload, self.reference)
        row["version"] = "17.7.0"
        row["source"] = "local"
        self.write_reference()
        with self.assertRaisesRegex(ValueError, "Non-public reference dependency"):
            expected_tree(self.commit, self.payload, self.reference)

    def test_archive_rejects_unsafe_and_unexpected_paths(self):
        for name in ("../escape.cs", "VFX/../escape.cs", "VFX/private.asset",
                     "C:/outside.cs", "docs/private.md"):
            with self.subTest(name=name):
                data = io.BytesIO()
                with zipfile.ZipFile(data, "w") as archive:
                    archive.writestr(name, "unexpected")
                with self.assertRaises(ValueError):
                    read_archive(data.getvalue())

    def test_duplicate_json_keys_are_refused(self):
        with self.assertRaisesRegex(ValueError, "Duplicate JSON key"):
            load_bytes(b'{"version":"a","version":"b"}')


if __name__ == "__main__":
    unittest.main()
