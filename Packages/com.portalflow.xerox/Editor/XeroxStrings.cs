using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortalFlow.Xerox.Editor
{
    public static class XeroxStrings
    {
        [Serializable] private sealed class Entry { public string key; public string value; }
        [Serializable] private sealed class Table { public Entry[] entries; }
        private static Dictionary<string, string> values;
        public static readonly string[] RequiredKeys = {
            "title", "intro", "target", "contract", "createContract", "newContractTitle", "newContractPrompt",
            "inspect", "openNative", "noBackend", "nativeGraphTitle", "schemaLabel", "idLabel", "eventLabel",
            "variablesLabel", "nameLabel", "typeLabel", "addVariable", "removeVariable", "resultEmpty", "validShape",
            "diag.contractMissing", "diag.schema", "diag.contractId", "diag.eventName", "diag.variablesMissing",
            "diag.variableName", "diag.duplicate", "diag.typeUnsupported", "diag.targetMissing", "diag.targetAmbiguous", "diag.sourceUnsupported",
            "diag.programMissing", "diag.eventMissing", "diag.variableMissing", "diag.variablePrivate",
            "diag.variableType", "diag.freshness", "diag.compatible", "diag.openFailed", "diag.programUnreadable"
        };

        private static Dictionary<string, string> Values
        {
            get
            {
                if (values != null) return values;
                values = new Dictionary<string, string>(StringComparer.Ordinal);
                var resource = Resources.Load<TextAsset>("PortalFlowXeroxStrings.en");
                if (resource == null) return values;
                var table = JsonUtility.FromJson<Table>(resource.text);
                if (table?.entries == null) return values;
                foreach (var entry in table.entries)
                    if (entry != null && !string.IsNullOrEmpty(entry.key)) values[entry.key] = entry.value;
                return values;
            }
        }

        public static bool Has(string key) => Values.ContainsKey(key);
        public static string Get(string key, params string[] arguments)
        {
            if (!Values.TryGetValue(key, out var value)) return "[" + key + "]";
            return arguments == null || arguments.Length == 0 ? value : string.Format(value, arguments);
        }
    }
}
