"""Validate the source-only UPM package contract without importing Unity."""
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def load(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def check_package(root=ROOT):
    root = Path(root)
    package = load(root / "package.json")
    assert package["name"] == "com.salmeun.vfx"
    assert package["license"] == "MPL-2.0"
    assert (root / "LICENCE").is_file()
    assert package["unity"] == "6000.7"
    assert package["dependencies"] == {"com.unity.visualeffectgraph": "17.7.0"}

    directories = [path for scope in ("CustomCoroutine", "VFX", "Tests")
                   for path in [root / scope, *(root / scope).rglob("*")] if path.is_dir()]
    files = [path for scope in ("CustomCoroutine", "VFX", "Tests")
             for path in (root / scope).rglob("*") if path.is_file()]
    guids = {}
    for path in [root / "CustomCoroutine.meta", root / "VFX.meta",
                 root / "Tests.meta", *[p for p in files if p.suffix == ".meta"]]:
        match = re.search(r"^guid: ([0-9a-f]{32})$", path.read_text(encoding="utf-8-sig"), re.M)
        assert match, f"Invalid GUID: {path}"
        assert match[1] not in guids, f"Duplicate GUID: {path}"
        assert path.with_suffix("").exists(), f"Orphan metadata: {path}"
        guids[match[1]] = path

    sources = [p for p in files if p.suffix == ".cs"]
    assemblies = [p for p in files if p.suffix == ".asmdef"]
    for path in directories + sources + assemblies:
        assert Path(str(path) + ".meta").is_file(), f"Missing metadata: {path}"
    assert all(p.suffix in (".cs", ".asmdef", ".meta") for p in files), "Unexpected non-source asset"
    names = {}
    for path in assemblies:
        data = load(path)
        assert data["name"] not in names
        names[data["name"]] = data
    assert set(names) == {"CustomCoroutine", "VFXController", "VFXController.Editor",
                          "CustomCoroutine.Tests", "VFXController.Tests"}
    assert names["CustomCoroutine"]["references"] == []
    assert names["VFXController"]["references"] == ["Unity.VisualEffectGraph.Runtime"]
    for name in ("VFXController.Editor", "CustomCoroutine.Tests", "VFXController.Tests"):
        assert names[name]["includePlatforms"] == ["Editor"]
    for name in ("CustomCoroutine.Tests", "VFXController.Tests"):
        assert names[name]["optionalUnityReferences"] == ["TestAssemblies"]
        assert names[name].get("autoReferenced") is False
    assert names["VFXController.Editor"]["references"] == ["VFXController", "Unity.VisualEffectGraph.Runtime"]
    assert names["CustomCoroutine.Tests"]["references"] == ["CustomCoroutine"]
    assert names["VFXController.Tests"]["references"] == ["VFXController", "Unity.VisualEffectGraph.Runtime"]
    return {"sources": len(sources), "assemblies": len(assemblies), "guids": len(guids)}


def main():
    counts = check_package()
    print(f"PASS package: {counts['sources']} C# sources, {counts['assemblies']} assembly definitions, {counts['guids']} unique GUIDs")
    print("Source-only contract; Unity package installation and tests not executed.")


if __name__ == "__main__":
    main()
