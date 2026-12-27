Shader "DS/Arazi"
{
    Properties
    {
        [NoScaleOffset] _KatmanA("Albedo+yukseklik", 2DArray) = "" {}
        [NoScaleOffset] _KatmanN("Normal+puruzsuzluk+ao", 2DArray) = "" {}
        [NoScaleOffset] _Kontrol0("Kontrol 0", 2D) = "red" {}
        [NoScaleOffset] _Kontrol1("Kontrol 1", 2D) = "black" {}
        [NoScaleOffset] _Kontrol2("Kontrol 2", 2D) = "black" {}
        [NoScaleOffset] _Renk("Cimen rengi", 2D) = "gray" {}
        _Kutu("Arazi kosesi, 1/boy", Vector) = (0,0,1,0)
        _KayaTon("Kaya tonu", Color) = (1,1,1,1)
        _ToprakTon("Toprak tonu", Color) = (1,1,1,1)
        _UzakTon("Uzak orman tonu", Color) = (.10,.14,.06,1)
        _CimUzak("Cim halkasi", Float) = 90
        _KarCizgi("Kar cizgisi (uzak daglar)", Float) = 180
        _Orman("Uzak orman orani", Float) = .5
    }
    SubShader
    {
        Tags { "Queue"="Geometry-100" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "TerrainCompatible"="True" "IgnoreProjector"="False" }
        HLSLINCLUDE
        #pragma target 4.5
        #include "Arazi.hlsl"
        #ifdef UNITY_INSTANCING_ENABLED
        TYPED_TEXTURE2D(float4, _TerrainHeightmapTexture); TEXTURE2D(_TerrainNormalmapTexture); SAMPLER(sampler_TerrainNormalmapTexture);
        #endif
        UNITY_INSTANCING_BUFFER_START(Terrain)
        UNITY_DEFINE_INSTANCED_PROP(float4, _TerrainPatchInstanceData)
        UNITY_INSTANCING_BUFFER_END(Terrain)
        CBUFFER_START(_Terrain)
        #ifdef UNITY_INSTANCING_ENABLED
        float4 _TerrainHeightmapRecipSize;
        #endif
        float4 _TerrainHeightmapScale;
        CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct G { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; };
        void Yama(inout float4 p, inout float3 n, inout float2 uv)
        {
        #ifdef UNITY_INSTANCING_ENABLED
            float2 y = p.xy; float4 d = UNITY_ACCESS_INSTANCED_PROP(Terrain, _TerrainPatchInstanceData); float2 k = (y + d.xy) * d.z; float h = UnpackHeightmap(_TerrainHeightmapTexture.Load(int3(k, 0)));
            p.xz = k * _TerrainHeightmapScale.xz; p.y = h * _TerrainHeightmapScale.y; p.w = 1; uv = k * _TerrainHeightmapRecipSize.zw; n = _TerrainNormalmapTexture.Load(int3(k, 0)).rgb * 2 - 1;
        #endif
        }
        G vert(A v) { G o; UNITY_SETUP_INSTANCE_ID(v); Yama(v.p, v.n, v.uv); o.ws = TransformObjectToWorld(v.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(v.n); o.uv = v.uv; return o; }
        float3 PikselNormal(G i)
        {
        #ifdef UNITY_INSTANCING_ENABLED
            float2 s = (i.uv / _TerrainHeightmapRecipSize.zw + .5) * _TerrainHeightmapRecipSize.xy; return normalize(SAMPLE_TEXTURE2D(_TerrainNormalmapTexture, sampler_TerrainNormalmapTexture, s).rgb * 2 - 1);
        #else
            return normalize(i.n);
        #endif
        }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            half4 frag(G i) : SV_Target
            {
                float3 N = PikselNormal(i); float2 uv = (i.ws.xz - _Kutu.xy) * _Kutu.z;
                float2 e = (DSGurultu(i.ws.xz * .19).rg - .5) * .0035 + (DSGurultu(i.ws.xz * .9).rg - .5) * .0012;   // sinirlari kir
                half4 a = SAMPLE_TEXTURE2D(_Kontrol0, sampler_LinearClamp, uv + e), b = SAMPLE_TEXTURE2D(_Kontrol1, sampler_LinearClamp, uv + e), c = SAMPLE_TEXTURE2D(_Kontrol2, sampler_LinearClamp, uv + e), r = SAMPLE_TEXTURE2D(_Renk, sampler_LinearClamp, uv);
                float w[KATMAN] = { a.r, a.g, a.b, a.a, b.r, b.g, b.b, b.a, c.r, c.g, c.b, c.a };
                half3 al; half pur, ao; float3 Nd = N; AraziYuzey(i.ws, N, w, r.rgb, r.a, al, Nd, pur, ao);
                return DSIsik(i.cs, i.ws, Nd, al, 0, pur, ao, 0);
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
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float4 vs(A v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); Yama(v.p, v.n, v.uv); return DSGolge(TransformObjectToWorld(v.p.xyz), TransformObjectToWorldNormal(v.n)); }
            half4 fs() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fd
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            half fd(G i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fn
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 fn(G i) : SV_Target { return half4(PackNormalWSToTexture(PikselNormal(i)), 0); }
            ENDHLSL
        }
    }
}
