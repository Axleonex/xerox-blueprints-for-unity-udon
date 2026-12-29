using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace PortalFlow.Xerox.VRChat.Editor
{
    [Serializable]
    public sealed class XeroxEffectNode
    {
        public string id,op,caption;
        // Each socket holds either a numeric literal or a reference to a node's output.
        public string[] inputs;
        public float x,y;
    }

    [CreateAssetMenu(fileName="Light",menuName="Xerox/Effect Graph")]
    public sealed class XeroxEffectGraph : ScriptableObject
    {
        public string title="Light", parameter="Amount", primary="00dbee", accent="fff576", particles="Motes";
        public int profile;
        public float amount=.5f;
        public List<XeroxEffectNode> nodes=new List<XeroxEffectNode>();
        public string folder="Assets/XeroxMuseum/Compiled";
        public string stem;
        public string surfacePath,particlePath;
        public XeroxEffectNode Output=>nodes.Single(n=>n.op=="Effect");
        public XeroxEffectNode Find(string id)=>nodes.Single(n=>n.id==id);
        public XeroxEffectNode Emitter=>Find(Output.inputs[1]);
        public void Organize()
        {
            // Keep the particle and fragment lanes apart. Right-align nodes with their nearest consumer.
            var ranks=new Dictionary<string,int>();
            var index=nodes.ToDictionary(n=>n.id);
            void Walk(string key,int depth,HashSet<string> stack){
                if(!index.TryGetValue(key,out var n))return;
                if(!stack.Add(key))throw new InvalidOperationException("Feedback loop at "+key);
                if(!ranks.TryGetValue(key,out int old)||depth>old){
                    ranks[key]=depth;
                    foreach(var input in n.inputs)Walk(input,depth+1,stack);
                }
                stack.Remove(key);
            }
            var used=new HashSet<string>();
            void Lane(string root,float y){
                ranks.Clear();Walk(root,1,new HashSet<string>());
                foreach(var col in nodes.Where(n=>ranks.ContainsKey(n.id)&&!used.Contains(n.id)).GroupBy(n=>ranks[n.id])){
                    float offset=y;
                    foreach(var n in col){n.x=-col.Key*294;n.y=offset;offset+=Math.Max(193,107+n.inputs.Length*30);used.Add(n.id);}
                }
            }
            Lane(Output.inputs[0],0);
            float split=nodes.Where(n=>used.Contains(n.id)).Max(n=>n.y)+330;
            Lane(Output.inputs[1],split);
            Output.x=30;Output.y=split-170;used.Add(Output.id);
            int j=0;
            foreach(var n in nodes.Where(n=>!used.Contains(n.id))){n.x=-300*j++;n.y=-270;}
        }
    }
}
