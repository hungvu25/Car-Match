Shader "CarMatch/Station3D" {
 Properties { _Color("Color",Color)=(.2,.3,.4,1) _Glow("Glow",Float)=0 }
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   Cull Back ZWrite On ZTest LEqual
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float4 _Color; float _Glow;
   struct A { float4 vertex:POSITION; float3 normal:NORMAL; };
   struct V { float4 vertex:SV_POSITION; float3 normal:TEXCOORD0; float3 world:TEXCOORD1; };
   V vert(A a) { V o; o.vertex=TransformObjectToHClip(a.vertex.xyz); o.normal=TransformObjectToWorldNormal(a.normal); o.world=TransformObjectToWorld(a.vertex.xyz); return o; }
   half4 frag(V i):SV_Target {
    float3 n=normalize(i.normal), l=normalize(float3(-.35,.45,-.82));
    float diffuse=.38+.68*saturate(dot(n,l));
    float3 eye=normalize(_WorldSpaceCameraPos-i.world);
    float spec=pow(saturate(dot(n,normalize(l+eye))),24)*.18;
    return half4(_Color.rgb*(diffuse+_Glow)+spec,1);
   }
   ENDHLSL
  }
 }
}
