// SPDX-License-Identifier: MIT
Shader "Xerox/Light haze" {SubShader{Tags{"Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True"}
 Pass{Blend One One ZWrite Off Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 struct A{float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct B{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;UNITY_VERTEX_OUTPUT_STEREO};
 B vert(A v){B o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
 float4 frag(B i):SV_Target{float2 d=i.uv*2-1;float a=saturate(1.-dot(d,d));return float4(GammaToLinearSpace(i.color.rgb)*i.color.a*a*a*a,0);}
 ENDCG
 }} }
