Shader "CarMatch/Exhaust" {
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
  Pass {
   Blend SrcAlpha One
   ZWrite Off
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct A { float4 positionOS:POSITION; float4 color:COLOR; };
   struct V { float4 positionCS:SV_POSITION; float4 color:COLOR; };
   V vert(A v) { V o; o.positionCS=TransformObjectToHClip(v.positionOS.xyz); o.color=v.color; return o; }
   half4 frag(V i):SV_Target { return i.color; }
   ENDHLSL
  }
 }
}
