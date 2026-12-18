Shader "CarMatch/Hangar" {
 Properties { _MainTex("Paint",2D)="white" {} _Color("Tint",Color)=(1,1,1,1) }
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   Cull Off ZWrite On ZTest LEqual
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); float4 _Color;
   struct A { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
   struct V { float4 vertex:SV_POSITION; float3 normal:TEXCOORD0; float2 uv:TEXCOORD1; float3 world:TEXCOORD2; };
   V vert(A a) { V o; o.vertex=TransformObjectToHClip(a.vertex.xyz);o.normal=TransformObjectToWorldNormal(a.normal);o.uv=a.uv;o.world=TransformObjectToWorld(a.vertex.xyz);return o; }
   half4 frag(V i):SV_Target {
    float3 n=normalize(i.normal),l=normalize(float3(-.35,.45,-.82));
    float3 eye=normalize(_WorldSpaceCameraPos-i.world);
    float spec=pow(saturate(dot(n,normalize(l+eye))),24)*.11;
    float3 paint=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb*_Color.rgb;
    return half4(paint*(.65+.45*saturate(dot(n,l)))+spec,1);
   }
   ENDHLSL
  }
 }
}
