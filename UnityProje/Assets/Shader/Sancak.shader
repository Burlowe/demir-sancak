// Sancak bezi: diregin solundan tutulu kumas; yurunen dalga, sarkma, arkadan isik gecisi, cift yuz, golge.
// Dalga nesne uzayindadir (yerel +x disari), hizi ve gucu _DS_Ruzgar'dan gelir.
Shader "DS/Sancak"
{
    Properties
    {
        [MainTexture] _BaseMap("Doku", 2D) = "white" {}
        _Dalga("Dalga gucu", Range(0, 2)) = 1
        _Gecirgen("Arkadan isik", Range(0, 1)) = .32
        _Puruz("Pariltisi", Range(0, 1)) = .16
        _Isik("Isik carpani", Range(0, 2)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #pragma target 4.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
        float4 _DS_Ruzgar;      // xy yon, z guc, w zaman carpani
        float3 _LightDirection; float3 _LightPosition;
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST; float _Dalga; half _Gecirgen; half _Puruz; half _Isik;
        CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct G { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; half kivrim : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };

        // yerel konum ve normali dalgalandirir; kivrim: kumasin cukurluk olcusu (yapay ortme icin)
        void Dalgalan(inout float3 p, out float3 n, out half kivrim, float2 uv)
        {
            float3 m = TransformObjectToWorld(float3(0, 0, 0));
            float en = max(p.x / max(uv.x, 1e-3), .05), guc = _Dalga * clamp(_DS_Ruzgar.z, .25, 2);
            float t = _Time.y * 4.6 * max(_DS_Ruzgar.w, .2) + m.x * 1.7 + m.z * 2.3, a = uv.x * (1.15 - .25 * uv.y);
            float f1 = uv.x * 7.0 - t + uv.y * 1.5, f2 = uv.x * 12.5 - t * 1.63 - uv.y * 2.6, f3 = uv.y * 5.0 + t * .7;
            float w1 = .085 * en * guc, w2 = .030 * en * guc, w3 = .018 * en * guc;
            p.z += (sin(f1) * w1 + sin(f2) * w2 + sin(f3) * w3) * a;
            p.y -= a * a * en * (.10 + .035 * sin(t * .6)) ;
            p.x -= a * a * en * .035 * guc;
            float dx = (cos(f1) * 7.0 * w1 + cos(f2) * 12.5 * w2) * a / en + (sin(f1) * w1 + sin(f2) * w2) * 1.0 / en;
            float dy = (cos(f1) * 1.5 * w1 - cos(f2) * 2.6 * w2 + cos(f3) * 5.0 * w3) * a / (en * 1.5);
            n = normalize(float3(dx, dy, -1));
            kivrim = saturate(.5 + .5 * (sin(f1) * .75 + sin(f2) * .25) * a);
        }
        G vert(A v)
        {
            G o = (G)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            float3 p = v.p.xyz, n; half k; Dalgalan(p, n, k, v.uv);
            o.ws = TransformObjectToWorld(p); o.n = TransformObjectToWorldNormal(n); o.cs = TransformWorldToHClip(o.ws); o.uv = TRANSFORM_TEX(v.uv, _BaseMap); o.kivrim = k; return o;
        }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Cull Off ZWrite On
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
                UNITY_SETUP_INSTANCE_ID(i);
                half3 al = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _Isik;
                float3 N = normalize(i.n) * (on ? 1 : -1);
                half ao = lerp(.72, 1, on ? 1 - i.kivrim * .8 : i.kivrim);
                InputData d = (InputData)0; d.positionWS = i.ws; d.positionCS = i.cs; d.normalWS = N; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.ws);
                d.shadowCoord = TransformWorldToShadowCoord(i.ws, false); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs); d.shadowMask = half4(1, 1, 1, 1); d.bakedGI = SampleSH(N); d.preExposureMultiplier = GetPreExposureMultiplier();
                SurfaceData s = (SurfaceData)0; s.albedo = al; s.smoothness = _Puruz; s.occlusion = ao; s.alpha = 1; s.normalTS = half3(0, 0, 1);
                // gunes bezin arkasindaysa kumas parlar
                Light g = GetMainLight(d.shadowCoord); s.emission = al * al * g.color * g.shadowAttenuation * saturate(dot(-N, g.direction)) * _Gecirgen;
                half4 c = UniversalFragmentPBR(d, s, false, true, false, false, true, false, true);
                c.rgb = d.preExposureMultiplier * BlendDistanceFog(c.rgb, i.cs); c.a = 1; return c;
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } Cull Off ColorMask 0
            HLSLPROGRAM
            #pragma vertex vs
            #pragma fragment fs
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float4 vs(A v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v); float3 p = v.p.xyz, n; half k; Dalgalan(p, n, k, v.uv);
                float3 ws = TransformObjectToWorld(p), N = TransformObjectToWorldNormal(n);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 L = normalize(_LightPosition - ws);
                #else
                float3 L = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, N, L)));
            }
            half4 fs() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } Cull Off ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fd
            #pragma multi_compile_instancing
            half fd(G i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" } Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fn
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 fn(G i, bool on : SV_IsFrontFace) : SV_Target { return half4(PackNormalWSToTexture(normalize(i.n) * (on ? 1 : -1)), 0); }
            ENDHLSL
        }
    }
}
