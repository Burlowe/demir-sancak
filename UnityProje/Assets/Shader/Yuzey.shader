Shader "DS/Yuzey"
{
    Properties
    {
        [NoScaleOffset] _AlbedoDizi("Albedo dizisi", 2DArray) = "" {}
        [NoScaleOffset] _NormalDizi("Normal dizisi", 2DArray) = "" {}
        _Ton("Ton", Color) = (1,1,1,1)
        _Dalga("Bayrak dalgasi", Float) = 0
        _Toz("Toz (rgb) miktar (a)", Color) = (.42,.36,.27,0)
        _Parla("Vurgu", Color) = (0,0,0,0)
        _NormalGuc("Normal gucu", Float) = 1
        _Cevre("Cevre yuzeyi (leke, yosun, kar, islaklik)", Float) = 0
        _UcYuz("Uc duzlemli kaplama olcegi (0: UV)", Float) = 0
        _TasSon("Bu dilime kadar tas sayilir", Float) = 8.5
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #pragma target 4.5
        #include "Ortak.hlsl"
        TEXTURE2D_ARRAY(_AlbedoDizi); SAMPLER(sampler_AlbedoDizi); TEXTURE2D_ARRAY(_NormalDizi); SAMPLER(sampler_NormalDizi);
        CBUFFER_START(UnityPerMaterial)
        half4 _Ton; half4 _Toz; half4 _Parla; float _Dalga; float _NormalGuc; float _Cull; float _Cevre; float _UcYuz; float _TasSon;
        CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; float4 t : TANGENT; half4 c : COLOR; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct G { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float4 t : TEXCOORD2; half4 c : COLOR; float4 uv : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
        void Dalgalan(inout float3 ws, inout float3 n, float2 uv, float3 merkez)
        {
            float a = saturate(uv.x) * _Dalga; float t = _Time.y * 5.2 + merkez.x * 1.7 + merkez.z * 2.3; float3 yan = normalize(cross(float3(0, 1, 0), float3(_DS_Ruzgar.x, 0, _DS_Ruzgar.y) + 1e-4));
            float w = sin(uv.x * 7.5 - t + uv.y * 1.6) * .16 + sin(uv.x * 13 - t * 1.7 + uv.y * 3.) * .05; ws += yan * w * a; ws.y -= a * a * .10 + a * .04 * sin(t * .7); n = normalize(n + float3(_DS_Ruzgar.x, 0, _DS_Ruzgar.y) * cos(uv.x * 7.5 - t + uv.y * 1.6) * .75 * a);
        }
        G vert(A v)
        {
            G o = (G)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); o.ws = TransformObjectToWorld(v.p.xyz); o.n = TransformObjectToWorldNormal(v.n);
            if (_Dalga > 0) Dalgalan(o.ws, o.n, v.uv, TransformObjectToWorld(float3(0, 0, 0)));
            o.t = float4(TransformObjectToWorldDir(v.t.xyz), v.t.w * GetOddNegativeScale()); o.cs = TransformWorldToHClip(o.ws); o.c = v.c; o.uv = float4(v.uv, v.uv1); return o;
        }
        void Oku(float2 uv, float dl, out half4 a, out half4 m) { a = SAMPLE_TEXTURE2D_ARRAY(_AlbedoDizi, sampler_AlbedoDizi, uv, dl); m = SAMPLE_TEXTURE2D_ARRAY(_NormalDizi, sampler_NormalDizi, uv, dl); }
        float3 NormalAc(half4 m) { float3 n; n.xy = (m.xy * 2 - 1) * _NormalGuc; n.z = sqrt(saturate(1 - dot(n.xy, n.xy))); return n; }
        /// Doku ve dunya normali: UV'li ya da uc duzlemli (kaya)
        float3 YuzeyOku(G i, bool on, out half4 a, out half4 m)
        {
            float dl = round(i.uv.z); float3 N = normalize(i.n) * (on ? 1 : -1);
            if (_UcYuz > 0)
            {
                float3 w = pow(abs(N), 5); w /= w.x + w.y + w.z; float3 p = i.ws * _UcYuz; half4 a1, m1, a2, m2, a3, m3;
                Oku(p.zy, dl, a1, m1); Oku(p.xz + .37, dl, a2, m2); Oku(p.xy + .71, dl, a3, m3); a = a1 * w.x + a2 * w.y + a3 * w.z; m = m1 * w.x + m2 * w.y + m3 * w.z;
                float3 n1 = NormalAc(m1), n2 = NormalAc(m2), n3 = NormalAc(m3);
                return normalize(N + float3(0, n1.y, n1.x) * w.x + float3(n2.x, 0, n2.y) * w.y + float3(n3.x, n3.y, 0) * w.z);
            }
            Oku(i.uv.xy, dl, a, m); float3 n = NormalAc(m); float3 T = normalize(i.t.xyz + 1e-5); float3 B = i.t.w * cross(N, T); return normalize(n.x * T + n.y * B + n.z * N);
        }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Cull [_Cull] ZWrite On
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
            /// Yapi ve kayalar icin: buyuk lekeler, yer kiri, yosun, akinti izi, islaklik, kar
            void CevreYuzey(G i, inout half3 al, inout float3 N, inout half pur, inout half met, inout half ao, half oyuk)
            {
                float3 g = normalize(i.n); float2 q = abs(g.y) > .6 ? i.ws.xz : float2(i.ws.x + i.ws.z * 1.13, i.ws.y);
                half4 n = DSGurultu(q * .043), n2 = DSGurultu(q * .29 + .3); half tas = step(i.uv.z, _TasSon);
                al *= lerp(.80, 1.20, n.r * .65 + n2.g * .35);
                if (abs(g.y) < .6) { half iz = DSGurultu(float2(q.x * .55, q.y * .045)).r; al *= 1 - tas * .34 * smoothstep(.50, .72, iz) * saturate(1.2 - ao); }
                if (_DS_YerKutu.w > .5)
                {
                    float h = i.ws.y - DSYerKotu(i.ws.xz); half kir = saturate(exp(-max(h, 0) * 1.7) * (.45 + n2.r)) * .62;
                    al = lerp(al, al * half3(.60, .52, .40) + half3(.020, .016, .009), kir); pur *= 1 - kir * .6;
                    half yos = tas * (_UcYuz > 0 ? .55 : 1) * smoothstep(.54, .76, n2.r * .55 + n.r * .30 + saturate(g.y) * .10 + (1 - oyuk) * .35 + saturate(.6 - h * .22) * .14);
                    al = lerp(al, half3(.075, .092, .028) * (.6 + n2.g), yos * .72);
                }
                DSIslat(al, pur, N, 1); half k = DSKarOran(i.ws, lerp(N, g, .5), oyuk - .6); DSKarla(al, N, pur, met, ao, k, i.ws);
            }
            half4 frag(G i, bool on : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); half4 a, m; float3 N = YuzeyOku(i, on, a, m);
                half3 vc = i.c.rgb * i.c.rgb; half3 al = a.rgb * vc * _Ton.rgb; half ao = saturate(m.a) * i.c.a; half met = m.b; half pur = a.a;
                if (_Cevre > .5) CevreYuzey(i, al, N, pur, met, ao, m.a);
                else { half toz = _Toz.a * saturate(.35 + N.y * .5) * saturate(1.15 - ao * .4); al = lerp(al, _Toz.rgb * .8, toz); met *= 1 - toz * .8; pur *= 1 - toz * .6; }
                half f = pow(1 - saturate(dot(N, GetWorldSpaceNormalizeViewDir(i.ws))), 3);
                half3 isi = _Parla.rgb * _Parla.a * (f + .08); half yan = i.uv.w > 3.5 ? step(.40, frac(frac(i.uv.w) / .9 + DSZar(floor(i.ws.xz / 23)))) : i.uv.w > 2.5; if (_Cevre > .5) isi += yan * step(abs(i.n.y), .6) * half3(1, .46, .13) * _DS_Gece * (1.15 + .3 * sin(_Time.y * 5 + i.ws.x * 3) * sin(_Time.y * 3.1 + i.ws.z));
                return DSIsik(i.cs, i.ws, N, al, met, pur, ao, isi);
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
            float4 vs(A v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); float3 ws = TransformObjectToWorld(v.p.xyz), n = TransformObjectToWorldNormal(v.n); if (_Dalga > 0) Dalgalan(ws, n, v.uv, TransformObjectToWorld(float3(0, 0, 0))); return DSGolge(ws, n); }
            half4 fs() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } Cull [_Cull] ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fd
            #pragma multi_compile_instancing
            half fd(G i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" } Cull [_Cull]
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
