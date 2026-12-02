using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortalFlow.Xerox.Editor
{
    [Serializable]
    public sealed class XeroxVariableRequirement
    {
        public string name = "";
        public string typeName = "System.Single";
    }

    public sealed class XeroxContractAsset : ScriptableObject
    {
        public int schemaVersion = 1;
        public string contractId = "";
        public string entryEvent = "";
        public List<XeroxVariableRequirement> variables = new List<XeroxVariableRequirement>();
    }

    [Serializable]
    public sealed class XeroxDiagnostic
    {
        public string code;
        public string[] arguments;
        public bool error;
        public XeroxDiagnostic(string code, bool error, params string[] arguments)
        { this.code = code; this.error = error; this.arguments = arguments; }
        public string Message => XeroxStrings.Get(code, arguments);
    }

    public interface IXeroxBackend
    {
        List<XeroxDiagnostic> Inspect(UnityEngine.Object target, XeroxContractAsset contract);
        bool CanOpenNativeGraph(UnityEngine.Object target);
        void OpenNativeGraph(UnityEngine.Object target);
    }

    public static class XeroxServices
    {
        public static IXeroxBackend Backend { get; set; }
    }

    public static class XeroxContractRules
    {
        public static readonly string[] SupportedTypes = {
            "System.Boolean", "System.Int32", "System.Single", "System.String",
            "UnityEngine.GameObject", "UnityEngine.Transform", "UnityEngine.Object"
        };

        public static List<XeroxDiagnostic> Validate(XeroxContractAsset contract)
        {
            var diagnostics = new List<XeroxDiagnostic>();
            if (contract == null)
            {
                diagnostics.Add(new XeroxDiagnostic("diag.contractMissing", true));
                return diagnostics;
            }
            if (contract.schemaVersion != 1)
                diagnostics.Add(new XeroxDiagnostic("diag.schema", true, contract.schemaVersion.ToString()));
            if (string.IsNullOrWhiteSpace(contract.contractId))
                diagnostics.Add(new XeroxDiagnostic("diag.contractId", true));
            if (string.IsNullOrWhiteSpace(contract.entryEvent) || contract.entryEvent != contract.entryEvent.Trim())
                diagnostics.Add(new XeroxDiagnostic("diag.eventName", true));
            var seen = new HashSet<string>(StringComparer.Ordinal);
            if (contract.variables == null)
            {
                diagnostics.Add(new XeroxDiagnostic("diag.variablesMissing", true));
                return diagnostics;
            }
            foreach (var variable in contract.variables)
            {
                if (variable == null || string.IsNullOrWhiteSpace(variable.name)
                    || variable.name != variable.name.Trim())
                {
                    diagnostics.Add(new XeroxDiagnostic("diag.variableName", true));
                    continue;
                }
                if (!seen.Add(variable.name))
                    diagnostics.Add(new XeroxDiagnostic("diag.duplicate", true, variable.name));
                if (Array.IndexOf(SupportedTypes, variable.typeName) < 0)
                    diagnostics.Add(new XeroxDiagnostic("diag.typeUnsupported", true, variable.name, variable.typeName ?? ""));
            }
            return diagnostics;
        }
    }
}
