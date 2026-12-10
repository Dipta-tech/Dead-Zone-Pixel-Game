Shader "DeadZone/Car"
{
    // Mobil 3D (mesh dari World/CarModel.cs) di renderer 2D: diterangi cahaya 2D dari tanah di bawahnya + cahaya bulan.
    // Vertex color = warna bagian (a = kusam, 0 = logam). uv.x = bahan: 0 polos, 1 cat mobil, 2 kaca, 3 lampu.
    // uv.y = 1 -> bangkai terbakar (arang + karat).
    // Kaca depan: uv.x = 2.3, uv.y = posisi sepanjang kaca (untuk retakan).
    // Kedalaman: di kamera miring karakter adalah billboard yang condong, jadi mobil menulis kedalaman titik tanah di
    // bawah pikselnya. Siapa pun yang berdiri di depan mobil tampil utuh, yang di belakang tertutup bodinya.
    Properties { _NoiseTex("Noise (R kasar, G halus, B lembut)", 2D) = "gray" {} }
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

            struct Attributes { float3 positionOS : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                half2 lightingUV  : TEXCOORD1;
                float3 posWS      : TEXCOORD2;
                float3 posOS      : TEXCOORD3;
                float3 nWS        : TEXCOORD4;
                float seed        : TEXCOORD5;
                half4 color       : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"

            float _DZCot; // global: > 0 saat kamera 3D

            // pola debu/karat/pantulan diambil dari tekstur noise (dibuat sekali di CarModel) supaya ringan di GPU laptop
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            half3 Noise(float2 uv) { return SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv).rgb; }

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                o.posWS = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(o.posWS);
                o.posOS = v.positionOS;
                o.nWS = TransformObjectToWorldDir(v.normal);
                o.uv = v.uv; o.color = v.color;
                float4x4 m = GetObjectToWorldMatrix();
                o.seed = frac(dot(m._m03_m13, float2(0.137, 0.271))) * 40.0;
                float4 g = TransformWorldToHClip(float3(o.posWS.xy, 0.0));
                o.lightingUV = half2(ComputeScreenPos(g / g.w).xy);
                if (_DZCot > 0.0) o.positionCS.z = g.z / g.w * o.positionCS.w;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 albedo = i.color.rgb;
                half metal = 1 - i.color.a;
                bool paint = i.uv.x > 0.5 && i.uv.x < 1.5, glassy = i.uv.x > 1.5 && i.uv.x < 2.5, lamp = i.uv.x > 2.5;
                float burnt = glassy ? 0 : i.uv.y, h = -i.posOS.z;
                half3 nz = Noise(float2(i.posOS.x + i.posOS.y * 0.6, i.posOS.y + h) * 0.4 + i.seed * 0.37);
                half n1 = nz.r, n2 = nz.g;

                float3 V = normalize(_WorldSpaceCameraPos.xyz - i.posWS);
                if (_DZCot <= 0.0) V = float3(0, 0, -1);
                float3 N = normalize(i.nWS);
                if (dot(N, V) < 0) N = -N;
                half up = saturate(-N.z);

                half gloss = 0, crack = 0;
                if (burnt > 0.5)
                {
                    half rust = smoothstep(0.44, 0.62, n1 * 0.65 + n2 * 0.35);
                    half3 c = lerp(half3(0.030, 0.027, 0.026), half3(0.26, 0.095, 0.032), rust);
                    c = lerp(c, half3(0.24, 0.23, 0.22), smoothstep(0.58, 0.75, n2) * up * 0.6);   // abu
                    albedo = paint ? c : albedo * 0.45;
                }
                else if (paint)
                {
                    half dust = saturate(smoothstep(0.55, 0.12, h) * (0.35 + n1 * 0.8)) * 0.75 + smoothstep(0.50, 0.80, n1) * up * 0.35;
                    dust = saturate(dust) * saturate(0.30 + 4.0 * dot(albedo, half3(0.3, 0.6, 0.1))); // cat gelap: debunya tipis supaya tetap hitam
                    albedo = lerp(albedo, half3(0.115, 0.098, 0.078), dust);
                    half rust = smoothstep(0.66, 0.74, n2 * 0.6 + n1 * 0.4);
                    albedo = lerp(albedo, half3(0.20, 0.072, 0.026), rust * 0.85);
                    gloss = 1 - saturate(dust * 1.2 + rust);
                }
                else if (glassy)
                {
                    // retakan memancar + cincin dari satu titik benturan
                    float2 q = float2(i.posOS.y, i.uv.y * 0.55) - float2((frac(i.seed * 1.7) - 0.5) * 0.7, 0.14 + 0.28 * frac(i.seed * 2.3));
                    float r = length(q), a = atan2(q.y, q.x) * 1.9 + Noise(q * 1.1 + i.seed).b * 0.35;
                    float spoke = abs(frac(a) - 0.5), ring = abs(frac(r * 7.0 + n1) - 0.5);
                    crack = (smoothstep(0.05 + 0.02 / max(r, 0.05), 0.0, spoke) * smoothstep(0.62, 0.1, r) + smoothstep(0.07, 0.0, ring) * smoothstep(0.4, 0.05, r) * 0.6) * step(0.35, frac(i.seed * 3.1)) * step(2.2, i.uv.x);
                    albedo = lerp(albedo, half3(0.10, 0.09, 0.08), smoothstep(0.45, 0.8, n1) * 0.22);
                }

                SurfaceData2D sd; InputData2D id;
                InitializeSurfaceData(half3(1, 1, 1), 1.0, half4(1, 1, 1, 1), half3(0, 0, 1), sd);
                InitializeInputData(i.uv, i.lightingUV, id);
                half3 L2 = min(CombinedShapeLightShared(sd, id).rgb, 1.6);

                float3 Lm = normalize(float3(-0.45, 0.10, -0.85));   // bulan: kiri atas
                half nl = saturate(dot(N, Lm) * 0.75 + 0.25);
                half ao = lerp(0.45, 1.0, smoothstep(0.0, 0.42, h)); // gelap menjelang tanah
                half3 light = half3(0.42, 0.50, 0.64) * nl * nl * 0.95 + half3(0.055, 0.06, 0.075) + L2 * (0.42 + 0.36 * (1 - up) + 0.26 * up);
                half3 c = albedo * light * ao;

                // pantulan: langit malam kebiruan di atas, pendar lampu kota di cakrawala
                float3 H = normalize(Lm + V), R = reflect(-V, N);
                half fres = 0.04 + 0.96 * pow(1 - saturate(dot(N, V)), 4);
                half3 env = lerp(half3(0.13, 0.115, 0.10), half3(0.09, 0.14, 0.23), saturate(-R.z * 1.3));
                env *= 0.65 + 0.7 * smoothstep(0.35, 0.7, Noise(R.xy * 0.3 + i.seed).b);
                half shine = glassy && burnt < 0.5 ? 1.0 : paint ? gloss * 0.55 : 0.12 + 0.5 * metal;
                c += (env + L2 * 0.30) * shine * (fres + 0.12);
                half spec = pow(saturate(dot(N, H)), glassy ? 90 : paint ? 48 : 18);
                c += half3(0.65, 0.78, 1.0) * spec * (glassy ? 0.9 : paint ? 0.30 * gloss : 0.08 + 0.35 * metal) * (1 - burnt * 0.8);
                c += crack * (half3(0.16, 0.19, 0.23) + L2 * 0.45) * (1 - burnt);
                if (lamp && burnt < 0.5) c += i.color.rgb * 0.55;
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
