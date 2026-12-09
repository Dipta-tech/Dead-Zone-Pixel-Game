Shader "DeadZone/Building3D"
{
    // Gedung 3D (mesh) untuk kamera miring: opaque, menulis depth sehingga karakter/zombie di belakang
    // gedung otomatis tertutup, tetap menerima cahaya 2D (lampu jalan, senter). Bagian gedung yang
    // menghalangi pemain dilubangi dengan pola dither (see-through) agar pemain tetap terlihat.
    Properties
    {
        _MainTex("Diffuse", 2D) = "white" {}
        _Color("Tint", Color) = (1,1,1,1)
        _Cutoff("Alpha Cutoff", Range(0,1)) = 0.5
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend Off
        Cull Back
        ZWrite On
        ZTest LEqual

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex LitVertex
            #pragma fragment LitFragment

            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                float3 normal     : NORMAL;
                float2 anchor     : TEXCOORD1;   // titik tanah (xy dunia) tempat cahaya 2D diambil
                half4 color       : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                half2 lightingUV  : TEXCOORD1;
                float3 posWS      : TEXCOORD2;
                half4 color       : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Cutoff;
            CBUFFER_END

            float4 _DZHolePos;
            static const float bayer[16] = { 0.03, 0.53, 0.16, 0.66, 0.78, 0.28, 0.91, 0.41, 0.22, 0.72, 0.09, 0.59, 0.97, 0.47, 0.84, 0.34 };   // xyz = titik tengah badan pemain (world), w = radius lubang (0 = mati)

            Varyings LitVertex(Attributes input)
            {
                Varyings o = (Varyings)0;
                o.posWS = TransformObjectToWorld(input.positionOS);
                o.positionCS = TransformWorldToHClip(o.posWS);
                o.uv = input.uv;
                // cahaya diambil di titik tanah milik permukaan ini (kaki fasad, bawah atap, depan dinding samping)
                float4 gcs = TransformWorldToHClip(float3(input.anchor, 0.0));
                o.lightingUV = half2(ComputeScreenPos(gcs / gcs.w).xy);
                o.color = input.color * _Color;
                return o;
            }

            half4 LitFragment(Varyings input) : SV_Target
            {
                half4 main = input.color * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                clip(main.a - _Cutoff);

                // lubang see-through di antara kamera dan pemain (dither 4x4)
                float r = _DZHolePos.w;
                if (r > 0.0)
                {
                    float3 cam = _WorldSpaceCameraPos.xyz;
                    float3 dir = _DZHolePos.xyz - cam;
                    float len = length(dir);
                    dir /= max(len, 1e-4);
                    float3 rel = input.posWS - cam;
                    float t = dot(rel, dir);
                    if (t < len - 0.25)
                    {
                        float d = length(rel - dir * t);
                        float fade = saturate((d - r * 0.55) / (r * 0.45));
                        float keep = lerp(0.22, 1.0, fade);
                        uint2 p = uint2(input.positionCS.xy) & 3;
                        clip(keep - bayer[p.y * 4 + p.x]);
                    }
                }

                SurfaceData2D surfaceData;
                InputData2D inputData;
                InitializeSurfaceData(main.rgb, 1.0, half4(1, 1, 1, 1), half3(0, 0, 1), surfaceData);
                InitializeInputData(input.uv, input.lightingUV, inputData);
                half4 c = CombinedShapeLightShared(surfaceData, inputData);
                c.a = 1.0;
                return c;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
