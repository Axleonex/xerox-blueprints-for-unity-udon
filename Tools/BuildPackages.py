"""Build the Xerox Unity UPM tarballs and optional VPM (VCC) zip packages + listing."""
import argparse
import copy
import gzip
import hashlib
import json
import pathlib
import tarfile
import zipfile

ROOT = pathlib.Path(__file__).resolve().parents[1]
BASE = "com.portalflow.xerox"
STORY = "com.portalflow.xerox.story"
MCP = "com.portalflow.xerox.mcp"
SUITE = "com.portalflow.xerox.suite"

DEFAULT_AUTHOR_EMAIL = "57645501+Axleonex@users.noreply.github.com"
DEFAULT_WORLDS_RANGE = ">=3.10.6 <4.0.0"
DEFAULT_RELEASE_BASE = "https://github.com/Axleonex/xerox-blueprints-for-unity-udon/releases/download"
DEFAULT_VPM_REPO_URL = "https://axleonex.github.io/xerox-blueprints-for-unity-udon/index.json"
DEFAULT_VPM_REPO_ID = "com.portalflow.xerox.vpm"
DEFAULT_VPM_REPO_NAME = "Xerox for Unity Udon"


def resolved_dir(path):
    return pathlib.Path(path).resolve()


def manifest(root):
    return json.loads((root / "package.json").read_text(encoding="utf-8"))


def minor_range(version):
    parts = [int(p) for p in version.split(".")[:3]]
    major, minor = parts[0], parts[1]
    return f">={version} <{major}.{minor + 1}.0"


def build_vpm_manifest(data, zip_url, repo_url):
    vpm = copy.deepcopy(data)
    author = dict(vpm.get("author") or {})
    author.setdefault("name", "Axleonex")
    author.setdefault("email", DEFAULT_AUTHOR_EMAIL)
    vpm["author"] = author

    upm_deps = dict(vpm.get("dependencies") or {})
    vpm_deps = dict(vpm.get("vpmDependencies") or {})
    vpm_deps.setdefault("com.vrchat.worlds", DEFAULT_WORLDS_RANGE)

    kept_upm_deps = {}
    for dep_name, dep_ver in upm_deps.items():
        if dep_name.startswith("com.portalflow."):
            vpm_deps.setdefault(dep_name, minor_range(dep_ver))
        else:
            kept_upm_deps[dep_name] = dep_ver

    if kept_upm_deps:
        vpm["dependencies"] = kept_upm_deps
    else:
        vpm.pop("dependencies", None)

    vpm["vpmDependencies"] = vpm_deps
    vpm["url"] = zip_url
    vpm["repo"] = repo_url
    return vpm


def pack(root, destination):
    with destination.open("xb") as output, gzip.GzipFile(fileobj=output, filename="", mode="wb", mtime=0) as zipped:
        with tarfile.open(fileobj=zipped, mode="w", format=tarfile.PAX_FORMAT) as tar:
            for file in sorted(root.rglob("*")):
                if not file.is_file():
                    continue
                if file.resolve() != file:
                    raise ValueError(f"Package contains a link: {file}")
                entry = tarfile.TarInfo("package/" + file.relative_to(root).as_posix())
                entry.size = file.stat().st_size
                entry.mode = 0o644
                with file.open("rb") as source:
                    tar.addfile(entry, source)
    return hashlib.sha256(destination.read_bytes()).hexdigest()


def pack_vpm_zip(root, destination, vpm_manifest):
    manifest_bytes = (json.dumps(vpm_manifest, indent=2) + "\n").encode("utf-8")
    with zipfile.ZipFile(destination, mode="x", compression=zipfile.ZIP_DEFLATED) as zf:
        for file in sorted(root.rglob("*")):
            if not file.is_file():
                continue
            if file.resolve() != file:
                raise ValueError(f"Package contains a link: {file}")
            rel = file.relative_to(root).as_posix()
            info = zipfile.ZipInfo(rel, date_time=(2026, 1, 1, 0, 0, 0))
            info.compress_type = zipfile.ZIP_DEFLATED
            info.external_attr = 0o644 << 16
            if rel == "package.json":
                zf.writestr(info, manifest_bytes)
            else:
                zf.writestr(info, file.read_bytes())
    return hashlib.sha256(destination.read_bytes()).hexdigest()


def write_vpm_index(index_path, vpm_entries, repo_url, repo_id, repo_name):
    existing_packages = {}
    if index_path.is_file():
        old = json.loads(index_path.read_text(encoding="utf-8"))
        existing_packages = copy.deepcopy(old.get("packages") or {})

    for name, version, entry in vpm_entries:
        pkg = existing_packages.setdefault(name, {"versions": {}})
        versions = pkg.setdefault("versions", {})
        versions[version] = entry

    listing = {
        "name": repo_name,
        "id": repo_id,
        "url": repo_url,
        "author": "Axleonex",
        "packages": existing_packages,
    }
    index_path.parent.mkdir(parents=True, exist_ok=True)
    index_path.write_text(json.dumps(listing, indent=2) + "\n", encoding="utf-8")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--output", type=resolved_dir, required=True)
    parser.add_argument("--include-mcp", action="store_true", help="Also package the optional Xerox MCP bridge and its stdio server.")
    parser.add_argument("--vpm", action="store_true", help="Also build VPM (.zip) archives, the one-click Suite metapackage, and a VCC index.json listing.")
    parser.add_argument("--vpm-tag", default="v0.3.0", help="GitHub release tag used in VPM download URLs.")
    parser.add_argument("--vpm-release-base", default=DEFAULT_RELEASE_BASE, help="Base download URL for VPM zip assets.")
    parser.add_argument("--vpm-repo-url", default=DEFAULT_VPM_REPO_URL, help="Public URL where index.json will be hosted.")
    parser.add_argument("--vpm-index-out", type=resolved_dir, help="Optional extra path to write/merge index.json (e.g. docs/index.json).")
    options = parser.parse_args()

    packages = resolved_dir(ROOT / "Packages")
    include_mcp = options.include_mcp or options.vpm
    names = (BASE, STORY, MCP) if include_mcp else (BASE, STORY)
    manifests = {name: manifest(packages / name) for name in names}
    if manifests[STORY]["dependencies"][BASE] != manifests[BASE]["version"]:
        raise ValueError("The Story Pack dependency must match this Xerox release.")
    if MCP in manifests and any(manifests[MCP]["dependencies"][name] != manifests[name]["version"]
                                for name in (BASE, STORY)):
        raise ValueError("Xerox MCP dependencies must match this Xerox release.")
    if any(data["name"] != name for name, data in manifests.items()):
        raise ValueError("Unexpected package identifier.")

    options.output.mkdir(parents=True, exist_ok=True)
    release = {}
    for name, data in manifests.items():
        filename = f'{name}-{data["version"]}.tgz'
        path = options.output / filename
        release[name] = {"version": data["version"], "archive": filename, "sha256": pack(packages / name, path)}

    if include_mcp:
        relay = ROOT / "Tools/XeroxMcpServer.py"
        with (options.output / relay.name).open("xb") as output:
            relay_bytes = relay.read_bytes()
            output.write(relay_bytes)
        release[MCP]["stdio_server"] = {"file": relay.name, "sha256": hashlib.sha256(relay_bytes).hexdigest()}

    if options.vpm:
        suite_manifest = manifest(packages / SUITE)
        if suite_manifest["name"] != SUITE:
            raise ValueError("Unexpected suite package identifier.")
        vpm_manifests = dict(manifests)
        vpm_manifests[SUITE] = suite_manifest
        vpm_entries = []
        base_dl = options.vpm_release_base.rstrip("/")
        for name in (BASE, STORY, MCP, SUITE):
            data = vpm_manifests[name]
            zip_name = f'{name}-{data["version"]}.zip'
            zip_url = f"{base_dl}/{options.vpm_tag}/{zip_name}"
            vpm_manifest = build_vpm_manifest(data, zip_url, options.vpm_repo_url)
            zip_sha = pack_vpm_zip(packages / name, options.output / zip_name, vpm_manifest)
            listing_entry = copy.deepcopy(vpm_manifest)
            listing_entry["zipSHA256"] = zip_sha
            vpm_entries.append((name, data["version"], listing_entry))
            entry_rec = release.setdefault(name, {"version": data["version"]})
            entry_rec["vpm_zip"] = zip_name
            entry_rec["vpm_zip_sha256"] = zip_sha

        write_vpm_index(options.output / "index.json", vpm_entries, options.vpm_repo_url, DEFAULT_VPM_REPO_ID, DEFAULT_VPM_REPO_NAME)
        if options.vpm_index_out is not None:
            write_vpm_index(options.vpm_index_out, vpm_entries, options.vpm_repo_url, DEFAULT_VPM_REPO_ID, DEFAULT_VPM_REPO_NAME)

    (options.output / "PACKAGES.json").write_text(json.dumps(release, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(release, indent=2))


if __name__ == "__main__":
    main()
