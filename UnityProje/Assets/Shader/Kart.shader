Shader "DS/Kart"
{
    // Uzak agaclar: 8 yonden pisirilmis kart (renk + normal). Butun turler tek cizimde; golge kopyasi gunese doner.
    Properties
    {
        [NoScaleOffset] _KartA("Kart renk dizisi", 2DArray) = "" {}
        [NoScaleOffset] _KartN("Kart normal dizisi", 2DArray) = "" {}
        _Kapla("Alfa kaplama (MSAA)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest+5" }
        Cull Off
        HLSLINCLUDE
        #pragma target 4.5
        #include "Ortak.hlsl"
        TEXTURE2D_ARRAY(_KartA); SAMPLER(sampler_KartA); TEXTURE2D_ARRAY(_KartN);
        CBUFFER_START(UnityPerMaterial)
        float _Kapla;
        CBUFFER_END
        StructuredBuffer<float4> _Ornek;    // xyz, w = tur * 16 + olcek
        int _OrnekBas; float4 _Lod;
        float4 _KartBilgi[32];              // x kart boyu (m), y salinim, z geciren isik, w renk oynamasi
        half4 _KartTon[32];
        struct A { float3 p : POSITION; float2 uv : TEXCOORD0; uint id : SV_InstanceID; };
        struct G { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float4 uv : TEXCOORD1; half4 t : TEXCOORD2; nointerpolation float3 d : TEXCOORD3; half d2 : TEXCOORD4; };
        G Kur(A v, float3 bak)
        {
            G o; float4 q = _Ornek[_OrnekBas + v.id]; int tur = (int)(q.w / 16); float ol = q.w - tur * 16; float4 b = _KartBilgi[tur];
            float3 z = normalize(float3(bak.x, 0, bak.z) + 1e-5), x = float3(z.z, 0, -z.x); float rs = DSZar(q.xz * 3.17);
            float3 p = x * (v.uv.x - .5) * b.x * ol + float3(0, v.uv.y * b.x * ol, 0); o.ws = q.xyz + p; o.ws += RuzgarSapma(q.xyz, v.uv.y * v.uv.y * b.y * ol, 0, 0);
            float a = fmod(q.x * 37.7 + q.z * 91.3, 360) * .0174533; float yon = atan2(z.x, z.z) - a; float f = frac(yon / 6.2831853 + 2) * 8; o.uv = float4(v.uv, floor(f), frac(f)); o.d = float3(z.x, tur, z.z);
            half c = DSGurultuL(q.xz * .013, 0).r; float u = distance(q.xyz, _WorldSpaceCameraPos); o.t = half4(rs, c, saturate((u - _Lod.x) / _Lod.z + 1), v.uv.y); o.d2 = saturate((940 - u) / 260); o.cs = 0; return o;
        }
        float2 Kare(float2 uv, float k) { k = fmod(k, 8); return (float2(fmod(k, 4), 1 - floor(k / 4)) + clamp(uv, .004, .996)) * float2(.25, .5); }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } AlphaToMask [_Kapla]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            G vert(A v) { float4 q = _Ornek[_OrnekBas + v.id]; G o = Kur(v, _WorldSpaceCameraPos - q.xyz); o.cs = TransformWorldToHClip(o.ws); return o; }
            half4 frag(G i) : SV_Target
            {
                if (i.t.z < .995) clip(i.t.z - InterleavedGradientNoise(i.cs.xy, 0) - .001); int tur = (int)i.d.y; float k = i.uv.z + (i.uv.w > InterleavedGradientNoise(i.cs.xy, 3) ? 1 : 0); float2 uv = Kare(i.uv.xy, k); float2 gx = ddx(i.uv.xy) * float2(.25, .5), gy = ddy(i.uv.xy) * float2(.25, .5);
                half4 a = SAMPLE_TEXTURE2D_ARRAY_GRAD(_KartA, sampler_KartA, uv, tur, gx, gy); float mip = max(0, log2(max(length(gx * float2(2048, 1024)), length(gy * float2(2048, 1024))))); half al1 = a.a * (1 + min(mip, 3) * .13); half kap = 1;
                if (_AlphaToMaskAvailable != 0) { half uzk = saturate(fwidth(i.uv.y) * 26 - .2); kap = lerp(saturate((al1 - .38) / .14 + .5), smoothstep(.18, .80, a.a), uzk) * i.d2; clip(kap - .01); } else clip(al1 * i.d2 - .38);
                half4 m = SAMPLE_TEXTURE2D_ARRAY_GRAD(_KartN, sampler_KartA, uv, tur, gx, gy); float3 n; n.xy = m.xy * 2 - 1; n.z = sqrt(saturate(1 - dot(n.xy, n.xy))); float3 z = float3(i.d.x, 0, i.d.z), x = float3(z.z, 0, -z.x); float3 N = normalize(x * n.x + float3(0, n.y, 0) + z * n.z);
                half4 b = _KartBilgi[tur]; half q = (i.t.x - .5) * b.w, q2 = (i.t.y - .5) * b.w * 1.6; half3 al = a.rgb * lerp(half3(1, 1, 1), _KartTon[tur].rgb * (1 + q * .55 + q2 * .5) * half3(1 + q * .45 + q2 * .55, 1 + q2 * .10, 1 - q * .35), m.a); al *= 1 - _DS_Islak * .3;
                half kr = DSKarOranK(i.ws + N, N, (m.b - .78) * 1.1 + (dot(a.rgb, half3(1, 2, 1)) - .22) * 1.1, _DS_Kar * .60); al = lerp(al, KAR_RENK, kr * .94);
                half g = DSBulutGolge(i.ws); if (distance(i.ws, _WorldSpaceCameraPos) < _MainLightShadowParams.x * 0 + 160) g = DSGolgeKose(i.ws + z * 1.6);
                return half4(DSBitkiIsik(i.cs, i.ws, N, al, g, m.b, b.z * m.a * (1 - kr), .2).rgb, kap);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex vs
            #pragma fragment fs
            G vs(A v) { G o = Kur(v, _LightDirection); o.cs = DSGolge(o.ws, 0); return o; }
            half4 fs(G i) : SV_Target { clip(SAMPLE_TEXTURE2D_ARRAY(_KartA, sampler_KartA, Kare(i.uv.xy, i.uv.z), (int)i.d.y).a - .35); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vd
            #pragma fragment fd
            G vd(A v) { float4 q = _Ornek[_OrnekBas + v.id]; G o = Kur(v, _WorldSpaceCameraPos - q.xyz); o.cs = TransformWorldToHClip(o.ws); return o; }
            half fd(G i) : SV_Target { clip(SAMPLE_TEXTURE2D_ARRAY(_KartA, sampler_KartA, Kare(i.uv.xy, i.uv.z), (int)i.d.y).a - .38); return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vd
            #pragma fragment fn
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            G vd(A v) { float4 q = _Ornek[_OrnekBas + v.id]; G o = Kur(v, _WorldSpaceCameraPos - q.xyz); o.cs = TransformWorldToHClip(o.ws); return o; }
            half4 fn(G i) : SV_Target { clip(SAMPLE_TEXTURE2D_ARRAY(_KartA, sampler_KartA, Kare(i.uv.xy, i.uv.z), (int)i.d.y).a - .38); return half4(PackNormalWSToTexture(float3(i.d.x, 0, i.d.z)), 0); }
            ENDHLSL
        }
    }
}
