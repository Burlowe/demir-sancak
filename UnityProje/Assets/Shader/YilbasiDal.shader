Shader "DS/YilbasiDal"
{
    // Karli cam dali kartlari. Dal_A: renk+alfa, Dal_N: normal xy, kar maskesi, ortu. Kose rengi: R salinim, A ortu.
    Properties
    {
        [NoScaleOffset] _DalA("Dal rengi", 2D) = "white" {}
        [NoScaleOffset] _DalN("Dal normali, kar, ortu", 2D) = "bump" {}
        _Ton("Ton", Color) = (1.25,1.32,1.15,1)
        _Kes("Alfa esigi", Range(0,1)) = .40
        _KarK("Kar miktari", Range(0,1)) = 1
        _Gecirgen("Isik gecirgenligi", Float) = .45
        _Salinim("Salinim (m)", Float) = .35
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }
        Cull Off
        HLSLINCLUDE
        #pragma target 4.5
        #include "Yilbasi.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
        TEXTURE2D(_DalA); SAMPLER(sampler_DalA); TEXTURE2D(_DalN); SAMPLER(sampler_DalN);
        CBUFFER_START(UnityPerMaterial)
        half4 _Ton; float _Kes, _KarK, _Gecirgen, _Salinim;
        CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; float4 t : TANGENT; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct G { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float4 t : TEXCOORD2; half4 c : COLOR; float2 uv : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
        float3 Konum(A v) { return TransformObjectToWorld(v.p.xyz) + YbSalla(TransformObjectToWorld(float3(0, 0, 0)), v.c.r * _Salinim); }
        G vert(A v)
        {
            G o = (G)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o);
            o.ws = Konum(v); o.n = TransformObjectToWorldNormal(v.n); o.t = float4(TransformObjectToWorldDir(v.t.xyz), v.t.w * GetOddNegativeScale());
            o.cs = TransformWorldToHClip(o.ws); o.c = v.c; o.uv = v.uv; return o;
        }
        /// uzakta incelen igneler kaybolmasin diye esik mip ile duser
        half Alfa(float2 uv)
        {
            half a = SAMPLE_TEXTURE2D(_DalA, sampler_DalA, uv).a; float2 d = fwidth(uv) * 2048; float mip = max(0, log2(max(d.x, d.y)));
            return a * (1 + mip * .22);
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
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } ZWrite On AlphaToMask On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            half4 frag(G i, bool on : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); Gecis(i.cs);
                half al0 = Alfa(i.uv), kp = 1;
                if (_AlphaToMaskAvailable != 0) { kp = saturate((al0 - _Kes) / max(fwidth(al0), .001) + .5); clip(kp - .01); } else clip(al0 - _Kes);
                half4 a = SAMPLE_TEXTURE2D(_DalA, sampler_DalA, i.uv), m = SAMPLE_TEXTURE2D(_DalN, sampler_DalN, i.uv);
                float3 G0 = normalize(i.n), T = normalize(i.t.xyz + 1e-5), B = i.t.w * cross(G0, T); half2 nx = (m.xy * 2 - 1) * .8;
                float3 N = normalize(G0 + T * nx.x + B * nx.y);
                half ao = m.a * i.c.a, pur = .16, k = saturate(m.b * _KarK + smoothstep(.45, 1.0, N.y) * .08 * _KarK);
                half3 al = a.rgb * _Ton.rgb * lerp(.62, 1, i.c.a);
                YbKar(al, pur, i.ws, N, k, .93);
                half g = YbGolge(i.ws); half3 e = 0;
                Light L = GetMainLight(); float3 Vd = GetWorldSpaceNormalizeViewDir(i.ws);
                e += al * half3(1.1, 1.15, .6) * L.color * g * (1 - k) * _Gecirgen * (pow(saturate(dot(Vd, -L.direction)), 4) + .22 * saturate(-dot(N, L.direction))) * ao;
                e += al * half3(1, .52, .19) * i.c.g * 1.9 * _DS_YbGece * YbTitre(.3) * lerp(.5, 1, ao);   // pisirilmis mum isigi
                half4 c = YbDalIsik(i.cs, i.ws, N, al, ao, g, k, e); c.a = kp; return c;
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
            struct GG { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            GG vs(A v) { GG o; UNITY_SETUP_INSTANCE_ID(v); o.cs = DSGolge(Konum(v), TransformObjectToWorldNormal(v.n)); o.uv = v.uv; return o; }
            half4 fs(GG i) : SV_Target { clip(SAMPLE_TEXTURE2D(_DalA, sampler_DalA, i.uv).a - _Kes * .8); return 0; }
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
            half fd(G i) : SV_Target { Gecis(i.cs); clip(Alfa(i.uv) - _Kes); return i.cs.z; }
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
            half4 fn(G i) : SV_Target { Gecis(i.cs); clip(Alfa(i.uv) - _Kes); return half4(PackNormalWSToTexture(normalize(i.n)), 0); }
            ENDHLSL
        }
    }
}
