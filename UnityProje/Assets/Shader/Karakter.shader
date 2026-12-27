// Askerler, atlar, silahlar ve kalkanlar. Renk paleti _DS_PaletDoku'dan, asker basina veri SetShaderUserValue'dan gelir.
Shader "DS/Karakter"
{
    Properties
    {
        [NoScaleOffset] _AlbedoDizi("Albedo dizisi (a: puruzsuzluk)", 2DArray) = "" {}
        [NoScaleOffset] _NormalDizi("Normal xy, metal, golge", 2DArray) = "" {}
        _Ton("Ton", Color) = (1,1,1,1)
        _Toz("Toprak rengi", Color) = (.42,.36,.27,1)
        _Parla("Vurgu", Color) = (0,0,0,0)
        _NormalGuc("Normal gucu", Float) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #pragma target 4.5
        #define DS_ARMA_MASKE 1
        #include "KarakterOrtak.hlsl"
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Cull [_Cull] ZWrite On
            HLSLPROGRAM
            #pragma vertex KVert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            half4 frag(G i, bool on : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                KYuzey y = KOku(i, on);
                half f = pow(1 - saturate(dot(y.N, GetWorldSpaceNormalizeViewDir(i.ws))), 3);
                return KIsik(i.cs, i.ws, y, _Parla.rgb * _Parla.a * (f + .08));
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } Cull [_Cull] ColorMask 0
            HLSLPROGRAM
            #pragma vertex vs
            #pragma fragment fs
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float4 vs(A v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 ws = KSalla(TransformObjectToWorld(v.p.xyz), v.ek.z, KDeger(), v.uv.x);
                return KGolgeCS(ws, TransformObjectToWorldNormal(v.n));
            }
            half4 fs() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } Cull [_Cull] ColorMask R
            HLSLPROGRAM
            #pragma vertex vd
            #pragma fragment fd
            #pragma multi_compile_instancing
            float4 vd(A v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                return TransformWorldToHClip(KSalla(TransformObjectToWorld(v.p.xyz), v.ek.z, KDeger(), v.uv.x));
            }
            half fd(float4 cs : SV_POSITION) : SV_Target { return cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" } Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vn
            #pragma fragment fn
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            struct D { float4 cs : SV_POSITION; float3 n : TEXCOORD0; };
            D vn(A v)
            {
                D o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.cs = TransformWorldToHClip(KSalla(TransformObjectToWorld(v.p.xyz), v.ek.z, KDeger(), v.uv.x));
                o.n = TransformObjectToWorldNormal(v.n);
                return o;
            }
            half4 fn(D i, bool on : SV_IsFrontFace) : SV_Target { return half4(PackNormalWSToTexture(normalize(i.n) * (on ? 1 : -1)), 0); }
            ENDHLSL
        }
        Pass
        {
            // STP/TAA icin nesne hareket vektorleri (derili orgude onceki kare konumu TEXCOORD4'ten gelir)
            Name "MotionVectors" Tags { "LightMode"="MotionVectors" } Cull [_Cull] ColorMask RG
            HLSLPROGRAM
            #pragma vertex vm
            #pragma fragment fm
            #pragma multi_compile_instancing
            struct AM { float4 p : POSITION; float2 uv : TEXCOORD0; float4 ek : TEXCOORD1; float3 eski : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct GM { float4 cs : SV_POSITION; float4 yeni : TEXCOORD0; float4 once : TEXCOORD1; };
            GM vm(AM v)
            {
                GM o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 ws = TransformObjectToWorld(v.p.xyz), sw = KSalla(ws, v.ek.z, KDeger(), v.uv.x);
                o.cs = TransformWorldToHClip(sw);
                o.yeni = mul(_NonJitteredViewProjMatrix, float4(sw, 1));
                float4 e = unity_MotionVectorsParams.x == 1 ? float4(v.eski, 1) : v.p;
                float3 pw = mul(UNITY_PREV_MATRIX_M, float4(e.xyz, 1)).xyz;
                o.once = mul(_PrevViewProjMatrix, float4(pw + (sw - ws), 1));
                return o;
            }
            float4 fm(GM i) : SV_Target { return float4(CalcNdcMotionVectorFromCsPositions(i.yeni, i.once), 0, 0); }
            ENDHLSL
        }
    }
}
