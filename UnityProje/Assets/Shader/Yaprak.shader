Shader "DS/Yaprak"
{
    Properties
    {
        _MainTex("Doku", 2D) = "white" {}
        _Ton("Ton", Color) = (1,1,1,1)
        _Kes("Alfa esigi", Range(0,1)) = .42
        _Salinim("Salinim", Float) = .35
        _Titre("Titreme", Float) = .05
        _Gecirgen("Isik gecirgenligi", Float) = .55
        _Pur("Puruzsuzluk", Float) = .12
        _Kart("Uzak kart", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }
        Cull Off
        HLSLINCLUDE
        #pragma target 4.5
        #include "Ortak.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial)
        float4 _MainTex_ST; half4 _Ton; float _Kes, _Salinim, _Titre, _Gecirgen, _Pur, _Kart;
        CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct G { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; half4 c : COLOR; float2 uv : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
        void Kur(A v, out float3 ws, out float3 n) { ws = TransformObjectToWorld(v.p.xyz); n = TransformObjectToWorldNormal(v.n); ws += RuzgarSapma(TransformObjectToWorld(float3(0, 0, 0)), v.c.r * _Salinim, v.c.g * _Titre, v.c.b); }
        G vert(A v) { G o = (G)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); Kur(v, o.ws, o.n); o.cs = TransformWorldToHClip(o.ws); o.c = v.c; o.uv = v.uv * _MainTex_ST.xy + _MainTex_ST.zw; return o; }
        half4 Oku(float2 uv) { half4 a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv); return a; }
        void Kesim(half al, float2 uv) { float w = fwidth(uv.x) * 1024; clip(al - _Kes + saturate((w - 2) * .06) * .22); }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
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
                UNITY_SETUP_INSTANCE_ID(i); half4 a = Oku(i.uv); Kesim(a.a, i.uv); float3 N = normalize(i.n); half3 al = a.rgb * _Ton.rgb * (.82 + .36 * i.c.b); Light L = GetMainLight(TransformWorldToShadowCoord(i.ws, false)); float3 V = GetWorldSpaceNormalizeViewDir(i.ws);
                half g = saturate(dot(-N, L.direction) * .5 + .5) * _Gecirgen * (.4 + pow(saturate(dot(V, -L.direction)), 3) * 1.4) * i.c.a;
                return DSIsik(i.cs, i.ws, N, al, 0, _Pur, i.c.a, al * half3(1.1, 1.05, .5) * L.color * g * L.shadowAttenuation * .5);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex vs
            #pragma fragment fs
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            struct S { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            S vs(A v) { S o; UNITY_SETUP_INSTANCE_ID(v); float3 ws, n; Kur(v, ws, n); o.cs = DSGolge(ws, n * .3); o.uv = v.uv; return o; }
            half4 fs(S i) : SV_Target { clip(Oku(i.uv).a - _Kes); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fd
            #pragma multi_compile_instancing
            half fd(G i) : SV_Target { Kesim(Oku(i.uv).a, i.uv); return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fn
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 fn(G i) : SV_Target { Kesim(Oku(i.uv).a, i.uv); return half4(PackNormalWSToTexture(normalize(i.n)), 0); }
            ENDHLSL
        }
    }
}
