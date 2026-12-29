Shader "Xerox/Graph/44" {
Properties {
_A("Primary",Color)=(1,1,1,1)
_B("Accent",Color)=(1,1,1,1)
_Case("Phase",Float)=0
_Fold("Fold",Range(0,1))=0.5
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
float _Case,_Particle,_SampleTime,_Fold;
float4 frag(Output i):SV_Target{
 float2 p=(i.uv-.5)*2;
 float seconds=_SampleTime<0?_Time.y:_SampleTime;
if(_Particle>.5)return float4(i.color.rgb*i.color.a*band(max((abs(p)).x,(abs(p)).y),0.5)*1.8*smoothstep(1.0,0.54,length(abs(p))),1);
float sum0=0; [unroll] for(int j=0;j<8;j++){sum0+=((beam((max(abs((spin(p,(((frac(((0.17 * (seconds + (_Case * 2.3))) + (((float)j) * 0.125))) * _Fold) * 3.0) + (0.22 * (seconds + (_Case * 2.3)))))).x),abs((spin(p,(((frac(((0.17 * (seconds + (_Case * 2.3))) + (((float)j) * 0.125))) * _Fold) * 3.0) + (0.22 * (seconds + (_Case * 2.3)))))).y)) - exp2(((-frac(((0.17 * (seconds + (_Case * 2.3))) + (((float)j) * 0.125)))) * 3.0))),0.015) * (1.0 - frac(((0.17 * (seconds + (_Case * 2.3))) + (((float)j) * 0.125))))) * 2.0);}
float sum1=0; [unroll] for(int j=0;j<8;j++){sum1+=((beam((max(abs((spin(p,(((frac(((0.17 * (seconds + (_Case * 2.3))) + (((float)j) * 0.125))) * _Fold) * 3.0) + (0.22 * (seconds + (_Case * 2.3)))))).x),abs((spin(p,(((frac(((0.17 * (seconds + (_Case * 2.3))) + (((float)j) * 0.125))) * _Fold) * 3.0) + (0.22 * (seconds + (_Case * 2.3)))))).y)) - exp2(((-frac(((0.17 * (seconds + (_Case * 2.3))) + (((float)j) * 0.125)))) * 3.0))),0.015) * frac(((0.17 * (seconds + (_Case * 2.3))) + (((float)j) * 0.125)))) * 1.6);}
float sum2=0; [unroll] for(int j=0;j<8;j++){sum2+=((beam((max(abs((spin(p,(((frac(((0.17 * (seconds + (_Case * 2.3))) + (((float)j) * 0.125))) * _Fold) * 3.0) + (0.22 * (seconds + (_Case * 2.3)))))).x),abs((spin(p,(((frac(((0.17 * (seconds + (_Case * 2.3))) + (((float)j) * 0.125))) * _Fold) * 3.0) + (0.22 * (seconds + (_Case * 2.3)))))).y)) - exp2(((-frac(((0.17 * (seconds + (_Case * 2.3))) + (((float)j) * 0.125)))) * 3.0))),0.015) * beam((max(abs((spin(p,(((frac(((0.17 * (seconds + (_Case * 2.3))) + (((float)j) * 0.125))) * _Fold) * 3.0) + (0.22 * (seconds + (_Case * 2.3)))))).x),abs((spin(p,(((frac(((0.17 * (seconds + (_Case * 2.3))) + (((float)j) * 0.125))) * _Fold) * 3.0) + (0.22 * (seconds + (_Case * 2.3)))))).y)) - exp2(((-frac(((0.17 * (seconds + (_Case * 2.3))) + (((float)j) * 0.125)))) * 3.0))),0.015)) * 0.52);}
return float4((_A.rgb*sum0+_B.rgb*sum1+sum2)*smoothstep(1.0,0.7,length(p)),1);
}
ENDCG
}
}
}
