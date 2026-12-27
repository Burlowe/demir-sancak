#ifndef DS_YILBASI
#define DS_YILBASI
#include "Ortak.hlsl"
// Yilbasi golgelendiricilerinin ortak parcalari. Ortak.hlsl'den yalniz DSIsik, DSGolge, RuzgarSapma (ve varsa DSSis) kullanilir.
float _DS_YbGece;           // 0 gunduz, 1 gece: isikli parcalarin gucu (YilbasiSahne yazar)

float3 YbSis(float3 c, float3 ws, float4 cs)
{
#ifdef DS_ISIK_PRAGMA
    return BlendDistanceFog(c, cs);
#else
    return DSSis(c, ws, cs);
#endif
}
float YbZar(float3 p) { p = frac(p * float3(.1031, .1030, .0973)); p += dot(p, p.yxz + 33.33); return frac((p.x + p.y) * p.z); }
/// mum/fener titremesi (~.72-1.08); faz: isik basina rastgele
half YbTitre(float faz)
{
    float t = _Time.y * 1.7 + faz * 57.3;
    half a = sin(t * 3.1) * .5 + sin(t * 7.3 + 1.7) * .3 + sin(t * 13.7 + faz * 9) * .2;
    half dus = smoothstep(.82, 1, sin(t * .61) * .5 + .5) * (sin(t * 21) * .5 + .5);
    return .90 + a * .10 - dus * .16;
}
float3 YbSalla(float3 kok, float sal) { return sal <= 0 ? 0 : RuzgarSapma(kok, sal, 0, 0); }

/// tek ornekli ucuz golge (dagilan isik ve dallar icin; asil golge DSIsik'te)
half YbGolge(float3 ws)
{
#if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
    float4 k = TransformWorldToShadowCoord(ws, false);
    half g = SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, k.xyz);
    g = BEYOND_SHADOW_FAR(k) ? 1 : lerp(1, g, GetMainLightShadowParams().x);
    return lerp(g, 1, GetMainLightShadowFade(ws));
#else
    return 1;
#endif
}
/// Kar: yumusak golge gecisi, soguk golge, yakin parilti. al: ton (beyaz=1), k: kar orani
void YbKar(inout half3 al, inout half pur, float3 ws, float3 N, half k, half doku)
{
    half3 kar = lerp(half3(.52, .60, .73), half3(.80, .835, .885), saturate(doku * 3.4 - 2.3));
    al = lerp(al, kar, k);
    float d = distance(ws, _WorldSpaceCameraPos);
    float3 h = floor(ws * 210);
    half pul = step(.988, YbZar(h)) * saturate(1 - d / 11);
    pur = lerp(pur, .24 + .62 * pul, k);
}
/// karin icinde dagilan isik (sarma + geriden gecen)
half3 YbKarIsik(float3 ws, float3 N, half3 al, half k, half golge)
{
    if (k <= .001) return 0;
    Light L = GetMainLight();
    half nl = dot(N, L.direction), sar = saturate((nl + .45) / 1.45);
    half3 r = (sar * sar - saturate(nl)) * half3(.72, .86, 1.08);
    r = max(r, 0) + saturate(-nl) * .06;
    return al * L.color * r * lerp(.35, 1, golge) * k * .55;
}
/// Dal kartlari icin yalin aydinlatma: sarilmis gunes, gok isigi, kume isiklari; yansima ve cok ornekli golge yok
half4 YbDalIsik(float4 cs, float3 ws, float3 N, half3 al, half ao, half golge, half kar, half3 e)
{
    Light L = GetMainLight();
    half nl = dot(N, L.direction), sar = lerp(saturate(nl * .80 + .20), saturate(nl * .65 + .35), kar);
    float3 r = al * (SampleSH(N) * ao + L.color * golge * sar * lerp(.6, 1, ao));
#if defined(_ADDITIONAL_LIGHTS)
    InputData inputData = (InputData)0; inputData.positionWS = ws; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(cs);
    uint pixelLightCount = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(pixelLightCount)
        Light i = GetAdditionalLight(lightIndex, ws);
        r += al * i.color * i.distanceAttenuation * saturate(dot(N, i.direction) * .6 + .4) * ao;
    LIGHT_LOOP_END
#endif
    return half4(GetPreExposureMultiplier() * YbSis(r + e, ws, cs), 1);
}
#endif
