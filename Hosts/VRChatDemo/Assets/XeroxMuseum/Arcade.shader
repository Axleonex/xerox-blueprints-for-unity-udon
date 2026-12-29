Shader "Xerox/Museum/Arcade" {
Properties {
_Color("Surface",Color)=(1,1,1,1)
_Mode("Mode",Float)=0
_MainTex("Print",2D)="white" {}
}
SubShader { Tags { "Queue"="Geometry" "RenderType"="Opaque" }
 Pass { Cull Off ZWrite On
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

float4 _Color; float _Mode; sampler2D _MainTex;
float4 frag(Output i):SV_Target {
 float3 p=i.world;float2 uv=i.uv;
 float3 col=_Color.rgb;float d=distance(_WorldSpaceCameraPos,p);
 if(_Mode==0){
 float3 n=abs(normalize(cross(ddy(p),ddx(p))));
 col*=.52+.45*n.y+.2*n.x;
 col+=.025*pow(saturate(dot(n,abs(normalize(p-_WorldSpaceCameraPos)))),5);
 }
 if(_Mode==2){
 float2 u=float2(p.x+p.z,p.y)*float2(.89,.63);float2 f=frac(u);
 float id=hash(floor(u));float lit=step(.65,id)*step(.24,f.x)*step(.42,f.y)*step(f.y,.86);
 col=col*(.3+.7*uv.y)+lit*lerp(float3(.02,.2,.32),float3(.7,.24,.11),id*id*id)*(.15+.7*hash(floor(u)*19));
 }
 if(_Mode==3){
 float2 u=p.xz-float2(47,-10);float r=length(u);float2 f=abs(frac(u/2)-.5);
 col+=.032*band(max(f.x,f.y)-.5,.002);
 col+=float3(.03,.08,.1)*beam(r-15,.9)+float3(.13,.34,.37)*(band(r-12,.012)+band(r-12.15,.006)+band(r-5,.015));
 col+=.019*noise(u*3);
 }
 if(_Mode==4)return tex2D(_MainTex,uv);
 if(_Mode==5){
 float2 q=(uv-.5)*2; float r=length(q);
 col=lerp(float3(.002,.006,.018),col*(.014+.16*beam(r-.74,.064)+.075*beam(r,.47))+.002,smoothstep(1,.74,r));
 col+=_Color.rgb*(.46*band(r-.74,.002)+.23*band(r-.79,.001)*step(0,sin(atan2(q.y,q.x)*64)));
 }
 if(_Mode==7){
 float rim=1-abs(dot(normalize(p-float3(47,4.85,-10)),normalize(_WorldSpaceCameraPos-p)));
 float n=fb(p.xy*4+p.z*2+_Time.y*.18);
 col=lerp(float3(1,.14,.035),float3(1,.82,.3),n)+float3(.25,.46,.6)*pow(saturate(rim),2);
 }
 if(_Mode==6){
 float3 ray=normalize(p-_WorldSpaceCameraPos);float2 s=ray.xz/(.15+abs(ray.y))*160;
 col=lerp(float3(.13,.048,.18),float3(.003,.009,.041),smoothstep(-.1,.54,ray.y));
 col+=step(.995,hash(floor(s)))*beam(length(frac(s)-.5),.18);
 }
 return float4(lerp(col,float3(.056,.038,.115),smoothstep(27,68,d)*.64*(_Mode!=6)),1);
}
 ENDCG
 }
}
}
