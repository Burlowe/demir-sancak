#ifndef DS_ARAZI
#define DS_ARAZI
#include "Ortak.hlsl"
// Arazi yuzeyi: 12 katmanli doku dizisi, yukseklige gore karisim, uzak olcek, dik yamacta yandan kaplama, kar, islaklik, su birikintisi, iz.
#define KATMAN 12
#define K_CIMEN 0
#define K_KURU 1
#define K_KAYA 4
#define K_CAMUR 6
#define K_KAR 8
#define K_BOZKIR 9

TEXTURE2D_ARRAY(_KatmanA); SAMPLER(sampler_KatmanA); TEXTURE2D_ARRAY(_KatmanN);
TEXTURE2D(_Kontrol0); TEXTURE2D(_Kontrol1); TEXTURE2D(_Kontrol2);
TEXTURE2D(_UfukNormal);     // uzak arazi: rg normal xz, b oyukluk, a sirt
TEXTURE2D(_Renk);           // rgb cimen rengi (dogrusal), a cim yogunlugu
CBUFFER_START(UnityPerMaterial)
float4 _Kutu;               // xy arazi kosesi, z 1/boy
half4 _KayaTon; half4 _ToprakTon; half4 _UzakTon;
float _CimUzak, _KarCizgi, _Orman;
CBUFFER_END

static const float OLCEK[KATMAN] = { 1 / 3.0, 1 / 3.2, 1 / 3.4, 1 / 3.6, 1 / 9.0, 1 / 3.6, 1 / 4.2, 1 / 2.7, 1 / 5.0, 1 / 4.4, 1 / 3.6, 1 / 4.0 };

// ikinci buyuk olcegin payi: desenli zeminlerde (parke, saban izi) ikinci desen gorunmesin
static const float IKINCI[KATMAN] = { 1, 1, .8, .9, .7, .9, .8, .12, 1, .7, .5, .0 };
struct Katki { half3 al; float3 n; half pur, ao, yuk; };

Katki KatmanOku(int id, float3 ws, float3 N, float3 dx, float3 dy, float uz)
{
    float s = OLCEK[id]; float2 uv = ws.xz * s, ux = dx.xz * s, uy = dy.xz * s; float2x2 yan = float2x2(1, 0, 0, 1); bool dik = (id == K_KAYA || id == 10) && N.y < .80; float3 T = float3(1, 0, 0), B = float3(0, 0, 1);
    if (dik) { bool x = abs(N.x) > abs(N.z); uv = (x ? ws.zy : ws.xy) * s; ux = (x ? dx.zy : dx.xy) * s; uy = (x ? dy.zy : dy.xy) * s; T = x ? float3(0, 0, 1) : float3(1, 0, 0); B = float3(0, 1, 0); }
    half4 a = SAMPLE_TEXTURE2D_ARRAY_GRAD(_KatmanA, sampler_KatmanA, uv, id, ux, uy), m = SAMPLE_TEXTURE2D_ARRAY_GRAD(_KatmanN, sampler_KatmanA, uv, id, ux, uy);
    // ikinci, buyuk olcek: doku tekrarini kirar, uzakta ayrinti birakir
    float2 u2 = float2(uv.x * .81 + uv.y * .59, uv.y * .81 - uv.x * .59) * .19; half3 b = SAMPLE_TEXTURE2D_ARRAY_GRAD(_KatmanA, sampler_KatmanA, u2, id, ux * .19, uy * .19).rgb, o = SAMPLE_TEXTURE2D_ARRAY_LOD(_KatmanA, sampler_KatmanA, u2, id, 9).rgb;
    half3 oran = b / max(o, .02); Katki k; k.al = a.rgb * lerp(half3(1, 1, 1), oran, saturate(.35 + uz * .012) * IKINCI[id]);
    float2 n = (m.xy * 2 - 1); k.n = T * n.x + B * n.y; k.pur = m.b; k.ao = m.a; k.yuk = a.a; return k;
}

/// Agirliklarin en buyuk ucunu secer, 4.yu cikararak gecisi surekli tutar.
void EnBuyuk3(float w[KATMAN], out int3 id, out float3 g)
{
    id = 0; float4 v = 0;
    [unroll] for (int i = 0; i < KATMAN; i++)
    {
        float x = w[i];
        if (x > v.x) { v = float4(x, v.xyz); id = int3(i, id.xy); }
        else if (x > v.y) { v = float4(v.x, x, v.yz); id = int3(id.x, i, id.y); }
        else if (x > v.z) { v = float4(v.xy, x, v.z); id.z = i; }
        else if (x > v.w) v.w = x;
    }
    g = max(v.xyz - v.w, 0); g /= g.x + g.y + g.z + 1e-4;
}

void AraziYuzey(float3 ws, float3 N, float w[KATMAN], half3 cimRenk, half cimYog, out half3 al, inout float3 Nd, out half pur, out half ao)
{
    float uz = distance(ws, _WorldSpaceCameraPos); float3 dx = ddx(ws), dy = ddy(ws); int3 id; float3 g; EnBuyuk3(w, id, g);
    Katki k[3]; float3 h; [unroll] for (int i = 0; i < 3; i++) { k[i] = (Katki)0; if (g[i] > .004) k[i] = KatmanOku(id[i], ws, N, dx, dy, uz); h[i] = g[i] > .004 ? g[i] * 1.6 + k[i].yuk * .55 : -1; }
    float en = max(h.x, max(h.y, h.z)) - .22; float3 b = max(h - en, 0) * step(.004, g); b /= b.x + b.y + b.z;
    half4 n = DSGurultu(ws.xz * .0061), n2 = DSGurultu(ws.xz * .047 + .37); al = 0; float3 dn = 0; pur = 0; ao = 0; half yuk = 0; half ot = 0;
    [unroll] for (int j = 0; j < 3; j++)
    {
        half3 c = k[j].al; int q = id[j];
        if (q == K_CIMEN || q == K_KURU) { half par = dot(c, half3(.3, .6, .1)); half ort = q == K_CIMEN ? .0623 : .1308; c = lerp(c, cimRenk * (par / ort), .88); ot += b[j]; }
        else if (q == K_KAR) c *= .70 * lerp(half3(.80, .86, .95), half3(1, 1, 1), n2.r); else if (q == 2) c = lerp(dot(c, half3(.3, .55, .15)).xxx, c, .70) * half3(.96, .97, .92); else if (q == K_KAYA || q == 10) c *= _KayaTon.rgb; else if (q == 3 || q == 5 || q == 11) c *= _ToprakTon.rgb;
        al += c * b[j]; dn += k[j].n * b[j]; pur += k[j].pur * b[j]; ao += k[j].ao * b[j]; yuk += k[j].yuk * b[j];
    }
    al *= lerp(.74, 1.26, n.r * .5 + n2.r * .5) ;
    // cim halkasinin otesinde otlarin dokusu: seyrek golgeli tutamlar
    if (ot > .02) { half ut = saturate((uz - _CimUzak * .45) / (_CimUzak * .5)) * ot * cimYog; half tk = DSGurultu(ws.xz * .21).g * .55 + DSGurultu(ws.xz * .07).a * .45; al *= lerp(1, .52 + .92 * tk, ut); dn.xz += (float2(DSGurultu(ws.xz * .13).g, DSGurultu(ws.xz * .13 + .5).g) - .5) * ut * .8; al *= lerp(1, .80, (1 - ut) * ot * cimYog * .8); }
    Nd = normalize(N + dn * lerp(1, .55, saturate(uz / 160)));
    // iz: ezilen yer hafif koyulasir / camurlasir
    float2 iz = DSEzme(ws.xz); half met = 0;
    al = lerp(al, al * half3(.72, .66, .58), iz.x * .55 * (1 - _DS_Kar));
    // islaklik ve su birikintileri
    if (_DS_Islak > .001)
    {
        half duz = saturate((N.y - .965) * 40), cukur = smoothstep(.50, .66, n2.r * .62 + n2.b * .30 + (1 - yuk) * .20 + iz.x * .12) * duz * _DS_Islak * (1 - ot * .75);
        DSIslat(al, pur, N, 1 - ot * .5); pur = lerp(pur, min(pur, .40), ot); al = lerp(al, al * .55, cukur); pur = lerp(pur, .94, cukur); float3 su = float3(0, 1, 0);
        if (_DS_Yagmur > .01 && uz < 45)
        {
            float2 r = 0; [unroll] for (int e = 0; e < 2; e++) { float2 p = ws.xz * (e ? 2.7 : 1.9) + e * 7.3, c = floor(p), f = frac(p) - .5; float z = DSZar(c + e), t = frac(_Time.y * 1.4 + z); float2 mr = (float2(DSZar(c + 3.1), DSZar(c + 8.7)) - .5) * .5; float2 d = f - mr; float L = length(d); r += d / (L + .001) * sin((L - t * .42) * 60) * smoothstep(.09, 0, abs(L - t * .42)) * (1 - t); }
            su = normalize(float3(r.x * .5 * _DS_Yagmur, 1, r.y * .5 * _DS_Yagmur));
        }
        Nd = normalize(lerp(Nd, su, cukur)); ao = lerp(ao, 1, cukur);
    }
    // kar: patikalar ve taze izler kismen acik kalir
    half yol = saturate(w[5] + w[7] * .6 + w[6] * .7 + w[3] * .7 + w[1] * .22 + w[10] * .4); half k0 = DSKarOran(ws, N, (yuk - .5) * .9 - yol * (3.3 - _DS_Kar * 1.2) - iz.x * 2.0);
    if (k0 > .001)
    {
        half4 a = SAMPLE_TEXTURE2D_ARRAY_GRAD(_KatmanA, sampler_KatmanA, ws.xz * .2, K_KAR, dx.xz * .2, dy.xz * .2), m = SAMPLE_TEXTURE2D_ARRAY_GRAD(_KatmanN, sampler_KatmanA, ws.xz * .2, K_KAR, dx.xz * .2, dy.xz * .2);
        float2 k1 = DSGurultu(ws.xz * .021).rg, k2 = DSGurultu(ws.xz * .021 + float2(.004, 0)).rg, k3 = DSGurultu(ws.xz * .021 + float2(0, .004)).rg; float2 ruz = float2(k1.x - k2.x, k1.x - k3.x) * 24; half3 kar = a.rgb * .70 * lerp(.60, 1.04, saturate(n2.r * .55 + k1.y * .25 + k1.x * .25)) * lerp(half3(1, 1, 1), half3(.80, .84, .90), iz.x * .6); al = lerp(al, kar, k0); Nd = normalize(lerp(Nd, normalize(N + float3(m.x * 2 - 1, 0, m.y * 2 - 1) * .9 + float3(ruz.x, 0, ruz.y)), k0));
        half pul = step(.988, DSZar(floor(ws.xz * 110))) * saturate(1 - uz / 16); pur = lerp(pur, .24 + .55 * pul, k0); ao = lerp(ao, 1, k0 * .7);
    }
}
#endif
