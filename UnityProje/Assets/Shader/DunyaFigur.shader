// Harita birlikleri: kemiksiz canlandirma. Kose UV2 = (eklem y, eklem z), UV3 = (tur, genlik).
// tur: 1 uzuv, 2 vurus kolu, 3 bas, 4 kuyruk, 5 pelerin, 6 teker, 7 alt bacak
Shader "DS/DunyaFigur"
{
    Properties
    {
        [NoScaleOffset] _A("Albedo dizisi", 2DArray) = "" {}
        [NoScaleOffset] _N("Normal dizisi", 2DArray) = "" {}
        _Kus("Kus kanadi", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+2" }
        HLSLINCLUDE
        #pragma target 4.5
        #include "DunyaOrtak.hlsl"
        #include "DunyaMinyatur.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float _Kus;
        CBUFFER_END
        // yer: xyz, yon(rad)  can: x adim fazi, y tempo 0-1 (0 dur, .5 yuru, 1 dortnal), z olcek, w gorunurluk   a.rgb/b.rgb sahip renkleri, a.w vurus 0-1, b.w vurgu
        struct Birim
        {
            float4 yer;
            float4 can;
            float4 a;
            float4 b;
        };
        StructuredBuffer<Birim> _Birim;
        int _BirimBas;
        struct A
        {
            float3 p : POSITION;
            float3 n : NORMAL;
            half4 c : COLOR;
            float2 uv : TEXCOORD0;
            float2 k : TEXCOORD1;
            float2 e : TEXCOORD2;
            float2 f : TEXCOORD3;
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
            nointerpolation half4 a : TEXCOORD4;
            nointerpolation half4 b : TEXCOORD5;
            nointerpolation half2 g : TEXCOORD6;
        };
        void Don(inout float3 p, inout float3 n, float2 m, float a)
        {
            float s, c;
            sincos(a, s, c);
            p.yz -= m.yx;
            p.yz = float2(c * p.y - s * p.z, s * p.y + c * p.z);
            p.yz += m.yx;
            n.yz = float2(c * n.y - s * n.z, s * n.y + c * n.z);
        }
        void Oynat(A v, out float3 ws, out float3 n, out Birim b)
        {
            b = _Birim[v.id + _BirimBas];
            float3 p = v.p;
            n = v.n;
            float faz = b.can.x, tm = b.can.y;
            float tur = v.f.x, gen = v.f.y;
            float2 m = v.e;
            float guc = saturate(tm * 2), dort = saturate(tm * 2 - 1);
            float sak = _Time.y + b.yer.x * .7 + b.yer.z * .3;
            if (_Kus > .5)
            {
                float k = abs(p.x);
                float cirp = sin(faz * 6.2832) * saturate(sin(faz * .61) + .55);
                p.y += k * k * 2.6 * cirp * 0.55 + k * .10;
            }
            else if (tur > .5 && tur < 1.5 || tur > 6.5)
            {
                // dortnalda on ve arka ciftler ayri vurur
                float yn = sign(gen), af = abs(gen);
                float w = faz * 6.2832 + (yn > 0 ? 0 : lerp(PI, .85, dort)) + (af < .95 && af > .85 ? lerp(PI * .5, PI, dort) : 0);
                float a = sin(w) * lerp(.42, .72, dort) * af * guc;
                if (tur > 6.5)
                {
                    float d = saturate(cos(w)) * lerp(.7, 1.35, dort) * guc * af;
                    float2 dz = float2(m.x + .03, m.y * .52);
                    Don(p, n, dz, d);
                }
                Don(p, n, m, a);
            }
            else if (tur > 1.5 && tur < 2.5)
            {
                float w = b.a.w;
                float a = 0;
                if (w > 0)
                {
                    float t = frac(sak * .85 + b.yer.x * 1.7 + b.yer.z * 2.3);
                    a = -(smoothstep(0, .45, t) - smoothstep(.45, .62, t) * 1.75 + smoothstep(.62, 1, t) * .75) * 1.9 * w;
                }
                else a = sin(faz * 6.2832) * .07 * guc + sin(sak * 1.3) * .02;
                Don(p, n, m, a);
            }
            else if (tur > 2.5 && tur < 3.5) Don(p, n, m, (sin(faz * 6.2832 + .6) * lerp(.06, .16, dort) + dort * .22) * guc + sin(sak * .8) * .05 * (1 - guc) + (1 - guc) * step(.62, frac(sak * .055)) * .62 * step(m.x, .5));
            else if (tur > 3.5 && tur < 4.5) Don(p, n, m, dort * .75 + sin(faz * 12.566) * .12 * guc + sin(sak * 1.9) * .10);
            else if (tur > 4.5 && tur < 5.5)
            {
                float u = saturate((m.y - p.y) / .62);
                Don(p, n, m, u * (dort * .95 + guc * .28 + .06) + u * sin(sak * 5 - u * 4) * (.06 + .12 * guc));
            }
            else if (tur > 5.5 && tur < 6.5) Don(p, n, m, faz * 6.2832 * 1.1);
            if (_Kus < .5)
            {
                float zp = sin(faz * 12.566 + .4);
                p.y += guc * lerp(.022, .075, dort) * zp;
                float eg = sin(faz * 6.2832 + 1.1) * dort * .075;
                float s, c;
                sincos(eg, s, c);
                p.yz = float2(c * p.y - s * p.z, s * p.y + c * p.z);
                p.y += (1 - guc) * p.y * .006 * sin(sak * 1.6);
            }
            p *= b.can.z;
            float s, c;
            sincos(b.yer.w, s, c);
            ws = b.yer.xyz + float3(c * p.x + s * p.z, p.y, -s * p.x + c * p.z);
            n = float3(c * n.x + s * n.z, n.y, -s * n.x + c * n.z);
        }
        G vert(A v)
        {
            G o;
            float3 ws, n;
            Birim b;
            Oynat(v, ws, n, b);
            o.ws = ws;
            o.n = n;
            o.cs = TransformWorldToHClip(ws);
            o.c = v.c;
            o.uv = v.uv;
            o.k = v.k;
            o.a = b.a;
            o.b = b.b;
            o.g = half2(b.can.w, DTaban(b.yer.xz));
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
            half4 frag(G i) : SV_Target
            {
                DErit(i.cs, i.g.x);
                DYuzey y = DMinyatur(i.ws, i.n, i.c, i.uv, i.k, i.a.rgb, i.b.rgb, i.g.y * .35, .22);
                half3 c = DIsik(i.cs, i.ws, y.N, y.al, y.pur, y.ao, 0) + y.isima;
                half f = pow(1 - saturate(dot(y.N, GetWorldSpaceNormalizeViewDir(i.ws))), 2);
                c += y.al * SampleSH(half3(0, 1, 0)) * .28;
                c += half3(1.0, .82, .45) * (i.b.w * (.10 + .8 * f));
                c += y.al * half3(1.0, .52, .2) * (_DSD_Gece.x * .22);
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
            struct S
            {
                float4 cs : SV_POSITION;
                nointerpolation half g : TEXCOORD0;
            };
            S vs(A v)
            {
                S o;
                float3 ws, n;
                Birim b;
                Oynat(v, ws, n, b);
                o.cs = DGolge(ws, n);
                o.g = b.can.w;
                return o;
            }
            half4 fs(S i) : SV_Target
            {
                DErit(i.cs, i.g);
                return 0;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fd
            half fd(G i) : SV_Target
            {
                DErit(i.cs, i.g.x);
                return i.cs.z;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fn
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 fn(G i) : SV_Target
            {
                DErit(i.cs, i.g.x);
                return half4(PackNormalWSToTexture(normalize(i.n)), 0);
            }
            ENDHLSL
        }
    }
}
