Shader "DeadZone/Smoke"
{
    // Kepulan asap bergulung: gumpalannya berputar dan terurai menurut umur (bukan gambar yang sekadar dipudarkan),
    // bawahnya menyala oranye oleh api, dan ikut tersinari senter & lampu jalan (cahaya 2D dari tanah di bawahnya).
    // Vertex color = data: r = benih acak, g = kuat cahaya api, b = pekat, a = umur 0..1.
    Properties
    {
        [PerRendererData] _MainTex("Sprite", 2D) = "white" {}
        _NoiseTex("Noise (CarModel.Noise)", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            struct Attributes { float3 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; half2 lightingUV : TEXCOORD1; float2 rot : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"

            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            float3 Noise(float2 p) { return SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, p).rgb; }

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                SetUpSpriteInstanceProperties();
                o.positionCS = TransformObjectToHClip(v.positionOS);
                float3 ws = TransformObjectToWorld(v.positionOS);
                float4 g = TransformWorldToHClip(float3(ws.xy, 0.0));
                o.lightingUV = half2(ComputeScreenPos(g / g.w).xy);
                o.uv = v.uv; o.color = v.color * unity_SpriteColor;
                // arah "kiri atas layar" di ruang kepulan (kepulannya berputar, cahaya bulannya tidak)
                o.rot = normalize(mul((float3x3)GetWorldToObjectMatrix(), float3(-0.7, 0.7, -0.4)).xy + 1e-4);
                return o;
            }

            float Density(float2 q, float seed, float k)
            {
                float3 n = Noise(q * 0.115 + seed * float2(0.37, 0.61) + float2(0.0, -k * 0.10));
                float3 m = Noise(q * 0.27 + seed * float2(0.83, 0.29) + (n.rg - 0.5) * 0.12 + float2(k * 0.05, -k * 0.16));
                return (1.0 - length(q)) * 1.25 + (n.r - 0.5) * 1.9 + (m.r - 0.5) * 1.0 + (m.g - 0.5) * 0.45 - lerp(0.10, 0.55, k);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float k = saturate(i.color.a), seed = i.color.r * 11.3;
                float2 q = i.uv * 2.0 - 1.0;
                float d = Density(q, seed, k), d2 = Density(q + i.rot * 0.16, seed, k);
                half a = smoothstep(0.0, 0.75, d) * smoothstep(1.0, 0.70, length(q));
                a *= smoothstep(0.0, 0.14, k) * (1.0 - smoothstep(0.45, 1.0, k)) * i.color.b;
                half sh = saturate(0.5 + (d - d2) * 1.1);          // sisi gumpalan yang menghadap bulan lebih terang

                SurfaceData2D sd; InputData2D id;
                InitializeSurfaceData(half3(1, 1, 1), 1.0, half4(1, 1, 1, 1), half3(0, 0, 1), sd);
                InitializeInputData(i.uv, i.lightingUV, id);
                half3 L2 = min(CombinedShapeLightShared(sd, id).rgb, 1.2);

                half3 base = lerp(half3(0.040, 0.037, 0.036), half3(0.17, 0.165, 0.17), sqrt(k)); // hitam pekat -> abu-abu
                half3 c = base * (half3(0.34, 0.40, 0.50) * (0.35 + sh * 1.1) + L2 * (0.25 + 0.55 * sh) * lerp(0.75, 0.30, k));
                c += half3(1.0, 0.30, 0.06) * i.color.g * exp(-k * 13.0) * (1.15 - sh * 0.6) * 0.75; // bagian bawah dijilat cahaya api
                return half4(c, saturate(a));
            }
            ENDHLSL
        }
    }
    Fallback Off
}
