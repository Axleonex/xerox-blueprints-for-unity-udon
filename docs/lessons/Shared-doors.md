# Test two shared doors

**Goal.** A visitor opens door B. Both players see B open, A stays closed, and a later visitor sees the same state.

Use the [base Xerox package](../XEROX-MANUAL.md#install-xerox) in a test Worlds project. The **Two-Door Starter Scene** is a separate sample. You can inspect the wiring alone. To test synchronization, use the SDK’s local **Build & Test** with multiple clients.

## Inspect the ready-made sample

1. In Unity, open **Window → Package Manager**.
2. Select **Xerox** and expand **Samples**.
3. Import **Two-Door Starter Scene**. Open `TwoDoorStarter.unity` from the imported sample under `Assets/Samples`.
4. Select **Open Door A**. In its Udon Behaviour, choose **Open Udon Graph**.
5. Follow **Interact** to **Send Custom Event**. The button sends a named request to a door.
6. Check both callers in the Inspector against this table.

| Button | Target component | Action |
| --- | --- | --- |
| Open Door A | Door A’s Udon Behaviour | `RequestOpen` |
| Open Door B | Door B’s Udon Behaviour | `RequestOpen` |

**Why separate targets matter.** Both doors use the same graph. Each instance has its own `isOpen` state and visual object. The owner writes the synchronized state. Other players send requests to the owner.

## Run three checks

Keep the test local. Record what each client sees rather than inferring a network result from a single editor window.

1. Launch two clients through [SDK Build & Test](https://creators.vrchat.com/worlds/udon/using-build-test/). Confirm both doors start closed.
2. In the second client, press **Open Door A**. Both clients should show A open and B closed.
3. Start a fresh two-client instance. Press **Open Door B**. Both clients should show A closed and B open.
4. Join that same instance with a third client. Check for a closed A and an open B before touching a button.

**If both buttons open A**, inspect B’s target before changing the shared graph. **If the late arrival sees B closed**, check the door’s sync mode and the object assigned to its visual.

**Try it yourself.** In a scene copy, point both buttons at A. Set the second caller’s action to `RequestClose`. Test the first button, then the second. A should open and close while B stays shut. Restore the second target to B and its action to `RequestOpen`. Save, reopen and repeat the B test.

[Wire the prefab in your own scene](../../Packages/com.portalflow.xerox/Samples~/Two-Door%20Starter%20Scene/QUICKSTART.md#wire-two-doors-in-your-world) · [Manual](../XEROX-MANUAL.md)
