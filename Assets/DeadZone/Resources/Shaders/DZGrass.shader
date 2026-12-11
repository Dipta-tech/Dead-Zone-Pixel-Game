Shader "DeadZone/Grass"
{
    // Rumput, bunga, dan semak 3D di lapangan helipad (mesh dari World/HeliField.cs).
    // uv = (t sepanjang helai 0..1, fase acak), uv1 = titik akar di tanah. Animasinya di vertex shader:
    //   angin bergelombang melintasi lapangan, helai menyibak di kaki pemain/zombie (_DZBend), dan rebah tersapu baling-baling (_DZWash).
    // Cahaya 2D dan kedalaman diambil dari titik akar, sama seperti DZCar.
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend Off
        Cull Off
        ZWrite On
        ZTest LEqual

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex vert
            #pragma fragment frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            struct Attributes { float3 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float2 root : TEXCOORD1; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                half2 lightingUV  : TEXCOORD1;
                half sheen        : TEXCOORD2; // kilau embusan angin
                float4 color      : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"

            #define BENDS 12
            float _DZCot;            // global: > 0 saat kamera 3D
            float4 _DZBend[BENDS];   // xy = kaki, z = jari-jari (0 = kosong)
            float4 _DZWash;          // angin baling-baling: xy pusat, z jangkauan, w kuat

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float3 p = TransformObjectToWorld(v.positionOS);
                float2 r = v.root; float t = v.uv.x, ph = v.uv.y * 6.2832, h = max(-p.z, 0.0), T = _Time.y;

                float gust = sin(r.x * 0.46 + r.y * 0.21 - T * 1.5) * 0.5 + 0.5;
                gust *= gust * (0.65 + 0.35 * sin(r.y * 0.37 - T * 0.43));
                float2 d = float2(1.0, 0.24) * (0.07 + 0.52 * gust + 0.09 * sin(T * 2.7 + ph + r.x * 1.3)) + 0.05 * float2(sin(T * 6.1 + ph * 1.7), cos(T * 5.3 + ph));
                float2 push = 0.0; float low = 0.0;
                for (int i = 0; i < BENDS; i++)
                {
                    float2 q = r - _DZBend[i].xy; float l = length(q), k = _DZBend[i].z > 0.01 ? saturate(1.0 - l / max(_DZBend[i].z, 0.01)) : 0.0;
                    push += q / max(l, 0.06) * k; low = max(low, k);
                }
                float2 w = r - _DZWash.xy; float wl = length(w), wk = _DZWash.w * saturate(1.15 - wl / max(_DZWash.z, 0.1));
                float flut = 0.78 + 0.22 * sin(wl * 2.6 - T * 24.0 + ph);
                d = d * (1.0 - 0.7 * wk) + push * 1.25 + w / max(wl, 0.3) * wk * 1.5 * flut;

                p.xy += d * (t * h);
                p.z = -h * (1.0 - t * saturate(0.62 * low + 0.58 * wk * flut + 0.12 * dot(d, d)));

                o.positionCS = TransformWorldToHClip(p);
                float4 g = TransformWorldToHClip(float3(r, 0.0));
                o.lightingUV = half2(ComputeScreenPos(g / g.w).xy);
                if (_DZCot > 0.0) o.positionCS.z = g.z / g.w * o.positionCS.w;
                o.uv = v.uv; o.color = v.color; o.sheen = saturate(gust * 0.8 + wk * 0.6) * t;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                SurfaceData2D sd; InputData2D id;
                InitializeSurfaceData(half3(1, 1, 1), 1.0, half4(1, 1, 1, 1), half3(0, 0, 1), sd);
                InitializeInputData(i.uv, i.lightingUV, id);
                half3 L2 = min(CombinedShapeLightShared(sd, id).rgb, 1.5);
                half ao = lerp(0.38, 1.0, saturate(i.uv.x * 1.25));
                half3 light = half3(0.15, 0.19, 0.27) + L2 * 0.86;
                half3 c = i.color.rgb * light * ao;
                c += i.color.rgb * (half3(0.10, 0.13, 0.17) + L2 * 0.22) * i.sheen; // punggung helai berkilat saat diterpa angin
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
