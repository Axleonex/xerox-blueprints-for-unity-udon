# Wiring native Udon with Xerox

## Set up the editor

1. Open a VRChat Worlds project in the Unity version supported by its Worlds SDK. Install Xerox in Unity Package Manager with **Add package from disk** and choose the base Xerox package's `package.json`, or choose **Install package from tarball** for the Xerox archive.
2. Select an active GameObject in the scene and add an **Udon Behaviour**. Create a graph using its program source menu or **Assets → Create → VRChat → Udon → Udon Graph Program Asset**. Assign the graph to the behaviour and open it. For a player-facing Interact, use a Collider on the same object and set Interaction Text and Proximity so the player can reach the intended target.
3. Choose **Xerox Find** in the graph toolbar. Search a concrete operation such as `ParticleSystem Emit`. Select the installed placeable result and check its pin types. Blueprint or Bolt search matches can suggest equivalents. The graph runs the native Udon definitions you place. This Xerox release enables its direct placement on Unity 2022.3.22f1 with Worlds SDK 3.10.6. If placement is unavailable, use the official graph's **Create Node** search to add the installed native node manually.

A stock-editor workflow supports every starter. If you already have a compatible Xerox MCP bridge configured, it can inspect or edit supported native nodes. Preview a bounded edit, apply it against the inspected revision, and inspect the compiled graph. Use the Unity editor for variable declarations, artwork, and Inspector bindings.

## Connect and bind

- Use the Udon graph's blackboard to declare typed variables. Mark scene bindings public and assign them on the **scene instance's Udon Behaviour** Inspector. `ParticleSystem` binds to the emitter component, `Transform` binds to the pose or anchor, and `GameObject` binds to the visible object. Use the blackboard and native editor to add **Get Variable** and **Set Variable** nodes.
- Connect flow ports from the event through actions in execution order. Connect value ports to the corresponding typed inputs. For instance methods, the receiver pin needs the object that should receive the operation.
- For player interaction, wire **Interact** on the controller itself. For external controls, use a named **Custom Event** and pass its name exactly to `SendCustomEvent` on the target Udon Behaviour. A scene button or a separate Interact caller can send that event. Use two custom events when start and stop should have different callers.
- Store state and deadlines in private graph variables. Keep the controller GameObject active while hiding or resetting the effect. For a local effect, use local events and set the behaviour's **Synchronization** to **None**. For a shared persistent loop, define who can change the state and how clients apply it on deserialization. Check ownership and late join separately.

| Operation | Receiver and input | Native definition on the reference SDK |
|---|---|---|
| Emit a burst | `ParticleSystem`, then `Int32` count | `UnityEngineParticleSystem.__Emit__SystemInt32__SystemVoid` |
| Start an emitter | `ParticleSystem` | `UnityEngineParticleSystem.__Play__SystemVoid` |
| Stop emission and let live particles expire | `ParticleSystem` | `UnityEngineParticleSystem.__Stop__SystemVoid` |
| Clear existing particles | `ParticleSystem`, then `Boolean` include children | `UnityEngineParticleSystem.__Clear__SystemBoolean__SystemVoid` |
| Show or hide a cosmetic layer | `GameObject`, then `Boolean` active | `UnityEngineGameObject.__SetActive__SystemBoolean__SystemVoid` |
| Read or write world position | `Transform` and `Vector3` for the setter | `UnityEngineTransform.__get_position__UnityEngineVector3` / `UnityEngineTransform.__set_position__UnityEngineVector3__SystemVoid` |
| Read or write world rotation | `Transform` and `Quaternion` for the setter | `UnityEngineTransform.__get_rotation__UnityEngineQuaternion` / `UnityEngineTransform.__set_rotation__UnityEngineQuaternion__SystemVoid` |
| Read the world clock for local scheduling | Static property returning `Single` | `UnityEngineTime.__get_time__SystemSingle` |

Search by operation and verify the installed overload. If your SDK offers `Stop(Boolean, ParticleSystemStopBehavior)`, choose `StopEmitting` to leave a tail or `StopEmittingAndClear` to cut it. `Clear` removes current particles. For a looping emitter, stop emission before clearing if the graph needs to keep it stopped.

## Route an Interact button to another graph

Create one reusable native caller graph. In its blackboard, add public `target` (`UdonBehaviour` in the type picker, serialized as `IUdonEventReceiver`) and `eventName` (`String`). Wire `Interact` into the flow input of `SendCustomEvent`. Wire the `target` getter to its receiver and the `eventName` getter to its string input. The stock definition is `VRCUdonCommonInterfacesIUdonEventReceiver.__SendCustomEvent__SystemString__SystemVoid`.

Create a reachable Cube with its Collider enabled and add an Udon Behaviour that uses this caller graph. In its Inspector, assign the effect controller's Udon Behaviour to `target` and enter the matching custom event name. Duplicate the button and change `eventName` for each action. The instances share one caller graph and retain their own Inspector values.

## Check the result

- Confirm each event flows into every expected action. Compile and save. Reopen the graph and compare the saved getters and input connections.
- Save the scene and check each public slot on the active Udon Behaviour. A graph can compile with an empty scene reference.
- Open **Show Control Panel** from the **VRChat SDK** menu and select **Builder** and use **Build & Test** for local client behavior. Check the trigger first, then check placement, repeat, and cleanup. Look for Udon exceptions as well as the visible result. Editor particle preview verifies appearance independently of Udon. Build & Test verifies the control graph in the client.

[VRChat Udon Graph](https://creators.vrchat.com/worlds/udon/graph/) · [Unity ParticleSystem.Stop](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ParticleSystem.Stop.html)
