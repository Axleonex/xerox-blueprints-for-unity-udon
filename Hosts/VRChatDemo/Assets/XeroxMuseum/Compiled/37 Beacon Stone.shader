Shader "Xerox/Graph/36" {
Properties {
_A("Primary",Color)=(1,1,1,1)
_B("Accent",Color)=(1,1,1,1)
_Case("Phase",Float)=0
_Facet("Facet",Range(0,1))=0.5
[HideInInspector]_Particle("Sprite",Float)=0
[HideInInspector]_SampleTime("Comparison clock",Float)=-1
}
SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" }
 Pass { Cull Off Blend One One ZWrite Off
 CGPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
#include "UnityCG.cginc"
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
float _Case,_Particle,_SampleTime,_Facet;
float4 frag(Output i):SV_Target{
 float2 p=(i.uv-.5)*2;
 float seconds=_SampleTime<0?_Time.y:_SampleTime;
if(_Particle>.5)return float4(i.color.rgb*i.color.a*((beam(length(abs(p)),0.18) + (beam((abs(p)).x,0.028) * beam((abs(p)).y,0.34))) + (beam((abs(p)).y,0.028) * beam((abs(p)).x,0.34)))*1.8*smoothstep(1.0,0.54,length(abs(p))),1);
return float4((_A.rgb*(step(max(((float2((p).x,((p).y - (0.13 + (0.063 * sin(((seconds + (_Case * 2.3)) * 2.0))))))).y - 0.49),max(((abs((float2((p).x,((p).y - (0.13 + (0.063 * sin(((seconds + (_Case * 2.3)) * 2.0))))))).x) + (0.44 * (float2((p).x,((p).y - (0.13 + (0.063 * sin(((seconds + (_Case * 2.3)) * 2.0))))))).y)) - 0.37),((abs((float2((p).x,((p).y - (0.13 + (0.063 * sin(((seconds + (_Case * 2.3)) * 2.0))))))).x) - (0.64 * (float2((p).x,((p).y - (0.13 + (0.063 * sin(((seconds + (_Case * 2.3)) * 2.0))))))).y)) - 0.35))),0.0) * (0.27 + (0.86 * frac((((2.0 * (seconds + (_Case * 2.3))) * 0.18) + (atan2(abs((float2((p).x,((p).y - (0.13 + (0.063 * sin(((seconds + (_Case * 2.3)) * 2.0))))))).x),((float2((p).x,((p).y - (0.13 + (0.063 * sin(((seconds + (_Case * 2.3)) * 2.0))))))).y + 0.54)) * (2.0 + (4.0 * _Facet))))))))+_B.rgb*(beam(max(((float2((p).x,((p).y - (0.13 + (0.063 * sin(((seconds + (_Case * 2.3)) * 2.0))))))).y - 0.49),max(((abs((float2((p).x,((p).y - (0.13 + (0.063 * sin(((seconds + (_Case * 2.3)) * 2.0))))))).x) + (0.44 * (float2((p).x,((p).y - (0.13 + (0.063 * sin(((seconds + (_Case * 2.3)) * 2.0))))))).y)) - 0.37),((abs((float2((p).x,((p).y - (0.13 + (0.063 * sin(((seconds + (_Case * 2.3)) * 2.0))))))).x) - (0.64 * (float2((p).x,((p).y - (0.13 + (0.063 * sin(((seconds + (_Case * 2.3)) * 2.0))))))).y)) - 0.35))),0.029) + (step(max(((float2((p).x,((p).y - (0.13 + (0.063 * sin(((seconds + (_Case * 2.3)) * 2.0))))))).y - 0.49),max(((abs((float2((p).x,((p).y - (0.13 + (0.063 * sin(((seconds + (_Case * 2.3)) * 2.0))))))).x) + (0.44 * (float2((p).x,((p).y - (0.13 + (0.063 * sin(((seconds + (_Case * 2.3)) * 2.0))))))).y)) - 0.37),((abs((float2((p).x,((p).y - (0.13 + (0.063 * sin(((seconds + (_Case * 2.3)) * 2.0))))))).x) - (0.64 * (float2((p).x,((p).y - (0.13 + (0.063 * sin(((seconds + (_Case * 2.3)) * 2.0))))))).y)) - 0.35))),0.0) * beam((frac((((2.0 * (seconds + (_Case * 2.3))) * 0.18) + (atan2(abs((float2((p).x,((p).y - (0.13 + (0.063 * sin(((seconds + (_Case * 2.3)) * 2.0))))))).x),((float2((p).x,((p).y - (0.13 + (0.063 * sin(((seconds + (_Case * 2.3)) * 2.0))))))).y + 0.54)) * (2.0 + (4.0 * _Facet))))) - 0.4),0.043)))+(beam(max(((float2((p).x,((p).y - (0.13 + (0.063 * sin(((seconds + (_Case * 2.3)) * 2.0))))))).y - 0.49),max(((abs((float2((p).x,((p).y - (0.13 + (0.063 * sin(((seconds + (_Case * 2.3)) * 2.0))))))).x) + (0.44 * (float2((p).x,((p).y - (0.13 + (0.063 * sin(((seconds + (_Case * 2.3)) * 2.0))))))).y)) - 0.37),((abs((float2((p).x,((p).y - (0.13 + (0.063 * sin(((seconds + (_Case * 2.3)) * 2.0))))))).x) - (0.64 * (float2((p).x,((p).y - (0.13 + (0.063 * sin(((seconds + (_Case * 2.3)) * 2.0))))))).y)) - 0.35))),0.009) + beam((length(float2((p).x,(((p).y + 0.57) * 4.0))) - 0.39),0.018)))*smoothstep(1.0,0.7,length(p)),1);
}
ENDCG
}
}
}
