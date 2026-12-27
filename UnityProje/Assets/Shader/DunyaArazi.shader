// Sefer haritasi arazisi: tek izgara orgu yukseklik dokusuyla bukulur (DunyaArazi parca parca cizer).
// Katmanlar iklim, egim, kiyi, yol, tarla ve yerlesim maskelerinden karistirilir; sahiplik siniri yere boyanir.
Shader "DS/DunyaArazi"
{
    Properties
    {
        [NoScaleOffset] _A("Albedo dizisi", 2DArray) = "" {}
        [NoScaleOffset] _N("Normal dizisi", 2DArray) = "" {}
        [NoScaleOffset] _Nor("Dunya normali + ortme + egrilik", 2D) = "bump" {}
        [NoScaleOffset] _Mes("yol, nehir, kiyi, yerlesim", 2D) = "white" {}
        [NoScaleOffset] _Tar("Tarlalar", 2D) = "black" {}
        _Cim1("Cim koyu", Color) = (.24,.36,.10,1) _Cim2("Cim acik", Color) = (.45,.56,.18,1) _Cim3("Cim sari", Color) = (.58,.58,.24,1)
        _Boz1("Bozkir altin", Color) = (.78,.62,.30,1) _Boz2("Bozkir soluk", Color) = (.86,.74,.46,1) _Boz3("Bozkir yesil", Color) = (.56,.55,.26,1)
        _Orman("Orman tabani", Color) = (.30,.27,.15,1) _Kaya1("Kaya", Color) = (.52,.49,.46,1) _Kaya2("Kaya sicak", Color) = (.64,.56,.46,1)
        _Kum("Kum", Color) = (.88,.76,.54,1) _Yol("Yol", Color) = (.62,.47,.31,1) _Toprak("Toprak", Color) = (.42,.30,.19,1) _Bugday("Bugday", Color) = (.92,.72,.30,1) _Sebze("Sebze", Color) = (.42,.55,.20,1)
        _Tas("Yerlesim zemini", Color) = (.66,.58,.47,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+20" }
        HLSLINCLUDE
        #pragma target 4.5
        #include "DunyaOrtak.hlsl"
        TEXTURE2D_ARRAY(_A);
        SAMPLER(sampler_A);
        TEXTURE2D_ARRAY(_N);
        TEXTURE2D(_Nor);
        TEXTURE2D(_Mes);
        TEXTURE2D(_Tar);
        TEXTURE2D(_DSD_SinirDoku);
        float4 _Tar_TexelSize;
        float4 _DSD_SinirAyar;
        CBUFFER_START(UnityPerMaterial)
        half4 _Cim1, _Cim2, _Cim3, _Boz1, _Boz2, _Boz3, _Orman, _Kaya1, _Kaya2, _Kum, _Yol, _Toprak, _Bugday, _Sebze, _Tas;
        CBUFFER_END
        float4 _DSD_Ort[8];
        StructuredBuffer<float4> _Parca;   // xy: kose, z: boyut, w: adim
        int _ParcaBas;
        struct A
        {
            float3 p : POSITION;
            uint id : SV_InstanceID;
        };
        struct G
        {
            float4 cs : SV_POSITION;
            float3 ws : TEXCOORD0;
        };
        float3 Yer(A v)
        {
            float4 c = _Parca[v.id + _ParcaBas];
            float2 xz = c.xy + v.p.xz * c.z;
            return float3(xz.x, DunyaYuk(xz) + v.p.y * c.w, xz.y);
        }
        G vert(A v)
        {
            G o;
            o.ws = Yer(v);
            o.cs = TransformWorldToHClip(o.ws);
            return o;
        }
        half3 TemelN(float2 uv, out half2 ek)
        {
            half4 n = SAMPLE_TEXTURE2D(_Nor, sampler_LinearClamp, uv);
            half2 q = n.xy * 2 - 1;
            ek = n.zw;
            return normalize(half3(q.x, sqrt(saturate(1 - dot(q, q))), q.y));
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

            // tek katman: iki olcekte ornekle, tekrar gorunmesin. donus: rgb ayrinti (ort 1), a yukseklik; n: teget kayma, ao
            half4 Kat(int k, float2 p, float4 g, float2 p2, float4 g2, half kar, inout half3 n)
            {
                half4 a = SAMPLE_TEXTURE2D_ARRAY_GRAD(_A, sampler_A, p, k, g.xy, g.zw), b = SAMPLE_TEXTURE2D_ARRAY_GRAD(_A, sampler_A, p2, k, g2.xy, g2.zw);
                half4 na = SAMPLE_TEXTURE2D_ARRAY_GRAD(_N, sampler_A, p, k, g.xy, g.zw), nb = SAMPLE_TEXTURE2D_ARRAY_GRAD(_N, sampler_A, p2, k, g2.xy, g2.zw);
                n = lerp(half3(na.xy * 2 - 1, na.z), half3(nb.xy * 2 - 1, nb.z), kar);
                half4 c = lerp(a, b, kar);
                return half4(c.rgb / _DSD_Ort[k].rgb, c.a);
            }
            void Ekle(inout half3 al, inout half3 nt, inout half yuk, half3 renk, half4 d, half3 n, half w)
            {
                half t = saturate(w * 1.0 + (d.a - yuk) * .55 * saturate(w * 4) * saturate((1 - w) * 4));
                al = lerp(al, renk * d.rgb, t);
                nt = lerp(nt, n, t);
                yuk = lerp(yuk, d.a, t);
            }

            half4 frag(G i) : SV_Target
            {
                float3 ws = i.ws;
                float2 uv = DunyaUV(ws.xz);
                half2 ek;
                half3 N0 = TemelN(uv, ek);
                half ao = ek.x, eg = ek.y;
                half4 bi = SAMPLE_TEXTURE2D(_DSD_BiyomDoku, sampler_LinearClamp, uv), me = SAMPLE_TEXTURE2D(_Mes, sampler_LinearClamp, uv);
                half4 g1 = Gur(ws.xz * .0093), g2 = Gur(ws.xz * .041 + .37), g3 = Gur(ws.xz * .21 + .11);
                float yolD = me.r * 8, neh = me.g * 16, kiyi = me.b * 64 - 32;
                half yer = me.a;
                half egim = 1 - N0.y;
                half kuz = bi.g, boz = bi.r, orm = bi.b;
                float2 pc = ws.xz / 6.2, pd = mul(float2x2(.7934, .6087, -.6087, .7934), ws.xz) / 9.7;
                float4 gc = float4(ddx(pc), ddy(pc)), gd = float4(ddx(pd), ddy(pd));
                half kr = smoothstep(.35, .65, g2.r) * .55 + .12;
                half3 n;
                half4 d;
                half3 nt;
                half yuk;

                // cim <-> bozkir
                half3 cim = lerp(_Cim1.rgb, _Cim2.rgb, smoothstep(.15, .85, g1.r * .6 + g2.g * .4));
                cim = lerp(cim, _Cim3.rgb, smoothstep(.55, .98, g1.g * .55 + g2.r * .45) * .75);
                cim *= .92 + .16 * g3.a;
                half yay = smoothstep(7.5, 17, ws.y + (g2.g - .5) * 5) * (1 - boz * .5);
                cim = lerp(cim, half3(.150, .165, .085) * (.8 + .5 * g2.r), yay * .80);
                half3 bz = lerp(_Boz1.rgb, _Boz2.rgb, smoothstep(.2, .8, g1.g * .5 + g2.g * .5));
                bz = lerp(bz, _Boz3.rgb, smoothstep(.62, .95, g1.r * .7 + g2.r * .3) * .7);
                bz *= .90 + .18 * g3.a;
                half cor = smoothstep(.70, .90, g1.b * .35 + g2.g * .40 + g1.g * .32) * (1 - kuz);
                half kb = smoothstep(.30, .70, boz + (g2.r - .5) * .5 + (g3.g - .5) * .2);
                d = Kat(0, pc, gc, pd, gd, kr, n);
                half yum = lerp(.72, .45, _DSD_Gece.z);
                half3 al = cim * lerp(half3(1, 1, 1), d.rgb, yum);
                nt = n;
                yuk = d.a;
                if (kb > .004)
                {
                    d = Kat(1, pc * .8, gc * .8, pd * .8, gd * .8, kr, n);
                    d.rgb = lerp(half3(1, 1, 1), d.rgb, yum);
                    Ekle(al, nt, yuk, bz, d, n, kb);
                    if (cor * kb > .01)
                    {
                        d = Kat(5, pc * 1.3, gc * 1.3, pd * 1.3, gd * 1.3, kr, n);
                        Ekle(al, nt, yuk, lerp(_Toprak.rgb, _Boz1.rgb, .45), d, n, cor * kb * .75);
                    }
                }
                // orman tabani
                half wo = smoothstep(.12, .60, orm + (g2.g - .5) * .35);
                if (wo > .004)
                {
                    d = Kat(6, pc * 2.1, gc * 2.1, pd * 1.9, gd * 1.9, kr, n);
                    d.rgb = lerp(half3(1, 1, 1), d.rgb, .75);
                    Ekle(al, nt, yuk, lerp(_Orman.rgb * .82, cim * .55, .20 + .55 * smoothstep(.3, .8, g2.r)), d, n, wo * .92);
                }
                // tarlalar
                int2 tp = int2(uv * _Tar_TexelSize.zw);
                half4 tn = LOAD_TEXTURE2D(_Tar, tp);
                half te = SAMPLE_TEXTURE2D(_Tar, sampler_LinearClamp, uv).b;
                half wt = smoothstep(.10, .34, te + (g3.g - .5) * .14) * step(.02, tn.r);
                if (wt > .004)
                {
                    float a = tn.g * PI, sa, ca;
                    sincos(a, sa, ca);
                    float2 q = float2(ca * ws.x + sa * ws.z, -sa * ws.x + ca * ws.z) / 5.2;
                    float4 gq = float4(ddx(ws.xz), ddy(ws.xz)) / 5.2;
                    gq = float4(ca * gq.x + sa * gq.y, -sa * gq.x + ca * gq.y, ca * gq.z + sa * gq.w, -sa * gq.z + ca * gq.w);
                    int t = (int)(tn.r * 8 + .5);
                    half3 r = t == 1 ? _Bugday.rgb : t == 2 ? _Sebze.rgb : t == 3 ? _Toprak.rgb : t == 4 ? _Bugday.rgb * half3(.86, .82, .72) : lerp(_Cim2.rgb, _Sebze.rgb, .4);
                    d = SAMPLE_TEXTURE2D_ARRAY_GRAD(_A, sampler_A, q, 7, gq.xy, gq.zw);
                    half4 m = SAMPLE_TEXTURE2D_ARRAY_GRAD(_N, sampler_A, q, 7, gq.xy, gq.zw);
                    half2 k = m.xy * 2 - 1;
                    n = half3(ca * k.x - sa * k.y, sa * k.x + ca * k.y, m.z);
                    d.rgb /= _DSD_Ort[7].rgb;
                    half sir = lerp(1, d.g, t == 3 ? 1 : .62);
                    Ekle(al, nt, yuk, lerp(r, r * (.80 + .4 * g2.g), .6), half4(sir.xxx * lerp(half3(1, 1, 1), d.rgb / max(d.g, .01), .5), d.a), n, wt);
                    al *= lerp(1, .74, wt * (1 - smoothstep(.34, .60, te)));   // tarla kenari koyu
                }
                // nehir kiyisi ve kumsal
                half wk = (1 - smoothstep(1.5, 5.5, kiyi + (g2.r - .5) * 5 + (g3.g - .5) * 1.6)) * (1 - smoothstep(.9, 2.1, ws.y + (g2.g - .5) * .9));
                half wn = (1 - smoothstep(.2, 2.2, neh + (g3.r - .5) * 1.5)) * smoothstep(-2, 6, kiyi);
                wk = max(wk, wn * .85);
                if (wk > .004)
                {
                    d = Kat(4, pc * 1.2, gc * 1.2, pd * 1.2, gd * 1.2, kr, n);
                    half3 kr_ = lerp(_Kum.rgb, _Kum.rgb * half3(.70, .72, .74), saturate(wn + kuz * .5));
                    half isl = 1 - .42 * (1 - smoothstep(-.1, .55, min(ws.y, 9))) - .30 * (1 - smoothstep(-.6, .7, neh));
                    Ekle(al, nt, yuk, kr_ * isl, d, n, wk);
                }
                // kaya: egim, yukseklik; dik yuzde uc eksenli
                half wr = smoothstep(.20, .40, egim + (g2.r - .5) * .16 + (g3.g - .5) * .08 + (eg - .5) * .28 + smoothstep(17, 34, ws.y) * .10);
                wr *= smoothstep(.7, 2.0, ws.y);
                if (wr > .004)
                {
                    float2 px = ws.zy / 11.0, pz = ws.xy / 11.0;
                    float2 py = ws.xz / 11.0;
                    half3 w = pow(abs(N0), 5);
                    w /= w.x + w.y + w.z;
                    half4 c = 0;
                    half3 m = 0;
                    float3 dx = ddx(ws) / 11.0, dy = ddy(ws) / 11.0;
                    if (w.x > .02)
                    {
                        half4 a = SAMPLE_TEXTURE2D_ARRAY_GRAD(_A, sampler_A, px, 3, dx.zy, dy.zy), b = SAMPLE_TEXTURE2D_ARRAY_GRAD(_N, sampler_A, px, 3, dx.zy, dy.zy);
                        c += a * w.x;
                        m += half3(0, b.x * 2 - 1, b.z) * w.x;
                    }
                    if (w.y > .02)
                    {
                        half4 a = SAMPLE_TEXTURE2D_ARRAY_GRAD(_A, sampler_A, py, 3, dx.xz, dy.xz), b = SAMPLE_TEXTURE2D_ARRAY_GRAD(_N, sampler_A, py, 3, dx.xz, dy.xz);
                        c += a * w.y;
                        m += half3(b.xy * 2 - 1, b.z) * w.y;
                    }
                    if (w.z > .02)
                    {
                        half4 a = SAMPLE_TEXTURE2D_ARRAY_GRAD(_A, sampler_A, pz, 3, dx.xy, dy.xy), b = SAMPLE_TEXTURE2D_ARRAY_GRAD(_N, sampler_A, pz, 3, dx.xy, dy.xy);
                        c += a * w.z;
                        m += half3(b.x * 2 - 1, 0, b.z) * w.z;
                    }
                    c.rgb /= _DSD_Ort[3].rgb;
                    half tab = Gur(float2(ws.y * .13 + g2.r * .22, g1.g * .4)).g;
                    half3 r = lerp(_Kaya1.rgb, _Kaya2.rgb, saturate(boz * .8 + (tab - .5) * .9 + .12)) * (.80 + .36 * tab);
                    r = lerp(r, cim * .55, smoothstep(.6, .95, g2.g) * .30 * (1 - boz) * (1 - kuz));
                    r *= .84 + .34 * smoothstep(.35, .72, eg);
                    Ekle(al, nt, yuk, r, c, m * half3(1.5, 1.5, 1), wr);
                }
                // yerlesim zemini + yol
                half wy = smoothstep(.10, .55, yer + (g3.g - .5) * .30 + (g2.r - .5) * .14);
                float yd = yolD + (g3.r - .5) * .55 + (g2.g - .5) * .45;
                half yolW = 1 - smoothstep(.78, 1.22, yd), yolKen = (1 - smoothstep(1.0, 2.1, yd)) * (1 - yolW);
                half kopr = smoothstep(-.2, .9, neh);
                yolW *= kopr;
                yolKen *= kopr;
                half ys = max(wy * .94, yolW * .96);
                al = lerp(al, al * half3(.90, .82, .70), yolKen * .75);
                if (ys > .004)
                {
                    d = Kat(5, pc * 1.5, gc * 1.5, pd * 1.5, gd * 1.5, kr, n);
                    half3 r = lerp(_Yol.rgb, _Tas.rgb, wy * (1 - yolW * .6));
                    r = lerp(r, r * half3(.66, .68, .74), kuz * .8);
                    half tek = smoothstep(.16, .0, abs(abs(yolD) - .42)) * yolW * (1 - wy);
                    r *= 1 - .22 * tek;
                    r *= .9 + .2 * g2.r;
                    Ekle(al, nt, yuk, r, d, n, ys);
                    nt.xy *= 1 + tek * .3;
                }

                // kar: iklim + dag tepeleri + hava/tema
                half dag = smoothstep(21, 33, ws.y + (g2.r - .5) * 12 + (eg - .5) * -6) * .96;
                half taban = saturate(max(kuz * (.78 + .20 * smoothstep(.15, .75, g1.r * .6 + g2.g * .4)), dag));
                half dir = yolW * .56 + yolKen * .22 + wy * .30 + wk * .22 + wt * .22 * (1 - te * .6);
                // tema kari iklimleri ortmesin: kuzey disinda yer yer cim ve bozkir gorunur
                dir += max(0, _DS_Kar - taban) * lerp(lerp(.20, .40, boz), 0, kuz) + _DS_Kar * wo * .10 * (1 - kuz);
                half3 Nk = N0;
                half kk = DKar(ws, half3(0, saturate(Nk.y * 1.04), 0), taban, dir, yuk);
                kk *= 1 - wr * smoothstep(.34, .60, egim + (g3.g - .5) * .16);
                if (kk > .004)
                {
                    d = Kat(2, pc * .8, gc * .8, pd * .7, gd * .7, .4, n);
                    half3 r = KAR_RENK * lerp(half3(1.04, 1.03, 1.0), half3(.80, .88, 1.0), smoothstep(.2, .9, g1.g * .6 + g2.r * .4));
                    r *= lerp(half3(1, 1, 1), lerp(half3(1.0, 1.0, .95), half3(1.08, .99, .83), boz), (1 - kuz) * (1 - dag) * .8);
                    r = lerp(r, r * half3(.93, .93, .90), saturate(yolW + wy * .5) * .5);
                    al = lerp(al, r * lerp(half3(1, 1, 1), d.rgb, .55), kk);
                    nt = lerp(nt, half3(n.xy * .9, n.z), kk * .85);
                }

                half isl = _DSD_Gece.w * (1 - kk);
                al *= 1 - .30 * isl;
                half pur = lerp(.10, .16, kk);
                pur = lerp(pur, .72, isl * saturate(.35 + yolW * .5 + (1 - yuk) * .4));
                half3 N = normalize(N0 + half3(nt.x, 0, nt.y) * lerp(.62, .34, _DSD_Gece.z));
                half o = lerp(1, ao, .85) * lerp(1, nt.z, .55);

                // sahiplik siniri: rgb renk, a: sinira uzaklik (0-1 = 0-16 birim)
                half3 par = 0; if (_DSD_SinirAyar.x > .001 && kiyi > .6)
                {
                    half4 s = SAMPLE_TEXTURE2D(_DSD_SinirDoku, sampler_LinearClamp, float2(ws.x * .001, ws.z / 760.0));
                    float u = s.a * 16;
                    half gen = _DSD_SinirAyar.y;
                    half ciz = smoothstep(gen * .30, gen * .55, u) * (1 - smoothstep(gen * 1.2, gen * 1.55, u)), ic = pow(1 - smoothstep(gen * .5, gen * 7.0, u), 1.6) * .26;
                    half3 r = s.rgb * s.rgb;
                    half w = saturate(ciz * .85 + ic) * _DSD_SinirAyar.x * (1 - .5 * yolW) * (1 - .80 * smoothstep(9, 22, ws.y)) * smoothstep(-.4, .8, neh);
                    half l = dot(al, half3(.3, .6, .1));
                    al = lerp(al, r * (.30 + 1.05 * saturate(l * 2.2)), w);
                    par = r * (ciz * .16 + ic * .05) * _DSD_SinirAyar.x * _DSD_SinirAyar.z;
                }
                half3 c = DKarKis(DIsik(i.cs, ws, N, al, pur, o, 0), kk);
                c += al * half3(1.0, .50, .17) * (bi.a * bi.a * _DSD_Gece.x * (1.0 + 1.5 * g2.g) * _DSD_Gece.y) + par;   // gece yerlesim isigi
                return DSon(c, ws);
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
                float3 ws = Yer(v);
                return DGolge(ws, float3(0, 1, 0));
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
            half4 fn(G i) : SV_Target
            {
                half2 e;
                return half4(PackNormalWSToTexture(TemelN(DunyaUV(i.ws.xz), e)), 0);
            }
            ENDHLSL
        }
    }
}
