"""Prepare/verify an isolated, source-only Unity consumer. Never launch Unity.

The package snapshot is taken from a committed revision, not mutable files,
and contains only the package manifest, source trees, metadata and license.
Reference project metadata supplies observed versions, not project assets.
"""
import argparse
import hashlib
import io
import json
import os
from pathlib import Path, PurePosixPath
import re
import stat
import subprocess
import tempfile
import zipfile

from check_package_cli import check_package, ROOT

SCOPES = ("CustomCoroutine", "VFX", "Tests")
ROOT_FILES = ("package.json", "README.md", "LICENCE", *(s + ".meta" for s in SCOPES))
OPTIONAL_FILES = ("docs/consumer-smoke.md",)
PACKAGE_NAME = "com.salmeun.vfx"
PACKAGE_DIR = "package/" + PACKAGE_NAME
DIRECT_DEPENDENCIES = (
    "com.unity.visualeffectgraph",
    "com.unity.render-pipelines.universal",
    "com.unity.test-framework",
    "com.unity.ext.nunit",
    "com.unity.modules.physics",
    "com.unity.modules.imgui",
)
REFERENCE_FILES = ("ProjectSettings/ProjectVersion.txt", "Packages/manifest.json",
                   "Packages/packages-lock.json")


def require(condition, message):
    if not condition:
        raise ValueError(message)


def canonical_json(value):
    return (json.dumps(value, ensure_ascii=False, indent=2, sort_keys=True) + "\n").encode("utf-8")


def fingerprint(data):
    return {"bytes": len(data), "sha256": hashlib.sha256(data).hexdigest()}


def load_bytes(data):
    def unique(pairs):
        result = {}
        for key, value in pairs:
            require(key not in result, "Duplicate JSON key: " + key)
            result[key] = value
        return result
    return json.loads(data.decode("utf-8-sig"), object_pairs_hook=unique)


def read_archive(data):
    files = {}
    seen = set()
    with zipfile.ZipFile(io.BytesIO(data)) as archive:
        for entry in archive.infolist():
            name = entry.filename.rstrip("/")
            path = PurePosixPath(name)
            require(name and not path.is_absolute() and "\\" not in name and
                    ":" not in name and all(part not in ("", ".", "..") for part in name.split("/")),
                    "Unsafe archive entry: " + name)
            require(name.casefold() not in seen, "Case-insensitive duplicate: " + name)
            seen.add(name.casefold())
            require(not stat.S_ISLNK(entry.external_attr >> 16), "Symlink not allowed: " + name)
            if entry.is_dir():
                require(path.parts[0] in SCOPES or name == "docs", "Unexpected directory: " + name)
                continue
            require(name in ROOT_FILES or name in OPTIONAL_FILES or (path.parts[0] in SCOPES and len(path.parts) > 1 and
                    path.suffix in (".cs", ".asmdef", ".meta")), "Unexpected package file: " + name)
            files[name] = archive.read(entry)
    require(set(ROOT_FILES) <= files.keys(), "Missing package root files")
    return files


def archive_package(revision):
    commit = subprocess.check_output(
        ["git", "rev-parse", "--verify", "--end-of-options", revision + "^{commit}"],
        cwd=ROOT, text=True).strip()
    require(re.fullmatch(r"[0-9a-f]{40}", commit), "Invalid Git revision")
    # Include only the public consumer guide when present in this revision.
    # Older receipts remain reproducible without it.
    optional = subprocess.check_output(
        ["git", "ls-tree", "--name-only", "-r", commit, "--", *OPTIONAL_FILES],
        cwd=ROOT, text=True).splitlines()
    require(set(optional) <= set(OPTIONAL_FILES), "Unexpected optional archive path")
    data = subprocess.check_output(
        ["git", "archive", "--format=zip", commit, "--", *ROOT_FILES, *SCOPES, *optional], cwd=ROOT)
    return commit, read_archive(data)


def reference_contract(reference, package):
    reference = reference.resolve(strict=True)
    raw = {name: (reference / name).read_bytes() for name in REFERENCE_FILES}
    version_text = raw[REFERENCE_FILES[0]].decode("utf-8-sig")
    version = re.search(r"^m_EditorVersion: (\S+)", version_text, re.M)
    require(version and version[1].startswith(package["unity"] + "."),
            "Reference Unity version does not match package manifest")
    manifest = load_bytes(raw[REFERENCE_FILES[1]])["dependencies"]
    lock = load_bytes(raw[REFERENCE_FILES[2]])["dependencies"]
    roots = {}
    for name in DIRECT_DEPENDENCIES:
        require(name in lock and name in manifest, "Reference direct dependency missing: " + name)
        require(manifest[name] == lock[name]["version"], "Reference dependency mismatch: " + name)
        roots[name] = lock[name]["version"]
    require(package["dependencies"] == {"com.unity.visualeffectgraph": roots["com.unity.visualeffectgraph"]},
            "Reference VFX version differs from package requirement")
    observed = {}
    pending = list(roots)
    while pending:
        name = pending.pop()
        if name in observed:
            continue
        require(name in lock, "Reference dependency closure missing: " + name)
        row = lock[name]
        require(row.get("source") in ("builtin", "registry"), "Non-public reference dependency: " + name)
        deps = row.get("dependencies", {})
        observed[name] = {"version": row["version"], "source": row["source"], "dependencies": deps}
        pending.extend(deps)
    return raw[REFERENCE_FILES[0]], roots, {
        "path": reference.as_posix(), "editorVersion": version[1],
        "metadata": {name: fingerprint(data) for name, data in raw.items()},
        "observedClosure": observed,
    }


def expected_tree(commit, package_files, reference):
    package = load_bytes(package_files["package.json"])
    require(package["name"] == PACKAGE_NAME, "Wrong package")
    version, dependencies, evidence = reference_contract(reference, package)
    # Unity resolves local file dependencies relative to Packages/manifest.json.
    dependencies[PACKAGE_NAME] = "file:../../" + PACKAGE_DIR
    files = {PACKAGE_DIR + "/" + name: data for name, data in package_files.items()}
    files.update({
        "project/Assets/.gitkeep": b"",
        "project/Packages/manifest.json": canonical_json({
            "dependencies": dependencies, "testables": [PACKAGE_NAME]}),
        "project/ProjectSettings/ProjectVersion.txt": version,
    })
    receipt = {
        "schema": 1, "sourceCommit": commit, "package": package["name"],
        "version": package["version"], "reference": evidence,
        "verificationScope": "pre-import source snapshot; package resolution and runtime not executed",
        "files": {name: fingerprint(data) for name, data in files.items()},
    }
    files["preflight.json"] = canonical_json(receipt)
    return files, receipt


def verify_tree(path, expected):
    actual = {}
    expected_dirs = {parent.as_posix() for name in expected
                     for parent in PurePosixPath(name).parents if parent != PurePosixPath(".")}
    require(path.is_dir(), "Missing pre-import directory")
    # Reject unexpected directories before descending: never walk an
    # accidentally imported consumer's potentially huge Library cache.
    for folder, directories, filenames in os.walk(path, followlinks=False):
        for name in directories:
            item = Path(folder) / name
            require(not item.is_symlink() and not item.is_junction(),
                    "Linked path is not allowed: " + str(item))
            relative = item.relative_to(path).as_posix()
            require(relative in expected_dirs, "Unexpected pre-import directory: " + relative)
        for name in filenames:
            item = Path(folder) / name
            require(not item.is_symlink() and item.is_file(), "Nonregular file: " + str(item))
            relative = item.relative_to(path).as_posix()
            require(relative in expected, "Unexpected pre-import file: " + relative)
            actual[relative] = item
    require(actual.keys() == expected.keys(), "Missing files: " + ", ".join(sorted(expected.keys() - actual.keys())))
    for name, data in expected.items():
        require(actual[name].read_bytes() == data, "Changed pre-import file: " + name)
    manifest = load_bytes(expected["project/Packages/manifest.json"])
    local_uri = manifest["dependencies"][PACKAGE_NAME]
    require(local_uri.startswith("file:"), "Expected local file dependency")
    package_dir = (path / "project/Packages" / local_uri[5:]).resolve()
    require(package_dir == (path / PACKAGE_DIR).resolve(), "Local dependency escapes snapshot")
    return check_package(package_dir)


def stage_consumer(destination, expected):
    require(not destination.exists(), "Destination exists; no overwrite: " + str(destination))
    destination.parent.mkdir(parents=True, exist_ok=True)
    stage = Path(tempfile.mkdtemp(prefix=destination.name + ".stage-", dir=destination.parent))
    for name, data in expected.items():
        target = stage / name
        target.parent.mkdir(parents=True, exist_ok=True)
        with target.open("xb") as stream:
            stream.write(data)
    counts = verify_tree(stage, expected)
    require(not destination.exists(), "Destination appeared during staging")
    stage.rename(destination)
    return counts


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    operation = parser.add_mutually_exclusive_group(required=True)
    operation.add_argument("--prepare", type=Path)
    operation.add_argument("--verify", type=Path)
    parser.add_argument("--reference-project", required=True, type=Path)
    parser.add_argument("--revision", default="HEAD")
    args = parser.parse_args()
    destination = (args.prepare or args.verify).resolve()
    reference = args.reference_project.resolve(strict=True)
    require(not destination.is_relative_to(ROOT) and not destination.is_relative_to(reference) and
            not ROOT.is_relative_to(destination) and not reference.is_relative_to(destination),
            "Destination must be separate from the source and reference projects")
    revision = args.revision
    if args.verify:
        revision = load_bytes((destination / "preflight.json").read_bytes())["sourceCommit"]
    commit, payload = archive_package(revision)
    expected, receipt = expected_tree(commit, payload, reference)
    counts = (stage_consumer(destination, expected) if args.prepare else verify_tree(destination, expected))
    print("PREPARED" if args.prepare else "VERIFIED", destination)
    print(json.dumps({"commit": commit, "packageFiles": len(payload), "fileCount": len(expected),
                      "payloadBytes": sum(len(data) for data in payload.values()),
                      "observedDependencies": len(receipt["reference"]["observedClosure"]), **counts}))
    print("No Unity import, generated lockfile, cache copy, build or NUnit execution.")


if __name__ == "__main__":
    main()
