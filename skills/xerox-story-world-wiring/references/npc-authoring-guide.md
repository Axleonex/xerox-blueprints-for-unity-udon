# NPC Authoring Guide (Story Pack)

Build talking VRChat NPCs cleanly with `com.portalflow.xerox.story`—from simple counter conversations to character-staged, world-reactive NPCs.

## Ways to start an NPC conversation

| Entry method | How to wire | Best for |
|---|---|---|
| **Auto-generated caller** | Place the baked story prefab beside the NPC, select the instance, and run **GameObject → Xerox → Create Story Interact Caller**. | Fast starter NPCs—creates a cube Interact caller with an editable Udon Graph bound to the story player. |
| **Existing Udon Graph (`StartStory`)** | Wire your NPC’s `Event_Interact` (or custom event) to stock `SendCustomEvent(target, "StartStory")` targeting the baked `StoryPlayer`’s backing `UdonBehaviour`. | Custom NPC meshes, proximity zones, or buttons you already have in the scene. |
| **Enter any specific node from Udon** | In Udon Graph, open **Xerox Find** → search **Story Pack Dialogue**, **Story Pack Choice**, or **Story Pack Branch** → pick the `StoryAsset` and target node → **Insert Story Node** → wire `Interact` into the inserted **Is Valid** node and bind the generated `Xerox Story … Player` variable on the caller’s Inspector. | Jumping straight into topic-specific lines or menus. Entries target stable node IDs, so editing text or moving nodes later never breaks callers. |
| **Auto Start** | Enable `AutoStart` on the `StoryAsset`. | Welcome boards or automatic ambient scripts on world join. |

## Starter NPC pattern (branching + recall + world reaction)

Use this minimal layout for an NPC like **Tero** (remembers a choice) or **Lock** (triggers a room reaction):

1. **Declare story variables** (`StoryAsset.Variables`, up to 128 per story; empty `Scene: ""` for global scope):
   - `pickedItem` (`String`, default `""`)
   - `talkedBefore` (`Bool`, default `false`)
2. **Wire the story flow:**
   - `Start` → `Branch` (`Condition: "talkedBefore"`)
     - `Else` (first visit): greeting `Dialogue` → `Set` (`Variable: "talkedBefore"`, `Operation: "set"`, `Text: "true"`) → `Choice`
     - `Next` (return visit): shorter greeting `Dialogue` → `Choice`
   - `Choice` (1–8 options; each option can include an optional Boolean `Condition` to hide/show unlocked options):
     - Option A → `Set` (`pickedItem = "blue"`) → `Signal` (`Text: "ReactBlue"`) → `Dialogue` → `End`
     - Option B → `Set` (`pickedItem = "amber"`) → `Signal` (`Text: "ReactAmber"`) → `Dialogue` → `End`
3. **Wire the scene receiver:**
   - On the placed `StoryPlayer` prefab instance, assign **Signal Target** to the world controller’s `UdonBehaviour` (do this on the scene instance so rebaking the prefab preserves your scene hook).
   - Optionally set **Completion Event** (e.g., `OnNpcFinished`) on the same receiver to reset idle animations, lights, or camera focus when the story hits `End`.

## Condition grammar & variable mutations

Conditions on `Branch` and `Choice` options must evaluate to a Boolean value:

- **Comparisons:** `==`, `!=`, `<`, `<=`, `>`, `>=` (e.g., `pickedItem == "blue"`, `visitCount >= 3`).
- **Boolean logic:** `&&`, `||`, `!`, parentheses, and bare `Bool` variables (e.g., `talkedBefore && !secretFound`).
- **`Set` operations:** `set` (or `assign`) for `Bool`/`Int`/`String`; `add` / `subtract` for `Int` only; `toggle` for `Bool` only.

## Character portraits, audio, subroutines, and checkpoints

- **Portraits & staging:** Use `Show` (`Character`, `Text` = expression name, `Sprite`, `Slot` in `0` left / `1` center / `2` right), `Expression` (swap sprite on a visible character), `Hide` (`Character`), and `Background` (`Sprite`).
- **Voice / SFX / music:** Use `PlaySound` or `PlayMusic` (`Audio` clip, `Volume` in `0..1`) and `Wait` (`Number` in `0..3600` seconds).
- **Reusable dialogue blocks:** Use `Label` (unique `Text` within `Scene`), `Call` (`Target` + `Next` return path), `Return`, and `Jump` (`Target`) instead of duplicating shared follow-up trees.
- **Checkpoints across multiple NPCs:** If `PersistentCheckpoints` is enabled and two scene instances reuse the same `StoryAsset`, assign distinct persistence **Slot** values on each instance so their saved progress does not collide.
- **Legacy migration:** Existing PortalFlow / GraphJson stories can be brought in through the Story Pack legacy importer, which validates compiled bytecode and reports any unsupported source features before saving.
