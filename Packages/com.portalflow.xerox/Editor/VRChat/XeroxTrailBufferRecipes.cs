using System;
using System.Linq;
using PortalFlow.Xerox.Editor;
using UnityEditor;
using UnityEngine;
using VRC.Udon.Editor;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram.UI.GraphView;
using VRC.Udon.Graph;
using VRC.Udon.Serialization;

namespace PortalFlow.Xerox.VRChat.Editor
{
    // Editor-only ordinary-stock graph expansion. Never creates a runtime module.
    public static class XeroxTrailBufferRecipes
    {
        public enum Kind { ReadPositions, ReadVisiblePositions }
        public const string IdPrefix="xerox.trail.";
        public static string Target(Kind kind)=>kind switch
        {
            Kind.ReadPositions=>"UnityEngineTrailRenderer.__GetPositions__UnityEngineVector3Array__SystemInt32",
            Kind.ReadVisiblePositions=>"UnityEngineTrailRenderer.__GetVisiblePositions__UnityEngineVector3Array__SystemInt32",
            _=>throw new ArgumentOutOfRangeException(nameof(kind))
        };
        public static bool TryKind(string id, out Kind kind)
        {
            kind = default;
            return id != null && id.StartsWith(IdPrefix, StringComparison.Ordinal) &&
                Enum.TryParse(id.Substring(IdPrefix.Length), out kind) && Enum.IsDefined(typeof(Kind), kind) &&
                id == IdPrefix + kind;
        }

        public static string Preview(UdonGraphData graph, Kind kind)
        {
            Target(kind);
            if (graph?.nodes == null) throw new ArgumentNullException(nameof(graph));
            var used = graph.nodes.Select(n => n.fullName.StartsWith("Variable_", StringComparison.Ordinal)
                ? n.nodeValues.ElementAtOrDefault(1)?.Deserialize() as string
                : n.fullName == "Event_Custom" ? n.nodeValues.ElementAtOrDefault(0)?.Deserialize() as string : null)
                .Where(n => n != null).ToArray();
            for (int number = 1; number <= graph.nodes.Count + 1; number++)
            {
                string prefix = "Xerox" + kind + number + "_";
                if (!used.Any(n => n.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
                    return XeroxStrings.Get("finder.trailPreview", prefix);
            }
            throw new InvalidOperationException("No collision-free recipe prefix.");
        }

        public static string Insert(UdonGraph view, UdonGraphProgramAsset target, Kind kind, Vector2 position)
        {
            if (!XeroxStockNodePlacement.SupportsEditing || !XeroxStockNodePlacement.IsEditable(view, target))
                throw new InvalidOperationException(XeroxStrings.Get("finder.uneditable"));
            var original = target.graphData;
            var staged = Build(original, kind, position, out string prefix);
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            string label = XeroxStrings.Get("finder.insertRecipe");
            Undo.SetCurrentGroupName(label);
            Undo.RegisterCompleteObjectUndo(target, label);
            try
            {
                target.graphData = staged;
                target.RefreshProgram();
                var program = target.SerializedProgramAsset?.RetrieveProgram();
                if (!string.IsNullOrEmpty(target.AssemblyError) || program == null ||
                    !program.EntryPoints.HasExportedSymbol(prefix + "Enter"))
                    throw new InvalidOperationException(XeroxStrings.Get("finder.trailCompile", target.AssemblyError ?? ""));
                var names = new[] { "Receiver", "Buffer", "Count", "Positions" };
                var types = new[] { typeof(TrailRenderer), typeof(Vector3[]), typeof(int), typeof(Vector3[]) };
                for (int i = 0; i < names.Length; i++)
                    if (!program.SymbolTable.HasAddressForSymbol(prefix + names[i]) ||
                        !program.SymbolTable.GetExportedSymbols().Contains(prefix + names[i]) ||
                        program.SymbolTable.GetSymbolType(prefix + names[i]) != types[i])
                        throw new InvalidOperationException(XeroxStrings.Get("finder.trailContract", prefix + names[i]));
                EditorUtility.SetDirty(target);
                view.Reload();
                Undo.FlushUndoRecordObjects();
                Undo.CollapseUndoOperations(group);
                return prefix;
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                target.graphData = original;
                target.RefreshProgram();
                view.Reload();
                throw;
            }
        }

        public static UdonGraphData Build(UdonGraphData source,Kind kind,Vector2 position,out string prefix)
        {
            if(source==null||source.nodes==null)throw new ArgumentNullException(nameof(source));
            string target=Target(kind);
            var registry=UdonEditorManager.Instance.GetNodeDefinitions().Where(d=>!string.IsNullOrEmpty(d?.fullName)).ToLookup(d=>d.fullName);
            var definition=registry[target].Single();
            if(!definition.Inputs.Select(p=>p.type).SequenceEqual(new[]{typeof(TrailRenderer),typeof(Vector3[])})||
                !definition.Outputs.Select(p=>p.type).SequenceEqual(new[]{typeof(Vector3[]),typeof(int)}))
                throw new InvalidOperationException("Pinned trail-reader signature differs.");
            var graph=new UdonGraphData(source){updateOrder=source.updateOrder};
            var used=source.nodes.Select(n=>n.fullName.StartsWith("Variable_",StringComparison.Ordinal)?n.nodeValues.ElementAtOrDefault(1)?.Deserialize() as string:n.fullName=="Event_Custom"?n.nodeValues.ElementAtOrDefault(0)?.Deserialize() as string:null).Where(n=>n!=null).ToArray();
            prefix=null;
            for(int number=1;number<=source.nodes.Count+1;number++)
            {
                string candidate="Xerox"+kind+number+"_";
                if(!used.Any(n=>n.StartsWith(candidate,StringComparison.OrdinalIgnoreCase))){prefix=candidate;break;}
            }
            if(prefix==null)throw new InvalidOperationException("No collision-free recipe prefix.");
            string namePrefix=prefix;int sequence=0;
            UdonNodeData Add(string id,string[] input,string[] flow,params SerializableObjectContainer[] values)
            {
                if(!registry.Contains(id))throw new InvalidOperationException("Missing stock recipe node: "+id);
                var node=new UdonNodeData(graph,id){uid=Guid.NewGuid().ToString(),fullName=id,position=position+new Vector2((sequence%4)*260,(sequence++/4)*150),nodeUIDs=input.Select(s=>s??"").ToArray(),flowUIDs=flow,nodeValues=values};node.SetGraph(graph);graph.nodes.Add(node);return node;
            }
            UdonNodeData Variable(string type,string name,Type clr,object value)=>Add("Variable_"+type,new string[5],Array.Empty<string>(),Value(value,clr),Value(namePrefix+name,typeof(string)),Value(true,typeof(bool)),Value(false,typeof(bool)),Value("none",typeof(string)));
            UdonNodeData Get(UdonNodeData variable)=>Add("Get_Variable",new string[1],Array.Empty<string>(),Value(variable.uid,typeof(string)));
            UdonNodeData Set(UdonNodeData variable,string wire,UdonNodeData next,Type type,object zero)=>Add("Set_Variable",new[]{"",wire,""},next==null?new string[1]:new[]{next.uid},Value(variable.uid,typeof(string)),Value(zero,type),Value(false,typeof(bool)));
            string Wire(UdonNodeData node,int output=0)=>node.uid+"|"+output;
            var receiver=Variable("UnityEngineTrailRenderer","Receiver",typeof(TrailRenderer),null);
            var buffer=Variable("UnityEngineVector3Array","Buffer",typeof(Vector3[]),null);
            var count=Variable("SystemInt32","Count",typeof(int),-1);
            var positions=Variable("UnityEngineVector3Array","Positions",typeof(Vector3[]),null);
            var call=Add(target,new[]{Wire(Get(receiver)),Wire(Get(buffer))},definition.flow?new string[1]:Array.Empty<string>(),Value(null,typeof(TrailRenderer)),Value(null,typeof(Vector3[])));
            // Typed Positions is explicitly the original caller-owned buffer, not faulty output0.
            var setPositions=Set(positions,Wire(Get(buffer)),null,typeof(Vector3[]),null);
            var setCount=Set(count,Wire(call,1),setPositions,typeof(int),-1);
            if(definition.flow)call.flowUIDs=new[]{setCount.uid};
            Add("Event_Custom",new string[2],new[]{(definition.flow?call:setCount).uid},Value(namePrefix+"Enter",typeof(string)),Value(0,typeof(int)));
            return graph;
        }
        private static SerializableObjectContainer Value(object value,Type declared)
        {
            if(value!=null&&!declared.IsInstanceOfType(value))throw new InvalidOperationException("Invalid typed stock value.");
            var result=SerializableObjectContainer.Serialize(value,value!=null&&declared==typeof(object)?value.GetType():declared);
            if(value is string expected&&(!(result.Deserialize() is string actual)||expected!=actual))throw new InvalidOperationException("SDK lost recipe string.");
            return result;
        }
    }
}
