// Agac, cali, kaya, cim ve ekin: GPU'da ornekli (RenderMeshIndirect). Ornek: xyz konum, w olcek; donus ve ton konumdan turetilir.
Shader "DS/DunyaBitki"
{
    Properties
    {
        [NoScaleOffset] _A("Albedo dizisi", 2DArray) = "" {}
        [NoScaleOffset] _N("Normal dizisi", 2DArray) = "" {}
        _Salin("Ruzgarda salinim", Float) = .06 _Gecir("Isik gecirgenligi", Float) = .45 _Kayb("Uzakta kuculme (0 yok)", Float) = 0 _Yere("Arazi rengine karisma", Float) = 0 _KarTut("Kar tutma", Float) = 1 _Egil("Egime yatma", Float) = 0
        _Ton("Ton", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+5" }
        Cull Off
        HLSLINCLUDE
        #pragma target 4.5
        #define UNITY_INDIRECT_DRAW_ARGS IndirectDrawIndexedArgs
        #include "UnityIndirect.cginc"
        #include "DunyaOrtak.hlsl"
        #include "DunyaMinyatur.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float _Salin, _Gecir, _Kayb, _Yere, _KarTut, _Egil;
        half4 _Ton;
        CBUFFER_END
        StructuredBuffer<float4> _Ornek;
        struct A
        {
            float3 p : POSITION;
            float3 n : NORMAL;
            half4 c : COLOR;
            float2 uv : TEXCOORD0;
            float2 k : TEXCOORD1;
            uint id : SV_InstanceID;
        };
        struct G
        {
            float4 cs : SV_POSITION;
            float3 ws : TEXCOORD0;
            float3 n : TEXCOORD1;
            half4 c : COLOR;
            float2 uv : TEXCOORD2;
            nointerpolation float2 k : TEXCOORD3;
            half tab : TEXCOORD4;
        };
        void Yerles(A v, out float3 ws, out float3 n, out half4 c, out half tab)
        {
            InitIndirectDrawArgs(0);
            float4 o = _Ornek[GetIndirectInstanceID_Base(v.id)];
            float r = DHash(o.xz * 3.17), r2 = DHash(o.zx * 1.93 + 7);
            float s, k;
            sincos(r * TWO_PI, s, k);
            float ol = o.w;
            if (_Kayb > 0) ol *= 1 - smoothstep(_Kayb * .72, _Kayb * (.86 + .14 * r2), distance(o.xyz, _WorldSpaceCameraPos));
            // oyuncunun onundeki agaclar alcalir: ormanda da gorunur
            if (_Kayb <= 0 && _DSD_Oyuncu.z > .1) ol *= lerp(.20, 1, smoothstep(.60, 1, distance(o.xz, _DSD_Oyuncu.xy) / _DSD_Oyuncu.z));
            float3 p = v.p * ol;
            p = float3(k * p.x + s * p.z, p.y, -s * p.x + k * p.z);
            n = float3(k * v.n.x + s * v.n.z, v.n.y, -s * v.n.x + k * v.n.z);
            float y = max(0, v.p.y);
            float t = _Time.y * 1.25;
            float2 d = _DS_Ruzgar.xy;
            float g = sin(t + dot(o.xz, d) * .16) * .5 + .5 + .3 * sin(t * 2.7 + o.x * .9 + o.z * .7);
            p.xz += d * (g * _Salin * y * y * ol * _DS_Ruzgar.z);
            p += float3(sin(t * 4.1 + v.p.x * 9 + o.x), 0, cos(t * 3.7 + v.p.z * 9 + o.z)) * (_Salin * .12 * y);
            ws = o.xyz + p;
            if (_Egil > 0) ws.y += (DunyaYuk(ws.xz) - o.y) * _Egil;
            half tz = 1 + (r2 - .5) * .34;
            c = v.c;
            half yap = v.k.x > 15.5 && v.k.x < 16.5 ? 1 : 0;
            half3 ek = lerp(half3(1, 1, 1), lerp(half3(1.06, 1.0, .80), half3(.80, 1.0, .90), r), yap * .85);
            half4 g1 = GurL(o.xz * .009);
            ek *= lerp(half3(1, 1, 1), half3(1.14, 1.02, .74), yap * smoothstep(.55, .95, g1.g) * .8);
            c.rgb = saturate(c.rgb * sqrt(ek * tz));
            half4 bi = SAMPLE_TEXTURE2D_LOD(_DSD_BiyomDoku, sampler_LinearClamp, DunyaUV(o.xz), 0);
            c.rgb *= lerp(half3(1, 1, 1), half3(1.16, 1.0, .72) * (.86 + .2 * r), yap * bi.r * (.55 + .45 * r2));
            tab = bi.g * .92;
        }
        G vert(A v)
        {
            G o;
            float3 ws, n;
            half4 c;
            half t;
            Yerles(v, ws, n, c, t);
            o.ws = ws;
            o.n = n;
            o.c = c;
            o.tab = t;
            o.cs = TransformWorldToHClip(ws);
            o.uv = v.uv;
            o.k = v.k;
            return o;
        }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            half4 frag(G i, bool on : SV_IsFrontFace) : SV_Target
            {
                half3 n = i.n;
                if (_Yere > 0) n = normalize(lerp(n * (on ? 1 : -1), half3(0, 1, 0), .6));
                DYuzey y = DMinyatur(i.ws, n, i.c, i.uv, i.k, 1, 1, i.tab, _KarTut);
                y.al *= _Ton.rgb;
                half gec = i.k.x > 15.5 && i.k.x < 16.5 || _Yere > 0 ? _Gecir * (1 - y.kar) : 0;
                half3 c = DKarKis(DIsik(i.cs, i.ws, y.N, y.al, y.pur, y.ao, gec), y.kar);
                half is = SAMPLE_TEXTURE2D(_DSD_BiyomDoku, sampler_LinearClamp, DunyaUV(i.ws.xz)).a;
                c += y.al * half3(1.0, .50, .17) * (is * is * _DSD_Gece.x * _DSD_Gece.y * .8);
                return DSon(c, i.ws);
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
            float4 vs(A v) : SV_POSITION
            {
                float3 ws, n;
                half4 c;
                half t;
                Yerles(v, ws, n, c, t);
                return DGolge(ws, n);
            }
            half4 fs() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fd
            half fd(G i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fn
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 fn(G i, bool on : SV_IsFrontFace) : SV_Target { return half4(PackNormalWSToTexture(normalize(i.n) * (on ? 1 : -1)), 0); }
            ENDHLSL
        }
    }
}
