Shader "DeadZone/Car"
{
    // Mobil 3D (mesh dari World/CarModel.cs) di renderer 2D: diterangi cahaya 2D dari tanah di bawahnya + cahaya bulan.
    // Vertex color = warna bagian (a = kusam, 0 = logam). uv.x = bahan: 0 polos, 1 cat mobil, 2 kaca, 3 lampu.
    // uv.y = 1 -> bangkai terbakar (arang + karat).
    // Kaca depan: uv.x = 2.3, uv.y = posisi sepanjang kaca (untuk retakan). Kaca: vertex a = data kabin (CarModel.GlassData),
    // dipakai menggambar jok, dasbor, dan setir di baliknya (ray vs kotak, tanpa mesh tambahan).
    // Senter pemain (_DZTorch) menyorot dari samping: sisi yang menghadapnya terang, sisi lain gelap, catnya mengilap.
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
            #pragma multi_compile_local _ DZ_HOLE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            struct Attributes { float3 positionOS : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                half2 lightingUV  : TEXCOORD1;
                float3 posWS      : TEXCOORD2;
                float3 posOS      : TEXCOORD3;
                float3 nWS        : TEXCOORD4;
                float seed        : TEXCOORD5;
                float4 color      : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"

            float _DZCot; // global: > 0 saat kamera 3D
            float4 _DZHolePos; // DZ_HOLE (fasad 3D): lubang tembus pandang di depan pemain, sama seperti DZFacade3D
            static const float dzBayer[16] = { 0.03, 0.53, 0.16, 0.66, 0.78, 0.28, 0.91, 0.41, 0.22, 0.72, 0.09, 0.59, 0.97, 0.47, 0.84, 0.34 };
            float4 _DZTorch, _DZTorchDir; // senter pemain: xyz posisi + w nyala; xy arah + w jangkauan

            // sinar vs kotak: jarak masuk (atau 1e5), n = sisi yang kena
            float Slab(float3 ro, float3 rd, float3 c, float3 h, inout float3 n)
            {
                float3 m = 1.0 / rd, k = abs(m) * h, a = -m * (ro - c) - k, b = -m * (ro - c) + k;
                float t0 = max(max(a.x, a.y), a.z), t1 = min(min(b.x, b.y), b.z);
                if (t0 > t1 || t1 < 0.0 || t0 < 0.0) return 1e5;
                n = -sign(rd) * step(a.yzx, a.xyz) * step(a.zxy, a.xyz);
                return t0;
            }
            // isi kabin di balik kaca: warna & normal permukaan pertama yang terlihat
            half3 Cabin(float3 p, float3 rd, float data, out float3 n)
            {
                float type = floor(data / 10000.0); data -= type * 10000.0;
                float hb = floor(data / 10.0) / 100.0, ax = data - hb * 1000.0 - 5.0; // tinggi garis jendela, x atap depan
                rd += 1e-4; n = float3(0, 0, -1);
                float best = (-(hb - 0.22) - p.z) / rd.z; if (best < 0.0) best = 1e4;   // lantai/jok bawah
                half3 col = half3(0.035, 0.036, 0.040);
                float3 m; float t;
                float row = type > 1.5 ? 0.62 : 0.66;
                int rows = type > 1.5 ? 6 : type > 0.5 ? 1 : 2;
                for (int r = 0; r < rows; r++)
                {
                    float x = ax - 0.36 - r * row;
                    bool bench = type < 0.5 && r == 1;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        t = Slab(p, rd, float3(x, s * 0.27, -(hb + 0.02)), float3(0.065, bench ? 0.235 : 0.175, 0.21), m);
                        if (t < best) { best = t; n = m; col = half3(0.15, 0.125, 0.105); }
                        t = Slab(p, rd, float3(x - 0.02, s * 0.27, -(hb + 0.275)), float3(0.045, 0.085, 0.055), m);
                        if (t < best) { best = t; n = m; col = half3(0.12, 0.10, 0.085); }
                    }
                }
                t = Slab(p, rd, float3(ax + 0.28, 0, -(hb - 0.05)), float3(0.13, 0.52, 0.07), m);  // dasbor
                if (t < best) { best = t; n = m; col = half3(0.060, 0.062, 0.068); }
                // setir
                float ts = (ax + 0.06 - p.x) / rd.x;
                if (ts > 0.0 && ts < best)
                {
                    float3 q = p + rd * ts; float2 d = float2(q.y - 0.27, -q.z - (hb + 0.07));
                    float l = length(d);
                    if (abs(l - 0.135) < 0.018 || (l < 0.135 && (abs(d.y) < 0.014 || l < 0.035))) { best = ts; n = float3(-sign(rd.x), 0, 0); col = half3(0.07, 0.07, 0.075); }
                }
                return col * exp(-best * 0.35);
            }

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
                #if defined(DZ_HOLE)
                {
                    float hr = _DZHolePos.w;
                    if (hr > 0.0)
                    {
                        float3 cam = _WorldSpaceCameraPos.xyz;
                        float3 hd = _DZHolePos.xyz - cam; float hl = length(hd); hd /= max(hl, 1e-4);
                        float3 rel = i.posWS - cam; float ht = dot(rel, hd);
                        if (ht < hl - 0.25)
                        {
                            float keep = lerp(0.22, 1.0, saturate((length(rel - hd * ht) - hr * 0.55) / (hr * 0.45)));
                            uint2 bp = uint2(i.positionCS.xy) & 3;
                            clip(keep - dzBayer[bp.y * 4 + bp.x]);
                        }
                    }
                }
                #endif
                half3 albedo = i.color.rgb;
                half metal = 1 - i.color.a;
                bool paint = i.uv.x > 0.5 && i.uv.x < 1.5, glassy = i.uv.x > 1.5 && i.uv.x < 2.5, lamp = i.uv.x > 2.5 && i.uv.x < 3.5;
                bool cloth = i.uv.x > 3.5 && i.uv.x < 4.5; // kain bercorak (karakter 3D): uv.y = jenis corak
                float burnt = glassy || cloth ? 0 : i.uv.y, h = -i.posOS.z;
                if (cloth)
                {   // 1 garis, 2 kotak-kotak, 3 loreng hijau, 4 loreng gurun, 5 loreng gelap; ditambah kain kusam & lusuh
                    float pat = i.uv.y; float3 q = i.posOS;
                    half b1 = Noise(float2(q.x + q.z * 0.7, q.y + q.z * 0.4) * 2.2 + 0.31).r, b2 = Noise(float2(q.x * 0.8 - q.z * 0.6, q.y * 1.1 + q.z * 0.5) * 2.4 + 0.67).r;
                    half fine = Noise(float2(q.x + q.z, q.y) * 9.0).g;
                    if (pat < 1.5) albedo = lerp(albedo, albedo * 0.45 + 0.42, step(frac(q.y * 16.0), 0.38) * 0.75);
                    else if (pat < 2.5)
                    {
                        float gx = step(frac((q.x + q.z) * 11.0), 0.28), gy = step(frac(q.y * 11.0), 0.28);
                        albedo = albedo * (1.0 - 0.42 * max(gx, gy)) + half3(0.05, 0.04, 0.03) * gx * gy;
                    }
                    else
                    {
                        half3 dk, mid, lt, br;
                        if (pat < 3.5) { dk = albedo * half3(0.42, 0.48, 0.40); br = albedo * half3(0.95, 0.72, 0.52); lt = albedo * half3(1.30, 1.32, 1.12); }
                        else if (pat < 4.5) { dk = albedo * half3(0.70, 0.62, 0.50); br = albedo * half3(0.86, 0.66, 0.48); lt = albedo * half3(1.25, 1.22, 1.12); }
                        else { dk = half3(0.035, 0.035, 0.04); br = albedo * half3(0.75, 0.80, 0.62); lt = albedo * half3(1.55, 1.55, 1.45); }
                        mid = albedo;
                        half3 c0 = mid;
                        c0 = lerp(c0, lt, smoothstep(0.40, 0.36, b1));
                        c0 = lerp(c0, br, smoothstep(0.60, 0.64, b2));
                        c0 = lerp(c0, dk, smoothstep(0.62, 0.66, b1));
                        albedo = c0;
                    }
                    albedo *= 0.88 + 0.24 * fine; // serat kain & noda
                }
                half3 nz = Noise(float2(i.posOS.x + i.posOS.y * 0.6, i.posOS.y + h) * 0.4 + i.seed * 0.37);
                half n1 = nz.r, n2 = nz.g;

                float3 V = normalize(_WorldSpaceCameraPos.xyz - i.posWS);
                if (_DZCot <= 0.0) V = float3(0, 0, -1);
                float3 N = normalize(i.nWS);
                if (dot(N, V) < 0) N = -N;
                // permukaan tidak rata sempurna: penyok halus & kulit jeruk cat, lebih kasar di bangkai terbakar
                half3 bump = Noise(float2(i.posOS.x * 2.7 + i.posOS.y * 1.3, i.posOS.y * 2.1 + h * 2.4) + i.seed * 0.53) - 0.5;
                if (!glassy) N = normalize(N + (float3)bump * (i.uv.y > 0.5 ? 0.22 : paint ? 0.045 : 0.09));
                half up = saturate(-N.z);

                half gloss = 0, crack = 0;
                if (burnt > 0.5)
                {
                    // bangkai terbakar: baja hangus kehitaman, karat cokelat tua yang halus merambat dari bawah & tepi, abu di atas
                    half grain = Noise(float2(i.posOS.x * 0.9 + i.seed, (i.posOS.y + h) * 0.9)).g;
                    half run = Noise(float2(i.posOS.x * 1.1 + i.seed * 0.7, h * 0.14 + i.posOS.y * 0.2)).r; // lelehan tegak
                    half r = saturate(nz.b * 0.45 + run * 0.30 + n1 * 0.25 + (grain - 0.5) * 0.16 + (1 - up) * 0.05 - 0.10 * up);
                    half rust = smoothstep(0.36, 0.80, r);
                    half3 c = lerp(half3(0.026, 0.024, 0.024), half3(0.044, 0.039, 0.037), grain);
                    c = lerp(c, lerp(half3(0.088, 0.042, 0.024), half3(0.125, 0.058, 0.028), grain), rust * 0.9);
                    c = lerp(c, half3(0.17, 0.165, 0.16), smoothstep(0.45, 0.95, nz.b * 0.6 + n2 * 0.4) * up * 0.3);
                    albedo = paint ? c : lerp(albedo, c, 0.6) * 0.6;
                }
                else if (paint)
                {
                    half dust = saturate(smoothstep(0.55, 0.12, h) * (0.35 + n1 * 0.8)) * 0.75 + smoothstep(0.50, 0.80, n1) * up * 0.35;
                    dust = saturate(dust) * saturate(0.30 + 4.0 * dot(albedo, half3(0.3, 0.6, 0.1))); // cat gelap: debunya tipis supaya tetap hitam
                    albedo = lerp(albedo, half3(0.115, 0.098, 0.078), dust);
                    half rust = smoothstep(0.68, 0.76, n2 * 0.6 + n1 * 0.4);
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

                // senter pemain: berapa bagian cahaya di titik ini berasal darinya, dan dari arah mana
                float3 tv = _DZTorch.xyz - i.posWS; float td = length(tv); float3 Lt = tv / max(td, 1e-3);
                float2 od = -tv.xy / max(length(tv.xy), 1e-3);
                half torch = _DZTorch.w * smoothstep(0.52, 0.88, dot(od, _DZTorchDir.xy)) * saturate(1.15 - td / max(_DZTorchDir.w, 1.0));
                half ndt = saturate(dot(N, Lt));
                half3 Lg = L2 * lerp(1.0, 0.30 + 1.25 * ndt, torch);

                float3 Lm = normalize(float3(-0.45, 0.10, -0.85));   // bulan: kiri atas
                half nl = saturate(dot(N, Lm) * 0.75 + 0.25);
                half ao = lerp(0.42, 1.0, smoothstep(0.0, 0.45, cloth || i.uv.x < 0.5 ? max(h, -i.posWS.z) : h)); // gelap menjelang tanah (karakter: tinggi dunia)
                half3 light = half3(0.42, 0.50, 0.64) * nl * nl * 0.95 + half3(0.055, 0.06, 0.075) + Lg * (0.42 + 0.36 * (1 - up) + 0.26 * up);
                half3 c = albedo * light * ao;
                if (glassy && burnt < 0.5)
                {
                    float3 rd = normalize(TransformWorldToObjectDir(-V, false)), cn;
                    half3 inside = Cabin(i.posOS, rd, i.color.a, cn);
                    float3 cw = TransformObjectToWorldDir(cn);
                    half3 li = half3(0.42, 0.50, 0.64) * 0.30 * saturate(dot(cw, Lm) * 0.6 + 0.4) + L2 * lerp(0.45, 0.25 + 1.1 * saturate(dot(cw, Lt)), torch);
                    c = inside * li * 1.5 + c * 0.35;
                }

                // pantulan: aspal di bawah, deretan lampu kota di cakrawala, langit malam kebiruan di atas
                float3 H = normalize(Lm + V), R = reflect(-V, N);
                half ndv = saturate(dot(N, V)), fres = 0.04 + 0.96 * pow(1 - ndv, 4);
                half elev = -R.z;
                half city = Noise(float2(atan2(R.y, R.x) * 0.55 + i.seed * 0.1, 0.31)).g;
                half3 env = lerp(half3(0.05, 0.048, 0.045), half3(0.085, 0.13, 0.215), smoothstep(-0.05, 0.9, elev));
                env += half3(0.42, 0.33, 0.22) * exp(-pow((elev - 0.16) / 0.085, 2)) * (0.35 + 1.5 * smoothstep(0.45, 0.68, city)); // garis cakrawala
                env *= 0.7 + 0.6 * smoothstep(0.35, 0.7, Noise(R.xy * 0.3 + i.seed).b);
                half shine = glassy && burnt < 0.5 ? 1.0 : paint ? gloss * 0.80 : 0.10 + 0.6 * metal;
                if (burnt > 0.5) shine *= 0.25;
                c += (env + L2 * 0.16) * shine * (fres + 0.13);
                half pw = glassy ? 110 : paint ? 64 : 22, sk = (glassy ? 0.9 : paint ? 0.42 * gloss : 0.08 + 0.4 * metal) * (1 - burnt * 0.8);
                c += half3(0.65, 0.78, 1.0) * pow(saturate(dot(N, H)), pw) * sk;
                if (paint && burnt < 0.5) c += half3(0.85, 0.92, 1.0) * pow(saturate(dot(N, H)), 420) * gloss * 0.7; // lapisan bening: titik kilap tajam
                c += L2 * torch * pow(saturate(dot(N, normalize(Lt + V))), pw * 0.6) * sk * 1.5;        // kilau senter di cat & kaca
                c += crack * (half3(0.16, 0.19, 0.23) + L2 * 0.45) * (1 - burnt);
                if (lamp && burnt < 0.5) c += i.color.rgb * 0.55 * i.color.a;
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
