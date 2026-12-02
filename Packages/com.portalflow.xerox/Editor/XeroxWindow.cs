using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PortalFlow.Xerox.Editor
{
    public sealed class XeroxWindow : EditorWindow
    {
        [SerializeField] private UnityEngine.Object target;
        [SerializeField] private XeroxContractAsset contract;
        private List<XeroxDiagnostic> diagnostics = new List<XeroxDiagnostic>();
        private Vector2 scroll;

        // Stable Unity command identifier; displayed window and content use the localization table.
        [MenuItem("Window/PortalFlow/Xerox")]
        public static void ShowWindow()
        {
            var window = GetWindow<XeroxWindow>();
            window.titleContent = new GUIContent(XeroxStrings.Get("title"));
            window.minSize = new Vector2(430, 330);
        }

        public void SetSelection(UnityEngine.Object newTarget, XeroxContractAsset newContract)
        { target = newTarget; contract = newContract; diagnostics.Clear(); Repaint(); }

        private void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField(XeroxStrings.Get("title"), EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(XeroxStrings.Get("intro"), MessageType.Info);
            EditorGUI.BeginChangeCheck();
            var nextTarget = EditorGUILayout.ObjectField(XeroxStrings.Get("target"), target, typeof(UnityEngine.Object), true);
            var nextContract = (XeroxContractAsset)EditorGUILayout.ObjectField(XeroxStrings.Get("contract"), contract, typeof(XeroxContractAsset), false);
            if (EditorGUI.EndChangeCheck()) SetSelection(nextTarget, nextContract);
            if (GUILayout.Button(XeroxStrings.Get("createContract"))) CreateContract();
            if (XeroxServices.Backend == null)
            {
                EditorGUILayout.HelpBox(XeroxStrings.Get("noBackend"), MessageType.Warning);
                EditorGUILayout.HelpBox(XeroxStrings.Get("finder.sdkMissing"), MessageType.Info);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(XeroxStrings.Get("inspect")))
                {
                    diagnostics = XeroxServices.Backend == null
                        ? XeroxContractRules.Validate(contract) : XeroxServices.Backend.Inspect(target, contract);
                    if (XeroxServices.Backend == null && diagnostics.Count == 0)
                        diagnostics.Add(new XeroxDiagnostic("validShape", false));
                }
                using (new EditorGUI.DisabledScope(XeroxServices.Backend == null || !XeroxServices.Backend.CanOpenNativeGraph(target)))
                    if (GUILayout.Button(XeroxStrings.Get("openNative")))
                    {
                        try { XeroxServices.Backend.OpenNativeGraph(target); }
                        catch (Exception exception)
                        { diagnostics.Add(new XeroxDiagnostic("diag.openFailed", true, exception.Message)); }
                    }
            }
            if (diagnostics.Count == 0) EditorGUILayout.LabelField(XeroxStrings.Get("resultEmpty"), EditorStyles.wordWrappedLabel);
            foreach (var diagnostic in diagnostics)
                EditorGUILayout.HelpBox(diagnostic.Message, diagnostic.error ? MessageType.Error : MessageType.Info);
            EditorGUILayout.EndScrollView();
        }

        private void CreateContract()
        {
            var path = EditorUtility.SaveFilePanelInProject(XeroxStrings.Get("newContractTitle"),
                "XeroxContract", "asset", XeroxStrings.Get("newContractPrompt"));
            if (string.IsNullOrEmpty(path)) return;
            var created = CreateInstance<XeroxContractAsset>();
            AssetDatabase.CreateAsset(created, path);
            AssetDatabase.SaveAssetIfDirty(created);
            contract = created;
            Selection.activeObject = created;
            diagnostics.Clear();
        }
    }

    [CustomEditor(typeof(XeroxContractAsset))]
    public sealed class XeroxContractInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("schemaVersion"), new GUIContent(XeroxStrings.Get("schemaLabel")));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("contractId"), new GUIContent(XeroxStrings.Get("idLabel")));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("entryEvent"), new GUIContent(XeroxStrings.Get("eventLabel")));
            var variables = serializedObject.FindProperty("variables");
            EditorGUILayout.LabelField(XeroxStrings.Get("variablesLabel"), EditorStyles.boldLabel);
            for (var index = 0; index < variables.arraySize; index++)
            {
                var item = variables.GetArrayElementAtIndex(index);
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.PropertyField(item.FindPropertyRelative("name"), new GUIContent(XeroxStrings.Get("nameLabel")));
                    var type = item.FindPropertyRelative("typeName");
                    var selected = Array.IndexOf(XeroxContractRules.SupportedTypes, type.stringValue);
                    var next = EditorGUILayout.Popup(XeroxStrings.Get("typeLabel"), selected, XeroxContractRules.SupportedTypes);
                    if (next >= 0 && next != selected) type.stringValue = XeroxContractRules.SupportedTypes[next];
                    if (GUILayout.Button(XeroxStrings.Get("removeVariable")))
                    { variables.DeleteArrayElementAtIndex(index); break; }
                }
            }
            if (GUILayout.Button(XeroxStrings.Get("addVariable")))
            {
                var index = variables.arraySize;
                variables.InsertArrayElementAtIndex(index);
                variables.GetArrayElementAtIndex(index).FindPropertyRelative("name").stringValue = "";
                variables.GetArrayElementAtIndex(index).FindPropertyRelative("typeName").stringValue = "System.Single";
            }
            serializedObject.ApplyModifiedProperties();
            foreach (var diagnostic in XeroxContractRules.Validate((XeroxContractAsset)target))
                EditorGUILayout.HelpBox(diagnostic.Message, MessageType.Error);
        }
    }
}
