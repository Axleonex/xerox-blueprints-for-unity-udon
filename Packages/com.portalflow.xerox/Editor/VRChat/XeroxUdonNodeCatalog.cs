using System;
using System.Collections.Generic;
using System.Linq;
using PortalFlow.Xerox.Editor;
using UnityEditor;
using VRC.Udon.Editor;
using VRC.Udon.Graph;

namespace PortalFlow.Xerox.VRChat.Editor
{
    [InitializeOnLoad]
    public static class XeroxUdonNodeCatalog
    {
        private const string OffMeshPrefix = "UnityEngineAIOffMeshLink.";
        private const string OffMeshReference = "Reference only for Worlds SDK 3.10.6. The tested Windows VRChat client could not access the configured OffMeshLink, either by its graph binding or by stock component lookup.";
        private static readonly HashSet<string> OffMeshReferenceSignatures = new HashSet<string>(StringComparer.Ordinal)
        {
            "__GetComponentInChildren__SystemType_SystemBoolean__UnityEngineComponent",
            "__GetComponentInChildren__SystemType__UnityEngineComponent",
            "__GetComponentInParent__SystemType_SystemBoolean__UnityEngineComponent",
            "__GetComponentInParent__SystemType__UnityEngineComponent",
            "__GetComponent__SystemString__UnityEngineComponent",
            "__GetComponent__SystemType__UnityEngineComponent",
            "__GetComponentsInChildren__SystemType_SystemBoolean__UnityEngineComponentArray",
            "__GetComponentsInChildren__SystemType__UnityEngineComponentArray",
            "__GetComponentsInParent__SystemType_SystemBoolean__UnityEngineComponentArray",
            "__GetComponentsInParent__SystemType__UnityEngineComponentArray",
            "__GetComponents__SystemType__UnityEngineComponentArray",
            "__Equals__SystemObject__SystemBoolean",
            "__GetHashCode__SystemInt32",
            "__GetInstanceID__SystemInt32",
            "__GetType__SystemType",
            "__ToString__SystemString",
            "__UpdatePositions__SystemVoid",
            "__get_activated__SystemBoolean",
            "__get_area__SystemInt32",
            "__get_autoUpdatePositions__SystemBoolean",
            "__get_biDirectional__SystemBoolean",
            "__get_costOverride__SystemSingle",
            "__get_enabled__SystemBoolean",
            "__get_endTransform__UnityEngineTransform",
            "__get_gameObject__UnityEngineGameObject",
            "__get_isActiveAndEnabled__SystemBoolean",
            "__get_name__SystemString",
            "__get_occupied__SystemBoolean",
            "__get_startTransform__UnityEngineTransform",
            "__get_transform__UnityEngineTransform",
            "__set_activated__SystemBoolean__SystemVoid",
            "__set_area__SystemInt32__SystemVoid",
            "__set_autoUpdatePositions__SystemBoolean__SystemVoid",
            "__set_biDirectional__SystemBoolean__SystemVoid",
            "__set_costOverride__SystemSingle__SystemVoid",
            "__set_enabled__SystemBoolean__SystemVoid",
            "__set_endTransform__UnityEngineTransform__SystemVoid",
            "__set_name__SystemString__SystemVoid",
            "__set_startTransform__UnityEngineTransform__SystemVoid",
        };

        private const string ConstraintLockReference = "Reference only for Worlds SDK 3.10.6. This constraint remains locked in Play Mode. Setting Locked to false did not change it in the tested Windows VRChat client.";
        private static readonly HashSet<string> ConstraintLockSetters = new HashSet<string>(StringComparer.Ordinal)
        {
            "UnityEngineAnimationsAimConstraint.__set_locked__SystemBoolean__SystemVoid",
            "UnityEngineAnimationsLookAtConstraint.__set_locked__SystemBoolean__SystemVoid",
            "UnityEngineAnimationsParentConstraint.__set_locked__SystemBoolean__SystemVoid",
            "UnityEngineAnimationsPositionConstraint.__set_locked__SystemBoolean__SystemVoid",
            "UnityEngineAnimationsRotationConstraint.__set_locked__SystemBoolean__SystemVoid",
            "UnityEngineAnimationsScaleConstraint.__set_locked__SystemBoolean__SystemVoid",
        };

        private static readonly Dictionary<string, string> RuntimeBehaviorNotices = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["UnityEngineTrailRenderer.__GetPositions__UnityEngineVector3Array__SystemInt32"] = "On Worlds SDK 3.10.6, connect a preallocated Vector3 array to the positions input. Leave the array output pin disconnected. After the call, read the same input array using the integer count.",
            ["UnityEngineTrailRenderer.__GetVisiblePositions__UnityEngineVector3Array__SystemInt32"] = "On Worlds SDK 3.10.6, connect a preallocated Vector3 array to the positions input. Leave the array output pin disconnected. After the call, read the same input array using the integer count.",
            ["UnityEngineTexture3D.__ctor__SystemInt32_SystemInt32_SystemInt32_UnityEngineTextureFormat_SystemBoolean_SystemBoolean__UnityEngineTexture3D"] = "Set createUninitialized to false. VRChat's Udon runtime rejects true and halts the behaviour.",
            ["UnityEngineRigidbody2D.__get_worldCenterOfMass__UnityEngineVector2"] = "Set the Rigidbody2D local center of mass in Udon before reading the world center. Both runtime readbacks matched Unity controls. The tested saved-scene setup did not reproduce those values.",
            ["UnityEngineRigidbody.__get_detectCollisions__SystemBoolean"] = "Set Detect Collisions at runtime before relying on its initial value. Local VRChat verified both false and true after explicit Udon writes. A false value set before saving was not retained in the tested scene.",
            ["UnityEngineSpriteRenderer.__HasPropertyBlock__SystemBoolean"] = "With a sprite assigned, this can stay true after clearing. A true result can include renderer-managed state. Read back the specific property value if you need to confirm your write.",
            ["UnityEngineBillboardRenderer.__GetPropertyBlock__UnityEngineMaterialPropertyBlock_SystemInt32__SystemVoid"] = "Assign a material to the Billboard Asset and the renderer. Local VRChat verified material index 0 with one saved slot. Check the saved material slots before using another index.",
            ["UnityEngineBillboardRenderer.__SetPropertyBlock__UnityEngineMaterialPropertyBlock_SystemInt32__SystemVoid"] = "Assign a material to the Billboard Asset and the renderer. Local VRChat verified material index 0 with one saved slot. Check the saved material slots before using another index.",
            ["UnityEngineSpriteRenderer.__GetPropertyBlock__UnityEngineMaterialPropertyBlock_SystemInt32__SystemVoid"] = "Use material index 0 for a SpriteRenderer with one saved material slot. Local VRChat verified indexed read and write at index 0. Assign materials in the Inspector and check the saved scene before using another index.",
            ["UnityEngineSpriteRenderer.__SetPropertyBlock__UnityEngineMaterialPropertyBlock_SystemInt32__SystemVoid"] = "Use material index 0 for a SpriteRenderer with one saved material slot. Local VRChat verified indexed read and write at index 0. Assign materials in the Inspector and check the saved scene before using another index.",
        };

        private static readonly Dictionary<string, string> SortingLayerGetterNotices = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["UnityEngineBillboardRenderer.__get_sortingLayerID__SystemInt32"] = "Local VRChat returned the Default layer or ID 0 for both configured custom layers. Default readback passed.",
            ["UnityEngineBillboardRenderer.__get_sortingLayerName__SystemString"] = "Local VRChat returned the Default layer or ID 0 for both configured custom layers. Default readback passed.",
            ["UnityEngineCanvas.__get_sortingLayerID__SystemInt32"] = "Canvas retained both configured custom sorting-layer IDs in local VRChat. The companion name getter returned <unknown layer> for those IDs.",
            ["UnityEngineCanvas.__get_sortingLayerName__SystemString"] = "Local VRChat returned Default on the Default layer and <unknown layer> for both custom-layer IDs.",
            ["UnityEngineLineRenderer.__get_sortingLayerID__SystemInt32"] = "Local VRChat returned the Default layer or ID 0 for both configured custom layers. Default readback passed.",
            ["UnityEngineLineRenderer.__get_sortingLayerName__SystemString"] = "Local VRChat returned the Default layer or ID 0 for both configured custom layers. Default readback passed.",
            ["UnityEngineMeshRenderer.__get_sortingLayerID__SystemInt32"] = "Local VRChat returned the Default layer or ID 0 for both configured custom layers. Default readback passed.",
            ["UnityEngineMeshRenderer.__get_sortingLayerName__SystemString"] = "Local VRChat returned the Default layer or ID 0 for both configured custom layers. Default readback passed.",
            ["UnityEngineParticleSystemRenderer.__get_sortingLayerID__SystemInt32"] = "Local VRChat returned the Default layer or ID 0 for both configured custom layers. Default readback passed.",
            ["UnityEngineParticleSystemRenderer.__get_sortingLayerName__SystemString"] = "Local VRChat returned the Default layer or ID 0 for both configured custom layers. Default readback passed.",
            ["UnityEngineRenderer.__get_sortingLayerID__SystemInt32"] = "Local VRChat returned the Default layer or ID 0 for both configured custom layers. Default readback passed.",
            ["UnityEngineRenderer.__get_sortingLayerName__SystemString"] = "Local VRChat returned the Default layer or ID 0 for both configured custom layers. Default readback passed.",
            ["UnityEngineSkinnedMeshRenderer.__get_sortingLayerID__SystemInt32"] = "Local VRChat returned the Default layer or ID 0 for both configured custom layers. Default readback passed.",
            ["UnityEngineSkinnedMeshRenderer.__get_sortingLayerName__SystemString"] = "Local VRChat returned the Default layer or ID 0 for both configured custom layers. Default readback passed.",
            ["UnityEngineSpriteRenderer.__get_sortingLayerID__SystemInt32"] = "Local VRChat returned the Default layer or ID 0 for both configured custom layers. Default readback passed.",
            ["UnityEngineSpriteRenderer.__get_sortingLayerName__SystemString"] = "Local VRChat returned the Default layer or ID 0 for both configured custom layers. Default readback passed.",
            ["UnityEngineTrailRenderer.__get_sortingLayerID__SystemInt32"] = "Local VRChat returned the Default layer or ID 0 for both configured custom layers. Default readback passed.",
            ["UnityEngineTrailRenderer.__get_sortingLayerName__SystemString"] = "Local VRChat returned the Default layer or ID 0 for both configured custom layers. Default readback passed.",
        };

        private static readonly Dictionary<string, string> RuntimeReferenceNotices = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["UnityEngineBoxCollider2D.__GetShapes__UnityEnginePhysicsShapeGroup2D_SystemInt32_SystemInt32__SystemInt32"] = "This call requires a live PhysicsShapeGroup2D. The pinned Udon Graph registry exposes no node that creates one, and an editor-serialized value was invalid when passed to Rigidbody2D.GetShapes.",
            ["UnityEngineBoxCollider2D.__GetShapes__UnityEnginePhysicsShapeGroup2D__SystemInt32"] = "This call requires a live PhysicsShapeGroup2D. The pinned Udon Graph registry exposes no node that creates one, and an editor-serialized value was invalid when passed to Rigidbody2D.GetShapes.",
            ["UnityEngineCapsuleCollider2D.__GetShapes__UnityEnginePhysicsShapeGroup2D_SystemInt32_SystemInt32__SystemInt32"] = "This call requires a live PhysicsShapeGroup2D. The pinned Udon Graph registry exposes no node that creates one, and an editor-serialized value was invalid when passed to Rigidbody2D.GetShapes.",
            ["UnityEngineCapsuleCollider2D.__GetShapes__UnityEnginePhysicsShapeGroup2D__SystemInt32"] = "This call requires a live PhysicsShapeGroup2D. The pinned Udon Graph registry exposes no node that creates one, and an editor-serialized value was invalid when passed to Rigidbody2D.GetShapes.",
            ["UnityEngineCircleCollider2D.__GetShapes__UnityEnginePhysicsShapeGroup2D_SystemInt32_SystemInt32__SystemInt32"] = "This call requires a live PhysicsShapeGroup2D. The pinned Udon Graph registry exposes no node that creates one, and an editor-serialized value was invalid when passed to Rigidbody2D.GetShapes.",
            ["UnityEngineCircleCollider2D.__GetShapes__UnityEnginePhysicsShapeGroup2D__SystemInt32"] = "This call requires a live PhysicsShapeGroup2D. The pinned Udon Graph registry exposes no node that creates one, and an editor-serialized value was invalid when passed to Rigidbody2D.GetShapes.",
            ["UnityEngineCollider2D.__GetShapes__UnityEnginePhysicsShapeGroup2D_SystemInt32_SystemInt32__SystemInt32"] = "This call requires a live PhysicsShapeGroup2D. The pinned Udon Graph registry exposes no node that creates one, and an editor-serialized value was invalid when passed to Rigidbody2D.GetShapes.",
            ["UnityEngineCollider2D.__GetShapes__UnityEnginePhysicsShapeGroup2D__SystemInt32"] = "This call requires a live PhysicsShapeGroup2D. The pinned Udon Graph registry exposes no node that creates one, and an editor-serialized value was invalid when passed to Rigidbody2D.GetShapes.",
            ["UnityEngineCompositeCollider2D.__GetShapes__UnityEnginePhysicsShapeGroup2D_SystemInt32_SystemInt32__SystemInt32"] = "This call requires a live PhysicsShapeGroup2D. The pinned Udon Graph registry exposes no node that creates one, and an editor-serialized value was invalid when passed to Rigidbody2D.GetShapes.",
            ["UnityEngineCompositeCollider2D.__GetShapes__UnityEnginePhysicsShapeGroup2D__SystemInt32"] = "This call requires a live PhysicsShapeGroup2D. The pinned Udon Graph registry exposes no node that creates one, and an editor-serialized value was invalid when passed to Rigidbody2D.GetShapes.",
            ["UnityEngineEdgeCollider2D.__GetShapes__UnityEnginePhysicsShapeGroup2D_SystemInt32_SystemInt32__SystemInt32"] = "This call requires a live PhysicsShapeGroup2D. The pinned Udon Graph registry exposes no node that creates one, and an editor-serialized value was invalid when passed to Rigidbody2D.GetShapes.",
            ["UnityEngineEdgeCollider2D.__GetShapes__UnityEnginePhysicsShapeGroup2D__SystemInt32"] = "This call requires a live PhysicsShapeGroup2D. The pinned Udon Graph registry exposes no node that creates one, and an editor-serialized value was invalid when passed to Rigidbody2D.GetShapes.",
            ["UnityEnginePolygonCollider2D.__GetShapes__UnityEnginePhysicsShapeGroup2D_SystemInt32_SystemInt32__SystemInt32"] = "This call requires a live PhysicsShapeGroup2D. The pinned Udon Graph registry exposes no node that creates one, and an editor-serialized value was invalid when passed to Rigidbody2D.GetShapes.",
            ["UnityEnginePolygonCollider2D.__GetShapes__UnityEnginePhysicsShapeGroup2D__SystemInt32"] = "This call requires a live PhysicsShapeGroup2D. The pinned Udon Graph registry exposes no node that creates one, and an editor-serialized value was invalid when passed to Rigidbody2D.GetShapes.",
            ["UnityEngineRigidbody2D.__GetShapes__UnityEnginePhysicsShapeGroup2D__SystemInt32"] = "This call requires a live PhysicsShapeGroup2D. The pinned Udon Graph registry exposes no node that creates one, and an editor-serialized value was invalid when passed to Rigidbody2D.GetShapes.",
            ["UnityEngineRigidbody.__SetDensity__SystemSingle__SystemVoid"] = "Local VRChat left mass unchanged for both tested box colliders, including after a half-second delay. Set Rigidbody mass directly when you need a specific mass.",
            ["UnityEngineBillboardRenderer.__set_sortingLayerID__SystemInt32__SystemVoid"] = "Local VRChat did not apply either tested custom sorting layer. Writing Default read back Default or 0 without demonstrating a change.",
            ["UnityEngineBillboardRenderer.__set_sortingLayerName__SystemString__SystemVoid"] = "Local VRChat did not apply either tested custom sorting layer. Writing Default read back Default or 0 without demonstrating a change.",
            ["UnityEngineCanvas.__set_sortingLayerID__SystemInt32__SystemVoid"] = "Local VRChat did not apply either tested custom sorting layer. Writing Default read back Default or 0 without demonstrating a change.",
            ["UnityEngineCanvas.__set_sortingLayerName__SystemString__SystemVoid"] = "Local VRChat did not apply either tested custom sorting layer. Writing Default read back Default or 0 without demonstrating a change.",
            ["UnityEngineLineRenderer.__set_sortingLayerID__SystemInt32__SystemVoid"] = "Local VRChat did not apply either tested custom sorting layer. Writing Default read back Default or 0 without demonstrating a change.",
            ["UnityEngineLineRenderer.__set_sortingLayerName__SystemString__SystemVoid"] = "Local VRChat did not apply either tested custom sorting layer. Writing Default read back Default or 0 without demonstrating a change.",
            ["UnityEngineMeshRenderer.__set_sortingLayerID__SystemInt32__SystemVoid"] = "Local VRChat did not apply either tested custom sorting layer. Writing Default read back Default or 0 without demonstrating a change.",
            ["UnityEngineMeshRenderer.__set_sortingLayerName__SystemString__SystemVoid"] = "Local VRChat did not apply either tested custom sorting layer. Writing Default read back Default or 0 without demonstrating a change.",
            ["UnityEngineParticleSystemRenderer.__set_sortingLayerID__SystemInt32__SystemVoid"] = "Local VRChat did not apply either tested custom sorting layer. Writing Default read back Default or 0 without demonstrating a change.",
            ["UnityEngineParticleSystemRenderer.__set_sortingLayerName__SystemString__SystemVoid"] = "Local VRChat did not apply either tested custom sorting layer. Writing Default read back Default or 0 without demonstrating a change.",
            ["UnityEngineRenderer.__set_sortingLayerID__SystemInt32__SystemVoid"] = "Local VRChat did not apply either tested custom sorting layer. Writing Default read back Default or 0 without demonstrating a change.",
            ["UnityEngineRenderer.__set_sortingLayerName__SystemString__SystemVoid"] = "Local VRChat did not apply either tested custom sorting layer. Writing Default read back Default or 0 without demonstrating a change.",
            ["UnityEngineSkinnedMeshRenderer.__set_sortingLayerID__SystemInt32__SystemVoid"] = "Local VRChat did not apply either tested custom sorting layer. Writing Default read back Default or 0 without demonstrating a change.",
            ["UnityEngineSkinnedMeshRenderer.__set_sortingLayerName__SystemString__SystemVoid"] = "Local VRChat did not apply either tested custom sorting layer. Writing Default read back Default or 0 without demonstrating a change.",
            ["UnityEngineSpriteRenderer.__set_sortingLayerID__SystemInt32__SystemVoid"] = "Local VRChat did not apply either tested custom sorting layer. Writing Default read back Default or 0 without demonstrating a change.",
            ["UnityEngineSpriteRenderer.__set_sortingLayerName__SystemString__SystemVoid"] = "Local VRChat did not apply either tested custom sorting layer. Writing Default read back Default or 0 without demonstrating a change.",
            ["UnityEngineTrailRenderer.__set_sortingLayerID__SystemInt32__SystemVoid"] = "Local VRChat did not apply either tested custom sorting layer. Writing Default read back Default or 0 without demonstrating a change.",
            ["UnityEngineTrailRenderer.__set_sortingLayerName__SystemString__SystemVoid"] = "Local VRChat did not apply either tested custom sorting layer. Writing Default read back Default or 0 without demonstrating a change.",
            ["UnityEngineRectTransform.__get_drivenByObject__UnityEngineObject"] = "The tested Windows VRChat client returned null for an active ContentSizeFitter after the RectTransform resized. Bind the configured layout component explicitly and read Behaviour.enabled when its activation matters.",
            ["UnityEngineWheelCollider.__ClosestPoint__UnityEngineVector3__UnityEngineVector3"] = "In the tested Windows VRChat client, grounded WheelCollider.ClosestPoint returned the supplied point. Use a BoxCollider shape for a closest surface point.",
            ["UnityEngineWheelCollider.__Raycast__UnityEngineRay_UnityEngineRaycastHitRef_SystemSingle__SystemBoolean"] = "In the tested Windows VRChat client, two grounded wheels had no hit from the side rays while the BoxCollider controls hit. Use WheelCollider.GetGroundHit for road contact or a BoxCollider for surface ray tests.",
            ["UnityEngineWheelCollider.__get_bounds__UnityEngineBounds"] = "The tested Windows VRChat client returned zero-size bounds with the expected center for both grounded wheels. Read the wheel Transform position for its location or use BoxCollider bounds for a solid volume.",
            ["UnityEngineCanvas.__get_cachedSortingLayerValue__SystemInt32"] = "The tested Windows VRChat client kept both custom Canvas layer IDs and returned the Default cached value for both. Use Canvas.sortingOrder to establish order within a shared sorting layer.",
            ["UnityEngineMaterial.__HasBuffer__SystemInt32__SystemBoolean"] = "The tested Windows client reported false for declared, unbound structured buffers. The pinned stock registry lacks the matching allocation and binding calls. For an ordinary Udon-controlled material setting, expose a float property and check it with Material.HasFloat.",
            ["UnityEngineMaterial.__HasBuffer__SystemString__SystemBoolean"] = "The tested Windows client reported false for declared, unbound structured buffers. The pinned stock registry lacks the matching allocation and binding calls. For an ordinary Udon-controlled material setting, expose a float property and check it with Material.HasFloat.",
            ["UnityEngineMaterial.__HasConstantBuffer__SystemInt32__SystemBoolean"] = "The tested Windows client reported false for declared, unbound constant buffers. The pinned stock registry lacks the matching allocation and binding calls. For an ordinary Udon-controlled material setting, expose a float property and check it with Material.HasFloat.",
            ["UnityEngineMaterial.__HasConstantBuffer__SystemString__SystemBoolean"] = "The tested Windows client reported false for declared, unbound constant buffers. The pinned stock registry lacks the matching allocation and binding calls. For an ordinary Udon-controlled material setting, expose a float property and check it with Material.HasFloat.",
            ["UnityEngineGizmos.__get_probeSize__SystemSingle"] = "Reads the scale used for Unity Editor Light Probe previews. To show a marker in a VRChat world, size a visible object through Transform.localScale.",
            ["UnityEngineCamera.__get_previousViewProjectionMatrix__UnityEngineMatrix4x4"] = "Reads Unity camera history. The previous view-projection matrix stayed fixed while both test cameras moved in the pinned Windows VRChat client. For world effects that need a prior pose, store Camera.worldToCameraMatrix once per rendered frame. Read the saved matrix before updating it. Cache Camera.projectionMatrix separately when the effect needs the prior projection.",
            ["UnityEngineAudioSource.__SetSpatializerFloat__SystemInt32_SystemSingle__SystemBoolean"] = "Writes an indexed setting to the active native spatializer. In the tested Windows VRChat client, writes to indices 0 and 7 read back in the same event and reverted on the next frame. Configure persistent VRC Spatial Audio Source settings in the Inspector. Use Get Spatializer Float to inspect a tested index and AudioSource.spatialBlend to set the 2D or 3D mix.",
            ["UnityEngineRectTransform.__ForceUpdateRectTransforms__SystemVoid"] = "Recalculates RectTransform internal data. In the tested Windows VRChat world, resizing and anchor changes already applied and this call did not run queued content layout. For an immediate layout update, rebuild the affected layout root and then run Canvas Force Update Canvases. In the tested layout, that sequence changed the width from 120 to 190.",
            ["UnityEngineUIImage.__DisableSpriteOptimizations__SystemVoid"] = "Clears pending Image sprite layout and material optimization flags. The tested stock Image swaps matched without it. Native callback changes required a custom Image subclass that deferred dirty work. Assign the Sprite normally. Use Image Set Layout Dirty or Image Set Material Dirty when that work needs an explicit refresh.",
            ["UnityEngineUIGraphic.__SetRaycastDirty__SystemVoid"] = "Refreshes a graphic's eligibility for UI raycasts. Ordinary graphics in the local Windows VRChat tests already routed clicks correctly after animation. A custom Image callback that deferred the update showed a separate effect in native Unity. Set Raycast Target on the graphic to control whether it catches clicks or lets them reach the control behind it.",
            ["UnityEngineUIImage.__SetRaycastDirty__SystemVoid"] = "Refreshes a graphic's eligibility for UI raycasts. Ordinary graphics in the local Windows VRChat tests already routed clicks correctly after animation. A custom Image callback that deferred the update showed a separate effect in native Unity. Set Raycast Target on the graphic to control whether it catches clicks or lets them reach the control behind it.",
            ["UnityEngineUIMaskableGraphic.__SetRaycastDirty__SystemVoid"] = "Refreshes a graphic's eligibility for UI raycasts. Ordinary graphics in the local Windows VRChat tests already routed clicks correctly after animation. A custom Image callback that deferred the update showed a separate effect in native Unity. Set Raycast Target on the graphic to control whether it catches clicks or lets them reach the control behind it.",
            ["UnityEngineUIRawImage.__SetRaycastDirty__SystemVoid"] = "Refreshes a graphic's eligibility for UI raycasts. Ordinary graphics in the local Windows VRChat tests already routed clicks correctly after animation. A custom Image callback that deferred the update showed a separate effect in native Unity. Set Raycast Target on the graphic to control whether it catches clicks or lets them reach the control behind it.",
            ["UnityEngineUIText.__SetRaycastDirty__SystemVoid"] = "Refreshes a graphic's eligibility for UI raycasts. Ordinary graphics in the local Windows VRChat tests already routed clicks correctly after animation. A custom Image callback that deferred the update showed a separate effect in native Unity. Set Raycast Target on the graphic to control whether it catches clicks or lets them reach the control behind it.",
            ["UnityEnginePhysics.__Simulate__SystemSingle__SystemVoid"] = "Requests an immediate physics step. The ordinary Windows VRChat local tests used automatic stepping, and the direct call did not advance the tested actor. Unity Play Mode showed an immediate step with simulation mode set to Script. Set Velocity on the corresponding Rigidbody to drive one body and let the client advance it on fixed ticks.",
            ["UnityEnginePhysics2D.__Simulate__SystemSingle__SystemBoolean"] = "Requests an immediate physics step. The ordinary Windows VRChat local tests used automatic stepping, and the direct call did not advance the tested actor. Unity Play Mode showed an immediate step with simulation mode set to Script. Set Velocity on the corresponding Rigidbody to drive one body and let the client advance it on fixed ticks.",
            ["UnityEnginePhysics.__RebuildBroadphaseRegions__UnityEngineBounds_SystemInt32__SystemVoid"] = "Rebuilds physics regions in Unity with Multi-box Pruning. In the tested Windows VRChat local room, neither subdivision setting changed the contacts. Use Sync Transforms after moving a collider when a physics query needs its current position.",
            ["UnityEngineParticleSystem.__GetTrails__UnityEngineParticleSystemTrailsRef__SystemInt32"] = "The Int32 output returned the position storage count in the tested Windows VRChat client. Connecting the ref overload's Trails output to Set Trails halted the behavior. Leave the Trails output unwired. Connect the parameterless Get Trails result directly to Set Trails.",
            ["UnityEngineCustomRenderTexture.__ResolveAntiAliasedSurface__SystemVoid"] = "Resolves a multisampled render texture in place. In the measured Windows VRChat workflow with Bind MS off, the later readback reached the same color with and without the extra call in all four matched profiles. Use the overload with a separate single-sample Render Texture destination when you need an explicit resolved copy.",
            ["UnityEngineRenderTexture.__ResolveAntiAliasedSurface__SystemVoid"] = "Resolves a multisampled render texture in place. In the measured Windows VRChat workflow with Bind MS off, the later readback reached the same color with and without the extra call in all four matched profiles. Use the overload with a separate single-sample Render Texture destination when you need an explicit resolved copy.",
            ["UnityEngineDebug.__DebugBreak__SystemVoid"] = "Debug Break requests a break into an attached debugger. Use Debug Log to record an observable diagnostic in a VRChat world.",
            ["UnityEngineParticleSystem.__SetMaximumPreMappedBufferCounts__SystemInt32_SystemInt32__SystemVoid"] = "This adjusts Unity's vertex and index buffer cache on graphics backends that use that pool. Unity documents no change on Direct3D 12, Vulkan or Metal. The pinned Udon registry exposes the setter with no cache readback. Use Emit and Particle Count to control and observe particle population.",
            ["UnityEngineParticleSystem.__AllocateMeshIndexAttribute__SystemVoid"] = "Allocation changes Unity particle job storage. Worlds SDK 3.10.6 does not expose that job channel. In local Windows tests it left the rendered meshes unchanged. For direct mesh selection, set Mesh Index on Emit Params and pass it to Emit.",
            ["UnityEngineParticleSystem.__AllocateCustomDataAttribute__UnityEngineParticleSystemCustomData__SystemVoid"] = "Allocates particle-job storage. Worlds SDK 3.10.6 exposes no node to read that job storage. Allocation alone left managed values and baked renderer data unchanged in the tested fixture. For shader input, configure Custom Data and the matching renderer vertex streams in the Particle System Inspector.",
            ["UnityEngineDebug.__LogException__SystemException__SystemVoid"] = "Requires a System.Exception value. Worlds SDK 3.10.6 exposes no stock node that supplies one. Use Log Error to write a diagnostic message.",
            ["UnityEngineDebug.__LogException__SystemException_UnityEngineObject__SystemVoid"] = "Requires a System.Exception value. Worlds SDK 3.10.6 exposes no stock node that supplies one. Use Log Error with Context to associate a diagnostic message with a Unity object.",
            ["UnityEngineUIInputField.__ProcessEvent__UnityEngineEvent__SystemVoid"] = "Requires a UnityEngine.Event value. Worlds SDK 3.10.6 exposes no stock node that supplies it. For player text entry, use Activate Input Field and then read Text after the player finishes editing.",
            ["UnityEngineCubemap.__ClearRequestedMipmapLevel__SystemVoid"] = "Clears an active mip request. Both Windows Local Tests left the prerequisite request unset. Use Cubemap Mipmap Count to inspect the imported mip chain. The pinned SDK exposes no creator control to enable runtime mip streaming.",
            ["UnityEngineCubemap.__get_desiredMipmapLevel__SystemInt32"] = "Reports a mip streaming level. Both Windows Local Tests returned the inactive-streaming defaults. Use Cubemap Mipmap Count to inspect the imported mip chain. The pinned SDK exposes no creator control to enable runtime mip streaming.",
            ["UnityEngineCubemap.__get_loadedMipmapLevel__SystemInt32"] = "Reports a mip streaming level. Both Windows Local Tests returned the inactive-streaming defaults. Use Cubemap Mipmap Count to inspect the imported mip chain. The pinned SDK exposes no creator control to enable runtime mip streaming.",
            ["UnityEngineCubemap.__get_loadingMipmapLevel__SystemInt32"] = "Reports a mip streaming level. Both Windows Local Tests returned the inactive-streaming defaults. Use Cubemap Mipmap Count to inspect the imported mip chain. The pinned SDK exposes no creator control to enable runtime mip streaming.",
            ["UnityEngineCubemap.__get_requestedMipmapLevel__SystemInt32"] = "Reports a mip streaming level. Both Windows Local Tests returned the inactive-streaming defaults. Use Cubemap Mipmap Count to inspect the imported mip chain. The pinned SDK exposes no creator control to enable runtime mip streaming.",
            ["UnityEngineCubemap.__set_requestedMipmapLevel__SystemInt32__SystemVoid"] = "Requests a mip level when runtime streaming is active. Both Windows Local Tests left the request unset. Use Cubemap Mipmap Count to inspect the imported mip chain. The pinned SDK exposes no creator control to enable runtime mip streaming.",
            ["UnityEngineTexture2D.__ClearRequestedMipmapLevel__SystemVoid"] = "Clears an active mip request. Both Windows Local Tests left the prerequisite request unset. Use Texture2D Mipmap Count to inspect the imported mip chain. The pinned SDK exposes no creator control to enable runtime mip streaming.",
            ["UnityEngineTexture2D.__set_requestedMipmapLevel__SystemInt32__SystemVoid"] = "Requests a mip level when runtime streaming is active. Both Windows Local Tests left the request unset. Use Texture2D Mipmap Count to inspect the imported mip chain. The pinned SDK exposes no creator control to enable runtime mip streaming.",
            ["UnityEngineTexture2D.__ClearMinimumMipmapLevel__SystemVoid"] = "Clears an active minimum mip setting. Neither streamed texture acquired an active minimum in the Windows Local Test. Use Texture2D Mipmap Count to inspect the imported mip chain. No creator control to enable runtime mip streaming was found in the pinned SDK.",
            ["UnityEngineTexture2D.__set_minimumMipmapLevel__SystemInt32__SystemVoid"] = "Sets a minimum mip level when runtime streaming is active. Both streamed textures kept a minimum of -1 in the Windows Local Test. Use Texture2D Mipmap Count to inspect the imported mip chain. No creator control to enable runtime mip streaming was found in the pinned SDK.",
            ["UnityEngineWheelCollider.__get_isTrigger__SystemBoolean"] = "Reads the trigger flag. The true flag did not survive WheelCollider save and reopen, and the Windows Local Test could not establish a true case. Use a separate BoxCollider with Is Trigger enabled when you need a trigger volume.",
            ["UnityEngineGameObject.__get_isStatic__SystemBoolean"] = "Reads Unity's editor static flags. In the measured Windows Unity Player and Worlds SDK 3.10.6 Local Test, both authored flag values returned False. Use Get Active Self to check whether the GameObject itself is enabled. Use an explicit Boolean variable for gameplay state.",
            ["UnityEngineGameObject.__set_isStatic__SystemBoolean__SystemVoid"] = "Sets Unity's static flags in the editor. In the measured Windows Unity Player and Worlds SDK 3.10.6 Local Test, both write directions left runtime readback False. Use Set Active to enable or disable the GameObject. Use an explicit Boolean variable for gameplay state.",
            ["UnityEngineBillboardRenderer.__ResetBounds__SystemVoid"] = "Restores default world bounds after a custom override. Neither tested setter established a world override in two visible BillboardRenderer profiles in Windows VRChat Local Test on Worlds SDK 3.10.6. Use a MeshRenderer with Set Bounds and Reset Bounds when the object needs a verified world-space override and reset.",
            ["UnityEngineBillboardRenderer.__ResetLocalBounds__SystemVoid"] = "In two visible BillboardRenderer profiles in Windows VRChat Local Test on Worlds SDK 3.10.6, Reset Local Bounds kept the assigned bounds and left the billboard culled. Save Get Local Bounds before the override, then pass that saved value to Set Local Bounds to restore visibility.",
            ["UnityEngineBillboardRenderer.__set_bounds__UnityEngineBounds__SystemVoid"] = "In two visible BillboardRenderer profiles in Windows VRChat Local Test on Worlds SDK 3.10.6, Set Bounds left the world bounds and visibility unchanged. For billboard culling, use Set Local Bounds and save the original value. Use MeshRenderer Set Bounds when a world-space override is required.",
            ["UnityEngineSkinnedMeshRenderer.__ResetLocalBounds__SystemVoid"] = "In two weighted profiles in Windows VRChat Local Test on Worlds SDK 3.10.6, Reset Local Bounds kept the override with Update When Offscreen disabled. With it enabled, neither tested override persisted at readback. With offscreen updating disabled, save Get Local Bounds before assignment and write the saved value with Set Local Bounds to restore visibility.",
            ["UnityEngineEdgeCollider2D.__get_usedByComposite__SystemBoolean"] = "EdgeCollider2D keeps its own shape and cannot contribute to the composite. The getter returned false in the saved native Unity and local Windows VRChat tests on Worlds SDK 3.10.6. For a contributing shape, use a Box Collider 2D with Used by Composite enabled on the same Rigidbody2D.",
            ["UnityEngineCamera.__get_allowDynamicResolution__SystemBoolean"] = "The Camera flag read false for both saved requests in the Windows VRChat Direct3D 11 Local Test. Pinned Unity Direct3D 12 ClientSim distinguished the flag values. For a fixed-resolution camera, inspect Camera Pixel Width and Pixel Height.",
            ["UnityEngineCamera.__set_allowDynamicResolution__SystemBoolean__SystemVoid"] = "Camera Allow Dynamic Resolution stayed false after both writes in the Windows VRChat Direct3D 11 Local Test. Pinned Unity Direct3D 12 ClientSim honored both flag changes. For a fixed-resolution camera, assign a Render Texture of the required size through Camera Target Texture.",
            ["UnityEngineCamera.__ResetTransparencySortSettings__SystemVoid"] = "Both stock reset calls left the custom transparency draw order in the Windows VRChat Direct3D 11 Local Test. Setting the same cameras to Default changed the mode readback but kept the custom draw order. Render with a separate Camera kept at Default to get the measured default draw order.",
        };

        private static XeroxNodeSearch search;
        public static IReadOnlyList<string> Exclusions { get; private set; } = Array.Empty<string>();

        static XeroxUdonNodeCatalog() => EditorApplication.projectChanged += () => search = null;

        public static XeroxNodeSearch Current => search ??= Build();

        private static XeroxNodeSearch Build()
        {
            var help = XeroxNodeSearch.LoadHelp();
            var library = XeroxNodeSearch.LoadLibrary();
            var definitions = UdonEditorManager.Instance.GetNodeDefinitions().ToArray();
            var entries = new Dictionary<string, XeroxNodeEntry>(StringComparer.Ordinal);
            var excluded = new List<string>();
            bool usePinnedCompatibility = XeroxStockNodePlacement.SupportsEditing;
            foreach (var definition in definitions)
            {
                string id = definition?.fullName;
                if (string.IsNullOrWhiteSpace(id) || entries.ContainsKey(id))
                {
                    excluded.Add((id ?? "<missing ID>") + ": missing or duplicate ID");
                    continue;
                }

                help.TryGetValue(id, out var guidance);
                library.TryGetValue(id, out var match);
                if (usePinnedCompatibility && (SortingLayerGetterNotices.TryGetValue(id, out string notice) ||
                    RuntimeBehaviorNotices.TryGetValue(id, out notice)))
                {
                    guidance ??= new XeroxNodeHelp { id = id };
                    guidance.summary = string.IsNullOrEmpty(guidance.summary) ? notice : guidance.summary + " " + notice;
                }
                string category = definition.type?.Name ?? "Udon";
                string referenceReason = usePinnedCompatibility ? GetReferenceReason(id) : null;
                bool reference = referenceReason != null;
                if (reference)
                {
                    match ??= new XeroxLibraryMatch { id = id };
                    match.referenceStatus = referenceReason;
                    category += "  ·  " + XeroxStrings.Get("finder.resultReference");
                }
                var pins = Pins(definition);
                entries.Add(id, new XeroxNodeEntry(id, guidance?.title ?? definition.name ?? id,
                    category, pins, guidance, !reference && CanPlace(id), match));
            }

            Exclusions = excluded;
            return new XeroxNodeSearch(entries.Values);
        }

        private static readonly Dictionary<string, string> UiEventPayloadReferences = new(StringComparer.Ordinal)
        {
            ["UnityEngineUIButton.__OnPointerClick__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "Button.OnPointerClick requires live PointerEventData with the actual pointer button. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. For a completed click, bind Button.onClick to UdonBehaviour.SendCustomEvent.",
            ["UnityEngineUIButton.__OnPointerDown__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "Button.OnPointerDown requires live PointerEventData with the actual pointer button. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. For a completed click, bind Button.onClick to UdonBehaviour.SendCustomEvent.",
            ["UnityEngineUIButton.__OnPointerUp__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "Button.OnPointerUp requires live PointerEventData with the actual pointer button. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. For a completed click, bind Button.onClick to UdonBehaviour.SendCustomEvent.",
            ["UnityEngineUIDropdown.__OnPointerDown__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "Dropdown.OnPointerDown requires live PointerEventData with the actual pointer button. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. For a changed choice, bind Dropdown.onValueChanged to an Udon custom event and read the selected value.",
            ["UnityEngineUIDropdown.__OnPointerUp__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "Dropdown.OnPointerUp requires live PointerEventData with the actual pointer button. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. For a changed choice, bind Dropdown.onValueChanged to an Udon custom event and read the selected value.",
            ["UnityEngineUIInputField.__OnBeginDrag__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "InputField.OnBeginDrag requires live PointerEventData with the actual pointer button. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. For changed text or a finished edit, use InputField.onValueChanged or onEndEdit and read the text.",
            ["UnityEngineUIInputField.__OnDrag__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "InputField.OnDrag requires live PointerEventData with the pointer position and raycast state. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. For changed text or a finished edit, use InputField.onValueChanged or onEndEdit and read the text.",
            ["UnityEngineUIInputField.__OnEndDrag__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "InputField.OnEndDrag requires live PointerEventData with the actual pointer button. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. For changed text or a finished edit, use InputField.onValueChanged or onEndEdit and read the text.",
            ["UnityEngineUIInputField.__OnPointerClick__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "InputField.OnPointerClick requires live PointerEventData with the actual pointer button. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. For changed text or a finished edit, use InputField.onValueChanged or onEndEdit and read the text.",
            ["UnityEngineUIInputField.__OnPointerDown__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "InputField.OnPointerDown requires live PointerEventData with the pointer position and raycast state. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. For changed text or a finished edit, use InputField.onValueChanged or onEndEdit and read the text.",
            ["UnityEngineUIInputField.__OnPointerUp__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "InputField.OnPointerUp requires live PointerEventData with the actual pointer button. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. For changed text or a finished edit, use InputField.onValueChanged or onEndEdit and read the text.",
            ["UnityEngineUIInputField.__OnUpdateSelected__UnityEngineEventSystemsBaseEventData__SystemVoid"] = "InputField.OnUpdateSelected requires live BaseEventData with the active EventSystem and its used state. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. For changed text or a finished edit, use InputField.onValueChanged or onEndEdit and read the text.",
            ["UnityEngineUIScrollRect.__OnBeginDrag__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "ScrollRect.OnBeginDrag requires live PointerEventData with the pointer position and raycast state. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. For a changed scroll position, bind ScrollRect.onValueChanged to an Udon custom event and read the position.",
            ["UnityEngineUIScrollRect.__OnDrag__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "ScrollRect.OnDrag requires live PointerEventData with the pointer position and raycast state. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. For a changed scroll position, bind ScrollRect.onValueChanged to an Udon custom event and read the position.",
            ["UnityEngineUIScrollRect.__OnEndDrag__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "ScrollRect.OnEndDrag requires live PointerEventData with the actual pointer button. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. For a changed scroll position, bind ScrollRect.onValueChanged to an Udon custom event and read the position.",
            ["UnityEngineUIScrollRect.__OnInitializePotentialDrag__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "ScrollRect.OnInitializePotentialDrag requires live PointerEventData with the actual pointer button. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. For a changed scroll position, bind ScrollRect.onValueChanged to an Udon custom event and read the position.",
            ["UnityEngineUIScrollRect.__OnScroll__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "ScrollRect.OnScroll requires live PointerEventData with a real scroll delta. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. For a changed scroll position, bind ScrollRect.onValueChanged to an Udon custom event and read the position.",
            ["UnityEngineUIScrollbar.__OnBeginDrag__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "Scrollbar.OnBeginDrag requires live PointerEventData with the pointer position and raycast state. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. For a changed scroll value, use Scrollbar.onValueChanged and read the scrollbar value in Udon.",
            ["UnityEngineUIScrollbar.__OnDrag__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "Scrollbar.OnDrag requires live PointerEventData with the pointer position and raycast state. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. For a changed scroll value, use Scrollbar.onValueChanged and read the scrollbar value in Udon.",
            ["UnityEngineUIScrollbar.__OnInitializePotentialDrag__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "Scrollbar.OnInitializePotentialDrag requires live PointerEventData with the live drag threshold state. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. For a changed scroll value, use Scrollbar.onValueChanged and read the scrollbar value in Udon.",
            ["UnityEngineUIScrollbar.__OnPointerDown__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "Scrollbar.OnPointerDown requires live PointerEventData with the pointer position and raycast state. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. For a changed scroll value, use Scrollbar.onValueChanged and read the scrollbar value in Udon.",
            ["UnityEngineUIScrollbar.__OnPointerUp__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "Scrollbar.OnPointerUp requires live PointerEventData with the actual pointer button. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. For a changed scroll value, use Scrollbar.onValueChanged and read the scrollbar value in Udon.",
            ["UnityEngineUISelectable.__OnPointerDown__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "Selectable.OnPointerDown requires live PointerEventData with the actual pointer button. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. Use the concrete widget's standard UnityEvent when the graph needs a completed click or a value change.",
            ["UnityEngineUISelectable.__OnPointerUp__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "Selectable.OnPointerUp requires live PointerEventData with the actual pointer button. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. Use the concrete widget's standard UnityEvent when the graph needs a completed click or a value change.",
            ["UnityEngineUISlider.__OnDrag__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "Slider.OnDrag requires live PointerEventData with the pointer position and raycast state. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. For a changed value, use Slider.onValueChanged and read the slider value in Udon.",
            ["UnityEngineUISlider.__OnInitializePotentialDrag__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "Slider.OnInitializePotentialDrag requires live PointerEventData with the live drag threshold state. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. For a changed value, use Slider.onValueChanged and read the slider value in Udon.",
            ["UnityEngineUISlider.__OnPointerDown__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "Slider.OnPointerDown requires live PointerEventData with the pointer position and raycast state. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. For a changed value, use Slider.onValueChanged and read the slider value in Udon.",
            ["UnityEngineUISlider.__OnPointerUp__UnityEngineEventSystemsPointerEventData__SystemVoid"] = "Slider.OnPointerUp requires live PointerEventData with the actual pointer button. In SDK 3.10.6 the stock editor registry has no producer for that payload. The tested save routes lose event fields and EventSystem context. Let Unity UI route the input to the widget. For a changed value, use Slider.onValueChanged and read the slider value in Udon.",
        };

        private static readonly Dictionary<string, string> EditorUiRebuildReferences = new(StringComparer.Ordinal)
        {
            ["UnityEngineUISlider.__Rebuild__UnityEngineUICanvasUpdate__SystemVoid"] = "Slider.Rebuild only sends the Prelayout callback in the Unity editor. The pinned uGUI Windows Player method is empty. For value changes in a world, use the widget's On Value Changed event to call an Udon custom event, then read its value in the graph.",
            ["UnityEngineUIScrollbar.__Rebuild__UnityEngineUICanvasUpdate__SystemVoid"] = "Scrollbar.Rebuild only sends the Prelayout callback in the Unity editor. The pinned uGUI Windows Player method is empty. For value changes in a world, use the widget's On Value Changed event to call an Udon custom event, then read its value in the graph.",
        };

        private static readonly Dictionary<string, string> ArticulationWorldReferences = new(StringComparer.Ordinal)
        {
            ["UnityEngineBoxCollider.__get_attachedArticulationBody__UnityEngineArticulationBody"] = "SDK 3.10.6 removes ArticulationBody from ordinary worlds. Use Collider.attachedRigidbody with an allowed Rigidbody when the setup needs a supported body.",
            ["UnityEngineCapsuleCollider.__get_attachedArticulationBody__UnityEngineArticulationBody"] = "SDK 3.10.6 removes ArticulationBody from ordinary worlds. Use Collider.attachedRigidbody with an allowed Rigidbody when the setup needs a supported body.",
            ["UnityEngineCollider.__get_attachedArticulationBody__UnityEngineArticulationBody"] = "SDK 3.10.6 removes ArticulationBody from ordinary worlds. Use Collider.attachedRigidbody with an allowed Rigidbody when the setup needs a supported body.",
            ["UnityEngineConfigurableJoint.__get_connectedArticulationBody__UnityEngineArticulationBody"] = "SDK 3.10.6 removes ArticulationBody from ordinary worlds. Use Joint.connectedBody to read a connected Rigidbody when the setup needs a supported body.",
            ["UnityEngineConfigurableJoint.__set_connectedArticulationBody__UnityEngineArticulationBody__SystemVoid"] = "SDK 3.10.6 removes ArticulationBody from ordinary worlds. Use Joint.connectedBody to connect an allowed Rigidbody when the setup needs a supported body.",
            ["UnityEngineFixedJoint.__get_connectedArticulationBody__UnityEngineArticulationBody"] = "SDK 3.10.6 removes ArticulationBody from ordinary worlds. Use Joint.connectedBody to read a connected Rigidbody when the setup needs a supported body.",
            ["UnityEngineFixedJoint.__set_connectedArticulationBody__UnityEngineArticulationBody__SystemVoid"] = "SDK 3.10.6 removes ArticulationBody from ordinary worlds. Use Joint.connectedBody to connect an allowed Rigidbody when the setup needs a supported body.",
            ["UnityEngineJoint.__get_connectedArticulationBody__UnityEngineArticulationBody"] = "SDK 3.10.6 removes ArticulationBody from ordinary worlds. Use Joint.connectedBody to read a connected Rigidbody when the setup needs a supported body.",
            ["UnityEngineJoint.__set_connectedArticulationBody__UnityEngineArticulationBody__SystemVoid"] = "SDK 3.10.6 removes ArticulationBody from ordinary worlds. Use Joint.connectedBody to connect an allowed Rigidbody when the setup needs a supported body.",
            ["UnityEngineMeshCollider.__get_attachedArticulationBody__UnityEngineArticulationBody"] = "SDK 3.10.6 removes ArticulationBody from ordinary worlds. Use Collider.attachedRigidbody with an allowed Rigidbody when the setup needs a supported body.",
            ["UnityEngineSphereCollider.__get_attachedArticulationBody__UnityEngineArticulationBody"] = "SDK 3.10.6 removes ArticulationBody from ordinary worlds. Use Collider.attachedRigidbody with an allowed Rigidbody when the setup needs a supported body.",
            ["UnityEngineSpringJoint.__get_connectedArticulationBody__UnityEngineArticulationBody"] = "SDK 3.10.6 removes ArticulationBody from ordinary worlds. Use Joint.connectedBody to read a connected Rigidbody when the setup needs a supported body.",
            ["UnityEngineSpringJoint.__set_connectedArticulationBody__UnityEngineArticulationBody__SystemVoid"] = "SDK 3.10.6 removes ArticulationBody from ordinary worlds. Use Joint.connectedBody to connect an allowed Rigidbody when the setup needs a supported body.",
            ["UnityEngineWheelCollider.__get_attachedArticulationBody__UnityEngineArticulationBody"] = "SDK 3.10.6 removes ArticulationBody from ordinary worlds. Use Collider.attachedRigidbody with an allowed Rigidbody when the setup needs a supported body.",
            ["UnityEngineCharacterController.__get_attachedArticulationBody__UnityEngineArticulationBody"] = "The pinned SDK 3.10.6 retains CharacterController but removes ArticulationBody from ordinary worlds. For supported controller movement, use CharacterController.Move.",
        };

        private static string GetReferenceReason(string id)
        {
            if (id == "UnityEngineInput.__get_anyKeyDown__SystemBoolean")
                return "Reference only for the tested Windows VRChat client with Worlds SDK 3.10.6. This getter stayed true throughout the key hold. Use Get Key Down for a specific key, Get Mouse Button Down for a specific mouse button, or a remappable Udon input event.";
            if (ArticulationWorldReferences.TryGetValue(id, out string worldReason))
                return worldReason;
            if (EditorUiRebuildReferences.TryGetValue(id, out string rebuildReason))
                return rebuildReason;
            if (UiEventPayloadReferences.TryGetValue(id, out string uiPayloadReason))
                return uiPayloadReason;
            if (id == XeroxTrailBufferRecipes.Target(XeroxTrailBufferRecipes.Kind.ReadPositions))
                return XeroxStrings.Get("finder.trailRawReference", "Trail Positions (Safe Buffer Recipe)");
            if (id == XeroxTrailBufferRecipes.Target(XeroxTrailBufferRecipes.Kind.ReadVisiblePositions))
                return XeroxStrings.Get("finder.trailRawReference", "Visible Trail Positions (Safe Buffer Recipe)");
            if (RuntimeReferenceNotices.TryGetValue(id, out string runtimeNotice))
                return "Reference only for Worlds SDK 3.10.6. " + runtimeNotice;
            if (id == "UnityEngineAINavMesh.__GetType__SystemType")
                return "Reference only for Worlds SDK 3.10.6. This GetType node needs an instance receiver, but UnityEngine.AI.NavMesh is a static class. Use GetType on an actual object to inspect its runtime type.";
            if (id == "UnityEngineRandom.__GetType__SystemType")
                return "Reference only for Worlds SDK 3.10.6. This GetType node needs an instance receiver, but UnityEngine.Random is a static class. Use GetType on an actual object to inspect its runtime type.";
            if (id == "UnityEngineAINavMesh.__Equals__SystemObject__SystemBoolean")
                return "Reference only for Worlds SDK 3.10.6. This Equals node needs an instance receiver, but UnityEngine.AI.NavMesh is a static class. Use Equals on an actual object.";
            if (id == "UnityEngineAINavMesh.__GetHashCode__SystemInt32")
                return "Reference only for Worlds SDK 3.10.6. This GetHashCode node needs an instance receiver, but UnityEngine.AI.NavMesh is a static class. Use GetHashCode on an actual object.";
            if (id == "UnityEngineAINavMesh.__ToString__SystemString")
                return "Reference only for Worlds SDK 3.10.6. This ToString node needs an instance receiver, but UnityEngine.AI.NavMesh is a static class. Use ToString on an actual object.";
            if (id == "UnityEngineRandom.__Equals__SystemObject__SystemBoolean")
                return "Reference only for Worlds SDK 3.10.6. This Equals node needs an instance receiver, but UnityEngine.Random is a static class. Use Equals on an actual object.";
            if (id == "UnityEngineRandom.__GetHashCode__SystemInt32")
                return "Reference only for Worlds SDK 3.10.6. This GetHashCode node needs an instance receiver, but UnityEngine.Random is a static class. Use GetHashCode on an actual object.";
            if (id == "UnityEngineRandom.__ToString__SystemString")
                return "Reference only for Worlds SDK 3.10.6. This ToString node needs an instance receiver, but UnityEngine.Random is a static class. Use ToString on an actual object.";
            if (id == "UnityEngineWheelCollider.__get_material__UnityEnginePhysicMaterial" ||
                id == "UnityEngineWheelCollider.__get_sharedMaterial__UnityEnginePhysicMaterial" ||
                id == "UnityEngineWheelCollider.__set_material__UnityEnginePhysicMaterial__SystemVoid" ||
                id == "UnityEngineWheelCollider.__set_sharedMaterial__UnityEnginePhysicMaterial__SystemVoid")
                return "Reference only for Worlds SDK 3.10.6. On grounded WheelColliders, the tested Windows VRChat client returned the default material or null sharedMaterial and neither material setter changed the readback.";
            if (id == "UnityEngineCamera.__get_overrideSceneCullingMask__SystemUInt64" ||
                id == "UnityEngineCamera.__set_overrideSceneCullingMask__SystemUInt64__SystemVoid")
                return "Reference only for Worlds SDK 3.10.6. Unity 2022.3.22f1 implements Camera.overrideSceneCullingMask in the Editor. The tested Windows VRChat client returned 0 after a nonzero write.";
            if (id == "UnityEngineTexture2D.__set_dimension__UnityEngineRenderingTextureDimension__SystemVoid" ||
                id == "UnityEngineTexture2D.__set_height__SystemInt32__SystemVoid" ||
                id == "UnityEngineTexture2D.__set_width__SystemInt32__SystemVoid")
                return "Reference only for Worlds SDK 3.10.6. This Texture2D setter throws System.NotImplementedException in the tested Windows VRChat client. Use Texture2D.Reinitialize for width or height changes, or choose a texture of the required dimension.";
            switch (id)
            {
                case "UnityEngineMathf.__SmoothDampAngle__SystemSingle_SystemSingle_SystemSingleRef_SystemSingle_SystemSingle_SystemSingle__SystemSingle":
                case "UnityEngineMathf.__SmoothDamp__SystemSingle_SystemSingle_SystemSingleRef_SystemSingle_SystemSingle_SystemSingle__SystemSingle":
                case "UnityEngineVector2.__SmoothDamp__UnityEngineVector2_UnityEngineVector2_UnityEngineVector2Ref_SystemSingle_SystemSingle_SystemSingle__UnityEngineVector2":
                case "UnityEngineVector3.__SmoothDamp__UnityEngineVector3_UnityEngineVector3_UnityEngineVector3Ref_SystemSingle_SystemSingle_SystemSingle__UnityEngineVector3":
                    return "Reference only for Worlds SDK 3.10.6. The tested Udon call returned the smooth value and left currentVelocity at its starting value.";
                case "UnityEngineMatrix4x4.__Inverse3DAffine__UnityEngineMatrix4x4_UnityEngineMatrix4x4Ref__SystemBoolean":
                    return "Reference only for Worlds SDK 3.10.6. The tested Udon call reported a successful inverse and left its result matrix unchanged.";
                case "UnityEngineVector3.__OrthoNormalize__UnityEngineVector3Ref_UnityEngineVector3Ref_UnityEngineVector3Ref__SystemVoid":
                case "UnityEngineVector3.__OrthoNormalize__UnityEngineVector3Ref_UnityEngineVector3Ref__SystemVoid":
                    return "Reference only for Worlds SDK 3.10.6. The tested Udon call left the named outputs and their graph variables at the starting vectors.";
            }

            switch (id)
            {
                case "UnityEngineGizmos.__DrawCube__UnityEngineVector3_UnityEngineVector3__SystemVoid":
                case "UnityEngineGizmos.__DrawFrustum__UnityEngineVector3_SystemSingle_SystemSingle_SystemSingle_SystemSingle__SystemVoid":
                case "UnityEngineGizmos.__DrawGUITexture__UnityEngineRect_UnityEngineTexture_SystemInt32_SystemInt32_SystemInt32_SystemInt32_UnityEngineMaterial__SystemVoid":
                case "UnityEngineGizmos.__DrawGUITexture__UnityEngineRect_UnityEngineTexture_SystemInt32_SystemInt32_SystemInt32_SystemInt32__SystemVoid":
                case "UnityEngineGizmos.__DrawGUITexture__UnityEngineRect_UnityEngineTexture_UnityEngineMaterial__SystemVoid":
                case "UnityEngineGizmos.__DrawGUITexture__UnityEngineRect_UnityEngineTexture__SystemVoid":
                case "UnityEngineGizmos.__DrawIcon__UnityEngineVector3_SystemString_SystemBoolean_UnityEngineColor__SystemVoid":
                case "UnityEngineGizmos.__DrawIcon__UnityEngineVector3_SystemString_SystemBoolean__SystemVoid":
                case "UnityEngineGizmos.__DrawIcon__UnityEngineVector3_SystemString__SystemVoid":
                case "UnityEngineGizmos.__DrawLine__UnityEngineVector3_UnityEngineVector3__SystemVoid":
                case "UnityEngineGizmos.__DrawRay__UnityEngineRay__SystemVoid":
                case "UnityEngineGizmos.__DrawRay__UnityEngineVector3_UnityEngineVector3__SystemVoid":
                case "UnityEngineGizmos.__DrawSphere__UnityEngineVector3_SystemSingle__SystemVoid":
                case "UnityEngineGizmos.__DrawWireCube__UnityEngineVector3_UnityEngineVector3__SystemVoid":
                case "UnityEngineGizmos.__DrawWireMesh__UnityEngineMesh_SystemInt32_UnityEngineVector3_UnityEngineQuaternion_UnityEngineVector3__SystemVoid":
                case "UnityEngineGizmos.__DrawWireMesh__UnityEngineMesh_SystemInt32_UnityEngineVector3_UnityEngineQuaternion__SystemVoid":
                case "UnityEngineGizmos.__DrawWireMesh__UnityEngineMesh_SystemInt32_UnityEngineVector3__SystemVoid":
                case "UnityEngineGizmos.__DrawWireMesh__UnityEngineMesh_SystemInt32__SystemVoid":
                case "UnityEngineGizmos.__DrawWireMesh__UnityEngineMesh_UnityEngineVector3_UnityEngineQuaternion_UnityEngineVector3__SystemVoid":
                case "UnityEngineGizmos.__DrawWireMesh__UnityEngineMesh_UnityEngineVector3_UnityEngineQuaternion__SystemVoid":
                case "UnityEngineGizmos.__DrawWireMesh__UnityEngineMesh_UnityEngineVector3__SystemVoid":
                case "UnityEngineGizmos.__DrawWireMesh__UnityEngineMesh__SystemVoid":
                case "UnityEngineGizmos.__DrawWireSphere__UnityEngineVector3_SystemSingle__SystemVoid":
                    return "Reference only for Worlds SDK 3.10.6. Unity draws editor gizmos from OnDrawGizmos or OnDrawGizmosSelected, which the pinned Udon Graph does not expose.";
            }

            switch (id)
            {
                case "UnityEngineDebug.__DrawLine__UnityEngineVector3_UnityEngineVector3_UnityEngineColor_SystemSingle_SystemBoolean__SystemVoid":
                case "UnityEngineDebug.__DrawLine__UnityEngineVector3_UnityEngineVector3_UnityEngineColor_SystemSingle__SystemVoid":
                case "UnityEngineDebug.__DrawLine__UnityEngineVector3_UnityEngineVector3_UnityEngineColor__SystemVoid":
                case "UnityEngineDebug.__DrawLine__UnityEngineVector3_UnityEngineVector3__SystemVoid":
                case "UnityEngineDebug.__DrawRay__UnityEngineVector3_UnityEngineVector3_UnityEngineColor_SystemSingle_SystemBoolean__SystemVoid":
                case "UnityEngineDebug.__DrawRay__UnityEngineVector3_UnityEngineVector3_UnityEngineColor_SystemSingle__SystemVoid":
                case "UnityEngineDebug.__DrawRay__UnityEngineVector3_UnityEngineVector3_UnityEngineColor__SystemVoid":
                case "UnityEngineDebug.__DrawRay__UnityEngineVector3_UnityEngineVector3__SystemVoid":
                    return "Reference only for Worlds SDK 3.10.6. Unity documents this drawing call for editor gizmo views.";
            }

            switch (id)
            {
                case "UnityEngineCubemap.__set_dimension__UnityEngineRenderingTextureDimension__SystemVoid":
                    return "Reference only for Worlds SDK 3.10.6. Changing dimension on an existing Cubemap throws NotImplementedException in VRChat.";
                case "UnityEngineCubemap.__set_height__SystemInt32__SystemVoid":
                    return "Reference only for Worlds SDK 3.10.6. Changing height on an existing Cubemap throws NotImplementedException in VRChat.";
                case "UnityEngineCubemap.__set_width__SystemInt32__SystemVoid":
                    return "Reference only for Worlds SDK 3.10.6. Changing width on an existing Cubemap throws NotImplementedException in VRChat.";
                case "UnityEngineTexture3D.__set_dimension__UnityEngineRenderingTextureDimension__SystemVoid":
                    return "Reference only for Worlds SDK 3.10.6. Changing dimension on an existing Texture3D throws NotImplementedException in VRChat.";
                case "UnityEngineTexture3D.__set_height__SystemInt32__SystemVoid":
                    return "Reference only for Worlds SDK 3.10.6. Changing height on an existing Texture3D throws NotImplementedException in VRChat.";
                case "UnityEngineTexture3D.__set_width__SystemInt32__SystemVoid":
                    return "Reference only for Worlds SDK 3.10.6. Changing width on an existing Texture3D throws NotImplementedException in VRChat.";
            }

            switch (id)
            {
                case "UnityEngineAnimator.__set_recorderStartTime__SystemSingle__SystemVoid":
                    return "Reference only in Unity 2022.3.22f1. Writing recorderStartTime has no effect. Use StartRecording and read the recorded time.";
                case "UnityEngineAnimator.__set_recorderStopTime__SystemSingle__SystemVoid":
                    return "Reference only in Unity 2022.3.22f1. Writing recorderStopTime has no effect. Use StopRecording and read the recorded time.";
            }

            if (id == "UnityEngineCharacterController.__set_isTrigger__SystemBoolean__SystemVoid")
                return "Reference only in Unity 2022.3.22f1. A CharacterController cannot act as a trigger. Use a separate CapsuleCollider with Is Trigger enabled.";

            if (id == "UnityEngineTargetJoint2D.__set_connectedBody__UnityEngineRigidbody2D__SystemVoid")
                return "Reference only in Unity 2022.3.22f1. TargetJoint2D attaches to a world-space point and rejects connectedBody. Use DistanceJoint2D to connect two Rigidbody2D objects.";

            if (id == "UnityEngineTargetJoint2D.__set_enableCollision__SystemBoolean__SystemVoid")
                return "Reference only in Unity 2022.3.22f1. TargetJoint2D locks Enable Collision. Use DistanceJoint2D to configure collision between connected Rigidbody2D objects.";

            if (id == "UnityEngineBounds.__Encapsulate__UnityEngineBounds__SystemVoid")
                return "Reference only in Worlds SDK 3.10.6. This call leaves the Bounds variable unchanged. Combine both bounds with component-wise min and max, then construct and assign a new Bounds.";

            if (id == "UnityEngineBounds.__Encapsulate__UnityEngineVector3__SystemVoid")
                return "Reference only in Worlds SDK 3.10.6. This call leaves the Bounds variable unchanged. Include the point in the component-wise min and max, then construct and assign a new Bounds.";

            if (id == "UnityEngineBounds.__Expand__SystemSingle__SystemVoid")
                return "Reference only in Worlds SDK 3.10.6. This call leaves the Bounds variable unchanged. Construct and assign a new Bounds with the same center and add the amount to each size axis.";

            if (id == "UnityEngineBounds.__Expand__UnityEngineVector3__SystemVoid")
                return "Reference only in Worlds SDK 3.10.6. This call leaves the Bounds variable unchanged. Construct and assign a new Bounds with the same center and add the amount vector to its size.";

            if (id == "UnityEngineBounds.__SetMinMax__UnityEngineVector3_UnityEngineVector3__SystemVoid")
                return "Reference only in Worlds SDK 3.10.6. This call leaves the Bounds variable unchanged. Construct and assign a new Bounds using center (min + max) / 2 and size max - min.";

            if (id == "UnityEngineRect.__Set__SystemSingle_SystemSingle_SystemSingle_SystemSingle__SystemVoid")
                return "Reference only in Worlds SDK 3.10.6. This call leaves the Rect variable unchanged. Construct a Rect from x, y, width and height, then assign it to the variable.";

            if (id == "UnityEngineParticleSystem.__get_lifetimeByEmitterSpeed__UnityEngineParticleSystemLifetimeByEmitterSpeedModule")
                return "Reference only in Worlds SDK 3.10.6. This getter returns an opaque module without stock pins to read or change its settings. Configure Lifetime by Emitter Speed in the Particle System Inspector.";

            if (id == "UnityEngineVector2.__Normalize__SystemVoid")
                return "Reference only in Worlds SDK 3.10.6. This call leaves the vector variable unchanged. Read Vector2.normalized and assign the result to your variable.";

            if (id == "UnityEngineVector2.__Scale__UnityEngineVector2__SystemVoid")
                return "Reference only in Worlds SDK 3.10.6. This call leaves the vector variable unchanged. Use the Vector2 Scale node that returns a vector, then assign the result.";

            if (id == "UnityEngineVector2.__Set__SystemSingle_SystemSingle__SystemVoid")
                return "Reference only in Worlds SDK 3.10.6. This call leaves the vector variable unchanged. Construct a Vector2 from the components and assign the result.";

            if (id == "UnityEngineVector3.__Normalize__SystemVoid")
                return "Reference only in Worlds SDK 3.10.6. This call leaves the vector variable unchanged. Read Vector3.normalized and assign the result to your variable.";

            if (id == "UnityEngineVector3.__Scale__UnityEngineVector3__SystemVoid")
                return "Reference only in Worlds SDK 3.10.6. This call leaves the vector variable unchanged. Use the Vector3 Scale node that returns a vector, then assign the result.";

            if (id == "UnityEngineVector3.__Set__SystemSingle_SystemSingle_SystemSingle__SystemVoid")
                return "Reference only in Worlds SDK 3.10.6. This call leaves the vector variable unchanged. Construct a Vector3 from the components and assign the result.";

            if (id == "UnityEngineVector4.__Normalize__SystemVoid")
                return "Reference only in Worlds SDK 3.10.6. This call leaves the vector variable unchanged. Read Vector4.normalized and assign the result to your variable.";

            if (id == "UnityEngineVector4.__Scale__UnityEngineVector4__SystemVoid")
                return "Reference only in Worlds SDK 3.10.6. This call leaves the vector variable unchanged. Use the Vector4 Scale node that returns a vector, then assign the result.";

            if (id == "UnityEngineVector4.__Set__SystemSingle_SystemSingle_SystemSingle_SystemSingle__SystemVoid")
                return "Reference only in Worlds SDK 3.10.6. This call leaves the vector variable unchanged. Construct a Vector4 from the components and assign the result.";

            if (id == "UnityEngineMaterial.__DisableKeyword__UnityEngineRenderingLocalKeywordRef__SystemVoid")
                return "Reference only in Worlds SDK 3.10.6. Udon Graph cannot resolve the single LocalKeyword operand. Use Material Disable Keyword (String) with the local keyword name.";

            if (id == "UnityEngineMaterial.__EnableKeyword__UnityEngineRenderingLocalKeywordRef__SystemVoid")
                return "Reference only in Worlds SDK 3.10.6. Udon Graph cannot resolve the single LocalKeyword operand. Use Material Enable Keyword (String) with the local keyword name.";

            if (id == "UnityEngineMaterial.__IsKeywordEnabled__UnityEngineRenderingLocalKeywordRef__SystemBoolean")
                return "Reference only in Worlds SDK 3.10.6. Udon Graph cannot resolve the single LocalKeyword operand. Use Material Is Keyword Enabled (String) with the local keyword name.";

            if (id == "UnityEngineMaterial.__SetKeyword__UnityEngineRenderingLocalKeywordRef_SystemBoolean__SystemVoid")
                return "Reference only in Worlds SDK 3.10.6. Udon Graph cannot resolve the single LocalKeyword operand. Choose Material Enable Keyword (String) or Disable Keyword (String) based on the requested Boolean state.";

            if (id == "UnityEngineCompositeCollider2D.__set_enabled__SystemBoolean__SystemVoid")
                return "Reference only in the pinned VRChat client. Setting Enabled to false left the CompositeCollider2D enabled and overlapping. Deactivate its GameObject with GameObject Set Active to stop its collisions.";

            if (id == "UnityEngineCompositeCollider2D.__set_usedByComposite__SystemBoolean__SystemVoid")
                return "Reference only in the pinned VRChat client. On a CompositeCollider2D, setting Used By Composite to true leaves it false. Set Used By Composite on a source BoxCollider2D attached to the same Rigidbody2D instead.";

            if (id == "UnityEngineUIAspectRatioFitter.__SetLayoutHorizontal__SystemVoid")
                return "The pinned uGUI implementation returns without work on the audited UnityEngine.UI.AspectRatioFitter receiver hierarchy. Direct calls preserved layout state in both local VRChat cases. Set the rect width and let the enabled layout components rebuild the canvas.";

            if (id == "UnityEngineUIAspectRatioFitter.__SetLayoutVertical__SystemVoid")
                return "The pinned uGUI implementation returns without work on the audited UnityEngine.UI.AspectRatioFitter receiver hierarchy. Direct calls preserved layout state in both local VRChat cases. Set the rect height and let the enabled layout components rebuild the canvas.";

            if (id == "UnityEngineUIGraphic.__GraphicUpdateComplete__SystemVoid")
                return "The pinned uGUI implementation returns without work on the audited UnityEngine.UI.Graphic receiver hierarchy. Direct calls preserved layout state in both local VRChat cases. Change the graphic property and let the canvas complete its scheduled graphic update.";

            if (id == "UnityEngineUIGraphic.__LayoutComplete__SystemVoid")
                return "The pinned uGUI implementation returns without work on the audited UnityEngine.UI.Graphic receiver hierarchy. Direct calls preserved layout state in both local VRChat cases. Change the layout input and let the canvas complete its scheduled layout update.";

            if (id == "UnityEngineUIImage.__CalculateLayoutInputHorizontal__SystemVoid")
                return "The pinned uGUI implementation returns without work on the audited UnityEngine.UI.Image receiver hierarchy. Direct calls preserved layout state in both local VRChat cases. Read the graphic's preferred width for the current content.";

            if (id == "UnityEngineUIImage.__CalculateLayoutInputVertical__SystemVoid")
                return "The pinned uGUI implementation returns without work on the audited UnityEngine.UI.Image receiver hierarchy. Direct calls preserved layout state in both local VRChat cases. Read the graphic's preferred height for the current content.";

            if (id == "UnityEngineUIImage.__GraphicUpdateComplete__SystemVoid")
                return "The pinned uGUI implementation returns without work on the audited UnityEngine.UI.Image receiver hierarchy. Direct calls preserved layout state in both local VRChat cases. Change the graphic property and let the canvas complete its scheduled graphic update.";

            if (id == "UnityEngineUIImage.__LayoutComplete__SystemVoid")
                return "The pinned uGUI implementation returns without work on the audited UnityEngine.UI.Image receiver hierarchy. Direct calls preserved layout state in both local VRChat cases. Change the layout input and let the canvas complete its scheduled layout update.";

            if (id == "UnityEngineUIImage.__OnBeforeSerialize__SystemVoid")
                return "The pinned uGUI implementation returns without work on the audited UnityEngine.UI.Image receiver hierarchy. Direct calls preserved layout state in both local VRChat cases. Set the Image properties directly. Unity invokes serialization callbacks as part of saving.";

            if (id == "UnityEngineUIMaskableGraphic.__GraphicUpdateComplete__SystemVoid")
                return "The pinned uGUI implementation returns without work on the audited UnityEngine.UI.MaskableGraphic receiver hierarchy. Direct calls preserved layout state in both local VRChat cases. Change the graphic property and let the canvas complete its scheduled graphic update.";

            if (id == "UnityEngineUIMaskableGraphic.__LayoutComplete__SystemVoid")
                return "The pinned uGUI implementation returns without work on the audited UnityEngine.UI.MaskableGraphic receiver hierarchy. Direct calls preserved layout state in both local VRChat cases. Change the layout input and let the canvas complete its scheduled layout update.";

            if (id == "UnityEngineUIRawImage.__GraphicUpdateComplete__SystemVoid")
                return "The pinned uGUI implementation returns without work on the audited UnityEngine.UI.RawImage receiver hierarchy. Direct calls preserved layout state in both local VRChat cases. Change the graphic property and let the canvas complete its scheduled graphic update.";

            if (id == "UnityEngineUIRawImage.__LayoutComplete__SystemVoid")
                return "The pinned uGUI implementation returns without work on the audited UnityEngine.UI.RawImage receiver hierarchy. Direct calls preserved layout state in both local VRChat cases. Change the layout input and let the canvas complete its scheduled layout update.";

            if (id == "UnityEngineUIScrollbar.__GraphicUpdateComplete__SystemVoid")
                return "The pinned uGUI implementation returns without work on the audited UnityEngine.UI.Scrollbar receiver hierarchy. Direct calls preserved layout state in both local VRChat cases. Change the graphic property and let the canvas complete its scheduled graphic update.";

            if (id == "UnityEngineUIScrollbar.__LayoutComplete__SystemVoid")
                return "The pinned uGUI implementation returns without work on the audited UnityEngine.UI.Scrollbar receiver hierarchy. Direct calls preserved layout state in both local VRChat cases. Change the layout input and let the canvas complete its scheduled layout update.";

            if (id == "UnityEngineUISlider.__GraphicUpdateComplete__SystemVoid")
                return "The pinned uGUI implementation returns without work on the audited UnityEngine.UI.Slider receiver hierarchy. Direct calls preserved layout state in both local VRChat cases. Change the graphic property and let the canvas complete its scheduled graphic update.";

            if (id == "UnityEngineUISlider.__LayoutComplete__SystemVoid")
                return "The pinned uGUI implementation returns without work on the audited UnityEngine.UI.Slider receiver hierarchy. Direct calls preserved layout state in both local VRChat cases. Change the layout input and let the canvas complete its scheduled layout update.";

            if (id == "UnityEngineUIText.__CalculateLayoutInputHorizontal__SystemVoid")
                return "The pinned uGUI implementation returns without work on the audited UnityEngine.UI.Text receiver hierarchy. Direct calls preserved layout state in both local VRChat cases. Read the graphic's preferred width for the current content.";

            if (id == "UnityEngineUIText.__CalculateLayoutInputVertical__SystemVoid")
                return "The pinned uGUI implementation returns without work on the audited UnityEngine.UI.Text receiver hierarchy. Direct calls preserved layout state in both local VRChat cases. Read the graphic's preferred height for the current content.";

            if (id == "UnityEngineUIText.__GraphicUpdateComplete__SystemVoid")
                return "The pinned uGUI implementation returns without work on the audited UnityEngine.UI.Text receiver hierarchy. Direct calls preserved layout state in both local VRChat cases. Change the graphic property and let the canvas complete its scheduled graphic update.";

            if (id == "UnityEngineUIText.__LayoutComplete__SystemVoid")
                return "The pinned uGUI implementation returns without work on the audited UnityEngine.UI.Text receiver hierarchy. Direct calls preserved layout state in both local VRChat cases. Change the layout input and let the canvas complete its scheduled layout update.";

            if (id == "UnityEngineUIText.__SetNativeSize__SystemVoid")
                return "The pinned uGUI implementation returns without work on the audited UnityEngine.UI.Text receiver hierarchy. Direct calls preserved layout state in both local VRChat cases. Set the Text RectTransform size from the preferred width and height.";

            if (id == "UnityEngineUIToggle.__GraphicUpdateComplete__SystemVoid")
                return "The pinned uGUI implementation returns without work on the audited UnityEngine.UI.Toggle receiver hierarchy. Direct calls preserved layout state in both local VRChat cases. Change the graphic property and let the canvas complete its scheduled graphic update.";

            if (id == "UnityEngineUIToggle.__LayoutComplete__SystemVoid")
                return "The pinned uGUI implementation returns without work on the audited UnityEngine.UI.Toggle receiver hierarchy. Direct calls preserved layout state in both local VRChat cases. Change the layout input and let the canvas complete its scheduled layout update.";

            if (id == "UnityEngineDebug.__AssertFormat__SystemBoolean_SystemString_SystemObjectArray__SystemVoid")
                return "Reference only for Worlds SDK 3.10.6. The Udon wrapper does not emit assertion output. Use Branch and call LogErrorFormat on the false output.";

            if (id == "UnityEngineDebug.__AssertFormat__SystemBoolean_UnityEngineObject_SystemString_SystemObjectArray__SystemVoid")
                return "Reference only for Worlds SDK 3.10.6. The Udon wrapper does not emit assertion output. Use Branch and call LogErrorFormat on the false output.";

            if (id == "UnityEngineDebug.__Assert__SystemBoolean_SystemObject_UnityEngineObject__SystemVoid")
                return "Reference only for Worlds SDK 3.10.6. The Udon wrapper does not emit assertion output. Use Branch and call LogError on the false output.";

            if (id == "UnityEngineDebug.__Assert__SystemBoolean_SystemObject__SystemVoid")
                return "Reference only for Worlds SDK 3.10.6. The Udon wrapper does not emit assertion output. Use Branch and call LogError on the false output.";

            if (id == "UnityEngineDebug.__Assert__SystemBoolean_SystemString_UnityEngineObject__SystemVoid")
                return "Reference only for Worlds SDK 3.10.6. The Udon wrapper does not emit assertion output. Use Branch and call LogError on the false output.";

            if (id == "UnityEngineDebug.__Assert__SystemBoolean_SystemString__SystemVoid")
                return "Reference only for Worlds SDK 3.10.6. The Udon wrapper does not emit assertion output. Use Branch and call LogError on the false output.";

            if (id == "UnityEngineDebug.__Assert__SystemBoolean_UnityEngineObject__SystemVoid")
                return "Reference only for Worlds SDK 3.10.6. The Udon wrapper does not emit assertion output. Use Branch and call LogError on the false output.";

            if (id == "UnityEngineDebug.__Assert__SystemBoolean__SystemVoid")
                return "Reference only for Worlds SDK 3.10.6. The Udon wrapper does not emit assertion output. Use Branch and call LogError on the false output.";

            if (id == "UnityEngineDebug.__LogAssertionFormat__SystemString_SystemObjectArray__SystemVoid")
                return "Reference only for Worlds SDK 3.10.6. The Udon wrapper does not emit assertion output. Use LogErrorFormat to report an error.";

            if (id == "UnityEngineDebug.__LogAssertionFormat__UnityEngineObject_SystemString_SystemObjectArray__SystemVoid")
                return "Reference only for Worlds SDK 3.10.6. The Udon wrapper does not emit assertion output. Use LogErrorFormat to report an error.";

            if (id == "UnityEngineDebug.__LogAssertion__SystemObject_UnityEngineObject__SystemVoid")
                return "Reference only for Worlds SDK 3.10.6. The Udon wrapper does not emit assertion output. Use LogError to report an error.";

            if (id == "UnityEngineDebug.__LogAssertion__SystemObject__SystemVoid")
                return "Reference only for Worlds SDK 3.10.6. The Udon wrapper does not emit assertion output. Use LogError to report an error.";

            if (id == "UnityEngineCustomRenderTexture.__set_isPowerOfTwo__SystemBoolean__SystemVoid")
                return "Reference only for Worlds SDK 3.10.6. Unity's obsolete setter does not change the texture. Set Width and Height to powers of two before creating the texture. Use Next Power of Two to calculate each size.";

            if (id == "UnityEngineRenderTexture.__set_isPowerOfTwo__SystemBoolean__SystemVoid")
                return "Reference only for Worlds SDK 3.10.6. Unity's obsolete setter does not change the texture. Set Width and Height to powers of two before creating the texture. Use Next Power of Two to calculate each size.";

            if (id == "UnityEngineGizmos.__get_color__UnityEngineColor")
                return "Reference only for Worlds SDK 3.10.6. Gizmos color and matrix stay at their defaults in a Windows world build. Read a visible runtime line color with LineRenderer Get Start Color.";

            if (id == "UnityEngineGizmos.__get_matrix__UnityEngineMatrix4x4")
                return "Reference only for Worlds SDK 3.10.6. Gizmos color and matrix stay at their defaults in a Windows world build. Read an object-space conversion with Transform Local To World Matrix.";

            if (id == "UnityEngineGizmos.__set_color__UnityEngineColor__SystemVoid")
                return "Reference only for Worlds SDK 3.10.6. Gizmos color and matrix stay at their defaults in a Windows world build. Set a visible runtime line color with LineRenderer Set Start Color.";

            if (id == "UnityEngineGizmos.__set_matrix__UnityEngineMatrix4x4__SystemVoid")
                return "Reference only for Worlds SDK 3.10.6. Gizmos color and matrix stay at their defaults in a Windows world build. Build a runtime matrix with Matrix4x4 TRS.";

            if (id == "UnityEngineEdgeCollider2D.__set_usedByComposite__SystemBoolean__SystemVoid")
                return "Reference only in the pinned VRChat client. Setting Used By Composite on EdgeCollider2D left the flag false and added no paths. Use a BoxCollider2D or PolygonCollider2D on the same Rigidbody2D as the CompositeCollider2D.";

            if (id == "UnityEngineMatrix4x4.__SetColumn__SystemInt32_UnityEngineVector4__SystemVoid")
                return "Reference only in Worlds SDK 3.10.6. This call leaves the matrix variable unchanged. Read the four columns. Substitute the new column, construct a Matrix4x4 from the four columns, and assign the result.";

            if (id == "UnityEngineMatrix4x4.__SetRow__SystemInt32_UnityEngineVector4__SystemVoid")
                return "Reference only in Worlds SDK 3.10.6. This call leaves the matrix variable unchanged. Read the four columns. Change the selected row component in each column, construct a Matrix4x4, and assign the result.";

            if (id == "UnityEngineMatrix4x4.__SetTRS__UnityEngineVector3_UnityEngineQuaternion_UnityEngineVector3__SystemVoid")
                return "Reference only in Worlds SDK 3.10.6. This call leaves the matrix variable unchanged. Use Matrix4x4.TRS and assign the returned matrix.";

            if (id == "UnityEngineQuaternion.__Normalize__SystemVoid")
                return "Reference only in Worlds SDK 3.10.6. This call leaves the quaternion variable unchanged. Use the Quaternion.Normalize overload that returns a Quaternion and assign the result.";

            if (id == "UnityEngineQuaternion.__SetFromToRotation__UnityEngineVector3_UnityEngineVector3__SystemVoid")
                return "Reference only in Worlds SDK 3.10.6. This call leaves the quaternion variable unchanged. Use Quaternion.FromToRotation and assign the returned rotation.";

            if (id == "UnityEngineQuaternion.__SetLookRotation__UnityEngineVector3_UnityEngineVector3__SystemVoid")
                return "Reference only in Worlds SDK 3.10.6. This call leaves the quaternion variable unchanged. Use the matching Quaternion.LookRotation overload and assign the returned rotation.";

            if (id == "UnityEngineQuaternion.__SetLookRotation__UnityEngineVector3__SystemVoid")
                return "Reference only in Worlds SDK 3.10.6. This call leaves the quaternion variable unchanged. Use the matching Quaternion.LookRotation overload and assign the returned rotation.";

            if (id == "UnityEngineQuaternion.__Set__SystemSingle_SystemSingle_SystemSingle_SystemSingle__SystemVoid")
                return "Reference only in Worlds SDK 3.10.6. This call leaves the quaternion variable unchanged. Construct a Quaternion from the four components and assign the result.";

            if (id == "UnityEngineWheelCollider.__set_contactOffset__SystemSingle__SystemVoid")
                return "In both tested pinned Unity and VRChat profiles, setting Contact Offset on WheelCollider left the value unchanged. To adjust contact offset on a separate collider, use MeshCollider Set Contact Offset.";

            if (id == "UnityEngineWheelCollider.__set_isTrigger__SystemBoolean__SystemVoid")
                return "In both tested profiles on the pinned VRChat client, setting Is Trigger on WheelCollider left the value unchanged after a physics step. For a separate trigger shape, use BoxCollider Set Is Trigger.";

            if (id == "UnityEngineCubemap.__SmoothEdges__SystemInt32__SystemVoid")
                return "Smooth Edges with a width left the sampled pixels unchanged in pinned Unity and VRChat. The local test checked widths 1 and 3. To edit seam texels directly, use Cubemap Set Pixel and then Apply.";

            if (id == "UnityEngineCubemap.__SmoothEdges__SystemVoid")
                return "Smooth Edges left the sampled pixels unchanged on tested 8x8 and 16x16 cubemaps in pinned Unity and VRChat. To edit seam texels directly, use Cubemap Set Pixel and then Apply.";

            if (id == "UnityEngineUIToggle.__Rebuild__UnityEngineUICanvasUpdate__SystemVoid")
                return "Toggle Rebuild has no effect in the tested Windows VRChat client. Unity can fire a Prelayout callback in the Editor, but the Windows player method returns immediately. Use Set Is On on the Toggle to change its state.";

            if (id == "UnityEngineUIButton.__OnMove__UnityEngineEventSystemsAxisEventData__SystemVoid")
                return "This handler requires live AxisEventData with direction, move vector and EventSystem context. In pinned SDK 3.10.6 ordinary Udon Graph, no exposed typed producer or constructor was found; the tested inline and boxed serialization routes lose those fields and context. Use native Unity UI event routing. For script-driven selection, use Select; it does not recreate the full navigation event.";
            if (id == "UnityEngineUIDropdown.__OnMove__UnityEngineEventSystemsAxisEventData__SystemVoid")
                return "This handler requires live AxisEventData with direction, move vector and EventSystem context. In pinned SDK 3.10.6 ordinary Udon Graph, no exposed typed producer or constructor was found; the tested inline and boxed serialization routes lose those fields and context. Use native Unity UI event routing. For script-driven selection, use Select; it does not recreate the full navigation event.";
            if (id == "UnityEngineUIInputField.__OnMove__UnityEngineEventSystemsAxisEventData__SystemVoid")
                return "This handler requires live AxisEventData with direction, move vector and EventSystem context. In pinned SDK 3.10.6 ordinary Udon Graph, no exposed typed producer or constructor was found; the tested inline and boxed serialization routes lose those fields and context. Use native Unity UI event routing. For script-driven selection, use Select; it does not recreate the full navigation event.";
            if (id == "UnityEngineUIScrollbar.__OnMove__UnityEngineEventSystemsAxisEventData__SystemVoid")
                return "This handler requires live AxisEventData with direction, move vector and EventSystem context. In pinned SDK 3.10.6 ordinary Udon Graph, no exposed typed producer or constructor was found; the tested inline and boxed serialization routes lose those fields and context. Use native Unity UI event routing. For script-driven selection, use Select; it does not recreate the full navigation event.";
            if (id == "UnityEngineUISelectable.__OnMove__UnityEngineEventSystemsAxisEventData__SystemVoid")
                return "This handler requires live AxisEventData with direction, move vector and EventSystem context. In pinned SDK 3.10.6 ordinary Udon Graph, no exposed typed producer or constructor was found; the tested inline and boxed serialization routes lose those fields and context. Use native Unity UI event routing. For script-driven selection, use Select; it does not recreate the full navigation event.";
            if (id == "UnityEngineUISlider.__OnMove__UnityEngineEventSystemsAxisEventData__SystemVoid")
                return "This handler requires live AxisEventData with direction, move vector and EventSystem context. In pinned SDK 3.10.6 ordinary Udon Graph, no exposed typed producer or constructor was found; the tested inline and boxed serialization routes lose those fields and context. Use native Unity UI event routing. For script-driven selection, use Select; it does not recreate the full navigation event.";
            if (id == "UnityEngineUIToggle.__OnMove__UnityEngineEventSystemsAxisEventData__SystemVoid")
                return "This Toggle handler requires a live AxisEventData. The pinned SDK has no registered constructor or typed producer for that payload; passing null throws in the tested VRChat client. Use native Unity UI event routing. For a script-driven selection, use Select; that alternative does not recreate the full pointer or navigation event.";

            if (id == "UnityEngineUIToggle.__OnPointerClick__UnityEngineEventSystemsPointerEventData__SystemVoid")
                return "This Toggle handler requires a live PointerEventData. The pinned SDK has no registered constructor or typed producer for that payload; passing null throws in the tested VRChat client. Use native Unity UI event routing. For a script-driven toggle value, use Set Is On; that alternative does not recreate the full pointer or navigation event.";

            if (id == "UnityEngineUIToggle.__OnPointerDown__UnityEngineEventSystemsPointerEventData__SystemVoid")
                return "This Toggle handler requires a live PointerEventData. The pinned SDK has no registered constructor or typed producer for that payload; passing null throws in the tested VRChat client. Use native Unity UI event routing. For a script-driven toggle value, use Set Is On; that alternative does not recreate the full pointer or navigation event.";

            if (id == "UnityEngineUIToggle.__OnPointerUp__UnityEngineEventSystemsPointerEventData__SystemVoid")
                return "This Toggle handler requires a live PointerEventData. The pinned SDK has no registered constructor or typed producer for that payload; passing null throws in the tested VRChat client. Use native Unity UI event routing. For a script-driven toggle value, use Set Is On; that alternative does not recreate the full pointer or navigation event.";

            if (id == "UnityEngineRenderSettings.__set_name__SystemString__SystemVoid")
                return "Reference only for Worlds SDK 3.10.6. The RenderSettings singleton kept its original name after this write in the tested Unity editor and Windows VRChat client.";

            if (id == "UnityEngineRenderSettings.__set_defaultReflectionMode__UnityEngineRenderingDefaultReflectionMode__SystemVoid")
                return "Reference only for Worlds SDK 3.10.6. The stock Udon compiler could not resolve DefaultReflectionMode for this setter with a literal or a connected input.";
            switch (id)
            {
                case "UnityEngineUIAspectRatioFitter.__IsDestroyed__SystemBoolean":
                case "UnityEngineUIBaseMeshEffect.__IsDestroyed__SystemBoolean":
                case "UnityEngineUIButton.__IsDestroyed__SystemBoolean":
                case "UnityEngineUICanvasScaler.__IsDestroyed__SystemBoolean":
                case "UnityEngineUIContentSizeFitter.__IsDestroyed__SystemBoolean":
                case "UnityEngineUIDropdown.__IsDestroyed__SystemBoolean":
                case "UnityEngineUIGraphic.__IsDestroyed__SystemBoolean":
                case "UnityEngineUIGridLayoutGroup.__IsDestroyed__SystemBoolean":
                case "UnityEngineUIHorizontalLayoutGroup.__IsDestroyed__SystemBoolean":
                case "UnityEngineUIHorizontalOrVerticalLayoutGroup.__IsDestroyed__SystemBoolean":
                case "UnityEngineUIImage.__IsDestroyed__SystemBoolean":
                case "UnityEngineUIInputField.__IsDestroyed__SystemBoolean":
                case "UnityEngineUILayoutElement.__IsDestroyed__SystemBoolean":
                case "UnityEngineUILayoutGroup.__IsDestroyed__SystemBoolean":
                case "UnityEngineUIMask.__IsDestroyed__SystemBoolean":
                case "UnityEngineUIMaskableGraphic.__IsDestroyed__SystemBoolean":
                case "UnityEngineUIOutline.__IsDestroyed__SystemBoolean":
                case "UnityEngineUIPositionAsUV1.__IsDestroyed__SystemBoolean":
                case "UnityEngineUIRawImage.__IsDestroyed__SystemBoolean":
                case "UnityEngineUIRectMask2D.__IsDestroyed__SystemBoolean":
                case "UnityEngineUIScrollRect.__IsDestroyed__SystemBoolean":
                case "UnityEngineUIScrollbar.__IsDestroyed__SystemBoolean":
                case "UnityEngineUISelectable.__IsDestroyed__SystemBoolean":
                case "UnityEngineUIShadow.__IsDestroyed__SystemBoolean":
                case "UnityEngineUISlider.__IsDestroyed__SystemBoolean":
                case "UnityEngineUIText.__IsDestroyed__SystemBoolean":
                case "UnityEngineUIToggle.__IsDestroyed__SystemBoolean":
                case "UnityEngineUIToggleGroup.__IsDestroyed__SystemBoolean":
                case "UnityEngineUIVerticalLayoutGroup.__IsDestroyed__SystemBoolean":
                    return "Reference only for Worlds SDK 3.10.6. The stock Udon IsDestroyed wrapper halts on a destroyed UI receiver. Use UnityEngine.Object equality (== null) to check the reference instead.";
            }
            if (id == "UnityEngineUIGraphicRaycaster.__IsDestroyed__SystemBoolean")
                return "Reference only for Worlds SDK 3.10.6. The stock call halts Udon on a destroyed GraphicRaycaster, and the VM also fails while formatting the exception. Use UnityEngine.Object equality (== null).";
            if (ConstraintLockSetters.Contains(id)) return ConstraintLockReference;
            if (id.StartsWith(OffMeshPrefix, StringComparison.Ordinal) &&
                OffMeshReferenceSignatures.Contains(id.Substring(OffMeshPrefix.Length)))
                return OffMeshReference;
            return null;
        }

        private static IReadOnlyList<XeroxNodePin> Pins(UdonNodeDefinition definition)
        {
            var pins = new List<XeroxNodePin>();
            if (definition.flow)
            {
                if (!definition.fullName.StartsWith("Event_", StringComparison.Ordinal))
                    pins.Add(new XeroxNodePin("Execute", null, false, true));
                if (definition.outputFlowNames.Count == 0)
                    pins.Add(new XeroxNodePin("Then", null, true, true));
                else
                    foreach (var label in definition.outputFlowNames)
                        pins.Add(new XeroxNodePin(label, null, true, true));
            }
            foreach (var input in definition.Inputs)
                pins.Add(new XeroxNodePin(input.name, input.type, false));
            foreach (var output in definition.Outputs)
                pins.Add(new XeroxNodePin(output.name, output.type, true));
            return pins;
        }

        private static bool CanPlace(string id) =>
            !id.StartsWith("Variable_", StringComparison.Ordinal) &&
            id != "Get_Variable" && id != "Set_Variable" && id != "Event_OnVariableChanged";
    }
}

