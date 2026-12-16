Shader "DeadZone/Heli"
{
    // Helikopter 3D (mesh) di renderer 2D: menulis depth, diterangi cahaya 2D dari tanah di bawahnya + cahaya bulan,
    // kaca mengilap, kabin menyala, dan tersambar kilat senjata (_Flash).
    // Vertex color = warna bagian polos; uv.x = 1 -> memakai cat proyeksi samping/atas (Tools/art/HeliSkin.cs).
    Properties
    {
        _SideTex("Cat samping", 2D) = "white" {}
        _TopTex("Cat atas", 2D) = "white" {}
        _Flash("Kilat senjata", Vector) = (0,0,0,0)
        _Fade("Terang", Float) = 1
        _Burn("Bangkai terbakar", Float) = 0
        _NoiseTex("Noise (R kasar, G halus, B lembut)", 2D) = "gray" {}
    }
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
                float3 nOS        : TEXCOORD4;
                float3 nWS        : TEXCOORD5;
                half4 color       : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"

            TEXTURE2D(_SideTex); SAMPLER(sampler_SideTex);
            TEXTURE2D(_TopTex);  SAMPLER(sampler_TopTex);
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _Flash;
                float _Fade;
                float _Burn;
            CBUFFER_END

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                o.posWS = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(o.posWS);
                o.posOS = v.positionOS; o.nOS = v.normal;
                o.nWS = TransformObjectToWorldDir(v.normal);
                o.uv = v.uv; o.color = v.color;
                float4 g = TransformWorldToHClip(float3(o.posWS.xy, 0.0)); // cahaya 2D diambil di tanah tepat di bawahnya
                o.lightingUV = half2(ComputeScreenPos(g / g.w).xy);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 albedo = i.color.rgb;
                half glass = 0, glow = 0, metal = 1 - i.color.a;
                if (i.uv.x > 0.5)
                {
                    float x = (i.posOS.x + 5.6) / 8.2;
                    float2 dx = ddx(i.posOS.xy), dy = ddy(i.posOS.xy);
                    bool side = abs(i.nOS.y) > 0.60 * length(i.nOS);
                    float h = saturate(-i.posOS.z / 4.1) * 0.5 + (i.nOS.y > 0 ? 0.5 : 0.0);
                    half4 s = SAMPLE_TEXTURE2D(_SideTex, sampler_SideTex, float2(x, h));
                    half4 t = SAMPLE_TEXTURE2D(_TopTex, sampler_TopTex, float2(x, i.posOS.y / 4.1 + 0.5));
                    half4 p = side ? s : t;
                    if (!side && i.nOS.z > 0) p = half4(0.05, 0.055, 0.04, 1); // perut gelap
                    albedo = p.rgb * i.color.rgb;
                    glass = saturate(1 - abs(p.a - 0.502) * 8);
                    glow = saturate(1 - abs(p.a - 0.784) * 8);
                }
                half3 ember = 0;
                if (_Burn > 0.5)
                {
                    // jelaga menjalar dari mesin & kabin (tengah) ke arah hidung dan ekor; cat yang tersisa kusam, tepi lukanya karat dan masih membara
                    float3 p = i.posOS; float h = -p.z;
                    half3 a = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, float2(p.x + p.y * 0.35, p.y * 0.8 + h) * 0.21).rgb;
                    half3 b = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, float2(p.x - p.y * 0.2, p.y + h * 0.9) * 0.63).rgb;
                    half soot = saturate(0.80 - abs(p.x + 0.5) * 0.36 + (h - 1.2) * 0.22) + (a.r - 0.5) * 1.6 + (b.g - 0.5) * 0.35;
                    half black = smoothstep(0.30, 0.52, soot), edge = black * (1 - smoothstep(0.52, 0.72, soot));
                    half3 steel = lerp(half3(0.020, 0.019, 0.019), half3(0.052, 0.047, 0.045), b.g);
                    steel = lerp(steel, half3(0.125, 0.052, 0.024), smoothstep(0.48, 0.74, b.r * 0.6 + a.b * 0.4) * 0.75);
                    albedo = lerp(albedo * lerp(0.95, 0.60, a.g), steel, black);
                    albedo = lerp(albedo, half3(0.15, 0.058, 0.022), edge * 0.6);
                    if (glass > 0.5) { albedo = half3(0.008, 0.008, 0.010); if (b.r > 0.46) glass = 0; } // kaca pecah
                    glow = 0; metal *= 1 - 0.8 * black;
                    half pulse = 0.65 + 0.35 * sin(_Time.y * 2.3 + a.b * 14.0);
                    ember = half3(1.0, 0.24, 0.035) * smoothstep(0.66, 0.78, b.g * 0.65 + b.r * 0.35) * black * smoothstep(2.6, 0.4, abs(p.x + 0.6)) * pulse * 0.7;
                }
                float3 V = normalize(_WorldSpaceCameraPos.xyz - i.posWS);
                float3 N = normalize(i.nWS);
                if (dot(N, V) < 0) N = -N;

                SurfaceData2D sd; InputData2D id;
                InitializeSurfaceData(half3(1, 1, 1), 1.0, half4(1, 1, 1, 1), half3(0, 0, 1), sd);
                InitializeInputData(i.uv, i.lightingUV, id);
                half3 L2 = min(CombinedShapeLightShared(sd, id).rgb, 1.6);

                float3 Lm = normalize(float3(-0.45, 0.10, -0.85));   // bulan: kiri atas
                half nl = saturate(dot(N, Lm) * 0.75 + 0.25);
                half up = saturate(-N.z * 0.5 + 0.5);
                half3 light = half3(0.42, 0.50, 0.64) * nl * nl * 0.95 + half3(0.055, 0.06, 0.075) + L2 * (0.35 + 0.4 * (1 - up) + 0.25 * up);
                // kilat senjata menerangi badan di dekat moncong
                light += half3(1.0, 0.62, 0.25) * _Flash.w * saturate(1.0 - distance(i.posWS, _Flash.xyz) / 3.2) * 2.2;
                half3 c = albedo * light;

                float3 H = normalize(Lm + V);
                half fres = pow(1 - saturate(dot(N, V)), 3);
                half spec = pow(saturate(dot(N, H)), lerp(18, 90, glass)) * lerp(0.10 + 0.35 * metal, 1.1, glass);
                c += half3(0.65, 0.78, 1.0) * spec + half3(0.16, 0.22, 0.32) * fres * (0.35 + glass);
                // pantulan: tanah gelap di bawah, deretan lampu kota di cakrawala, langit malam di atas (sama dengan DZCar)
                float3 R = reflect(-V, N);
                half elev = -R.z;
                half city = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, float2(atan2(R.y, R.x) * 0.55, 0.31)).g;
                half3 env = lerp(half3(0.05, 0.048, 0.045), half3(0.085, 0.13, 0.215), smoothstep(-0.05, 0.9, elev));
                env += half3(0.42, 0.33, 0.22) * exp(-pow((elev - 0.16) / 0.085, 2)) * (0.35 + 1.5 * smoothstep(0.45, 0.68, city));
                c += (env + L2 * 0.16) * lerp(0.10 + 0.65 * metal, 1.0, glass) * (0.17 + 0.83 * fres) * (1 - _Burn);
                c += albedo * glow * 0.9 + ember;
                return half4(c * _Fade, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
