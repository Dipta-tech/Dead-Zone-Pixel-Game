Shader "DeadZone/Facade3D"
{
    // Gedung 3D hasil ray tracing (Tools/art/make_buildings.ps1) untuk kamera miring.
    // Alpha tekstur = kedalaman, jadi etalase, AC, papan nama, dan benda atap bergeser sesuai sudut kamera (relief mapping).
    //   alpha 0      : kosong
    //   alpha 1..24  : bayangan benda di trotoar / atap
    //   alpha 26..255: permukaan, tinggi -0,7 .. +0,7 unit dari bidang
    // Menerima cahaya 2D (diambil di titik tanah = UV2), cahaya bulan tipis, dan cahaya sendiri (_EmTex: lampu, neon, jendela).
    // Bagian yang menghalangi pemain dilubangi pola dither.
    Properties
    {
        _MainTex("Warna + kedalaman", 2D) = "white" {}
        _EmTex("Cahaya sendiri", 2D) = "black" {}
        _Relief("Kekuatan relief (0 = datar)", Float) = 1
        _Up("Sumbu tegak bidang", Vector) = (0,0.829,-0.559,0)
        _In("Arah masuk bidang", Vector) = (0,0.559,0.829,0)
        _PerUnit("UV per unit", Vector) = (1,1,0,0)
        _Slope("Kemiringan saat dirender", Float) = 0
        _Knee("Batas terang cahaya 2D", Float) = 0.9
        _Span("Sisa rentang di atas batas", Float) = 0.6
        _Glow("Kuat cahaya sendiri", Float) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite On
        ZTest LEqual

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma target 3.5
            #pragma multi_compile_local _ DZ_DEPTH // benda di jalan: kedalaman tiap piksel ikut bentuk aslinya
            #pragma vertex vert
            #pragma fragment frag

            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                float2 anchor     : TEXCOORD1;   // titik tanah (xy dunia) tempat cahaya 2D diambil
                half4 color       : COLOR;       // rgb = gelap-terang, a = benih kedip lampu (0 = stabil)
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float2 anchor     : TEXCOORD1;
                float3 posWS      : TEXCOORD2;
                half4 color       : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_EmTex);   SAMPLER(sampler_EmTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_TexelSize;
                float4 _Up, _In, _PerUnit;
                float _Relief, _Slope, _Glow, _Knee, _Span;
            CBUFFER_END

            float _DZAmb; // cahaya malam sekitar (naik saat night vision)
            float4 _DZHolePos; // xyz = titik tengah badan pemain, w = radius lubang (0 = mati)
            static const float bayer[16] = { 0.03, 0.53, 0.16, 0.66, 0.78, 0.28, 0.91, 0.41, 0.22, 0.72, 0.09, 0.59, 0.97, 0.47, 0.84, 0.34 };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                o.posWS = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(o.posWS);
                o.uv = v.uv; o.anchor = v.anchor; o.color = v.color;
                return o;
            }

            float Height(float2 uv, float lod)
            {
                float a = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, lod).a;
                return a < 0.098 ? -9.0 : (a - 0.1) / 0.9 * 1.4 - 0.7;
            }

            #if DZ_DEPTH
            half4 frag(Varyings i, out float zOut : SV_Depth) : SV_Target
            #else
            half4 frag(Varyings i) : SV_Target
            #endif
            {
                float hHit = 0.0;
                float3 cam = _WorldSpaceCameraPos.xyz;
                float2 uv = i.uv, dx = ddx(i.uv), dy = ddy(i.uv);

                if (_Relief > 0.001)
                {
                    float3 V = normalize(i.posWS - cam);
                    float vn = max(dot(V, _In.xyz), 0.2);
                    // geseran uv per unit tinggi, relatif terhadap arah pandang saat gambar dirender
                    float2 s = float2(V.x / vn, dot(V, _Up.xyz) / vn - _Slope);
                    s = -s * _PerUnit.xy * _Relief;
                    float2 px = max(abs(dx), abs(dy)) * _MainTex_TexelSize.zw;
                    float lod = max(0.0, log2(max(max(px.x, px.y), 1e-4)));
                    // makin miring pandangannya, makin banyak langkah
                    int n = (int)clamp(length(s * _MainTex_TexelSize.zw) * 0.28, 4.0, 18.0);
                    float st = 1.4 / n, h = 0.7, ph = 0.7; bool hit = false;
                    [loop] for (int k = 0; k <= n; k++)
                    {
                        if (Height(i.uv + s * h, lod) >= h - 0.001) { hit = true; break; }
                        ph = h; h -= st;
                    }
                    if (hit)
                    {
                        float a = h, b = ph; // permukaan di antara a (kena) dan b (belum)
                        [unroll] for (int q = 0; q < 5; q++) { float m = (a + b) * 0.5; if (Height(i.uv + s * m, lod) >= m - 0.001) a = m; else b = m; }
                        uv = i.uv + s * a; hHit = a;
                    }
                    else if (SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, lod).a > 0.098) discard;
                }

                #if DZ_DEPTH
                {   // titik permukaan yang sebenarnya: dipakai untuk kedalaman dan tempat mengambil cahaya
                    float3 R = normalize(i.posWS - cam);
                    i.posWS -= R / max(dot(R, _In.xyz), 0.2) * hHit;
                    i.anchor = i.posWS.xy + float2(0.0, -0.12);
                    float4 q = TransformWorldToHClip(i.posWS); zOut = q.z / q.w;
                    #if !UNITY_REVERSED_Z
                    zOut = zOut * 0.5 + 0.5;
                    #endif
                }
                #endif

                half4 c = SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, uv, dx, dy);
                clip(c.a - 0.008);

                // lubang tembus pandang di antara kamera dan pemain (dither 4x4)
                float r = _DZHolePos.w;
                if (r > 0.0)
                {
                    float3 dir = _DZHolePos.xyz - cam; float len = length(dir); dir /= max(len, 1e-4);
                    float3 rel = i.posWS - cam; float t = dot(rel, dir);
                    if (t < len - 0.25)
                    {
                        float keep = lerp(0.22, 1.0, saturate((length(rel - dir * t) - r * 0.55) / (r * 0.45)));
                        uint2 p = uint2(i.positionCS.xy) & 3;
                        clip(keep - bayer[p.y * 4 + p.x]);
                    }
                }
                if (c.a < 0.098) return half4(0, 0, 0, saturate(c.a / 0.094) * 0.85); // bayangan

                // cahaya 2D diambil di titik tanah milik permukaan ini
                float4 g = TransformWorldToHClip(float3(i.anchor, 0.0));
                half2 luv = half2(ComputeScreenPos(g / g.w).xy);
                half3 alb = c.rgb * i.color.rgb;
                SurfaceData2D sd; InputData2D id;
                InitializeSurfaceData(alb, 1.0, half4(1, 1, 1, 1), half3(0, 0, 1), sd);
                InitializeInputData(uv, luv, id);
                half4 o = CombinedShapeLightShared(sd, id);
                // cahaya di atas batas dilandaikan: warna toko tidak hilang jadi putih, dan atap tidak ikut terang oleh senter dari jalan
                half l = max(o.r, max(o.g, o.b)) / max(max(alb.r, max(alb.g, alb.b)), 0.01), kn = _Knee + _DZAmb;
                if (l > kn) o.rgb *= (kn + _Span * (1.0 - exp(-(l - kn) / _Span))) / l;
                o.rgb += alb * half3(0.040, 0.048, 0.066); // cahaya bulan

                // lampu & neon; sebagian berkedip seperti mau mati
                float f = 1.0;
                if (i.color.a > 0.004)
                {
                    float sd1 = i.color.a * 91.7, tt = _Time.y * 11.0 + sd1 * 13.0, k1 = floor(tt);
                    float rn = frac(sin(k1 * 12.9898 + sd1) * 43758.5453), slow = sin(_Time.y * 0.7 + sd1) * sin(_Time.y * 1.9 + sd1 * 2.0);
                    f = slow > 0.25 ? (rn > 0.45 ? 1.0 : 0.22) : 0.94 + 0.06 * sin(_Time.y * 47.0 + sd1);
                }
                o.rgb += SAMPLE_TEXTURE2D_GRAD(_EmTex, sampler_EmTex, uv, dx, dy).rgb * (_Glow * f);
                o.a = 1.0;
                return o;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
