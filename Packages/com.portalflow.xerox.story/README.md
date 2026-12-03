# Xerox Story Pack

Author a branching story in Unity and connect it to normal Udon events. The pack installs alongside Xerox and the VRChat Worlds SDK. The reference environment is Unity 2022.3.22f1, Worlds 3.10.6, and Xerox help.103.

## Create and play a story

1. Install Xerox and the Story Pack into a Worlds project. With local archives, add the Xerox archive first and then add the Story Pack archive in Package Manager.
2. Open **Window > Xerox > Story Pack**. Create the starter story or a new story asset. Edit nodes and wire their outputs. Save the asset, validate it, and bake a prefab under `Assets`.
3. Drag the prefab into the scene. Select the instance and choose **GameObject > Xerox > Create Story Interact Caller**. This generates a regular Udon Graph and an interactable object bound to that story instance. Adjust the caller's position and appearance in the scene.
4. To use an existing Udon Graph, connect its event to stock **Send Custom Event**, assign the story's backing Udon behaviour as the target, and use `StartStory` as the event name. Enable **Auto Start** on the story asset to begin automatically.
5. To trigger a world action, give the story a **Signal** node with the name of a custom Udon event. Assign the story player's **Signal Target** to the receiver's Udon behaviour in the scene. Wire that event to the desired stock actions. An optional **Completion Event** runs on the same receiver when the story ends.

Keep the generated player and UI bindings on a prefab you rebake. Use the prefab instance to set scene receiver references. Each viewer has local story state. When checkpointing is enabled, instances of the same story need distinct persistence **Slot** values if their progress should be separate.

## Enter a story node from Udon Graph

1. Open your graph in the official **Udon Graph**. In **Xerox Find**, search for **Story Pack Dialogue**, **Story Pack Choice**, **Story Pack Branch**, or another Story Pack node type.
2. Choose a Story asset and the node you want to enter. Click **Insert Story Node**.
3. Connect an event such as **Interact** to the inserted **Is Valid** node. On the caller's Udon Behaviour, assign the new **Xerox Story … Player** variable to the matching baked Story Player's Udon Behaviour.
4. Save your graph and scene. The inserted stock nodes send a local entry request to the player. The story then follows its authored wires. A Choice shows its buttons, and a Branch evaluates the story's variables.

Write dialogue, choice labels, and branch conditions in the Story asset. Reapply the baked story data to the target player after editing. Entries point to stable node IDs, so editing text or moving the node leaves existing Udon callers connected.

## Move an existing graph

Open the Xerox legacy story import command. Choose the entry and any linked legacy graphs. Legacy assets can also be supplied as GraphJson exported to JSON. Keep referenced Unity media in the project with its original IDs. The importer validates the compiled story before saving a new asset and reports source features it cannot preserve.

## Source

The local story interpreter, checkpoint logic and prefab UI are adapted from the existing PortalFlow Visual Novel for VRChat package in this workspace. The Story Pack uses the GPL-3.0 license inherited from that work.
