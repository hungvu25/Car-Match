// Self-lit hull shader for the 2.5D board. It has no LightMode tag, so URP's 2D renderer
// draws it as SRPDefaultUnlit and no scene lights are needed. Shading matches FleetBake.
Shader "CarMatch/Fleet3D" {
    Properties {
        _MainTex("Paint", 2D) = "white" {}
        _Accent("Accent", Color) = (1,1,1,1)
    }
    SubShader {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass {
            Cull Off ZWrite On ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Accent;
            struct Output {
                float4 pos:SV_POSITION; float2 uv:TEXCOORD0;
                float3 normal:TEXCOORD1; float3 world:TEXCOORD2;
            };
            Output vert(appdata_base v) {
                Output o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }
            float4 frag(Output i):SV_Target {
                float3 n = normalize(i.normal);
                // Board space: +Y is the top of the screen, -Z points toward the camera.
                float3 up = float3(0,0,-1);
                float3 toLight = normalize(float3(-.35,.45,-.82));
                float3 toEye = normalize(_WorldSpaceCameraPos - i.world);
                float light = .68 + .65*saturate(dot(n,toLight));
                float rim = pow(1-saturate(abs(dot(n,up))),3);
                float spec = pow(saturate(dot(n,normalize(toLight+toEye))),40)*.35;
                float3 paint = tex2D(_MainTex,i.uv).rgb;
                float value = max(max(paint.r,paint.g),paint.b);
                float3 body = lerp(paint, _Accent.rgb*(.09+value),.34);
                body = body*1.42 + .13*pow(value,2);
                return float4(pow(saturate(body*light*1.25 + rim*.42 + _Accent.rgb*.09 + spec),.62),1);
            }
            ENDCG
        }
    }
}
