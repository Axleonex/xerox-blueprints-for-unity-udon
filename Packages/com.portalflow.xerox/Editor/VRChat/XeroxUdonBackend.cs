using System;
using System.Collections.Generic;
using System.Linq;
using PortalFlow.Xerox.Editor;
using UnityEditor;
using UnityEngine;
using VRC.Udon;
using VRC.Udon.ProgramSources;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram.UI.GraphView;

namespace PortalFlow.Xerox.VRChat.Editor
{
    [InitializeOnLoad]
    public sealed class XeroxUdonBackend : IXeroxBackend
    {
        static XeroxUdonBackend() { XeroxServices.Backend = new XeroxUdonBackend(); }

        private static UdonGraphProgramAsset Resolve(UnityEngine.Object target, out UdonBehaviour behaviour, out string failure)
        {
            behaviour = target as UdonBehaviour;
            failure = "diag.sourceUnsupported";
            if (target is GameObject gameObject)
            {
                var components = gameObject.GetComponents<UdonBehaviour>();
                if (components.Length > 1)
                {
                    failure = "diag.targetAmbiguous";
                    return null;
                }
                if (components.Length == 1) behaviour = components[0];
            }
            return behaviour != null ? behaviour.programSource as UdonGraphProgramAsset : target as UdonGraphProgramAsset;
        }

        public bool CanOpenNativeGraph(UnityEngine.Object target) => Resolve(target, out _, out _) != null;

        public void OpenNativeGraph(UnityEngine.Object target)
        {
            var source = Resolve(target, out var behaviour, out var failure);
            if (source == null) throw new InvalidOperationException(XeroxStrings.Get(failure));
            var window = EditorWindow.GetWindow<UdonGraphWindow>(XeroxStrings.Get("nativeGraphTitle"), true, typeof(SceneView));
            window.LoadGraphFromAsset(source, behaviour);
        }

        public List<XeroxDiagnostic> Inspect(UnityEngine.Object target, XeroxContractAsset contract)
        {
            var diagnostics = XeroxContractRules.Validate(contract);
            if (diagnostics.Any(item => item.error)) return diagnostics;
            if (target == null)
            {
                diagnostics.Add(new XeroxDiagnostic("diag.targetMissing", true));
                return diagnostics;
            }
            var source = Resolve(target, out _, out var failure);
            if (source == null)
            {
                diagnostics.Add(new XeroxDiagnostic(failure, true));
                return diagnostics;
            }
            // SerializedProgramAsset may create/compile/delete SDK caches. Inspection must not call it.
            // This convention is pinned to the installed 3.10.4/3.10.6 SDK sources; freshness is still unverified.
            var path = AssetDatabase.GetAssetPath(source);
            var guid = string.IsNullOrEmpty(path) ? "" : AssetDatabase.AssetPathToGUID(path);
            var snapshot = string.IsNullOrEmpty(guid) ? null : AssetDatabase.LoadAssetAtPath<AbstractSerializedUdonProgramAsset>(
                "Assets/SerializedUdonPrograms/" + guid + ".asset");
            VRC.Udon.Common.Interfaces.IUdonProgram program = null;
            try { if (snapshot != null && snapshot.name == guid) program = snapshot.RetrieveProgram(); }
            catch (Exception exception)
            {
                diagnostics.Add(new XeroxDiagnostic("diag.programUnreadable", true, exception.Message));
                return diagnostics;
            }
            if (program?.EntryPoints == null || program.SymbolTable == null)
            {
                diagnostics.Add(new XeroxDiagnostic("diag.programMissing", true));
                return diagnostics;
            }
            if (!program.EntryPoints.HasExportedSymbol(contract.entryEvent))
                diagnostics.Add(new XeroxDiagnostic("diag.eventMissing", true, contract.entryEvent));
            foreach (var variable in contract.variables)
            {
                if (!program.SymbolTable.GetSymbols().Contains(variable.name))
                    diagnostics.Add(new XeroxDiagnostic("diag.variableMissing", true, variable.name));
                else if (!program.SymbolTable.HasExportedSymbol(variable.name))
                    diagnostics.Add(new XeroxDiagnostic("diag.variablePrivate", true, variable.name));
                else if (program.SymbolTable.GetSymbolType(variable.name)?.FullName != variable.typeName)
                    diagnostics.Add(new XeroxDiagnostic("diag.variableType", true, variable.name, variable.typeName,
                        program.SymbolTable.GetSymbolType(variable.name)?.FullName ?? ""));
            }
            if (!diagnostics.Any(item => item.error)) diagnostics.Add(new XeroxDiagnostic("diag.compatible", false));
            diagnostics.Add(new XeroxDiagnostic("diag.freshness", false));
            return diagnostics;
        }
    }
}
