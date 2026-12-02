"""Build the Xerox Unity tarballs from this checkout."""
import argparse
import gzip
import hashlib
import json
import pathlib
import tarfile

ROOT = pathlib.Path(__file__).resolve().parents[1]
BASE = "com.portalflow.xerox"
STORY = "com.portalflow.xerox.story"
MCP = "com.portalflow.xerox.mcp"

def g_only(path):
    resolved = pathlib.Path(path).resolve()
    if resolved.drive.upper() != "G:":
        raise ValueError(f"Expected a physical G path: {resolved}")
    return resolved

def manifest(root):
    return json.loads((root / "package.json").read_text(encoding="utf-8"))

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

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--output", type=g_only, required=True)
    parser.add_argument("--include-mcp", action="store_true", help="Also package the optional Xerox MCP bridge and its stdio server.")
    options = parser.parse_args()
    packages = g_only(ROOT / "Packages")
    names = (BASE, STORY, MCP) if options.include_mcp else (BASE, STORY)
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
    if MCP in manifests:
        relay = ROOT / "Tools/XeroxMcpServer.py"
        with (options.output / relay.name).open("xb") as output:
            relay_bytes = relay.read_bytes()
            output.write(relay_bytes)
        release[MCP]["stdio_server"] = {"file": relay.name, "sha256": hashlib.sha256(relay_bytes).hexdigest()}
    (options.output / "PACKAGES.json").write_text(json.dumps(release, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(release, indent=2))

if __name__ == "__main__":
    main()
