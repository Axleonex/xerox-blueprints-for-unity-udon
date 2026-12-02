# Two-Door Starter Scene

Open **TwoDoorStarter.unity** from the imported sample. Each button uses a stock Udon Graph caller. Both door instances use the same native behavior graph and each holds its own synced state and visual reference.

## Inspect the sample

1. Select **Open Door A** or **Open Door B** and choose **Open Udon Graph** on its UdonBehaviour. Find the stock **Interact** event and **Send Custom Event** node.
2. In the caller's Inspector, check that **target** is the UdonBehaviour component of its own door. **action** is `RequestOpen`. The reusable door also exposes `RequestClose` for a caller that closes the door.
3. Select a door's UdonBehaviour and open its graph. The owner writes **isOpen**. A non-owner sends a request to the owner. Each client's visual follows the synced state.

## Wire two doors in your world

1. Place two **SyncedDoor** prefab instances in your world. Give each a distinct **doorId** and keep each **visual** assigned to its own blocker. Put an interaction object with a collider near each one.
2. Duplicate **SyncedDoorCaller** into your own Assets folder if you want to edit the wiring. Assign the graph to the interaction objects. Keep the caller sync mode set to **None** and the door behavior set to **Manual**.
3. In the official Udon Graph, connect **Interact** to **Send Custom Event**. If you started with the supplied caller, disconnect and reconnect the flow wire to practice. Keep the **target** variable connected to the receiver and **action** connected to the event name. Compile the graph.
4. In each caller's Inspector, assign its own door's UdonBehaviour to **target**. Keep **action** set to `RequestOpen` for the exercise. Save the scene.

| Caller | Expected target | Actual target | Action |
|---|---|---|---|
| A | Door A's UdonBehaviour |  | RequestOpen |
| B | Door B's UdonBehaviour |  | RequestOpen |

In your test scene, assign both callers to A once and use the table to catch the shared target. Restore B's target. Undo and redo one caller wire, save, reopen and compile. Check both target references again.

## Local multiplayer

Use the official VRChat SDK **Build & Test** with two clients. In a fresh world, use A from the second client and verify that both clients see A open and B closed. Start a fresh local instance and repeat for B. Bring in a late client after B opens. It should see A closed and B open. Record live and late-join results separately. Keep your test world local or private.

## Find the reusable behavior

With an official Udon Graph open from the scene caller, choose **Xerox Find** and search for **Synced Door**. Select the unconnected Interact node and use **Open Synced Door Wiring** to review the receiver and action.
