Shader "DS/Bitki"
{
    // Agac, cali, cicek, cakil: ornek konumlari StructuredBuffer'dan (BitkiCizici). Kose rengi: R govde salinimi, G yaprak titremesi, B rastgele, A AO. uv.z dilim, uv.w 1: kabuk/tas (opak, alfa = yukseklik)
    Properties
    {
        [NoScaleOffset] _Dizi("Yaprak dizisi", 2DArray) = "" {}
        _Kes("Alfa esigi", Range(0,1)) = .40
        _Kapla("Alfa kaplama (MSAA)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }
        Cull Off
        HLSLINCLUDE
        #pragma target 4.5
        #include "Ortak.hlsl"
        TEXTURE2D_ARRAY(_Dizi); SAMPLER(sampler_Dizi);
        CBUFFER_START(UnityPerMaterial)
        float _Kes, _Kapla;
        CBUFFER_END
        StructuredBuffer<float4> _Ornek;    // xyz konum, w olcek
        int _OrnekBas; float4 _Lod;         // x yakin, y uzak, z gecis payi, w bitki boyu
        half4 _TurTon; float4 _TurAyar;     // x salinim, y titreme, z geciren isik, w renk oynamasi
        struct A { float3 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float4 uv : TEXCOORD0; uint id : SV_InstanceID; };
        struct G { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; half4 c : COLOR; float4 uv : TEXCOORD2; half4 t : TEXCOORD3; };
        struct Y { float3 ws, n, kok; float rs, fade, boy; };
        Y Yerles(A v)
        {
            Y y; float4 o = _Ornek[_OrnekBas + v.id]; float a = fmod(o.x * 37.7 + o.z * 91.3, 360) * .0174533; float s, k; sincos(a, s, k); float3 p = v.p * o.w; p *= 1 - step(_Lod.w, .75) * .72 * saturate(_DS_Kar * 1.6 - .3);     /* cicekler kar altinda kalir */ y.kok = o.xyz; y.rs = DSZar(o.xz * 3.17);
            float3 q = float3(p.x * k + p.z * s, p.y, -p.x * s + p.z * k); y.n = float3(v.n.x * k + v.n.z * s, v.n.y, -v.n.x * s + v.n.z * k);
            q.xz += (float2(DSZar(o.xz + 5.1), DSZar(o.zx + 9.7)) - .5) * .12 * q.y * step(2.5, _Lod.w);       // hafif egik buyume
            y.ws = o.xyz + q; y.ws += RuzgarSapma(o.xyz, v.c.r * _TurAyar.x * o.w, v.c.g * _TurAyar.y, v.c.b); y.boy = saturate(p.y / max(_Lod.w * o.w, .1));
            float u = distance(o.xyz, _WorldSpaceCameraPos); y.fade = saturate((u - _Lod.x) / _Lod.z + 1) * saturate((_Lod.y - u) / _Lod.z + 1); return y;
        }
        /// LOD gecisinde ekran desenli seyrekleme
        void Gecis(float fade, float4 cs) { if (fade < .995) clip(fade - InterleavedGradientNoise(cs.xy, 0) - .001); }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } AlphaToMask [_Kapla]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            G vert(A v) { G o; Y y = Yerles(v); o.ws = y.ws; o.cs = TransformWorldToHClip(y.ws); o.n = y.n; o.c = v.c; o.uv = v.uv; half b = DSGurultuL(y.kok.xz * .013, 0).r; o.t = half4(y.rs, b, y.fade, y.boy); return o; }
            half4 frag(G i, bool on : SV_IsFrontFace) : SV_Target
            {
                Gecis(i.t.z, i.cs); float dl = round(i.uv.z); bool kabuk = i.uv.w > .5; half4 a = SAMPLE_TEXTURE2D_ARRAY(_Dizi, sampler_Dizi, kabuk ? i.uv.xy : clamp(i.uv.xy, .006, .994), dl); half kap = 1; float3 N = normalize(i.n); half ao = i.c.a; half3 al = a.rgb;
                half golge = DSGolgeAl(i.ws);
                if (kabuk)
                {
                    // yukseklikten kabartma (alfa kanali)
                    float3 sx = ddx(i.ws), sy = ddy(i.ws), r1 = cross(sy, N), r2 = cross(N, sx); float dt = dot(sx, r1); float hx = ddx(a.a), hy = ddy(a.a); float3 gr = sign(dt) * (hx * r1 + hy * r2) * .035; if (!on) N = -N; N = normalize(abs(dt) * N - gr);
                    al *= lerp(.80, 1.16, i.t.y) * max(_TurTon.rgb, 1); half pur = .12, met = 0; ao *= lerp(.55, 1, a.a); DSIslat(al, pur, N, 1); half k = DSKarOran(i.ws, N, a.a - .5); DSKarla(al, N, pur, met, ao, k, i.ws);
                    half4 r = DSBitkiIsik(i.cs, i.ws, N, al, golge, ao, 0, pur * .4); return r;
                }
                float mip = max(0, log2(max(length(ddx(i.uv.xy)), length(ddy(i.uv.xy))) * 1024)); half al0 = a.a * (1 + min(mip, 4) * .10);
                // yandan gorunen yaprak karti cizgi gibi durmasin (igne yaprakli ve otlar haric)
                if (dl > 3.5 && dl < 9.5) { float3 yn = normalize(cross(ddx(i.ws), ddy(i.ws))); al0 *= smoothstep(.06, .34, abs(dot(yn, GetWorldSpaceNormalizeViewDir(i.ws)))); }
                kap = DSKes(al0, _Kes);
                // agac basina ton: acik/koyu, sicak/soguk; ic yapraklar koyu
                half z = (i.t.x - .5) * _TurAyar.w, z2 = (i.t.y - .5) * _TurAyar.w * 1.6; al *= _TurTon.rgb * (1 + z * .55 + z2 * .5) * half3(1 + z * .45 + z2 * .55, 1 + z2 * .10, 1 - z * .35) * (.80 + .40 * i.c.b);
                half isl = _DS_Islak * .35; al *= 1 - isl;
                half kr = DSKarOranK(i.ws, N, (i.c.a - .78) * 1.1 + (i.c.b - .5) * .7 + (dot(a.rgb, half3(1, 2, 1)) - .22) * 1.1, _DS_Kar * .60); if (kr > 0) al = lerp(al, KAR_RENK, kr * .94);
                return half4(DSBitkiIsik(i.cs, i.ws, N, al, golge, ao, _TurAyar.z * (1 - kr * .7), .35 + isl * 2).rgb, kap);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex vs
            #pragma fragment fs
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            struct S { float4 cs : SV_POSITION; float4 uv : TEXCOORD0; };
            S vs(A v) { S o; Y y = Yerles(v); o.cs = DSGolge(y.ws, y.n * .3); o.uv = v.uv; return o; }
            half4 fs(S i) : SV_Target { if (i.uv.w < .5) clip(SAMPLE_TEXTURE2D_ARRAY(_Dizi, sampler_Dizi, i.uv.xy, round(i.uv.z)).a - _Kes * .8); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vd
            #pragma fragment fd
            G vd(A v) { G o = (G)0; Y y = Yerles(v); o.ws = y.ws; o.cs = TransformWorldToHClip(y.ws); o.uv = v.uv; o.t.z = y.fade; return o; }
            half fd(G i) : SV_Target { Gecis(i.t.z, i.cs); if (i.uv.w < .5) clip(SAMPLE_TEXTURE2D_ARRAY(_Dizi, sampler_Dizi, i.uv.xy, round(i.uv.z)).a - _Kes); return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vd
            #pragma fragment fn
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            G vd(A v) { G o = (G)0; Y y = Yerles(v); o.ws = y.ws; o.n = y.n; o.cs = TransformWorldToHClip(y.ws); o.uv = v.uv; o.t.z = y.fade; return o; }
            half4 fn(G i) : SV_Target { Gecis(i.t.z, i.cs); if (i.uv.w < .5) clip(SAMPLE_TEXTURE2D_ARRAY(_Dizi, sampler_Dizi, i.uv.xy, round(i.uv.z)).a - _Kes); return half4(PackNormalWSToTexture(normalize(i.n)), 0); }
            ENDHLSL
        }
        Pass
        {
            // Editor/KartPisir: uzak agac kartlari icin renk ve normal cikisi (tek ornek, orijinde)
            Name "Pisir" Tags { "LightMode"="DSPisir" }
            HLSLPROGRAM
            #pragma vertex vp
            #pragma fragment fp
            float _PisirNormal; float4x4 _PisirVP; float4x4 _PisirV;
            struct P { float3 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float4 uv : TEXCOORD0; };
            struct PG { float4 cs : SV_POSITION; float3 n : TEXCOORD0; half4 c : COLOR; float4 uv : TEXCOORD1; };
            PG vp(P v) { PG o; o.cs = mul(_PisirVP, float4(v.p, 1)); o.n = mul((float3x3)_PisirV, v.n); o.c = v.c; o.uv = v.uv; return o; }
            half4 fp(PG i, bool on : SV_IsFrontFace) : SV_Target
            {
                half4 a = SAMPLE_TEXTURE2D_ARRAY_BIAS(_Dizi, sampler_Dizi, i.uv.xy, round(i.uv.z), -1); if (i.uv.w < .5) clip(a.a - .35);
                float3 N = normalize(i.n); if (i.uv.w > .5 && !on) N = -N; if (_PisirNormal > .5) return half4(N.xy * .5 + .5, i.c.a, i.uv.w > .5 ? 0 : 1);
                return half4(a.rgb * (i.uv.w > .5 ? 1 : .80 + .40 * i.c.b), 1);
            }
            ENDHLSL
        }
    }
}
