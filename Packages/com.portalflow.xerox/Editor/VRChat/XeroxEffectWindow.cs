using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.Experimental.GraphView;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
namespace PortalFlow.Xerox.VRChat.Editor
{
    public sealed class XeroxEffectWindow:EditorWindow
    {
        [SerializeField] XeroxEffectGraph graph;
        public static void Open(XeroxEffectGraph graph){
            var w=GetWindow<XeroxEffectWindow>("Xerox Effects");w.graph=graph;w.Show();w.Refresh();
        }
        [OnOpenAsset] public static bool ShowGraph(int id,int line){
            if(!(EditorUtility.InstanceIDToObject(id) is XeroxEffectGraph g))return false;
            Open(g);return true;
        }
        [MenuItem("Window/PortalFlow/Xerox Effect Graph")]
        static void SelectionGraph()=>Open(Selection.activeObject as XeroxEffectGraph);
        void OnEnable(){Undo.undoRedoPerformed+=Refresh;}
        void OnDisable(){Undo.undoRedoPerformed-=Refresh;}
        public void CreateGUI()=>Refresh();
        void Refresh(){
            var root=rootVisualElement;root.Clear();Theme(root);
            var row=new Toolbar();root.Add(row);
            var picker=new ObjectField{objectType=typeof(XeroxEffectGraph),value=graph};
            picker.style.width=240;picker.RegisterValueChangedCallback(e=>Open((XeroxEffectGraph)e.newValue));row.Add(picker);
            if(!graph)return;
            var canvas=new Canvas(graph);
            row.Add(new ToolbarButton(()=>canvas.FrameAll()){text="Fit"});
            row.Add(new ToolbarButton(()=>{Undo.RecordObject(graph,"Organize");graph.Organize();EditorUtility.SetDirty(graph);Refresh();}){text="Arrange"});
            row.Add(new ToolbarButton(()=>Compile(graph)){text="Compile and apply"});
            row.Add(new ToolbarButton(()=>Selection.activeObject=graph){text="Inspect"});
            row.Add(new Label("  Right-click to add a node. Drag between pins to connect."));
            var options=new Toolbar();root.Add(options);
            var primary=new ColorField{value=XeroxEffectCompiler.ColorOf(graph.primary),showAlpha=false};
            var accent=new ColorField{value=XeroxEffectCompiler.ColorOf(graph.accent),showAlpha=false};
            var amount=new Slider(graph.parameter,0,1){value=graph.amount,showInputField=true};
            amount.style.width=400;primary.style.width=80;accent.style.width=80;
            void Edit(){Undo.RecordObject(graph,"Effect settings");EditorUtility.SetDirty(graph);}
            primary.RegisterValueChangedCallback(e=>{Edit();graph.primary=ColorUtility.ToHtmlStringRGB(e.newValue);});
            accent.RegisterValueChangedCallback(e=>{Edit();graph.accent=ColorUtility.ToHtmlStringRGB(e.newValue);});
            amount.RegisterValueChangedCallback(e=>{Edit();graph.amount=e.newValue;});
            options.Add(primary);options.Add(accent);options.Add(amount);
            canvas.style.flexGrow=1;root.Add(canvas);
            canvas.schedule.Execute(()=>canvas.FrameAll()).StartingIn(150);
        }
        public static void Compile(XeroxEffectGraph g){
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode before compiling.");
            XeroxEffectCompiler.EmitShader(g);
            AssetDatabase.ImportAsset(XeroxEffectCompiler.Location(g),ImportAssetOptions.ForceSynchronousImport);
            XeroxEffectCompiler.Apply(g);AssetDatabase.SaveAssets();
            Debug.Log("Xerox compiled "+g.title+" from "+g.nodes.Count+" nodes. Save your scene to retain emitter changes.",g);
        }
        public static void Theme(VisualElement root){
            root.AddToClassList("xerox-blueprint");
            var sheet=AssetDatabase.LoadAssetAtPath<StyleSheet>("Packages/com.portalflow.xerox/Editor/VRChat/XeroxBlueprint.uss");
            if(!root.styleSheets.Contains(sheet))root.styleSheets.Add(sheet);
        }
        public sealed class Canvas:GraphView
        {
            readonly XeroxEffectGraph g;
            readonly Dictionary<string,Port> outputs=new Dictionary<string,Port>();
            readonly Dictionary<string,Port> inputs=new Dictionary<string,Port>();
            readonly Dictionary<string,FloatField> literals=new Dictionary<string,FloatField>();
            readonly HashSet<string> sections=new HashSet<string>{"Emitter","Spawn","Motion","Sphere","Envelope","Sprite","Radiance","Effect"};
            public Canvas(XeroxEffectGraph graph){
                g=graph;
                var bg=new GridBackground{name="bg"};Insert(0,bg);bg.StretchToParentSize();
                SetupZoom(.06f,2.5f);
                this.AddManipulator(new ContentDragger());this.AddManipulator(new SelectionDragger());this.AddManipulator(new RectangleSelector());
                foreach(var n in graph.nodes)Create(n);
                foreach(var n in graph.nodes)for(int i=0;i<n.inputs.Length;i++){
                    if(!outputs.TryGetValue(n.inputs[i],out var source))continue;
                    var dest=inputs[n.id+":"+i];AddElement(source.ConnectTo(dest));
                }
                graphViewChanged=Change;
            }
            void Record(){Undo.RecordObject(g,"Edit Xerox graph");EditorUtility.SetDirty(g);}
            public override List<Port> GetCompatiblePorts(Port start,NodeAdapter adapter){
                return ports.ToList().Where(p=>p.direction!=start.direction&&p.node!=start.node&&p.portType==start.portType&&
                    (p.portType!=typeof(string)||p.portName==start.portName)).ToList();
            }
            void Create(XeroxEffectNode n){
                var node=new Node{title=n.op=="Control"?g.parameter:n.op,userData=n};
                node.AddToClassList("UdonNode");
                if(n.op=="Effect"||n.op=="Emitter")node.AddToClassList("Event");
                else if(n.inputs.Length==0)node.AddToClassList("Get");
                else if(sections.Contains(n.op)||n.op=="Sum")node.AddToClassList("branch");
                var border=node.Q("node-border");
                if(border!=null){
                    var shade=new VisualElement{pickingMode=PickingMode.Ignore};shade.AddToClassList("xerox-soft-bubble-shadow");
                    border.parent.hierarchy.Insert(border.parent.IndexOf(border),shade);
                }
                node.style.width=252;node.style.minWidth=252;
                if(n.op!="Effect"){
                    var output=node.InstantiatePort(Orientation.Horizontal,Direction.Output,Port.Capacity.Multi,sections.Contains(n.op)?typeof(string):typeof(float));
                    output.portName=sections.Contains(n.op)?n.op:"Out";node.outputContainer.Add(output);outputs[n.id]=output;
                }
                var names=XeroxEffectCompiler.Ports[n.op];
                for(int i=0;i<names.Length;i++){
                    int pin=i;string key=n.id+":"+i;bool linked=n.op=="Effect"||n.op=="Emitter";
                    var port=node.InstantiatePort(Orientation.Horizontal,Direction.Input,Port.Capacity.Single,linked?typeof(string):typeof(float));
                    port.portName=names[i];port.userData=key;
                    inputs[key]=port;node.inputContainer.Add(port);
                    if(!linked){
                        var field=new FloatField{isDelayed=true};field.style.width=74;
                        bool literal=float.TryParse(n.inputs[i],NumberStyles.Float,CultureInfo.InvariantCulture,out var f);
                        field.SetValueWithoutNotify(f);field.style.display=literal?DisplayStyle.Flex:DisplayStyle.None;
                        field.RegisterValueChangedCallback(e=>{Record();n.inputs[pin]=e.newValue.ToString("R",CultureInfo.InvariantCulture);});
                        port.Add(field);literals[key]=field;
                        if(sections.Contains(n.op)&&n.op!="Radiance"&&n.op!="Sprite"||n.op=="Sum"&&i>0)port.portType=typeof(int);
                    }
                }
                node.RefreshExpandedState();node.RefreshPorts();node.SetPosition(new Rect(n.x,n.y,252,120));AddElement(node);
            }
            void Link(Edge e,bool add){
                if(e.input==null||e.output==null)return;
                string key=(string)e.input.userData;
                var dest=(XeroxEffectNode)e.input.node.userData;
                int pin=int.Parse(key.Split(':')[1]);
                if(!add&&dest.inputs[pin]!=((XeroxEffectNode)e.output.node.userData).id)return;
                dest.inputs[pin]=add?((XeroxEffectNode)e.output.node.userData).id:"0";
                if(literals.TryGetValue(key,out var field)){field.SetValueWithoutNotify(0);field.style.display=add?DisplayStyle.None:DisplayStyle.Flex;}
            }
            GraphViewChange Change(GraphViewChange c){
                Record();
                if(c.movedElements!=null)foreach(var v in c.movedElements.OfType<Node>()){
                    var n=(XeroxEffectNode)v.userData;n.x=v.GetPosition().x;n.y=v.GetPosition().y;
                }
                if(c.elementsToRemove!=null){
                    foreach(var e in c.elementsToRemove.OfType<Edge>())Link(e,false);
                    foreach(var v in c.elementsToRemove.OfType<Node>())g.nodes.Remove((XeroxEffectNode)v.userData);
                }
                if(c.edgesToCreate!=null)foreach(var e in c.edgesToCreate)Link(e,true);
                return c;
            }
            public override void BuildContextualMenu(ContextualMenuPopulateEvent evt){
                base.BuildContextualMenu(evt);
                var p=this.ChangeCoordinatesTo(contentViewContainer,evt.localMousePosition);
                foreach(string op in XeroxEffectCompiler.Ports.Keys.OrderBy(x=>x)){
                    evt.menu.AppendAction("Xerox/"+op,a=>{
                        Record();int id=0;while(g.nodes.Any(n=>n.id=="n"+id))id++;
                        var n=new XeroxEffectNode{id="n"+id,op=op,x=p.x,y=p.y,inputs=XeroxEffectCompiler.Ports[op].Select(x=>"0").ToArray()};
                        g.nodes.Add(n);Create(n);
                    });
                }
            }
        }
    }
}
