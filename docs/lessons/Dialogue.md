# Build a conversation

[Open the demo](../XEROX-MANUAL.md#open-the-demo). At each counter, **Talk** starts or restarts the conversation. **Instructions**, **Graph** and **Deep Dive** change the overhead screen. Switching tabs does not advance the dialogue.

[![Three counters with Bex on the left, Tero in the middle and Lock on the right](../images/manual/market.png)](../District/README.md)

Pick one counter. Try the action first, then follow the matching graph. Select a graph image to open the original screenshot.

## Bex · Follow a button press

1. At the left counter, press **Talk**.
2. Choose **Notes for friends**.
3. Press **Continue** to read the next line.
4. Restart with **Talk** and choose **Kinds of notes**.

**Check.** The two topics lead to different lines. **Continue** advances the current topic.

[![Bex’s Interact and OpenDialogue events set text and show buttons](../images/xerox/bex-native-udon.png)](../images/xerox/bex-native-udon.png)

**Read the graph.** In [Bex_Blueprints](../../Hosts/VRChatDemo/Assets/XeroxNpcDemo/Generated/Bex_Blueprints.asset), the **Talk** button sends `OpenDialogue`. Follow the white flow wire to the action that sets the text. Trace the blue object wires to see which controls **SetActive** shows. Each topic saves a page number. [ContinueDialogue](../../Hosts/VRChatDemo/Assets/XeroxNpcDemo/WorkflowScreenshots/Bex-Continue-Graph.png) checks that number before showing the next line.

**If the wrong topic appears**, check the button events. **Notes for friends** sends `AskFriends`. **Kinds of notes** sends `AskKinds`.

## Tero · Change one answer

At the middle counter, press **Talk**. Advance to the candle choice. Try both routes before editing.

| Choose | Ask | Original answer mentions |
| --- | --- | --- |
| **The blue candle** | **Where do you keep it?** | The windowsill |
| **The birthday candle** | **Where do you keep it?** | The stove |

Press **Continue** and **Try the other candle** to compare the replies.

[![Tero’s askedAboutBirthday branch selects the stove or windowsill](../images/xerox/tero-story-pack.png)](../images/xerox/tero-story-pack.png)

**Read the graph.** In [Tero Candles](../../Hosts/VRChatDemo/Assets/XeroxDistrict/Tero%20Candles.asset), the choice sets `askedAboutBirthday`. The later **Branch** reads it. True selects the stove and false selects the windowsill.

### Edit the blue route

Work in a disposable checkout. This tool updates a shared story asset as well as the scene. A scene copy alone will still reference that asset.

1. Stop Play mode. Choose **Tools → Xerox → First reply**.
2. In **What Tero says**, enter “My blue candle sits beside the neon fish.”
3. Select **Apply story to Tero**.
4. Save the scene. Press **Play** and repeat both routes in the table.

**Check.** The blue reply mentions the neon fish. The birthday reply still mentions the stove. If neither changed, confirm you applied the story before entering Play mode.

| Original blue route | Example of an edited reply |
| --- | --- |
| [![Original windowsill answer](../District/Reply.png)](../District/Reply.png) | [![Edited blue candle reply](../District/Edited.png)](../District/Edited.png) |

**Restore.** Stop Play mode. Choose **Use original line**, then **Apply story to Tero**. Save the scene and check the windowsill answer again. If you began with a custom line, restore your own text instead.

## Lock · Keep the story running during an effect

1. At the right counter, press **Talk**. Read Lock’s first line about pens.
2. Press **Make sparks** at the counter. Look for particles and a temporary reaction caption.
3. Press **Continue**. Lock should continue the conversation without restarting it.
4. Try **Glow** at the effects booth. Return to Lock and check the conversation again.

[![ReactParticles sets and shows Lock’s caption](../District/Lock-2.png)](../../Hosts/VRChatDemo/Assets/XeroxNpcDemo/WorkflowScreenshots/Lock-World-Udon.png)

**Read the graph.** [Story Pack](../../Hosts/VRChatDemo/Assets/XeroxNpcDemo/Generated/Lock_HybridStory.asset) tracks the conversation. The scene controls send reaction events. Follow `ReactParticles` to **Set text** and **SetActive**. `ReactGlowOn` and `ReactGlowOff` reuse the caption. If you see sparks alone, check the reaction receiver and its caption binding.

## Build your own conversation

Use a test scene with [Story Pack installed](../XEROX-MANUAL.md#install-xerox). Start with a two-choice story. The starter already contains the first connections.

1. Open **Window → Xerox → Story Pack**.
2. Select **New Story** and save the asset under `Assets`.
3. Select the opening **Dialogue**. Set the speaker to `Guide` and the text to “Which way?”
4. Select **Choice**. Label the outputs `Market` and `Museum`.
5. Edit the matching **Dialogue** replies to say “Meet the shopkeepers” and “Follow the lights.”
6. Trace both paths from **Start** through **Choice** to their replies and **End**. Use **Frame** if a node is offscreen.
7. Select **Save**, then **Validate**. Fix any disconnected choice before continuing.
8. Select **Bake Prefab** and save the generated prefab under `Assets`.
9. Drag the prefab into the scene beside the character.
10. Select the prefab instance. Choose **GameObject → Xerox → Create Story Interact Caller**.
11. Position the interaction object within reach. Save the scene.
12. Run **Build & Test**. Try each choice in a new conversation.

**Check.** Market leads to the shopkeepers. Museum leads to the lights. If you see an older line, save, validate and rebake after editing the story.

**Try it yourself.** Change the Museum reply. Confirm that the Market reply stays the same. To restore the example, change the line back and rebake.

### Connect an existing button or world action

| Goal | Wiring |
| --- | --- |
| Start a story from an existing Udon button | Send `StartStory` to the story player’s backing Udon Behaviour. |
| Trigger a world action from a story | Add a **Signal** with the receiver’s custom event name. Assign **Signal Target** on the scene instance. Wire that event to the action. |
| Remember a choice | Set a story variable on each path. Merge the paths and use **Branch** to read the variable. |

Progress belongs to each viewer. If you enable checkpoints for multiple instances of one story, give each a distinct **Slot**.

[Next lesson · Make particles](Effects.md) · [All nine booth panels](../District/README.md#meet-the-shopkeepers) · [Story Pack reference](../../Packages/com.portalflow.xerox.story/README.md) · [Manual](../XEROX-MANUAL.md)
