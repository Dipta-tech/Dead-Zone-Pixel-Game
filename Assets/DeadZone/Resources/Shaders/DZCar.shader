Shader "DeadZone/Car"
{
    // Mobil 3D (mesh dari World/CarModel.cs) di renderer 2D: diterangi cahaya 2D dari tanah di bawahnya + cahaya bulan.
    // Vertex color = warna bagian (a = kusam, 0 = logam). uv.x = bahan: 0 polos, 1 cat mobil, 2 kaca, 3 lampu.
    // uv.y = 1 -> bangkai terbakar (arang + karat).
    // uv.x = 5..8: bahan HD pos militer (World/CampDetail.cs): 5 loreng baja, 6 kayu, 7 baja bercat usang, 8 karung goni. uv.y = benih,
    // uv.x = 9..11: bahan gedung rumah sakit (World/HospitalWorld.cs), pola dari posisi dunia: 9 lantai vinil/teraso berubin, 10 dinding
    // bercat (panel, kotor, goresan troli, cipratan darah), 11 beton atap (lempeng, retak, genangan). _DZIndoor = 1: di dalam gedung (tanpa bulan).
    // TEXCOORD1 = data bentuk (jarak ke tepi / posisi di papan / arah di karung). Polanya dihitung per piksel, jadi tajam dari dekat.
    // Kaca depan: uv.x = 2.3, uv.y = posisi sepanjang kaca (untuk retakan). Kaca: vertex a = data kabin (CarModel.GlassData),
    // dipakai menggambar jok, dasbor, dan setir di baliknya (ray vs kotak, tanpa mesh tambahan).
    // Senter pemain (_DZTorch) menyorot dari samping: sisi yang menghadapnya terang, sisi lain gelap, catnya mengilap.
    // Kedalaman: di kamera miring karakter adalah billboard yang condong, jadi mobil menulis kedalaman titik tanah di
    // bawah pikselnya. Siapa pun yang berdiri di depan mobil tampil utuh, yang di belakang tertutup bodinya.
    // _ZWrite = 0: bidang lantai rumah sakit (digambar paling awal, tidak boleh bertabrakan kedalaman dengan mayat/darah di atasnya).
    Properties { _NoiseTex("Noise (R kasar, G halus, B lembut)", 2D) = "gray" {} [Enum(Off, 0, On, 1)] _ZWrite("ZWrite", Float) = 1 }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend Off
        Cull Off
        ZWrite [_ZWrite]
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

            struct Attributes { float3 positionOS : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; float4 shape : TEXCOORD1; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                half2 lightingUV  : TEXCOORD1;
                float3 posWS      : TEXCOORD2;
                float3 posOS      : TEXCOORD3;
                float3 nWS        : TEXCOORD4;
                float seed        : TEXCOORD5;
                float4 shape      : TEXCOORD6;
                float4 color      : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"

            float _DZCot; // global: > 0 saat kamera 3D
            float4 _DZHolePos; // DZ_HOLE (fasad 3D): lubang tembus pandang di depan pemain, sama seperti DZFacade3D
            static const float dzBayer[16] = { 0.03, 0.53, 0.16, 0.66, 0.78, 0.28, 0.91, 0.41, 0.22, 0.72, 0.09, 0.59, 0.97, 0.47, 0.84, 0.34 };
            float _DZIndoor; // 1 = di dalam gedung (rumah sakit): cahaya bulan diredam, hanya lampu 2D & senter; 2 = listrik padam (gelap gulita)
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

            static float dzPx; // lebar satu piksel layar di permukaan (unit dunia): dihitung di luar cabang supaya Detail tidak butuh turunan
            half3 NoiseAt(float2 uv, float k) { return SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, uv, log2(max(256.0 * k * dzPx, 1e-4))).rgb; } // k = skala uv per unit
            // tepi bercak selebar kira-kira satu piksel, sedekat apa pun kamera
            half Cut(float v, float at) { float w = dzPx * 1.5 + 0.003; return smoothstep(at - w, at + w, v); }

            // Bahan HD pos militer. q = posisi di model (tinggi = -q.z), s = TEXCOORD1. Mengubah warna, logam, dan kemiringan halus permukaan.
            void Detail(float2 uv, float4 s, float3 q, half up, inout half3 albedo, inout half metal, inout half rough)
            {
                uv.y += 0.01; float h = -q.z, seed = floor(uv.y); int kind = (int)(uv.x + 0.5);
                float2 p = float2(q.x + q.y * 0.6, q.y + h);              // bidang datar & tegak sama-sama terpetakan
                half3 med = NoiseAt(p * 0.9 + seed * 0.173, 0.9), fine = NoiseAt(p * 2.3 + seed * 0.317, 2.3);
                if (kind == 9 || kind == 11)
                {   // ---- lantai: 9 ubin vinil/teraso 0,75 unit (nat, warna tiap ubin, serpih teraso, noda, bekas roda troli); 11 beton atap 3 unit
                    float T = kind == 9 ? 0.75 : 3.0; float2 gp = q.xy / T, id = floor(gp), fr = frac(gp);
                    float e = min(min(fr.x, 1.0 - fr.x), min(fr.y, 1.0 - fr.y)) * T;
                    float r = frac(sin(dot(id + seed * 0.37, float2(12.9898, 78.233))) * 43758.55);
                    half3 big = NoiseAt(q.xy * 0.11 + seed * 0.23, 0.11), mid = NoiseAt(q.xy * 0.47 + seed * 0.41, 0.47), chip = NoiseAt(q.xy * 3.3 + seed * 0.19, 3.3);
                    half3 c = albedo * (kind == 9 ? 0.94 + 0.10 * r : 0.90 + 0.16 * r);
                    if (kind == 9)
                    {
                        c = lerp(c, c * 0.62, Cut(chip.r, 0.70) * 0.55);                          // serpih gelap
                        c = lerp(c, min(c * 1.30 + 0.025, 1.0), Cut(chip.g, 0.72) * 0.45);        // serpih terang
                        c *= 0.86 + 0.20 * big.r;                                                 // kusam tak merata
                        c = lerp(c, c * half3(0.60, 0.54, 0.46), smoothstep(0.56, 0.80, big.g) * 0.55);  // kotoran kecokelatan
                        half wheel = smoothstep(0.64, 0.72, NoiseAt(float2(q.x * 0.07, q.y * 2.4) + seed * 0.3, 1.0).b);
                        c *= 1.0 - 0.22 * wheel;                                                  // bekas roda memanjang
                        c *= lerp(0.42, 1.0, smoothstep(0.004, 0.016 + dzPx, e));                 // nat
                        metal = saturate(0.34 - 0.30 * smoothstep(0.5, 0.8, big.g) - 0.25 * (1.0 - smoothstep(0.004, 0.02, e)));  // lantai dipel mengilap
                        rough = 0.02;
                    }
                    else
                    {
                        c *= 0.80 + 0.26 * mid.r + 0.14 * chip.b;                                  // agregat
                        c = lerp(c, c * half3(0.52, 0.54, 0.50), smoothstep(0.58, 0.82, big.b) * 0.7); // noda lembap & lumut
                        half crack = smoothstep(0.012 + dzPx, 0.0, abs(NoiseAt(q.xy * 0.21 + seed, 0.21).g - 0.5) * 0.35 + (1.0 - mid.g) * 0.02);
                        c *= 1.0 - 0.6 * crack * smoothstep(0.45, 0.6, big.r);
                        c *= lerp(0.55, 1.0, smoothstep(0.02, 0.05 + dzPx, e));                    // nat muai
                        half wet = smoothstep(0.66, 0.74, big.g);                                 // genangan
                        c = lerp(c, c * 0.45, wet * 0.8); metal = wet * 0.85; rough = lerp(0.10, 0.0, wet);
                    }
                    albedo = c; return;
                }
                if (kind == 10)
                {   // ---- dinding bercat: panel, kotor di bawah, goresan troli, cipratan & lelehan darah
                    float2 wq = float2(q.x + q.y, h);
                    half3 c = albedo * (0.90 + 0.10 * fine.g + 0.08 * med.r);
                    c *= 1.0 - 0.35 * smoothstep(0.45, 0.0, h) * (0.4 + 0.6 * med.g);            // kotor dekat lantai
                    half scuff = smoothstep(0.70, 0.76, NoiseAt(float2(wq.x * 0.9, h * 7.0) + seed * 0.7, 2.0).r) * smoothstep(0.25, 0.45, h) * smoothstep(1.0, 0.8, h);
                    c *= 1.0 - 0.35 * scuff;
                    float seam = abs(frac(wq.x / 1.25) - 0.5) * 1.25; c *= lerp(0.80, 1.0, smoothstep(0.0, 0.012 + dzPx, 0.625 - seam)); // sambungan panel
                    half sp = NoiseAt(wq * 0.55 + seed * 0.91, 0.55).b * 0.65 + fine.r * 0.35;
                    half drip = NoiseAt(float2(wq.x * 3.1 + seed, h * 0.18), 1.0).g;
                    half blood = smoothstep(0.70, 0.75, sp) + smoothstep(0.72, 0.78, drip) * smoothstep(0.66, 0.70, NoiseAt(float2(wq.x * 0.5, 0.3) + seed * 0.4, 0.5).b) * smoothstep(1.6, 0.4, h);
                    blood *= step(0.35, frac(seed * 0.618 + 0.1));
                    c = lerp(c, lerp(half3(0.20, 0.010, 0.012), half3(0.09, 0.005, 0.006), fine.g), saturate(blood) * 0.92);
                    albedo = c; rough = 0.07; metal = saturate(blood) * 0.25; return;
                }
                if (kind == 6)
                {   // ---- kayu: s = (sepanjang serat, melintang, setengah panjang, setengah lebar)
                    half painted = saturate((albedo.g - albedo.r) * 40.0 + 0.5); bool endCut = frac(uv.y) > 0.25;
                    float n = max(1.0, round(s.w * 2.0 / 0.17)), bw = s.w * 2.0 / n, t = (s.y + s.w) / bw, id = min(floor(t), n - 1.0), e = (t - id) * bw;
                    float r = frac(sin(id * 12.99 + seed * 7.13) * 437.5);
                    float warp = (NoiseAt(float2(s.x * 0.16 + r, s.y * 0.5 + seed * 0.41), 0.5).b - 0.5) * 0.07;
                    half3 g = NoiseAt(endCut ? float2(length(s.xy + 0.06) * 1.7, r) : float2(s.x * 0.11 + r * 3.1, (s.y + warp) * 1.55 + r * 5.7), 1.0);
                    half3 g2 = NoiseAt(float2(s.x * 0.32 + r, (s.y + warp) * 3.4 + r * 2.3), 2.2);
                    half grain = g.r * 0.55 + g2.g * 0.45;
                    half3 raw = half3(0.205, 0.118, 0.058) * lerp(0.50, 1.45, smoothstep(0.30, 0.70, grain));
                    half3 wood = lerp(albedo, raw * dot(albedo, 4.6), 0.25) * lerp(0.52, 1.42, smoothstep(0.32, 0.68, grain));
                    half chip = smoothstep(0.54, 0.62, grain * 0.5 + fine.g * 0.28 + med.r * 0.22 + 0.05);      // cat hijau terkelupas mengikuti serat
                    half3 c = lerp(wood, lerp(albedo * lerp(0.80, 1.14, grain), raw * 1.15, chip * 0.85), painted);
                    c *= 0.86 + 0.28 * r;
                    float edge = min(min(e, bw - e), s.z - abs(s.x));
                    c = lerp(c, raw * 1.4, smoothstep(0.026, 0.012, edge) * smoothstep(0.48, 0.64, fine.r) * 0.65);   // sudut papan aus
                    c *= lerp(0.34, 1.0, smoothstep(0.002, 0.011, edge));                                       // celah antar papan
                    float2 nail = float2(s.z - abs(s.x) - 0.045, (abs(e - bw * 0.5) - bw * 0.22));
                    half nd = smoothstep(0.017, 0.009, length(nail)) * step(0.1, s.z) * (endCut ? 0.0 : 1.0);
                    albedo = lerp(c, half3(0.05, 0.045, 0.042), nd * 0.9); rough = 0.12; return;
                }
                if (kind == 8)
                {   // ---- karung goni: s.xyz = arah di elips, s.w = setengah panjang
                    float2 w = float2(s.x * s.w, s.y * s.w * 0.62) * 150.0; half vis = saturate(1.6 - dzPx * 135.0);
                    half weave = (sin(w.x) * sin(w.y + step(0.0, sin(w.x)) * 1.57)) * vis;
                    half3 c = albedo * (0.74 + 0.36 * med.r + 0.30 * fine.g) * (1.0 + 0.16 * weave);
                    c = lerp(c, c * half3(0.52, 0.46, 0.40), smoothstep(0.52, 0.74, NoiseAt(p * 0.55 + seed * 0.61, 0.55).b) * 0.75);      // noda lembap
                    float a = s.x * s.w, seam = abs(a - s.w * 0.80), run = abs(s.y - 0.10) * s.w * 0.55;
                    half fold = smoothstep(0.030, 0.0, seam); c *= 1.0 - 0.45 * fold;                                     // mulut karung terlipat
                    half st = smoothstep(0.009, 0.004, seam) * step(0.42, frac(s.y * s.w * 0.55 * 22.0));
                    st = max(st, smoothstep(0.009, 0.004, run) * step(0.45, frac(a * 19.0)) * step(0.0, -s.z) * step(a, s.w * 0.78)); // jahitan jelujur
                    c *= 1.0 - 0.30 * smoothstep(0.022, 0.004, run) * step(0.0, -s.z);
                    albedo = lerp(c, half3(0.52, 0.46, 0.33), st * 0.8); rough = 0.26; return;
                }
                // ---- baja bercat: s = jarak ke empat tepi pelat
                float d = min(min(s.x, s.y), min(s.z, s.w)); half mud = 0;
                if (kind == 5)
                {
                    float2 b = float2(q.x - q.z * 0.6, q.y + q.z * 0.5); half j = (fine.r - 0.5) * 0.10 + (med.g - 0.5) * 0.10;
                    half3 a1 = NoiseAt(b * 0.125 + seed * 0.137, 0.13), a2 = NoiseAt(b * 0.16 + seed * 0.291 + 0.37, 0.16), a3 = NoiseAt(b * 0.21 + seed * 0.083 + 0.71, 0.21);
                    half3 c = half3(0.118, 0.140, 0.050);                                  // hijau zaitun
                    c = lerp(c, half3(0.033, 0.047, 0.018), Cut(a1.b + j, 0.54));          // hijau tua
                    c = lerp(c, half3(0.160, 0.098, 0.046), Cut(a2.b + j, 0.66));          // cokelat
                    c = lerp(c, half3(0.012, 0.013, 0.011), Cut(a3.b + j, 0.78));          // hitam
                    albedo = c; mud = frac(uv.y);
                }
                half side = 1.0 - up;
                albedo *= 0.84 + 0.20 * med.r + 0.16 * fine.g;
                albedo *= 1.0 - 0.42 * smoothstep(0.009, 0.003, abs(d - 0.052)) * step(0.0, 8.0 - d);                  // alur las di sekeliling pelat
                half streak = NoiseAt(float2(p.x * 1.3 + seed * 0.21, h * 0.10 + q.y * 0.05), 1.0).g;
                albedo = lerp(albedo, half3(0.072, 0.036, 0.018), smoothstep(0.56, 0.72, streak * 0.7 + med.r * 0.3) * side * 0.50);  // lelehan karat
                half rust = smoothstep(kind == 7 ? 0.60 : 0.68, kind == 7 ? 0.70 : 0.76, med.r * 0.55 + fine.g * 0.45);
                albedo = lerp(albedo, lerp(half3(0.085, 0.032, 0.013), half3(0.190, 0.078, 0.028), fine.g), rust * 0.85);
                albedo = lerp(albedo, half3(0.150, 0.130, 0.100), up * 0.30 * smoothstep(0.35, 0.70, NoiseAt(p * 0.35 + seed * 0.4, 0.35).r)); // debu di atas
                // goresan panjang tipis
                float2 sc = float2(p.x * 0.94 + p.y * 0.34, p.y * 0.94 - p.x * 0.34);
                half scr = smoothstep(0.685, 0.73, NoiseAt(float2(sc.x * 0.22, sc.y * 3.1) + seed * 0.57, 2.2).g) * smoothstep(0.50, 0.60, med.b);
                // cat terkelupas di tepi pelat: cincin cat dasar lalu baja telanjang
                float wear = 0.034 * saturate((fine.r * 0.55 + med.g * 0.45 - 0.49) * 4.5) * smoothstep(0.30, 0.62, med.b) + 0.0015;
                half bare = max(smoothstep(wear, wear * 0.55, d), scr * 0.75), prime = smoothstep(wear * 1.8, wear * 1.1, d);
                albedo = lerp(albedo, half3(0.070, 0.030, 0.018), prime * 0.45);
                albedo = lerp(albedo, half3(0.185, 0.178, 0.160) * (0.7 + 0.5 * fine.g), bare * 0.75);
                metal = saturate(metal + bare * 0.55 - rust * 0.3);
                if (mud > 0.0)
                {   // lumpur kering naik dari rantai, dengan cipratan
                    half m = smoothstep(0.30, 0.62, (mud - h) / mud * 1.25 + (med.r - 0.5) * 1.5 + (fine.r - 0.5) * 0.9 + 0.12);
                    albedo = lerp(albedo, half3(0.112, 0.078, 0.046) * (0.62 + 0.75 * fine.g), m * 0.9); metal *= 1.0 - m;
                }
                rough = kind == 5 ? 0.10 : 0.13;
            }

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                o.posWS = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(o.posWS);
                o.posOS = v.positionOS;
                o.nWS = TransformObjectToWorldDir(v.normal);
                o.uv = v.uv; o.color = v.color; o.shape = v.shape;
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
                bool hd = i.uv.x > 4.5;
                float burnt = glassy || cloth || hd ? 0 : i.uv.y, h = -i.posOS.z;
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
                half rough = burnt > 0.5 || cloth ? 0.22 : paint ? 0.045 : 0.09;
                dzPx = max(length(ddx(i.posWS)), length(ddy(i.posWS)));
                [branch] if (hd) Detail(i.uv, i.shape, i.posOS, saturate(-N.z), albedo, metal, rough);
                if (!glassy) N = normalize(N + (float3)bump * rough);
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
                bool floorish = (i.uv.x > 8.5 && i.uv.x < 9.5) || (i.uv.x > 10.5 && i.uv.x < 11.5);
                half ao = floorish ? 1.0 : lerp(0.42, 1.0, smoothstep(0.0, 0.45, cloth || hd || i.uv.x < 0.5 ? max(h, -i.posWS.z) : h)); // gelap menjelang tanah (karakter: tinggi dunia)
                half dark = saturate(_DZIndoor - 1.0); // 2 = listrik padam: tanpa bulan & pantulan langit sama sekali
                half moon = (1.0 - min(_DZIndoor, 1.0) * 0.82) * (1.0 - dark);
                half3 light = (half3(0.42, 0.50, 0.64) * nl * nl * 0.95 + half3(0.055, 0.06, 0.075)) * moon + Lg * (0.42 + 0.36 * (1 - up) + 0.26 * up);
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
                c += (env * (1.0 - dark) + L2 * 0.16) * shine * (fres + 0.13);
                half pw = glassy ? 110 : paint ? 64 : 22, sk = (glassy ? 0.9 : paint ? 0.42 * gloss : 0.08 + 0.4 * metal) * (1 - burnt * 0.8);
                c += half3(0.65, 0.78, 1.0) * pow(saturate(dot(N, H)), pw) * sk * moon;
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
