using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
namespace PortalFlow.Xerox.VRChat.Editor
{
    public static class XeroxEffectCompiler
    {
        public static readonly Dictionary<string,string[]> Ports=new Dictionary<string,string[]>();
        static readonly Dictionary<string,string> binary=new Dictionary<string,string>{
            {"Add","+"},{"Subtract","-"},{"Multiply","*"},{"Divide","/"},{"Less","<"},{"Greater",">"},{"Equal","=="},{"And","&&"}};
        static readonly Dictionary<string,string> alias=new Dictionary<string,string>{
            {"Fraction","frac"},{"Vector","float2"},{"Fractal","fb"},{"Rotate","spin"},{"Glow","beam"},{"Voronoi","cellgap"}};
        static XeroxEffectCompiler(){
            void Group(string names,string args){
                foreach(var op in names.Split(' '))Ports[op]=args==""?Array.Empty<string>():args.Split(' ');
            }
            Group("Coordinates Time Profile Control ParticleUV Index","");
            Group("X Y Swap Length Abs Negate Sqrt Fraction Sin Cos Saturate Floor Round Asin Exp2 Noise Fractal Hash","Value");
            Group("Add Subtract Multiply Divide Less Greater Equal And Min Max Dot Pow Atan2","A B");
            Group("Glow Band","Distance Width");Group("Vector","X Y");Group("Step","Edge Value");
            Group("Rotate","Point Radians");Group("Voronoi","Point Time");
            Group("Lerp","From To Blend");Group("Clamp","Value Min Max");Group("Smoothstep","Low High Value");Group("Select","Condition True False");
            Group("Sum","Value Start Count");Group("Radiance","Primary Highlight White Fade");
            Group("Sprite","Mask Fade Gain");Group("Spawn","Rate Limit Seed Burst");
            Group("Sphere","Radius Width Height Depth OffsetY");
            Group("Motion","Slow Fast Rise Orbit");Group("Envelope","LifeMin LifeMax SizeMin SizeMax Peak");
            Group("Emitter","Sprite Spawn Sphere Motion Envelope");Group("Effect","Radiance Emitter");
        }
        static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
        public static float Number(string token){
            if(!float.TryParse(token,NumberStyles.Float,Inv,out float value)||float.IsNaN(value)||float.IsInfinity(value))
                throw new ArgumentException("Expected a finite number, found "+token);
            return value;
        }
        static string Scalar(float f){
            string s=f.ToString("R",Inv);
            return s.Contains(".")||s.Contains("E")?s:s+".0";
        }
        static void Require(bool cond,string message){if(!cond)throw new InvalidOperationException(message);}
        static string PathInAssets(string path){
            Require(path!=null && path.StartsWith("Assets/",StringComparison.Ordinal)&&!path.Contains("..")&&!path.Contains("\\")&&!path.Contains(":"),"Invalid asset path");
            return path;
        }
        sealed class Writer
        {
            readonly XeroxEffectGraph graph;
            readonly Dictionary<string,XeroxEffectNode> map;
            readonly HashSet<string> open=new HashSet<string>();
            readonly StringBuilder body=new StringBuilder();
            readonly Dictionary<string,string> memo=new Dictionary<string,string>();
            int sums;
            public Writer(XeroxEffectGraph g){
                graph=g;map=g.nodes.ToDictionary(n=>n.id);
                foreach(var n in g.nodes){
                    Require(Ports.TryGetValue(n.op,out var pins)&&n.inputs.Length==pins.Length,"Invalid node "+n.op);
                    Require(Regex.IsMatch(n.id,"^n[0-9]+$"),"Invalid node ID");
                }
                Require(Regex.IsMatch(g.parameter,"^[A-Za-z][A-Za-z0-9_]{0,40}$"),"Invalid property");
                Require(g.Find(g.Output.inputs[0]).op=="Radiance" && g.Emitter.op=="Emitter","Output connections missing");
                for(int i=0;i<5;i++){
                    var n=g.Find(g.Emitter.inputs[i]);Require(n.op==Ports["Emitter"][i],"Incorrect emitter socket "+i);
                    if(i>0)foreach(var a in n.inputs)Number(a);
                }
            }
            string Visit(string key,bool inside=false){
                if(!map.TryGetValue(key,out var n))return Scalar(Number(key));
                string tag=(inside?"i":"o")+key;
                if(memo.TryGetValue(tag,out string known))return known;
                Require(open.Add(key),"Cyclic graph at "+key);
                string A(int i)=>Visit(n.inputs[i],inside);
                string output;
                switch(n.op){
                    case "Coordinates":output="p";break;
                    case "Time":output="seconds";break;
                    case "Profile":output="_Case";break;
                    case "Control":output="_"+graph.parameter;break;
                    case "ParticleUV":output="abs(p)";break;
                    case "Index":Require(inside,"Index must feed a Sum");output="((float)j)";break;
                    case "X":output="("+A(0)+").x";break;
                    case "Y":output="("+A(0)+").y";break;
                    case "Swap":output="("+A(0)+").yx";break;
                    case "Negate":output="(-"+A(0)+")";break;
                    case "Select":output="("+A(0)+"?"+A(1)+":"+A(2)+")";break;
                    case "Sum":{
                        Require(!inside,"Nested Sum not supported");
                        int start=(int)Number(n.inputs[1]),count=(int)Number(n.inputs[2]);
                        Require(count>=1&&count<=96&&Math.Abs(start)<1000,"Sum bounds");
                        string term=Visit(n.inputs[0],true);output="sum"+sums++;
                        body.AppendLine("float "+output+"=0; "+(count>12?"[loop]":"[unroll]")+" for(int j="+start+";j<"+(start+count)+";j++){"+output+"+="+term+";}");
                        break;
                    }
                    case "Radiance":output="float4((_A.rgb*"+A(0)+"+_B.rgb*"+A(1)+"+"+A(2)+")*"+A(3)+",1)";break;
                    case "Sprite":output="float4(i.color.rgb*i.color.a*"+A(0)+"*"+A(2)+"*"+A(1)+",1)";break;
                    case "Effect":case "Emitter":case "Sphere":case "Motion":case "Spawn":case "Envelope":throw new ArgumentException("Expected a math node at "+key);
                    default:
                        if(binary.TryGetValue(n.op,out string op))output="("+A(0)+" "+op+" "+A(1)+")";
                        else output=(alias.TryGetValue(n.op,out string fn)?fn:n.op.ToLowerInvariant())+"("+string.Join(",",Enumerable.Range(0,n.inputs.Length).Select(A))+")";
                        break;
                }
                open.Remove(key);
                Require(output.Length<65000,"Expression too large");
                memo[tag]=output;return output;
            }
            public string Source(){
                string sprite=Visit(graph.Emitter.inputs[0]);
                string surface=Visit(graph.Output.inputs[0]);
                return Header.Replace("PROFILE_ID",graph.profile.ToString("00")).Replace("PROPERTY_ID",graph.parameter)+
                    "\nif(_Particle>.5)return "+sprite+";\n"+body+"return "+surface+";\n}\nENDCG\n}\n}\n}\n";
            }
        }
        public static string Source(XeroxEffectGraph g)=>new Writer(g).Source();
        const string Header=@"Shader ""Xerox/Graph/PROFILE_ID"" {
Properties {
_A(""Primary"",Color)=(1,1,1,1)
_B(""Accent"",Color)=(1,1,1,1)
_Case(""Phase"",Float)=0
_PROPERTY_ID(""PROPERTY_ID"",Range(0,1))=0.5
[HideInInspector]_Particle(""Sprite"",Float)=0
[HideInInspector]_SampleTime(""Comparison clock"",Float)=-1
}
SubShader { Tags { ""Queue""=""Transparent"" ""RenderType""=""Transparent"" }
 Pass { Cull Off Blend One One ZWrite Off
 CGPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
#include ""UnityCG.cginc""
struct Input {float4 vertex:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID};
struct Output {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; float3 world:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO};
Output vert(Input v){
 Output o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_OUTPUT(Output,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
 o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;o.world=mul(unity_ObjectToWorld,v.vertex).xyz;return o;
}
float hash(float2 p){float3 h=frac(p.xyx*.1031);h+=dot(h,h.yzx+33.33);return frac((h.x+h.y)*h.z);}
float noise(float2 p){float2 i=floor(p),f=frac(p); f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
float fb(float2 p){return .55*noise(p)+.26*noise(p*2.13)+.13*noise(p*4.31)+.06*noise(p*8.63);}
float beam(float x,float w){return exp2(-abs(x)/w);}
float band(float x,float w){return 1-smoothstep(w,w+0.009,abs(x));}
float2 spin(float2 p,float a){float c=cos(a),s=sin(a);return float2(c*p.x-s*p.y,s*p.x+c*p.y);}


float cellgap(float2 q,float t){
 float first=4,second=4;
 [unroll]for(int j=-1;j<=1;j++) [unroll]for(int c=-1;c<=1;c++){
 float2 cell=floor(q)+float2(j,c);
 float2 site=cell+.5+.36*sin(t*.68+6.283*float2(hash(cell),hash(cell+7)));
 float d=length(site-q);second=min(second,max(first,d));first=min(first,d);}
 return second-first;
}
float4 _A,_B;
float _Case,_Particle,_SampleTime,_PROPERTY_ID;
float4 frag(Output i):SV_Target{
 float2 p=(i.uv-.5)*2;
 float seconds=_SampleTime<0?_Time.y:_SampleTime;";
        public static string Location(XeroxEffectGraph g){
            Require(Regex.IsMatch(g.stem??"","^[A-Za-z0-9 _-]+$"),"Set an output name");
            return PathInAssets(g.folder+"/"+g.stem+".shader");
        }
        public static Color ColorOf(string hex){
            if(!ColorUtility.TryParseHtmlString("#"+hex,out var c))throw new ArgumentException("Expected a hex colour");
            return c;
        }
        public static void EmitShader(XeroxEffectGraph g){
            var path=Location(g);string code=Source(g);Directory.CreateDirectory(g.folder);
            if(!File.Exists(path)||File.ReadAllText(path)!=code)File.WriteAllText(path,code,new UTF8Encoding(false));
        }
        public static Material Bind(XeroxEffectGraph g,bool sprite){
            string path=PathInAssets(sprite?g.particlePath:g.surfacePath);
            Require(path.EndsWith(".mat",StringComparison.Ordinal),"Material path expected");
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(Location(g));
            Require(shader && !ShaderUtil.ShaderHasError(shader),"Shader failed for "+g.title);
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,path);}
            mat.shader=shader;mat.SetFloat("_Case",g.profile);mat.SetFloat("_Particle",sprite?1:0);mat.SetFloat("_SampleTime",-1);
            mat.SetColor("_A",ColorOf(g.primary));mat.SetColor("_B",ColorOf(g.accent));mat.SetFloat("_"+g.parameter,g.amount);
            EditorUtility.SetDirty(mat);return mat;
        }
        // Keep the actual Udon controls and particle system in sync with the visual graph.
        public static void Apply(XeroxEffectGraph g){
            var mat=Bind(g,false);var sprite=Bind(g,true);
            var users=UnityEngine.Object.FindObjectsOfType<VRC.Udon.UdonBehaviour>(true);
            foreach(var u in users){
                if(!(u.programSource is VRC.Udon.Editor.ProgramSources.UdonGraphProgram.UdonGraphProgramAsset program))continue;
                if(!u.publicVariables.TryGetVariableValue<Material>("Surface",out var old)||old!=mat)continue;
                if(!u.publicVariables.TryGetVariableValue<ParticleSystem>(g.particles,out var ps))throw new InvalidOperationException("Emitter missing on "+g.title);
                Configure(g,ps,sprite);
                foreach(var node in program.graphData.nodes){
                    if(node.fullName.StartsWith("UnityEngineMaterial.__SetColor__")){
                        bool first=(string)node.nodeValues[1].Deserialize()=="_A";
                        node.nodeValues[2]=VRC.Udon.Serialization.SerializableObjectContainer.Serialize(ColorOf(first?g.primary:g.accent),typeof(Color));
                    }else if(node.fullName.StartsWith("UnityEngineMaterial.__SetFloat__")){
                        bool id=(string)node.nodeValues[1].Deserialize()=="_Case";
                        if(!id)node.nodeValues[1]=VRC.Udon.Serialization.SerializableObjectContainer.Serialize("_"+g.parameter,typeof(string));
                        node.nodeValues[2]=VRC.Udon.Serialization.SerializableObjectContainer.Serialize(id?(float)g.profile:g.amount,typeof(float));
                    }else if(node.fullName=="UnityEngineParticleSystem.__Emit__SystemInt32__SystemVoid"){
                        node.nodeValues[1]=VRC.Udon.Serialization.SerializableObjectContainer.Serialize((int)Number(g.Find(g.Emitter.inputs[1]).inputs[3]),typeof(int));
                    }
                }
                EditorUtility.SetDirty(program);program.RefreshProgram();
                Require(string.IsNullOrEmpty(program.AssemblyError),"Udon assembly "+program.AssemblyError);
                EditorUtility.SetDirty(u);UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(u.gameObject.scene);
                return;
            }
        }
        public static void Configure(XeroxEffectGraph g,ParticleSystem ps,Material sprite){
            float[] Port(int n)=>g.Find(g.Emitter.inputs[n]).inputs.Select(Number).ToArray();
            var spawn=Port(1);var region=Port(2);var motion=Port(3);var life=Port(4);
            Require(spawn[1]>=1&&spawn[1]<=4096&&spawn[0]>=0&&spawn[0]<=1024,"Particle budget");
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.useAutoRandomSeed=false;ps.randomSeed=(uint)spawn[2];
            ps.transform.localPosition=new Vector3(0,2.56f+region[4],-.22f);
            var main=ps.main;main.playOnAwake=false;main.loop=true;main.prewarm=false;
            main.startLifetime=new ParticleSystem.MinMaxCurve(life[0],life[1]);
            main.startSpeed=new ParticleSystem.MinMaxCurve(motion[0],motion[1]);
            main.maxParticles=(int)spawn[1];main.simulationSpace=ParticleSystemSimulationSpace.Local;
            main.startColor=new ParticleSystem.MinMaxGradient(ColorOf(g.primary),ColorOf(g.accent));
            main.startSize=new ParticleSystem.MinMaxCurve(life[2],life[3]);
            var shape=ps.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=region[0];
            shape.scale=new Vector3(region[1],region[2],region[3]);
            var emission=ps.emission;emission.enabled=true;emission.rateOverTime=spawn[0];
            var velocity=ps.velocityOverLifetime;velocity.enabled=true;
            velocity.y=motion[2];velocity.orbitalZ=motion[3];
            var size=ps.sizeOverLifetime;size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.1f),new Keyframe(life[4],1),new Keyframe(1,0)));
            var renderer=ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=sprite;renderer.renderMode=ParticleSystemRenderMode.Billboard;
            EditorUtility.SetDirty(ps);EditorUtility.SetDirty(renderer);
        }
    }
}
