Shader "DeadZone/HeliShadow"
{
    // Bayangan asli helikopter: mesh yang sama diratakan ke tanah. Stencil dipakai agar bagian yang tumpang tindih
    // tidak menggelap dua kali (tidak menulis depth supaya efek di atasnya tidak terpotong).
    Properties { _Alpha("Alpha", Float) = 0.5 }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        ZTest LEqual
        Stencil { Ref 64 ReadMask 64 WriteMask 64 Comp NotEqual Pass Replace }
        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex vert
            #pragma fragment frag
            CBUFFER_START(UnityPerMaterial)
                float _Alpha;
            CBUFFER_END
            float4 vert(float3 p : POSITION) : SV_POSITION
            {
                float3 w = TransformObjectToWorld(p);
                w.xy += float2(0.34, -0.26) * max(0, -w.z);
                w.z = 0.02;
                return TransformWorldToHClip(w);
            }
            half4 frag() : SV_Target { return half4(0, 0, 0, _Alpha); }
            ENDHLSL
        }
    }
    Fallback Off
}
