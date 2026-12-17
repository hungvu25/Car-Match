Shader "Hidden/CarMatch/FleetBake" {
    Properties { _MainTex("Paint", 2D) = "white" {} }
    SubShader {
        Pass {
            Cull Off ZWrite On ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Frame;
            float3 _Accent;
            struct Output { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 normal:TEXCOORD1; };
            Output vert(appdata_base v) {
                Output o;
                float3 p = (v.vertex.xyz - _Frame.xyz) * _Frame.w;
                o.pos = float4(p.x, -p.z, .5 + p.y*.4, 1);
                #if !defined(UNITY_REVERSED_Z)
                o.pos.z = 1 - o.pos.z;
                #endif
                o.uv = v.texcoord;
                o.normal = v.normal;
                return o;
            }
            float4 frag(Output i):SV_Target {
                float3 n = normalize(i.normal);
                float light = .68 + .65*saturate(dot(n,normalize(float3(-.4,.8,.6))));
                float3 paint = tex2D(_MainTex,i.uv).rgb;
                float rim = pow(1-saturate(abs(n.y)),3);
                float value = max(max(paint.r,paint.g),paint.b);
                float3 body = lerp(paint, _Accent*(.09+value),.34);
                body = body*1.42 + .13*pow(value,2);
                return float4(pow(saturate(body*light*1.25 + rim*.42 + _Accent*.09),.62),1);
            }
            ENDCG
        }
    }
}


