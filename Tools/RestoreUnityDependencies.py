"""Provision a G-only Unity host from the pinned SDK and Unity package snapshot."""
import argparse
import hashlib
import json
import pathlib
import subprocess

def physical_g(path):
    resolved = pathlib.Path(path).resolve()
    if resolved.drive.upper() != "G:":
        raise ValueError(f"Expected a physical G path: {resolved}")
    return resolved

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--host", type=physical_g, required=True)
    parser.add_argument("--vendor", type=physical_g, required=True)
    args = parser.parse_args()
    project_version = (args.host / "ProjectSettings" / "ProjectVersion.txt").read_text(encoding="utf-8")
    if project_version.splitlines()[0] != "m_EditorVersion: 2022.3.22f1":
        raise ValueError("Expected the pinned Xerox demo editor.")
    packages = args.host / "Packages"
    if not (packages / "manifest.json").is_file():
        raise ValueError("Expected a prepared Unity project.")
    inventory = json.loads((args.vendor / "dependency-inventory.json").read_text(encoding="utf-8"))["packages"]
    for name, expected in sorted(inventory.items()):
        if not name.startswith(("com.unity.", "com.vrchat.")) or any(c in name for c in "/\\:"):
            raise ValueError(f"Invalid vendor package name: {name}")
        source = physical_g(args.vendor / name)
        content = (source / "package.json").read_bytes()
        if hashlib.sha256(content).hexdigest() != expected["manifest_sha256"]:
            raise ValueError(f"Vendor manifest changed: {name}")
        destination = packages / name
        if destination.is_dir():
            local = (physical_g(destination) / "package.json").read_bytes()
            if local != content:
                raise ValueError(f"Existing host package differs from the pinned snapshot: {name}")
            continue
        subprocess.run(
            ["cmd.exe", "/d", "/c", "mklink", "/J", str(destination), str(source)],
            check=True, stdout=subprocess.DEVNULL
        )
        if not destination.samefile(source):
            raise ValueError(f"Expected a junction to the pinned snapshot: {name}")
    print(f"PASS {len(inventory)} pinned dependencies at {args.host}")

if __name__ == "__main__":
    main()
