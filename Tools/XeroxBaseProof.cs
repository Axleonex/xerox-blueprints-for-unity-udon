using System;
using System.IO;
using System.Linq;
using PortalFlow.Xerox.VRChat.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram.UI.GraphView;

public static class XeroxBaseProof
{
    public static void Run()
    {
        string output = Environment.GetEnvironmentVariable("XEROX_VERIFY_OUTPUT");
        try
        {
            var packages = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages();
            if (Application.unityVersion != "2022.3.22f1" ||
                !packages.Any(p => p.name == "com.vrchat.worlds" && p.version == "3.10.6") ||
                !packages.Any(p => p.name == "com.portalflow.xerox" && p.displayName == "Xerox" && p.version == "0.2.0-preview.73-standalone") ||
                packages.Any(p => p.name.StartsWith("com.portalflow.", StringComparison.Ordinal) && p.name != "com.portalflow.xerox"))
                throw new InvalidOperationException("Expected the isolated Xerox base with the pinned SDK.");
            const string scenePath = "Assets/XeroxBaseProof/TwoDoorStarter.unity";
            const string graphPath = "Assets/XeroxBaseProof/SyncedDoorCaller.asset";
            var scene = EditorSceneManager.OpenScene(scenePath);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the stock caller scene.");
            EditorSceneManager.OpenScene(scenePath);
            var graph = AssetDatabase.LoadAssetAtPath<UdonGraphProgramAsset>(graphPath);
            var window = EditorWindow.CreateWindow<UdonGraphWindow>();
            int count;
            try
            {
                window.Show();
                window.LoadGraphFromAsset(graph);
                var view = window.rootVisualElement.Query<UdonGraph>().ToList().Single(v => v.graphProgramAsset == graph);
                view.Reload();
                count = view.Query<UdonNode>().ToList().Count;
                if (count == 0 || !graph.graphData.nodes.Any(node => node.flowUIDs.Any(value => !string.IsNullOrEmpty(value))))
                    throw new InvalidOperationException("The stock graph lost its saved connections.");
                graph.RefreshProgram();
                if (graph.SerializedProgramAsset?.RetrieveProgram() == null || !string.IsNullOrEmpty(graph.AssemblyError))
                    throw new InvalidOperationException("The stock graph did not compile.");
                if (XeroxUdonNodeCatalog.Current == null) throw new InvalidOperationException("Finder's native catalog failed to load.");
            }
            finally { window.Close(); }
            File.WriteAllText(Path.Combine(output, "BASE-ONLY-PASS.txt"),
                "Xerox-only 3.10.6 host saved the Two-Door scene, reopened " + count + " native connected nodes in the official Udon Graph, and loaded Finder.");
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            File.WriteAllText(Path.Combine(output, "BASE-ONLY-ERROR.txt"), error.ToString());
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }
}
