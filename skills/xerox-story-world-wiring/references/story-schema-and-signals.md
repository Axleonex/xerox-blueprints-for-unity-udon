# Story Schema and Signals

## `StoryOp` operations

Supported `Op` enum names (exact casing for `xerox_edit_story`):

| Group | `Op` values |
|---|---|
| Flow | `Start`, `Dialogue`, `Choice`, `Branch`, `Jump`, `Call`, `Return`, `Label`, `Wait`, `End` |
| State | `Set` |
| Presentation & audio | `Background`, `Show`, `Hide`, `Expression`, `PlayMusic`, `StopMusic`, `PlaySound` |
| World bridge | `Signal` |

## `StoryNode` & `StoryAsset` fields

Inspect the target asset with `xerox_inspect` first so all field names match the live asset:

- **`StoryAsset` settings** (`kind: "settings"`): `Entry`, `AutoStart`, `PersistentCheckpoints`, `Variables` (`List<StoryVariable>` with `Name`, `Scene`, `Default`, `Type` in `Bool` | `Int` | `String`). Note: `StoryId` and `Nodes` cannot be modified through `settings`.
- **`StoryNode` fields** (`kind: "put_node"`): `Op`, `Scene`, `Next`, `Target`, `Else`, `Speaker`, `Text`, `Condition`, `Variable`, `Operation`, `Character`, `Flag`, `Number`, `Volume`, `Slot`, `Position`, `Choices` (`List<StoryChoice>` where each choice has `Label`, `Target`, `Condition`).
- **Key field bindings verified in `StoryCompiler`:**
  - `Signal`: `Text` holds the Udon custom event name (**no whitespace**), `Next` continues the story.
  - `Branch`: `Condition` (Boolean expression), `Next` = True path, `Else` = False path.
  - `Set`: `Variable` (declared `StoryVariable` name), `Operation` (`set` / `assign`, `add` / `subtract` for `Int`, `toggle` for `Bool`), `Text` (value; ignored for `toggle`).
  - `Choice`: 1–8 entries in `Choices`, optional prompt in `Text`.
  - `Jump` / `Call`: `Target` = destination node ID; `Call` also uses `Next` for the return continuation.
  - `Show` / `Expression`: `Character` = character name, `Text` = expression key, `Sprite` = portrait asset; `Show` also uses `Slot` (`0` = left, `1` = center, `2` = right).
  - `Hide`: `Character` = character name.
  - `Wait`: `Number` = duration in seconds (`0..3600`).
  - `PlayMusic` / `PlaySound`: `Audio` = clip asset, `Volume` = `0..1`, `Flag` = loop/mode flag.

## MCP branching dialogue batch example

Matches the built-in `branch_dialogue` workflow:

1. Call `xerox_inspect(asset="Assets/Stories/Tero.asset")` to read node IDs and `revision`.
2. Preview a batch with `xerox_edit_story` (omit `apply`), then apply with `expected_revision`:

```json
{
  "asset": "Assets/Stories/Tero.asset",
  "apply": true,
  "expected_revision": "<revision>",
  "operations": [
    {
      "kind": "put_node",
      "id": "reply_amber",
      "fields": {
        "Op": "Dialogue",
        "Speaker": "Tero",
        "Text": "I keep the amber candle behind the counter.",
        "Next": "node_end"
      }
    },
    {
      "kind": "put_node",
      "id": "signal_lamp",
      "fields": {
        "Op": "Signal",
        "Text": "ToggleCounterLamp",
        "Next": "reply_amber"
      }
    },
    {
      "kind": "put_node",
      "id": "choice_candles",
      "fields": {
        "Op": "Choice",
        "Speaker": "Tero",
        "Text": "Which candle do you want to ask about?",
        "Choices": [
          { "Label": "Blue candle", "Target": "reply_blue", "Condition": "" },
          { "Label": "Amber candle", "Target": "signal_lamp", "Condition": "" }
        ]
      }
    }
  ]
}
```

3. Validate with `xerox_validate(asset="Assets/Stories/Tero.asset")`.
4. Bake only when creating a new prefab output: `xerox_bake_story(asset=..., path="Assets/Prefabs/Tero_v2.prefab", expected_revision=...)`.

## Wiring `Signal` nodes to native Udon

- **Story → World:** A `Signal` node dispatches `node.Text` (custom event name, no whitespace) to the baked `StoryPlayer`'s **Signal Target** Udon Behaviour. You can also configure an optional **Completion Event** on the same receiver to run when the story reaches `End`.
- **World → Story / NPC:** Keep world sensing (triggers, room state, synced variables) in native Udon Graph. Have native Udon either start an alternate story entry/caller or toggle visual/behaviour state alongside Story Pack.
- **Local vs. shared boundary:** Because every visitor progresses through dialogue independently, keep `StoryPlayer` local (`Synchronization: None`). If a dialogue choice should change the room for everyone (e.g., unlocking a door), route the `Signal` into a networked owner-request Udon Behaviour.
