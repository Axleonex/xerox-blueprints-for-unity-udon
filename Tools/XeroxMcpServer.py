"""Local stdio MCP server for the Xerox Unity editor."""
import argparse
import json
import math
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
OBJECT = {"type": "object"}
REVISION = {"type": "string"}
TAGS = ("flow-control", "networking", "dialogue", "player", "audio", "animation", "physics", "ui")
PAGE = {"query": TEXT, "offset": INDEX, "limit": {"type": "integer", "minimum": 1, "maximum": 100}}
ASSET = {"asset": {"type": "string", "description": "A Unity asset path or GUID from xerox_assets."}}
EDIT = {**ASSET, "apply": {"type": "boolean", "description": "Omit for preview."},
        "expected_revision": {"type": "string", "description": "Required for apply. Use the revision from xerox_inspect."}}


def enum(*values):
    return {"type": "string", "enum": list(values)}


def obj(properties, required=()):
    return {"type": "object", "properties": properties, "required": list(required), "additionalProperties": False}


def array(items, maximum, minimum=1):
    return {"type": "array", "items": items, "minItems": minimum, "maxItems": maximum}


def operation(kind, fields, required=()):
    return obj({"kind": {"const": kind}, **fields}, ("kind", *required))


def choices(operations):
    return {"oneOf": list(operations)}


POSITION = {"x": NUMBER, "y": NUMBER}
NODE_ID = {"id": TEXT, **POSITION}
WIRE = {"from": TEXT, "to": TEXT, "input": INDEX, "output": INDEX, "flow": BOOL}
STOCK = (
    operation("place", NODE_ID, ("id",)),
    operation("connect", WIRE, ("from", "to", "input", "output")),
    operation("disconnect", WIRE, ("from", "to", "input", "output")),
    operation("set_value", {"uid": TEXT, "input": INDEX, "value": {}}, ("uid", "input", "value")),
    operation("remove", {"uid": TEXT}, ("uid",)),
)
BATCH_REFS = tuple({"$ref": "#/$defs/" + spec["properties"]["kind"]["const"]} for spec in STOCK[1:])
SINGLE = choices((STOCK[0], *BATCH_REFS,
    operation("place_with_receiver", NODE_ID, ("id",)),
    operation("recipe", {**NODE_ID, "count": INDEX, "donor": TEXT, "seconds": NUMBER}, ("id",)),
    operation("door", {"uid": TEXT, "caller": TEXT, "target": TEXT, "open": BOOL}, ("uid", "caller", "target")),
))
BATCH = choices((operation("place", {**NODE_ID, "as": {"type": "string", "pattern": r"^\$[A-Za-z][A-Za-z0-9_]{0,31}$"}},
                           ("id",)), *BATCH_REFS))
STORY = choices((
    operation("put_node", {"id": TEXT, "fields": OBJECT}, ("id", "fields")),
    operation("remove_node", {"id": TEXT}, ("id",)),
    operation("settings", {"fields": OBJECT}, ("fields",)),
))


def tool(name, summary, properties=None, required=(), read_only=True, destructive=False, output=None):
    return {"name": "xerox_" + name, "description": summary, "inputSchema": obj(properties or {}, required),
            "annotations": {"readOnlyHint": read_only, "destructiveHint": destructive, "openWorldHint": False},
            "outputSchema": {"type": "object", "properties": output, "required": list(output)}}


PAGE_RESULT = {"items": {"type": "array", "items": OBJECT}, "next_offset": {"type": ["integer", "null"]}}
EDIT_RESULT = {"applied": BOOL, "revision": REVISION}
TOOLS = [
    tool("status", "Report installed Unity, Worlds SDK, and editing support.",
         output={"unity": TEXT, "worlds_sdk": {"type": ["string", "null"]}, "editing_enabled": BOOL,
                 "udon_editing_supported": BOOL}),
    tool("catalog", "Find Udon nodes, Blueprint/Bolt matches, recipes, and story operations. Use a compact view for discovery.",
         {**PAGE, "source": enum("all", "udon", "blueprint", "bolt", "recipe", "story"),
          "id": TEXT, "view": enum("full", "compact"), "tags": array(enum(*TAGS), len(TAGS)), "placeable": BOOL,
          "pin": obj({"direction": enum("input", "output"), "flow": BOOL, "type": TEXT}, ("direction",))},
         output=PAGE_RESULT),
    tool("assets", "List Udon Graph, Story Pack, and Xerox contract assets with GUIDs.",
         {**PAGE, "kind": enum("all", "udon", "story", "contract")}, output=PAGE_RESULT),
    tool("scene_behaviours", "Find saved scene Udon behaviours and IDs for scene bindings.", PAGE, output=PAGE_RESULT),
    tool("inspect", "Read an asset and its revision. Use summary for identity or node_ids for a subset.",
         {**ASSET, "view": enum("full", "summary"), "node_ids": array(TEXT, 100)}, ("asset",),
         output={"kind": TEXT, "path": TEXT, "id": TEXT, "revision": REVISION}),
    tool("validate", "Validate a Story or contract, or read Udon diagnostics. compile=true runs the native SDK compiler and requires editing.",
         {**ASSET, "compile": BOOL, "target": TEXT}, ("asset",), False, output={"valid": BOOL}),
    tool("edit_udon", "Preview or apply a single edit or an Undoable stock batch. Bind earlier place results with $aliases.",
         {**EDIT, "operation": SINGLE, "operations": array(BATCH, 32), "compile": BOOL},
         ("asset",), False, True, EDIT_RESULT),
    tool("edit_story", "Preview or apply a batch of Story Pack edits. Fields use the casing returned by xerox_inspect.",
         {**EDIT, "operations": array(STORY, 100)}, ("asset", "operations"), False, True, EDIT_RESULT),
    tool("create_graph", "Create a new native Udon graph or Story Pack asset.",
         {"kind": enum("udon", "story"), "path": TEXT}, ("kind", "path"), False,
         output={"kind": TEXT, "path": TEXT, "id": TEXT, "revision": REVISION}),
    tool("bake_story", "Compile a Story graph and bake a prefab at a new path.",
         {**ASSET, "path": TEXT, "expected_revision": TEXT}, ("asset", "path", "expected_revision"), False,
         output={"path": TEXT}),
]
BY_NAME = {spec["name"]: spec for spec in TOOLS}
UDON_SCHEMA = BY_NAME["xerox_edit_udon"]["inputSchema"]
UDON_SCHEMA["oneOf"] = [{"required": ["operation"]}, {"required": ["operations"]}]
UDON_SCHEMA["$defs"] = {spec["properties"]["kind"]["const"]: spec for spec in STOCK[1:]}

WORKFLOWS = {
    "wire_udon": ("Wire native Udon nodes",
        "Find the exact node IDs with a compact catalog search. Inspect the target graph or use its revision summary. "
        "Preview a stock operations batch with $aliases on place operations, then apply the same batch with the preview revision "
        "and compile=true. Check validation and the relevant node IDs."),
    "wire_synced_door": ("Connect a Synced Door",
        "Find the saved scene caller and target with xerox_scene_behaviours. Validate the door contract and use an unwired native Interact. "
        "Preview a door operation with the Interact UID, caller ID and target ID. Apply against the returned revision, inspect the Interact wiring, "
        "and save the scene in Unity for the binding to persist."),
    "branch_dialogue": ("Add a branching Story Pack conversation",
        "Inspect the Story Pack graph for its entry and the IDs to connect. Preview a batch that adds Choice and Dialogue nodes, "
        "points the choice targets at those nodes, and connects the branches to an existing continuation. Apply against the preview revision, "
        "validate the saved story and bake only if a new prefab is needed."),
}


class BridgeError(Exception):
    def __init__(self, message, code="unity_error", details=None):
        super().__init__(message)
        self.code = code
        self.details = details


def invalid(message):
    raise BridgeError(message, "invalid_arguments")


def check(value, spec, field, definitions):
    if "oneOf" in spec:
        options = [definitions[option["$ref"].rsplit("/", 1)[-1]] if "$ref" in option else option
                   for option in spec["oneOf"]]
        if "properties" in options[0]:
            kind = value.get("kind") if isinstance(value, dict) else None
            selected = next((option for option in options if option["properties"]["kind"]["const"] == kind), None)
            if selected is None:
                invalid(f"{field}.kind is missing or unsupported.")
            check(value, selected, field, definitions)
        elif not isinstance(value, dict) or sum(set(option["required"]) <= value.keys() for option in options) != 1:
            invalid(f"{field} requires exactly one of operation or operations.")
    kind = spec.get("type")
    types = {"string": str, "boolean": bool, "integer": int, "number": (int, float), "object": dict, "array": list}
    if kind and (not isinstance(value, types[kind]) or (type(value) is bool and kind in ("integer", "number"))):
        invalid(f"{field} must be {kind}.")
    if "enum" in spec and value not in spec["enum"]:
        invalid(f"Unsupported {field}.")
    if kind == "number" and isinstance(value, float) and not math.isfinite(value):
        invalid(f"{field} must be finite.")
    if "pattern" in spec and not re.fullmatch(spec["pattern"], value):
        invalid(f"{field} must be a $node_alias.")
    if ("minimum" in spec and value < spec["minimum"]) or ("maximum" in spec and value > spec["maximum"]):
        invalid(f"{field} is out of range.")
    if kind == "object":
        properties = spec.get("properties", {})
        missing = set(spec.get("required", ())) - value.keys()
        if missing:
            invalid(f"{field} is missing {', '.join(sorted(missing))}.")
        extra = value.keys() - properties.keys()
        if spec.get("additionalProperties") is False and extra:
            invalid(f"{field} has unsupported fields: {', '.join(sorted(extra))}.")
        for name, item in value.items():
            if name in properties:
                check(item, properties[name], f"{field}.{name}", definitions)
    if kind == "array":
        if not spec.get("minItems", 0) <= len(value) <= spec.get("maxItems", MAX_BYTES):
            invalid(f"{field} has an invalid length.")
        for index, item in enumerate(value):
            check(item, spec.get("items", {}), f"{field}[{index}]", definitions)

class UnityBridge:
    def __init__(self, project, timeout):
        self.project = project.resolve(strict=True)
        if not (self.project / "ProjectSettings" / "ProjectVersion.txt").is_file():
            raise BridgeError("Select a Unity project directory containing ProjectSettings/ProjectVersion.txt.")
        self.root = self.project / "Library" / "XeroxMcp"
        self.timeout = timeout

    def call(self, name, args):
        endpoint = self.root / "endpoint.json"
        try:
            resolved_root = self.root.resolve(strict=True)
            if self.root.is_symlink() or endpoint.is_symlink() or endpoint.resolve(strict=True) != resolved_root / "endpoint.json" or time.time() - endpoint.stat().st_mtime > 20:
                raise OSError("Missing editor heartbeat")
            config = json.loads(endpoint.read_text(encoding="utf-8-sig"))
            if config.get("schema") != 1 or not re.fullmatch(r"[a-f0-9]{32}", config.get("session", "")):
                raise BridgeError("Unity editor bridge protocol does not match.")
            folder = self.root / config["session"]
            if folder.is_symlink() or folder.resolve(strict=True) != resolved_root / config["session"]:
                raise BridgeError("Unity editor mailbox must be a local physical directory inside the project.")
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
                        raise BridgeError(data["error"], data.get("error_code", "unity_error"), data.get("error_details"))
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
            return {"protocolVersion": self.version, "capabilities": {"tools": {}, "prompts": {}},
                    "serverInfo": {"name": "xerox", "version": "0.3.0"}}, None
        if method == "ping":
            return {}, None
        if method not in ("tools/list", "tools/call", "prompts/list", "prompts/get"):
            return None, error(-32601, "Method not found")
        if self.version is None:
            return None, error(-32002, "Initialize the server first")
        if method == "tools/list":
            return {"tools": TOOLS if self.version in PROTOCOLS[:2] else [
                {k: v for k, v in spec.items() if k != "outputSchema"} for spec in TOOLS]}, None
        if method == "prompts/list":
            return {"prompts": [{"name": name, "description": title,
                                "arguments": [{"name": "asset", "description": "Optional Unity path or GUID."}]}
                                for name, (title, _) in WORKFLOWS.items()]}, None
        if method == "prompts/get":
            name = params.get("name")
            arguments = params.get("arguments", {})
            if (not isinstance(name, str) or name not in WORKFLOWS or not isinstance(arguments, dict) or
                    arguments.keys() - {"asset"} or ("asset" in arguments and not isinstance(arguments["asset"], str))):
                return None, error(-32602, "Unknown workflow or unexpected arguments")
            title, instructions = WORKFLOWS[name]
            if target := arguments.get("asset"):
                instructions = f"Target Unity asset {json.dumps(target)}. {instructions}"
            return {"description": title, "messages": [
                {"role": "user", "content": {"type": "text", "text": instructions}}]}, None
        name = params.get("name")
        if not isinstance(name, str) or name not in BY_NAME:
            return None, error(-32602, "Unknown tool")
        args = params.get("arguments", {})
        try:
            schema = BY_NAME[name]["inputSchema"]
            check(args, schema, "arguments", schema.get("$defs", {}))
            if args.get("apply") and not str(args.get("expected_revision", "")).strip():
                invalid("expected_revision is required when apply=true.")
            if name == "xerox_edit_udon" and "compile" in args and "operations" not in args:
                invalid("compile is available for an operations batch.")
            if name == "xerox_catalog" and "pin" in args:
                pin = args["pin"]
                if bool(pin.get("flow")) == bool(pin.get("type")):
                    invalid("Supply exactly one pin type or flow=true.")
            if name == "xerox_inspect" and args.get("view") == "summary" and "node_ids" in args:
                invalid("Choose a summary or selected nodes.")
            data = self.bridge.call(name, args)
        except BridgeError as reason:
            result = {"isError": True, "content": [{"type": "text", "text": str(reason)}]}
            if self.version in PROTOCOLS[:2]:
                result["structuredContent"] = {"code": reason.code, "message": str(reason)}
                if reason.details is not None:
                    result["structuredContent"]["details"] = reason.details
            return result, None
        result = {"content": [{"type": "text", "text": json.dumps(data, ensure_ascii=True, separators=(",", ":"))}]}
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
