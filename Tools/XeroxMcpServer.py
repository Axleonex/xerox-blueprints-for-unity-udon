"""Local stdio MCP server for the Xerox Unity editor."""
import argparse
import json
import re
import sys
import time
import uuid
from pathlib import Path

PROTOCOLS = ("2025-11-25", "2025-06-18", "2025-03-26", "2024-11-05")
MAX_BYTES = 1024 * 1024
TEXT = {"type": "string"}
BOOL = {"type": "boolean"}
NUMBER = {"type": "number"}
INDEX = {"type": "integer", "minimum": 0}
PAGE = {"query": TEXT, "offset": INDEX, "limit": {"type": "integer", "minimum": 1, "maximum": 100}}
ASSET = {"asset": {"type": "string", "description": "A Unity asset path or GUID from xerox_assets."}}
EDIT = {**ASSET, "apply": {"type": "boolean", "description": "Omit for preview."},
        "expected_revision": {"type": "string", "description": "Required for apply. Use the revision from xerox_inspect."}}


def enum(*values):
    return {"type": "string", "enum": list(values)}


def obj(properties, required=()):
    return {"type": "object", "properties": properties, "required": list(required), "additionalProperties": False}


def tool(name, summary, properties=None, required=(), read_only=True, destructive=False):
    return {"name": "xerox_" + name, "description": summary, "inputSchema": obj(properties or {}, required),
            "annotations": {"readOnlyHint": read_only, "destructiveHint": destructive, "openWorldHint": False}}


TOOLS = [
    tool("status", "Report installed Unity, VRChat Worlds SDK and graph editing support."),
    tool("catalog", "Search native SDK nodes, Blueprint and Bolt matches and references, Xerox recipes, and Story Pack operations.",
         {**PAGE, "source": enum("all", "udon", "blueprint", "bolt", "recipe", "story")}),
    tool("assets", "List project Udon Graph, Story Pack, and Xerox contract assets.",
         {**PAGE, "kind": enum("all", "udon", "story", "contract")}),
    tool("scene_behaviours", "Find Udon behaviours in open saved scenes and their Unity GlobalObjectIds.", PAGE),
    tool("inspect", "Read graph nodes, wires, defaults, story fields, or contracts and return their revision.", ASSET, ("asset",)),
    tool("validate", "Validate a Story or contract, or read Udon diagnostics. compile=true runs the native SDK compiler and requires editing.",
         {**ASSET, "compile": BOOL, "target": TEXT}, ("asset",), False),
    tool("edit_udon", "Preview or apply an Undoable stock Udon graph edit.",
         {**EDIT, "operation": obj({
             "kind": enum("place", "place_with_receiver", "recipe", "door", "connect", "disconnect", "set_value", "remove"),
             "id": TEXT, "uid": TEXT, "from": TEXT, "to": TEXT, "input": INDEX, "output": INDEX, "flow": BOOL,
             "x": NUMBER, "y": NUMBER, "value": {"description": "Typed JSON value or a Unity GlobalObjectId."},
             "count": INDEX, "donor": TEXT, "seconds": NUMBER, "caller": TEXT, "target": TEXT, "open": BOOL,
         }, ("kind",))}, ("asset", "operation"), False, True),
    tool("edit_story", "Preview or apply a batch of Story Pack edits. Fields use the casing returned by xerox_inspect.",
         {**EDIT, "operations": {"type": "array", "minItems": 1, "maxItems": 100, "items": obj({
             "kind": enum("put_node", "remove_node", "settings"), "id": TEXT, "fields": {"type": "object"}
         }, ("kind",))}}, ("asset", "operations"), False, True),
    tool("create_graph", "Create a new native Udon graph or Story Pack asset.",
         {"kind": enum("udon", "story"), "path": TEXT}, ("kind", "path"), False),
    tool("bake_story", "Compile a Story graph and bake a prefab at a new path.",
         {**ASSET, "path": TEXT, "expected_revision": TEXT}, ("asset", "path", "expected_revision"), False),
]
BY_NAME = {spec["name"]: spec for spec in TOOLS}


class BridgeError(Exception):
    pass


def check(value, spec, field):
    kind = spec.get("type")
    types = {"string": str, "boolean": bool, "integer": int, "number": (int, float), "object": dict, "array": list}
    if kind and (not isinstance(value, types[kind]) or (type(value) is bool and kind in ("integer", "number"))):
        raise BridgeError(f"{field} must be {kind}.")
    if "enum" in spec and value not in spec["enum"]:
        raise BridgeError(f"Unsupported {field}.")
    if ("minimum" in spec and value < spec["minimum"]) or ("maximum" in spec and value > spec["maximum"]):
        raise BridgeError(f"{field} is out of range.")
    if kind == "object":
        properties = spec.get("properties", {})
        if set(spec.get("required", ())) - value.keys() or (
                spec.get("additionalProperties") is False and value.keys() - properties.keys()):
            raise BridgeError(f"Invalid fields for {field}.")
        for name, item in value.items():
            if name in properties:
                check(item, properties[name], f"{field}.{name}")
    if kind == "array":
        if not spec.get("minItems", 0) <= len(value) <= spec.get("maxItems", MAX_BYTES):
            raise BridgeError(f"{field} has an invalid length.")
        for item in value:
            check(item, spec.get("items", {}), field)

class UnityBridge:
    def __init__(self, project, timeout):
        self.project = project.resolve(strict=True)
        if self.project.drive.upper() != "G:" or not (self.project / "ProjectSettings/ProjectVersion.txt").is_file():
            raise BridgeError("Select a physical Unity project on G:.")
        self.root = self.project / "Library" / "XeroxMcp"
        self.timeout = timeout

    def call(self, name, args):
        endpoint = self.root / "endpoint.json"
        try:
            if endpoint.resolve() != endpoint or time.time() - endpoint.stat().st_mtime > 20:
                raise OSError("Missing editor heartbeat")
            config = json.loads(endpoint.read_text(encoding="utf-8-sig"))
            if config.get("schema") != 1 or not re.fullmatch(r"[a-f0-9]{32}", config.get("session", "")):
                raise BridgeError("Unity editor bridge protocol does not match.")
            folder = self.root / config["session"]
            if folder.resolve(strict=True) != folder:
                raise BridgeError("Unity editor mailbox must be on physical G: storage.")
        except (OSError, ValueError, TypeError) as cause:
            raise BridgeError("Open this Unity project and start Tools > Xerox > MCP.") from cause

        uid = uuid.uuid4().hex
        request = folder / f"{uid}.request.json"
        response = folder / f"{uid}.response.json"
        temporary = folder / f"{uid}.tmp"
        body = {"id": uid, "tool": name, "args": args, "deadline_ms": int((time.time() + self.timeout) * 1000)}
        deadline = time.monotonic() + self.timeout
        try:
            temporary.write_text(json.dumps(body, ensure_ascii=True, allow_nan=False), encoding="utf-8")
            temporary.replace(request)
            while time.monotonic() < deadline:
                try:
                    payload = response.read_text(encoding="utf-8-sig")
                except (FileNotFoundError, PermissionError):
                    payload = None
                if payload is not None:
                    data = json.loads(payload)
                    if "error" in data:
                        raise BridgeError(data["error"])
                    return data
                time.sleep(.10)
            raise BridgeError("Unity did not reply before the deadline. Inspect the asset before retrying an edit.")
        except (OSError, ValueError) as cause:
            detail = cause.strerror if isinstance(cause, OSError) else str(cause)
            raise BridgeError(f"The Unity mailbox operation failed: {detail}.") from cause
        finally:
            for path in (temporary, request, response):
                try:
                    path.unlink(missing_ok=True)
                except OSError:
                    pass


def error(code, message):
    return {"code": code, "message": message}


class Server:
    def __init__(self, bridge):
        self.bridge = bridge
        self.version = None

    def dispatch(self, request):
        if not isinstance(request, dict) or request.get("jsonrpc") != "2.0" or not isinstance(request.get("method"), str):
            return None, error(-32600, "Invalid Request")
        method = request["method"]
        params = request.get("params", {})
        if not isinstance(params, dict):
            return None, error(-32602, "Invalid params")
        if method == "initialize":
            requested = params.get("protocolVersion")
            self.version = requested if requested in PROTOCOLS else PROTOCOLS[0]
            return {"protocolVersion": self.version, "capabilities": {"tools": {}},
                    "serverInfo": {"name": "xerox", "version": "0.1.0"}}, None
        if method == "ping":
            return {}, None
        if method not in ("tools/list", "tools/call"):
            return None, error(-32601, "Method not found")
        if self.version is None:
            return None, error(-32002, "Initialize the server first")
        if method == "tools/list":
            return {"tools": TOOLS}, None
        name = params.get("name")
        if not isinstance(name, str) or name not in BY_NAME:
            return None, error(-32602, "Unknown tool")
        args = params.get("arguments", {})
        try:
            check(args, BY_NAME[name]["inputSchema"], "arguments")
            data = self.bridge.call(name, args)
        except BridgeError as reason:
            return {"isError": True, "content": [{"type": "text", "text": str(reason)}]}, None
        result = {"content": [{"type": "text", "text": json.dumps(data, ensure_ascii=True)}]}
        if self.version in PROTOCOLS[:2]:
            result["structuredContent"] = data
        return result, None

    def serve(self):
        while raw := sys.stdin.buffer.readline(MAX_BYTES + 1):
            identifier = None
            try:
                if len(raw) > MAX_BYTES:
                    while raw and not raw.endswith(b"\n"):
                        raw = sys.stdin.buffer.readline(MAX_BYTES + 1)
                    raise ValueError("Message exceeds 1 MiB")
                request = json.loads(raw)
                if isinstance(request, dict) and request.get("jsonrpc") == "2.0" and isinstance(request.get("method"), str):
                    if "id" not in request:
                        continue
                    identifier = request["id"]
                    if identifier is not None and type(identifier) not in (int, str):
                        identifier = None
                        raise ValueError("Invalid request ID")
                result, failure = self.dispatch(request)
            except (ValueError, RecursionError):
                result, failure = None, error(-32700, "Parse error")
            response = {"jsonrpc": "2.0", "id": identifier}
            response.update({"error": failure} if failure else {"result": result})
            print(json.dumps(response, ensure_ascii=True), flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project", type=Path, required=True)
    parser.add_argument("--timeout", type=int, default=60, choices=range(5, 181), metavar="5..180")
    opts = parser.parse_args()
    try:
        Server(UnityBridge(opts.project, opts.timeout)).serve()
    except (BridgeError, OSError) as reason:
        print(reason, file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
