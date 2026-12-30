# Make a switch fire once

**Goal.** Turn on a lamp with a button. Press it again and prove the action ran only once.

Start with the [demo’s two switches](../XEROX-MANUAL.md#try-your-first-switch) or a working VRChat Worlds scene with [Xerox installed](../XEROX-MANUAL.md#install-xerox). Use a copy of the scene. Keep the floor, spawn point and world descriptor.

## Read a working graph

[![The Compare booth shows a manual switch and a Xerox switch side by side](../District/Compare.png)](../District/Compare.png)

In the demo, open [Switch - Xerox Flip Flop](../../Hosts/VRChatDemo/Assets/XeroxDistrict/Switch%20-%20Xerox%20Flip%20Flop.asset) in `Assets/XeroxDistrict`. Follow the two paths to **SetActive**. One shows the sign and one hides it. The [standard switch](../../Hosts/VRChatDemo/Assets/XeroxDistrict/Switch%20-%20Standard%20Udon.asset) reads the current state of the sign to decide what to do.

For a one-time action, use **Do Once**. It lets the first event through and ignores later calls until reset.

## Set up the button and lamp

1. Stop Play mode. Choose **File → Save As** and save the scene copy under `Assets`.
2. Choose **GameObject → 3D Object → Cube**. Name it `LampButton`.
3. Position the cube within reach of the spawn point. Keep its **Box Collider** enabled.
4. Add a second cube named `Lamp` beside the button. Keep it separate in the Hierarchy.
5. Add a **Point Light** as a child of `Lamp`. Position it just outside the cube, near the floor.
6. Clear the checkbox beside `Lamp` in the Inspector. Leave `LampButton` active.

**Check.** The lamp disappears. The button stays visible. If both disappear, move the button out of the lamp’s hierarchy.

## Create the graph

1. On `LampButton`, add **Udon Behaviour** in the Inspector.
2. Set its program source type to **Udon Graph**. Create a new program asset under `Assets` and open it.
3. Enable the [Blueprint Inspired theme](../XEROX-MANUAL.md#set-up-the-graph-editor) to match the illustrated examples.
4. In the graph, add the **Interact** event. It runs when a player uses the button.
5. In the graph toolbar, open **Xerox Find** and search for **Do Once**.
6. Select the recipe and choose **Insert Editable Stock Recipe**.
7. Find its generated **Custom Event** ending in `Enter`. Copy its exact name, including the number and any underscores.

**Check.** Look for separate `Enter` and `Reset` events. The recipe inserts editable Udon nodes. They may span more than one screen.

## Connect the action

A **pin** is a connection point on a node. A flow wire sets the order of operations. A value wire supplies data. The **receiver** is the object that runs the operation.

| From | To | What to set |
| --- | --- | --- |
| **Interact** flow output | **Send Custom Event** flow input | Paste the generated `Enter` name. Leave the receiver empty for this same behaviour. |
| Recipe’s terminal **Block** after the `LastOutput` assignment | **GameObject SetActive** flow input | Set the Boolean value to `true`. |
| Reference to the `Lamp` GameObject | **SetActive** receiver | Drag `Lamp` from the Hierarchy into the graph and connect its GameObject output. |
| **SetActive** flow output | **Debug Log** flow input | Set the message to `Do Once fired`. |

The custom event connects the two parts by name. You do not need a wire between the sender and the event.

~~~text
Interact → Send Custom Event (generated Enter name)

Enter → Do Once logic → output Block → SetActive(Lamp, true) → Debug Log
~~~

**Check the binding.** Select the button’s Udon Behaviour. If you used a public GameObject variable instead, assign `Lamp` to that field on this instance.

## Prove it fired once

1. Compile the Udon graph. Resolve any compiler errors before continuing.
2. Save the scene. Start a fresh ClientSim session or use the SDK’s **Build & Test**.
3. Press the button once. The cube and its light should appear.
4. Press it again. The lamp should stay visible.
5. Check the Unity Console in ClientSim or the VRChat client log in Build & Test. Count `Do Once fired` messages for this run.

**Expected result.** Two presses produce one message. A lit lamp alone cannot prove it. Calling **SetActive** twice would look identical.

| Symptom | Smallest check |
| --- | --- |
| No interaction prompt | Check the collider and move the button within reach. |
| Prompt appears but the lamp stays hidden | Compare the event names character by character. Check the **SetActive** receiver. |
| Two messages appear | Follow **Interact**. The log must run after the recipe’s output. |

**Try it yourself.** In Edit mode, change the message and run a fresh session. Two clicks should give you one copy of the new message. The generated `Reset` event re-arms the recipe. It leaves the lamp visible until you hide it.

[Next lesson · Build a conversation](Dialogue.md) · [Manual](../XEROX-MANUAL.md) · [Recipe reference](../../Packages/com.portalflow.xerox/README.md#stock-flow-recipe-preview)
