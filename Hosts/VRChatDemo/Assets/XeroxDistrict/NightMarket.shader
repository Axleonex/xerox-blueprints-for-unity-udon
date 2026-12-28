// SPDX-License-Identifier: MIT
Shader "Xerox/Night Market" {
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   Tags { "LightMode"="ForwardBase" }
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   struct A {float4 vertex:POSITION;float3 normal:NORMAL;float4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct B {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float4 c:COLOR; UNITY_VERTEX_OUTPUT_STEREO };
   B vert(A v){B o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.p=mul(unity_ObjectToWorld,v.vertex).xyz;o.n=UnityObjectToWorldNormal(v.normal);o.c=v.color;o.pos=UnityObjectToClipPos(v.vertex);return o;}
   float rand2(float2 p){float3 p3=frac(float3(p.xyx)*.1031);p3+=dot(p3,p3.yzx+33.33);return frac((p3.x+p3.y)*p3.z);}
   float noise(float2 p){float2 f=frac(p);float2 i=floor(p);f=f*f*(3.-2.*f);return lerp(lerp(rand2(i),rand2(i+float2(1,0)),f.x),lerp(rand2(i+float2(0,1)),rand2(i+1),f.x),f.y);}
   float3 neon(float3 col){return col*1.28+pow(col,4)*.18;}
   float3 sky(float3 r){
    float3 c=lerp(float3(.69,.22,.48),float3(.185,.115,.36),smoothstep(-.05,.38,r.y));
    c=lerp(c,float3(.026,.045,.16),smoothstep(.28,.9,r.y));
    float2 uv=r.xz/max(r.y,.04);
    c+=.055*noise(uv*float2(1.,4.)+7)*noise(uv*18.);
    c+=step(.9965,rand2(floor(uv*190.)))*.65*smoothstep(.23,.7,r.y);
    float3 sun=normalize(float3(-.33,.64,1.));float d=distance(r,sun);
    c+=float3(.55,.15,.08)*exp(-d*6);
    float3 disk=lerp(float3(1,.13,.41),float3(1,.84,.49),saturate((r.y-.36)*4));
    return lerp(c,disk,(1.-smoothstep(.135,.136,d))*step(saturate((.54-r.y)*3),frac(r.y*77.)));
   }
   float3 wet(float3 p,float3 dir) {
    float2 q=p.xz; float2 tile=abs(frac(q*float2(.8,1.2))-.5);
    float joint=smoothstep(.479,.5,max(tile.x,tile.y));
    float n=noise(q*float2(5,46))*.52+noise(q*float2(12,133))*.24+noise(q*.8)*.24;
    float puddle=smoothstep(.31,.68,noise(q*1.6)+n*.36);
    float x=q.x+(n-.5)*1.65;
    float3 r=float3(.12,.14,.235)+.08*n;
    float lane=step(3.9,abs(q.y+7.5));
    r*=.7+.3*lane;
    float3 bar=float3(.08,.9,1)*exp(-abs(x+4.8)*1.35)+float3(1,.22,.57)*exp(-abs(x)*.94)+float3(1,.5,.12)*exp(-abs(x-4.8)*1.3);
    bar+=float3(.75,.14,.67)*exp(-abs(abs(x)-9.)*.82);
    bar+=lerp(float3(.15,.63,.97),float3(1,.14,.54),step(0,x))*exp(-abs(abs(x)-14)*.54);
    bar+=float3(.41,.21,.75)*exp(-abs(q.y+14.)*.5);
    float sheen=(.24+1.2*puddle)*(.2+.8*n)*(.28+.72*pow(1.-abs(dir.y),2));
    r+=bar*sheen*(.32+.68*saturate(1.-abs(q.y+4.)*.065));
    return r*(1.-.59*joint);
   }
   float4 frag(B i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 p=i.p, ray=p-_WorldSpaceCameraPos;float dist=length(ray);float3 dir=ray/max(.001,dist);
    float3 col=i.c.rgb;float m=i.c.a;float3 n=i.n;
    if(m>.19 && m<.31) return float4(GammaToLinearSpace(saturate(sky(dir))),1);
    if(m>.93) col=neon(col);
    else if(m>.45 && m<.55) col=wet(p,dir);
    else{
     float lit=.65+.18*n.y+.15*n.x-.09*n.z;
     col*=lit*(.83+.24*saturate(_LightColor0.rgb));
     if(m>.69 && abs(n.y)<.1){
      float2 q=float2(abs(n.x)>.5?p.z:p.x,p.y)*float2(.77,.63);
      float2 f=frac(q);float seed=rand2(floor(q)+floor(float2(p.x,p.z)*.01)*10.);
      float on=step(.64,seed)*step(.19,f.x)*step(f.x,.86)*step(.23,f.y)*step(f.y,.76);
      float3 window=lerp(float3(.25,.82,1),float3(1,.23,.68),step(.84,seed));
      window=lerp(window,float3(1,.69,.35),step(.95,seed));
      col+=window*on*(.41+.58*rand2(floor(q)+77.))*(1.-.48*step(.5,frac(f.y*9.)));
      col*=.84+.16*step(.12,f.y);
     }
    }
    float haze=1.-exp(-max(dist-14.,0.)*.026);
    float3 fog=lerp(float3(.27,.14,.44),float3(.16,.12,.34),saturate(dir.y));
    col=lerp(col,fog,haze*(m>.93?.58:.94));
    return float4(GammaToLinearSpace(saturate(col)),1);
   }
   ENDCG
  }
 }
}
