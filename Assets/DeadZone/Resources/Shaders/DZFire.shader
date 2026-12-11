Shader "DeadZone/Fire"
{
    // Lidah api prosedural: bentuk dihitung tiap frame dari noise yang mengalir ke atas, jadi gerakannya mulus
    // di fps berapa pun (tanpa frame gambar) dan tiap api berbeda. Dipakai di dunia (SpriteRenderer) dan lobby (UI Image).
    // Vertex color = data: r = benih acak, g = panas 0..1, a = pudar. Keluaran premultiplied: tepi api menambah cahaya,
    // intinya menutup latar.
    Properties
    {
        [PerRendererData] _MainTex("Sprite", 2D) = "white" {}
        _NoiseTex("Noise (CarModel.Noise)", 2D) = "gray" {}
        [HideInInspector] _Ui("UI", Float) = 0
        [HideInInspector] _UiT("Jam UI", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            struct Attributes { float3 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _NoiseTex_ST;
                half _Ui;  // 1 = UI Image (tanpa properti sprite)
                float _UiT; // jam lobby (di menu Time.timeScale = 0)
            CBUFFER_END

            float3 Noise(float2 p) { return SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, p).rgb; }

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                if (_Ui > 0.5) { o.positionCS = TransformObjectToHClip(v.positionOS); o.color = v.color; }
                else
                {
                    SetUpSpriteInstanceProperties();
                    o.positionCS = TransformObjectToHClip(UnityFlipSprite(v.positionOS, unity_SpriteProps.xy));
                    o.color = v.color * unity_SpriteColor;
                }
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float seed = i.color.r * 13.7, t = (_Ui > 0.5 ? _UiT : _Time.y) * (0.85 + 0.3 * frac(seed * 3.1)) + seed * 7.0;
                float x = i.uv.x * 2.0 - 1.0, y = i.uv.y;
                // embusan angin pelan mencondongkan seluruh api, makin ke ujung makin kuat
                float gust = Noise(float2(seed * 0.31, t * 0.035)).b - 0.5;
                x -= gust * 0.9 * y * y;
                // dua lapis gumpalan panas yang naik dengan laju berbeda
                float3 a = Noise(float2(x * 0.13 + seed * 0.17, y * 0.17 - t * 0.155));
                float3 b = Noise(float2(x * 0.24 + seed * 0.43, y * 0.26 - t * 0.31) + (a.rg - 0.5) * 0.06);
                float bend = (a.r - 0.5) * 2.1 * smoothstep(0.05, 0.75, y) + (b.r - 0.5) * 0.9 * y;
                float xx = x + bend * 0.55;
                // badan api: bulat di dasar, meruncing ke ujung
                float w = 0.56 * pow(saturate(1.0 - y * 0.98), 0.62) * lerp(0.72, 1.0, smoothstep(0.0, 0.2, y));
                float f = 1.0 - abs(xx) / max(w, 0.02);
                f = min(f, 1.0) * smoothstep(0.0, 0.07, y + 0.02 * (b.g - 0.5) + 0.03 * (1 - abs(x)));
                // ujungnya terkoyak menjadi lidah-lidah yang lepas dan padam
                float tear = (b.r - 0.5) * 2.6 + (b.g - 0.5) * 0.9;
                float heat = f + tear * (0.18 + 0.95 * y) - y * 0.34;
                heat *= 1.15 - 0.35 * y;
                heat = min(heat, 1.25) * lerp(0.6, 1.0, i.color.g);

                half cover = smoothstep(0.02, 0.34, heat);
                half3 c = lerp(half3(0.30, 0.022, 0.004), half3(0.95, 0.13, 0.012), smoothstep(0.05, 0.36, heat));
                c = lerp(c, half3(1.35, 0.42, 0.045), smoothstep(0.28, 0.62, heat));
                c = lerp(c, half3(1.7, 0.98, 0.26), smoothstep(0.55, 0.92, heat));
                c = lerp(c, half3(2.0, 1.65, 0.95), smoothstep(0.90, 1.2, heat));
                // pangkal api kebiruan tipis, transparan
                half edge = smoothstep(1.0, 0.82, abs(i.uv.x * 2.0 - 1.0)) * smoothstep(1.0, 0.9, y);
                half k = cover * edge * i.color.a;
                return half4(c * k, k * smoothstep(0.1, 0.7, heat) * 0.85);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
