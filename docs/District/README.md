# Xerox Testing world

[Open the Unity project](../../Hosts/VRChatDemo) with Unity 2022.3.22f1 and VRChat Worlds SDK 3.10.6. Load [Xerox Testing world.unity](../../Hosts/VRChatDemo/Assets/XeroxDistrict/Xerox%20Testing%20world.unity) and press **Play** with ClientSim enabled. [Setup instructions](../XEROX-MANUAL.md#open-the-demo)

![The three counters across the crossing](../images/manual/market.png)

## One switch, two ways

Walk to the **Compare** booth on the left. Press **Try Udon** twice, then **Try Xerox** twice. Each sign turns on and off independently. Try leaving both on.

[![Standard Udon and Xerox switches](Compare.png)](SwitchesLive.png)

| Open the graph in Unity | Follow the wires |
| --- | --- |
| [Standard Udon](../../Hosts/VRChatDemo/Assets/XeroxDistrict/Switch%20-%20Standard%20Udon.asset) | Follow `ToggleLamp` to the Branch. It checks `activeSelf` and calls `SetActive` to put the sign in the opposite state. |
| [Xerox Flip Flop](../../Hosts/VRChatDemo/Assets/XeroxDistrict/Switch%20-%20Xerox%20Flip%20Flop.asset) | In **Xerox Find**, the **Flip Flop** recipe builds the branch and the memory that alternates between two outputs. Follow each output to its `SetActive` action. |

Both run in native Udon. For one sign, the standard graph is smaller. Flip Flop also works when there is no sign to check. You could play a bell on the first press and send up sparks on the next. The generated nodes stay editable in Udon Graph.

## Meet the shopkeepers

[Follow the dialogue lesson](../lessons/Dialogue.md) to trace Bex’s page number, change one of Tero’s answers or trigger Lock’s reaction.

Walk back to the shop. **Talk** starts or restarts a conversation. Use **Instructions**, **Graph** and **Deep Dive** above each counter. Select any image below for a larger view.

### Bex · Native Udon Graph

Ask about notes for friends. Press **Continue**. The Talk button sends `OpenDialogue`. Follow the white wires to see which controls appear. Bex stores a page number so `ContinueDialogue` knows which line comes next. [Open Bex’s graph](../../Hosts/VRChatDemo/Assets/XeroxNpcDemo/Generated/Bex_Blueprints.asset)

| Instructions | Graph | Deep Dive |
| --- | --- | --- |
| [![Try a topic](Bex-1.png)](Bex-1.png) | [![OpenDialogue and visibility](Bex-2.png)](Bex-2.png) | [![ContinueDialogue branches](Bex-3.png)](Bex-3.png) |

### Tero · Story Pack

Pick a candle and ask where Tero keeps it. Press **Continue** and **Try the other candle**. Ask again. The story saves your choice and a Branch uses it to select the reply. [Open Tero’s story](../../Hosts/VRChatDemo/Assets/XeroxDistrict/Tero%20Candles.asset)

| Instructions | Graph | Deep Dive |
| --- | --- | --- |
| [![Choose a candle](Tero-1.png)](Tero-1.png) | [![Choice and dialogue](Tero-2.png)](Tero-2.png) | [![Remembering the candle](Tero-3.png)](Tero-3.png) |

Stop Play mode and open **Tools → Xerox → First reply**. Edit the blue candle line, choose **Apply story to Tero** and save the scene. Play both routes again. Only the blue answer should change. [Editing and undo instructions](../../Hosts/VRChatDemo/Assets/XeroxDistrict/Start%20here.txt)

| Original reply | Edited example |
| --- | --- |
| ![Original blue candle reply](Reply.png) | ![Example edited blue candle reply](Edited.png) |

### Lock · Story Pack with Udon

Start talking to Lock. Press **Make sparks**, read the caption and press **Continue**. Try **Glow** at the effects booth. The Udon events change the room while Story Pack keeps your place in the conversation. [Open Lock’s graph](../../Hosts/VRChatDemo/Assets/XeroxNpcDemo/Generated/Lock_Hybrid.asset) · [See the reaction](LockLive.png)

| Instructions | Graph | Deep Dive |
| --- | --- | --- |
| [![Make sparks](Lock-1.png)](Lock-1.png) | [![Follow the particles event](Lock-2.png)](Lock-2.png) | [![Change glow during a conversation](Lock-3.png)](Lock-3.png) |

## Visit the Light Museum

Follow the right passage from the crossing. At **01 Hearth Bloom**, press **ZOOM** to inspect a picture. Press **PLAY** to run the effect. **STOP** returns to the still. Cross the gold bridge for cases 25–48.

[![Hearth Bloom’s Udon graph in the zoom reader](../images/manual/reader.png)](../lessons/Effects.md#read-an-exhibit)

[Edit the shader and emitter](../lessons/Effects.md#change-hearth-bloom) · [Build your own particle burst](../lessons/Effects.md#build-a-burst-from-scratch)

[Asset credits and licenses](../../Hosts/VRChatDemo/Assets/XeroxDistrict/Credits.txt) · [Xerox Manual](../XEROX-MANUAL.md)
