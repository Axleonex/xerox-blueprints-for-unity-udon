# Designing effects from stock Unity components

Start with the silhouette, motion, and end state. Assemble a few clearly named layers in one prefab. Use Unity primitives, newly authored materials, Particle Systems, and simple animations as building blocks. Preview each layer before wiring it to a graph.

| Desired effect | Build the visual layer in Unity | Control it in native Udon |
|---|---|---|
| Hit, muzzle flash, sparks | Short bright burst plus stretched sparks. Add a second emitter for smoke with a longer lifetime | Move or orient the anchor, then emit each layer with a bounded count |
| Smoke, fire, or a vent | A loop with size and alpha curves. Use Noise for drift and a second low-rate emitter for embers | Play or Stop, and decide whether the tail fades or clears |
| Ground sweep or slash | Fan-shaped particles, a series of locally placed streaks, or a stretched billboard layer. Broaden the silhouette with overlapping thin primitives | Copy world position and rotation from a surface anchor, then fire the layers |
| Shield, dome, or warning zone | A Sphere or thin Cylinder with a suitable material. Pair it with short contact sparks | Toggle the surface and emit a separate burst at the contact anchor |
| Beam or trail | A stretched Cylinder, a Line Renderer with authored endpoints, a Trail Renderer on a moving object, or Particle System Trails | Drive a placed object or animation. Verify endpoint setters in the installed SDK before wiring dynamic endpoints |
| Falling projectile or meteor | A Sphere or mesh particle on an authored path, a world-space trail, a ground warning, and impact particles | Use explicit warning, motion, and impact phases. Reset the active phase on cancel or rearm |
| Orb, pickup, or portal | A primitive or a cluster of moving meshes, a looping mote system, and an optional pulse animation | Show the idle loop, trigger pickup or entry, stop or clear the loop, then reset the state as needed |

Use **World** simulation when a particle should stay where it was emitted as the source moves. Use **Local** when the entire effect should follow the object's pose. Test by moving the source while particles are alive. Preview colors at gameplay distance and verify that the material reads the particles' vertex colors.

Author unsupported appearance controls as prepared prefab variants or Animator states. A material parameter can be driven explicitly when that setter exists in the installed SDK and the material instance is safe to change. Keep gameplay hit decisions in the world logic. Particle collision and sub-emitters can provide cosmetic follow-up effects.

## Platform and performance

Start with small limits and finite lifetimes. Estimate a steady loop's active count as emission rate times lifetime, then add any burst overlaps and cap the emitter with **Max Particles**. Watch overlapping transparency, trail meshes, collision, bounds, and multiple active instances at gameplay distance. Run the actual platform build before claiming platform support. For a shared effect, test two viewers and check late-join behavior for persistent state.

[Unity Particle System modules](https://docs.unity3d.com/2022.3/Documentation/Manual/ParticleSystemModules.html) · [VRChat allowlisted world components](https://creators.vrchat.com/worlds/whitelisted-world-components/)
