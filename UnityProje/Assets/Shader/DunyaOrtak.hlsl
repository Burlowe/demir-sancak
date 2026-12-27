// Sefer haritasi golgelendiricilerinin ortak parcasi: arazi dokulari, isik, bulut golgesi, sis, harita kenari, kar.
// Genel degiskenler _DSD_ on ekiyle DunyaIsik / DunyaArazi tarafindan yazilir. _DS_Kar butun oyunda ortaktir.
#ifndef DS_DUNYA_ORTAK
#define DS_DUNYA_ORTAK
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"

float3 _LightDirection;
float3 _LightPosition;
float4 _DS_Ruzgar;   // xy yon, z guc, w zaman carpani
float _DS_Kar;   // 0-1 kar ortusu (tema ya da kar yagisi)

float4 _DSD_Alan;   // xy: dokularin sol alt kosesi, zw: 1/boyut
float4 _DSD_SisRenk;   // rgb uzak pus, a: yogunluk
float4 _DSD_SisAyar;   // x: baslangic uzakligi, y: hava sisi 0-1, z: gunes parlamasi, w: yer sisi yuksekligi
float4 _DSD_KenarRenk;   // rgb harita disi bulut denizi
float4 _DSD_Bulut;   // xy kayma, z golge gucu, w olcek
float4 _DSD_Gece;   // x: pencere/atesler 0-1, y: titresim, z: kamera uzakligi 0-1 (yakin-genel), w: islaklik
float4 _DSD_Oyuncu;                       // xy oyuncunun yeri, z agaclarin alcaldigi yaricap (0: kapali)
float4 _DSD_Odak;   // xy bakilan nokta, z kamera uzakligi

TEXTURE2D(_DSD_YukDoku);   // R16: (yukseklik + 10) / 100
TEXTURE2D(_DSD_BiyomDoku);   // r bozkir, g kar, b orman, a yerlesim isigi
TEXTURE2D(_DSD_GurDoku);   // dort farkli olcekte esitlenmis gurultu
TEXTURE2D(_DSD_BulutDoku);

float2 DunyaUV(float2 xz) { return (xz - _DSD_Alan.xy) * _DSD_Alan.zw; }
float DunyaYuk(float2 xz) { return SAMPLE_TEXTURE2D_LOD(_DSD_YukDoku, sampler_LinearClamp, DunyaUV(xz), 0).r * 100 - 10; }
half4 Gur(float2 p) { return SAMPLE_TEXTURE2D(_DSD_GurDoku, sampler_LinearRepeat, p); }
half4 GurL(float2 p) { return SAMPLE_TEXTURE2D_LOD(_DSD_GurDoku, sampler_LinearRepeat, p, 0); }

float DHash(float2 p)
{
    p = frac(p * float2(.1031, .1030));
    p += dot(p, p.yx + 33.33);
    return frac((p.x + p.y) * p.x * 7.13);
}

half DBulutGolge(float3 ws)
{
    float2 p = (ws.xz + ws.y * _MainLightPosition.xz * -1.2) * _DSD_Bulut.w + _DSD_Bulut.xy;
    half b = SAMPLE_TEXTURE2D(_DSD_BulutDoku, sampler_LinearRepeat, p).b;
    return 1 - _DSD_Bulut.z * smoothstep(.50, .86, b);
}

// harita disinda kalan her sey yumusak bir bulut denizine karisir
half DKenar(float2 xz)
{
    float2 d = max(-xz, xz - float2(1000, 760));
    float e = max(d.x, d.y);
    // kose yuvarlat
    float2 k = max(d + 60, 0);
    e = max(e, length(k) - 60);
    half g = GurL(xz * .0052 + _DSD_Bulut.xy * .35).r;
    half g2 = GurL(xz * .019 - _DSD_Bulut.xy * .6).g;
    return smoothstep(-6, 34, e + (g - .5) * 46 + (g2 - .5) * 16);
}
half3 DKenarRenk(float2 xz)
{
    half4 b = SAMPLE_TEXTURE2D_LOD(_DSD_BulutDoku, sampler_LinearRepeat, xz * .0031 + _DSD_Bulut.xy * .3, 1);
    half4 c = SAMPLE_TEXTURE2D_LOD(_DSD_BulutDoku, sampler_LinearRepeat, xz * .0085 - _DSD_Bulut.xy * .45, 1);
    half h = b.a * .65 + c.a * .35;
    half s = b.g * .6 + c.g * .4;
    return _DSD_KenarRenk.rgb * (.80 + .20 * h + (s - .5) * .22);
}
// uzak pus + hava sisi + harita kenari
half3 DSis(half3 c, float3 ws)
{
    float3 v = ws - _WorldSpaceCameraPos;
    float u = length(v);
    half3 r = _DSD_SisRenk.rgb;
    half g = saturate(dot(v / max(u, .01), _MainLightPosition.xyz));
    r += _MainLightColor.rgb * pow(g, 6) * _DSD_SisAyar.z;
    half f = 1 - exp(-max(0, u - _DSD_SisAyar.x) * _DSD_SisRenk.a);
    if (_DSD_SisAyar.y > .001)
    {
        half n = GurL(ws.xz * .0072 + _DSD_Bulut.xy * .9).r * .6 + GurL(ws.xz * .021 - _DSD_Bulut.xy).g * .4;
        half al = exp(-max(0, ws.y - 1) / _DSD_SisAyar.w);
        f = max(f, _DSD_SisAyar.y * saturate(al * (.25 + 1.1 * n) + .16));
    }
    c = lerp(c, r, saturate(f));
    half k = DKenar(ws.xz);
    if (k > .001) c = lerp(c, DKenarRenk(ws.xz), k);
    return c;
}

// yukari bakan yuzeyde biriken kar. taban: iklimden gelen kar, direnc: yol gibi yerlerde azalma
half DKar(float3 ws, half3 N, half taban, half direnc, half ince)
{
    half k = saturate(max(taban, _DS_Kar) - direnc);
    // mip'li ornekleme: uzakta desen tekrar etmez, ortalamaya yumusar
    half g = Gur(ws.xz * .043).g * .42 + Gur(ws.xz * .19).a * .36 + ince * .22;
    // genel gorunumde kucuk desen izgara gibi tekrar eder: yerine iri, dondurulmus gurultu ve yumusak kenar
    half uz = saturate(_DSD_Gece.z * 2.2 - .95);
    float2 q = float2(ws.x * .83 + ws.z * .56, ws.z * .83 - ws.x * .56);
    g = lerp(g, Gur(ws.xz * .0091 + .3).r * .40 + Gur(q * .0217).g * .34 + Gur(q.yx * .0571 + .7).r * .26, uz);
    if (k < .004) return 0;
    half y = smoothstep(.22, .72, N.y + (g - .5) * .25);
    return smoothstep(-.14 * uz, .22 + .20 * uz, g - (1 - k * 1.22)) * y;
}
static const half3 KAR_RENK = half3(.54, .59, .68);
// gunesli karda parlakligi bastirir: beyaz patlamasin, dalgalar okunsun
half3 DKarKis(half3 c, half kar)
{
    half l = max(c.r, max(c.g, c.b));
    return c * lerp(1, 1 / (1 + max(0, l - .48) * .72), kar);
}

half DOrtme(float4 cs) { return GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(cs), false).indirectAmbientOcclusion; }

// harita isigi: yumusak dolgu, bulut golgesi, basit parilti. gecir: yaprak/ot isik gecirgenligi
half3 DIsik(float4 cs, float3 ws, half3 N, half3 al, half pur, half ao, half gecir)
{
    Light L = GetMainLight(TransformWorldToShadowCoord(ws, false));
    half b = DBulutGolge(ws);
    half sh = L.shadowAttenuation * b;
    half so = DOrtme(cs);
    half nl = dot(N, L.direction);
    half d = saturate(nl);
    if (gecir > 0) d = lerp(d, saturate((nl + .5) / 1.5), gecir);
    half3 V = GetWorldSpaceNormalizeViewDir(ws);
    half o = ao * so;
    // yerden seken isik
    half3 amb = SampleSH(N) * o;
    amb += L.color * b * (.055 * o) * saturate(.6 - .4 * N.y);
    half3 c = al * (amb + L.color * (d * sh * lerp(1, so, .35)));
    if (gecir > 0) c += al * L.color * (sh * gecir * .30 * pow(saturate(dot(V, -L.direction)), 3));
    half3 H = normalize(L.direction + V);
    half p = exp2(1 + 9 * pur);
    half s = pow(saturate(dot(N, H)), p) * (p + 2) * .06 * pur;
    half fr = pow(1 - saturate(dot(N, V)), 4) * pur;
    c += L.color * (s * d * sh) + SampleSH(reflect(-V, N)) * (fr * o * .6);
    return c;
}
half4 DSon(half3 c, float3 ws) { return half4(DSis(c, ws) * GetPreExposureMultiplier(), 1); }

float4 DGolge(float3 ws, float3 N)
{
#if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 L = normalize(_LightPosition - ws);
#else
    float3 L = _LightDirection;
#endif
    return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, N, L)));
}
// gorus disindaki birlikler noktali bicimde erir
void DErit(float4 cs, half f)
{
    if (f < .995)
    {
        float n = frac(52.9829189 * frac(dot(cs.xy, float2(.06711056, .00583715))));
        clip(f - n - .001);
    }
}
#endif
