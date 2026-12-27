Shader "DS/YilbasiYuzey"
{
    // Yilbasi suslemelerinin tek malzemesi: 16 dilimlik doku dizisi. uv1 = (dilim, isima, salinim). Dilim 0 kar, 1 buz.
    Properties
    {
        [NoScaleOffset] _AlbedoDizi("Albedo dizisi", 2DArray) = "" {}
        [NoScaleOffset] _NormalDizi("Normal dizisi", 2DArray) = "" {}
        _KarToz("Ustune yagan kar", Range(0,1)) = .55
        _Isi("Isima gucu", Float) = 5
        _NormalGuc("Normal gucu", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull Off
        HLSLINCLUDE
        #pragma target 4.5
        #include "Yilbasi.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
        TEXTURE2D_ARRAY(_AlbedoDizi); SAMPLER(sampler_AlbedoDizi); TEXTURE2D_ARRAY(_NormalDizi); SAMPLER(sampler_NormalDizi);
        CBUFFER_START(UnityPerMaterial)
        float _KarToz, _Isi, _NormalGuc;
        CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; float4 t : TANGENT; half4 c : COLOR; float2 uv : TEXCOORD0; float3 u1 : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct G { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float4 t : TEXCOORD2; half4 c : COLOR; float4 uv : TEXCOORD3; float faz : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };
        float3 Konum(A v) { return TransformObjectToWorld(v.p.xyz) + YbSalla(TransformObjectToWorld(float3(0, 0, 0)), v.u1.z); }
        G vert(A v)
        {
            G o = (G)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o);
            o.ws = Konum(v); o.n = TransformObjectToWorldNormal(v.n); o.t = float4(TransformObjectToWorldDir(v.t.xyz), v.t.w * GetOddNegativeScale());
            o.cs = TransformWorldToHClip(o.ws); o.c = v.c; o.uv = float4(v.uv, v.u1.xy); o.faz = YbZar(floor(o.ws * .8) + 3.7); return o;
        }
        void Gecis(float4 cs)
        {
        #if defined(LOD_FADE_CROSSFADE)
            LODFadeCrossFade(cs);
        #endif
        }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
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
                UNITY_SETUP_INSTANCE_ID(i); Gecis(i.cs);
                float dl = round(i.uv.z);
                half4 m = SAMPLE_TEXTURE2D_ARRAY(_NormalDizi, sampler_NormalDizi, i.uv.xy, dl), a = SAMPLE_TEXTURE2D_ARRAY(_AlbedoDizi, sampler_AlbedoDizi, i.uv.xy, dl);
                float3 n; n.xy = (m.xy * 2 - 1) * _NormalGuc; n.z = sqrt(saturate(1 - dot(n.xy, n.xy)));
                float3 G0 = normalize(i.n) * (on ? 1 : -1), T = normalize(i.t.xyz + 1e-5), B = i.t.w * cross(G0, T), N = normalize(n.x * T + n.y * B + n.z * G0);
                float3 Vd = GetWorldSpaceNormalizeViewDir(i.ws);
                half3 vc = i.c.rgb * i.c.rgb, al = a.rgb * vc; half ao = saturate(m.a) * i.c.a, met = m.b, pur = a.a; half3 e = 0; half k;
                if (dl < .5) { k = 1; half3 ton = vc; YbKar(al, pur, i.ws, N, 1, a.g); al *= ton; ao = lerp(1, ao, .85); }
                else
                {
                    k = i.uv.w > .01 ? 0 : smoothstep(.60, .92, N.y + (a.g - .5) * .35 + (YbZar(floor(i.ws * 55)) - .5) * .10) * _KarToz * saturate(i.c.a * 1.3 - .25);
                    YbKar(al, pur, i.ws, N, k, .95); met *= 1 - k;
                }
                if (k > .01) e += YbKarIsik(i.ws, N, al, k, YbGolge(i.ws));
                if (dl > .5 && dl < 1.5)                                     // buz: kenarda parlak, icinden isik gecer
                {
                    Light L = GetMainLight(); half f = pow(1 - saturate(dot(N, Vd)), 3);
                    e += al * L.color * (pow(saturate(dot(Vd, -L.direction)), 3) * .8 + .10) + SampleSH(N) * f * .55;
                }
                if (i.uv.w > .01) { half g = lerp(.22, 1, _DS_YbGece) * YbTitre(i.faz); e += al * al * 1.15 * i.uv.w * _Isi * g; ao = 1; }
                else e += al * half3(1, .52, .19) * (-i.uv.w) * 1.4 * _DS_YbGece * YbTitre(i.faz);   // pisirilmis mum isigi
                return DSIsik(i.cs, i.ws, N, al, met, pur, ao, e);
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
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float4 vs(A v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return DSGolge(Konum(v), TransformObjectToWorldNormal(v.n)); }
            half4 fs(float4 cs : SV_POSITION) : SV_Target { Gecis(cs); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fd
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            half fd(G i) : SV_Target { Gecis(i.cs); return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fn
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 fn(G i, bool on : SV_IsFrontFace) : SV_Target { Gecis(i.cs); return half4(PackNormalWSToTexture(normalize(i.n) * (on ? 1 : -1)), 0); }
            ENDHLSL
        }
    }
}
