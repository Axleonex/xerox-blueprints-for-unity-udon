"""Exercise the Xerox stdio connection against a disposable Unity editor project."""
import argparse
import json
import subprocess
import sys
import time
from pathlib import Path


class Client:
    def __init__(self, project):
        self.process = subprocess.Popen(
            [sys.executable, "-B", str(Path(__file__).with_name("XeroxMcpServer.py")),
             "--project", str(project), "--timeout", "150"],
            stdin=subprocess.PIPE, stdout=subprocess.PIPE, text=True, encoding="utf-8",
        )
        self.count = 0
        info = self.request("initialize", {"protocolVersion": "2025-11-25", "capabilities": {},
                                           "clientInfo": {"name": "Xerox proof", "version": "0.1"}})
        assert info["protocolVersion"] == "2025-11-25"
        self.send({"jsonrpc": "2.0", "method": "notifications/initialized"})

    def send(self, message):
        self.process.stdin.write(json.dumps(message) + "\n")
        self.process.stdin.flush()

    def request(self, method, params):
        self.count += 1
        self.send({"jsonrpc": "2.0", "id": self.count, "method": method, "params": params})
        reply = json.loads(self.process.stdout.readline())
        assert reply["id"] == self.count and "error" not in reply, reply
        return reply["result"]

    def call(self, tool, fail_contains=None, **args):
        result = self.request("tools/call", {"name": "xerox_" + tool, "arguments": args})
        if fail_contains:
            assert result.get("isError") and fail_contains in result["content"][0]["text"], result
            return
        assert not result.get("isError"), (tool, result)
        return result["structuredContent"]

    def close(self):
        self.process.stdin.close()
        self.process.wait(timeout=10)


def run(project, token, bake, undo_signal=None):
    client = Client(project)
    try:
        tools = client.request("tools/list", {})["tools"]
        sdk = client.call("status")
        assert sdk["unity"] == "2022.3.22f1" and sdk["worlds_sdk"] == "3.10.6"
        assert sdk["editing_enabled"] and sdk["udon_editing_supported"]
        native = client.call("catalog", source="udon", query="Interact")
        assert any(item["id"] == "Event_Interact" for item in native["items"]), native
        assert client.call("catalog", source="blueprint", query="Branch")["items"]
        assert client.call("catalog", source="bolt", query="Branch")["items"]
        assert any(item["id"] == "Dialogue" for item in client.call("catalog", source="story")["items"])
        first_page = client.call("catalog", source="blueprint", limit=1)
        second_page = client.call("catalog", source="blueprint", offset=first_page["next_offset"], limit=1)
        assert first_page["items"][0]["id"] != second_page["items"][0]["id"]
        assert any(item["id"] == "xerox.flow.DoOnce" for item in client.call("catalog", source="recipe")["items"])

        udon = "Assets/McpUdon-" + token + ".asset"
        graph = client.call("create_graph", kind="udon", path=udon)
        client.call("edit_udon", asset=udon, operation={"kind": "place", "id": "Event_Interact"}, apply=True,
                    expected_revision="stale", fail_contains="Asset changed")
        preview = client.call("edit_udon", asset=udon, operation={"kind": "place", "id": "Event_Interact"})
        assert not preview["applied"] and preview["revision"] == graph["revision"]
        start = client.call("edit_udon", asset=udon, operation={"kind": "place", "id": "Event_Interact"},
                            apply=True, expected_revision=graph["revision"])
        branch = client.call("edit_udon", asset=udon, operation={"kind": "place", "id": "Branch", "x": 300},
                             apply=True, expected_revision=start["revision"])
        edge = {"kind": "connect", "from": start["detail"], "to": branch["detail"], "output": 0, "input": 0, "flow": True}
        client.call("edit_udon", asset=udon, operation=edge, apply=True, expected_revision=branch["revision"])
        saved = client.call("inspect", asset=udon)
        assert any(node["uid"] == start["detail"] and branch["detail"] in node["flow_outputs"] for node in saved["nodes"]), saved
        assert client.call("validate", asset=udon, compile=True)["valid"]
        compiled = client.call("inspect", asset=udon)
        recipe = client.call("edit_udon", asset=udon, operation={"kind": "recipe", "id": "xerox.flow.DoOnce", "y": 250},
                             apply=True, expected_revision=compiled["revision"])
        assert recipe["applied"]
        if undo_signal:
            ack = undo_signal.with_name(undo_signal.name + "-done")
            ack.unlink(missing_ok=True)
            undo_signal.touch(exist_ok=False)
            deadline = time.monotonic() + 15
            while not ack.is_file() and time.monotonic() < deadline:
                time.sleep(.1)
            assert ack.is_file(), "The Unity proof editor did not acknowledge Undo."
            undone = client.call("inspect", asset=udon)
            topology = ("uid", "definition", "flow_outputs", "value_inputs", "position")
            expected = [[node[key] for key in topology] for node in compiled["nodes"]]
            actual = [[node[key] for key in topology] for node in undone["nodes"]]
            assert actual == expected, ("Undo did not restore native graph topology.", expected, actual)
            recipe = client.call("edit_udon", asset=udon,
                                 operation={"kind": "recipe", "id": "xerox.flow.DoOnce", "y": 250},
                                 apply=True, expected_revision=undone["revision"])
            assert recipe["applied"]

        runtime = "Assets/McpRuntime-" + token + ".asset"
        runtime_graph = client.call("create_graph", kind="udon", path=runtime)
        trigger = client.call("edit_udon", asset=runtime, apply=True, expected_revision=runtime_graph["revision"],
                              operation={"kind": "place", "id": "Event_Start"})
        log = client.call("edit_udon", asset=runtime, apply=True, expected_revision=trigger["revision"],
                          operation={"kind": "place", "id": "UnityEngineDebug.__Log__SystemObject__SystemVoid", "x": 300})
        marker = "XEROX_MCP_NATIVE_RUNTIME_PASS_" + token
        literal = client.call("edit_udon", asset=runtime, apply=True, expected_revision=log["revision"],
                              operation={"kind": "set_value", "uid": log["detail"], "input": 0, "value": marker})
        runtime_nodes = client.call("inspect", asset=runtime)["nodes"]
        assert next(node for node in runtime_nodes if node["uid"] == log["detail"])["defaults"][0] == marker
        client.call("edit_udon", asset=runtime, apply=True, expected_revision=literal["revision"],
                    operation={"kind": "connect", "from": trigger["detail"], "to": log["detail"],
                               "output": 0, "input": 0, "flow": True})
        assert client.call("validate", asset=runtime, compile=True)["valid"]

        story_path = "Assets/McpStory-" + token + ".asset"
        story = client.call("create_graph", kind="story", path=story_path)
        start, end = next(node for node in story["nodes"] if node["Op"] == "Start"), next(node for node in story["nodes"] if node["Op"] == "End")
        operations = [
            {"kind": "put_node", "id": start["Id"], "fields": {"Next": "mcp-dialogue"}},
            {"kind": "put_node", "id": "mcp-dialogue", "fields": {"Op": "Dialogue",
                "Speaker": "Tero", "Text": "The candles are on the shelf.", "Next": end["Id"]}},
        ]
        preview = client.call("edit_story", asset=story_path, operations=operations)
        assert not preview["applied"] and preview["instructions"] == 3
        saved_story = client.call("edit_story", asset=story_path, operations=operations, apply=True,
                                  expected_revision=story["revision"])
        assert client.call("validate", asset=story_path)["instructions"] == 3
        prefab = None
        if bake:
            prefab = client.call("bake_story", asset=story_path, path="Assets/McpStory-" + token + ".prefab",
                                 expected_revision=saved_story["revision"])["path"]
            assert (project / prefab).is_file()
        assert any(item["path"] == udon for item in client.call("assets", kind="udon", query=token)["items"])
        return {"status": "PASS", "sdk": sdk, "tools": len(tools), "requests": client.count, "udon": udon,
                "story": story_path, "prefab": prefab, "native_wiring": edge, "recipe": recipe["detail"],
                "runtime_graph": runtime, "runtime_marker": marker, "undo_verified": undo_signal is not None}
    finally:
        client.close()


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("project", type=Path)
    parser.add_argument("--token", required=True)
    parser.add_argument("--without-bake", action="store_true")
    parser.add_argument("--undo-signal", type=Path, help="Optional signal file from the disposable Unity proof harness.")
    args = parser.parse_args()
    if len(args.token) > 32 or not args.token.isalnum():
        parser.error("Use a short alphanumeric token for the disposable fixture.")
    print(json.dumps(run(args.project, args.token, not args.without_bake, args.undo_signal), indent=2))
