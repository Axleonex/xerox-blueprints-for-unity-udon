# Xerox

Xerox adds node search and editable recipes to the official Udon Graph. Start with the [illustrated manual](https://github.com/Axleonex/xerox-blueprints-for-unity-udon/blob/main/docs/XEROX-MANUAL.md) or import the Two-Door Starter Scene to inspect a shared interaction.

## Install

In VRChat Creator Companion (VCC), install via the [1-click VPM listing](https://axleonex.github.io/xerox-blueprints-for-unity-udon/) (`https://axleonex.github.io/xerox-blueprints-for-unity-udon/index.json`). Or in Unity Package Manager, install via Git URL (`https://github.com/Axleonex/xerox-blueprints-for-unity-udon.git?path=/Packages/com.portalflow.xerox#v0.4.0`), **Add package from tarball** (selecting `com.portalflow.xerox-0.4.0.tgz` from GitHub Releases), or **Add package from disk**. The Two-Door Starter Scene requires the VRChat Worlds SDK. This release targets Unity 2022.3.22f1 and Worlds 3.10.6.

Select **Xerox** in Package Manager, expand **Samples**, and import **Two-Door Starter Scene**. See the imported QUICKSTART.md for graph wiring and multiplayer checks.

## Edit a museum effect

[Follow the Hearth Bloom lesson](https://github.com/Axleonex/xerox-blueprints-for-unity-udon/blob/main/docs/lessons/Effects.md#change-hearth-bloom) to adjust particle brightness and emission independently.

Included in `v0.4.0+` and the repository checkout. To explore the 48 museum exhibits, open the demo scene at `Assets/XeroxDistrict/Xerox Testing world.unity` in Edit Mode.

1. Double-click an effect asset in `Assets/XeroxMuseum/Designs`. Use **Fit** to frame the graph. The editor uses the Blueprint Inspired theme.
2. Follow **Radiance** to the surface output and **Sprite** to the particle mask. Adjust the **Spawn** rate or a colour. Right-click the canvas to add operations.
3. Choose **Compile and apply** and save the scene. The compiler writes the shader to `Assets/XeroxMuseum/Compiled` and updates the matching materials, particle system and Udon controls. Edit the graph to retain changes across recompiles.
4. Start ClientSim and press **PLAY** at the matching podium. The captioned Udon graph switches to the complete effect graph. **STOP** restores the preview and Udon graph.
5. Select **ZOOM** to inspect **UDON**, **EFFECT** or **PREVIEW** independently of playback. Use **+** and **-** for 1x to 32x zoom. Drag or scroll to pan, press **FIT** to see the full picture and **CLOSE** to return. These pictures show the supplied design and stay fixed when you edit the graph.

## Inspect a native behavior

1. Open **Window > PortalFlow > Xerox**. Select the sample's Synced Door contract, or create a contract and list the public event and variable types you expect.
2. Drag the Udon Graph asset or the exact UdonBehaviour component into **Udon target**. Choose **Inspect contract**. The result checks the available compiled snapshot and reports that freshness is unverified.
3. Choose **Open official Udon Graph** to edit and compile the native graph. Inspect again after compiling.

The editor window can validate the contract schema without the Worlds SDK. Install the SDK before importing the scene. Imported sample graphs and prefabs use the Worlds SDK. Keep the sample files together if you move them within Assets so their references remain intact.

## Insert a stock door call

1. Give each interaction object its own editable stock Udon Graph in Assets. Add an Interact node and leave its flow output free.
2. Open the graph from the caller component, select Interact, and choose **Window > PortalFlow > Xerox Door Call**.
3. Select the target Synced Door component and choose Open or Close. Review the receiver, event, and stock node sequence, then choose **Convert to Stock**.
4. Save the scene and graph. Repeat for the other door with a different target.

The graph stores stock nodes and the caller stores its own scene binding. The preview rejects a door already bound by another Xerox caller in the same scene. This version qualifies the conversion on Unity 2022.3.22f1 with Worlds SDK 3.10.6.

## Blueprint-inspired Udon Graph theme

Choose **Window > PortalFlow > Udon Graph Theme > Blueprint Inspired** to style all official Udon Graph windows, including stock graphs. The Soft Bubble look uses rounded, shaded headers, charcoal node bodies, soft shadows, and a dark graph grid. Title icons are controlled by the separate Node Title Icons preference. The menu checkmark shows your current preference. Choose it again to return to the stock look. The setting is stored in your Unity Editor preferences.

This theme covers the graph window. Unity's separate search popups and other editor windows keep their existing appearance. Verified on Unity 2022.3.22f1 and Worlds SDK 3.10.6.

## Node title icons

Choose **Window > PortalFlow > Udon Graph Theme > Node Title Icons** to show a small icon next to each node title in the official graph. The setting starts off and is saved in Unity Editor preferences. It works with the stock, Neon, and Blueprint Inspired palettes.

Title labels keep their native text measurement when icons are enabled.

## Node Finder

Choose **Xerox Find** in the official Udon Graph toolbar. Search by name, exact definition ID, or a phrase such as “wait three seconds”. Select a result to see its SDK pins and any authored guidance. Select a node and choose one of its ports to filter compatible stock results. Placement inserts a stock node for you to wire in the graph.

Search for **Synced Door** to open the existing wiring workflow, or import **Cooldown Recipe** from Package Manager and search for **Editable Cooldown** to insert a local copy. Direct placement is qualified on the reference SDK version listed above.

## Stock flow recipe preview

In an editable official Udon Graph, select **Xerox Find** and search for **Do Once**, **Do N Times**, **FlipFlop**, **Gate**, **Ordered MultiGate**, or **Integer Switch**. Review the generated name prefix and input events before insertion. The recipe adds editable stock nodes to the current graph. Call the generated Enter event and wire the stock Block at each output to the next operation.

Each copy owns its own variables and event names. Reset clears the recipe state. Gate starts closed. Ordered MultiGate advances through the chosen output count once, then waits for Reset. Integer Switch compares Input with the integers from zero to count minus one and uses the final Block as its default output.

The Finder also includes aliases and descriptions for selected stock math, data, timing, transform, physics, Animator, UI, and audio definitions. Compatibility notes explain the limits of the preview.
