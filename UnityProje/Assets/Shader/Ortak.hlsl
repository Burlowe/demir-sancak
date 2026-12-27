#ifndef DS_ORTAK
#define DS_ORTAK
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Random.hlsl"

// ------------------------------------------------------------ genel degiskenler (Ortam.cs yazar)
float4 _DS_Ruzgar;          // xy yon, z guc, w zaman carpani
float _DS_Kar;              // 0-1 kar ortusu
float _DS_Islak;            // 0-1 islaklik
float _DS_Gece;             // 0-1 karanlik: pencereler ve fenerler yanar
float _DS_Yagmur;           // 0-1 yagmur siddeti (halkalar, sicramalar)
float4 _DS_Sis;             // x mesafe sisi yogunlugu (0: URP sisi), y yukseklik azalmasi, z taban kotu, w yer sisi yogunlugu
float4 _DS_UfukRenk;        // rgb ufuk/sis rengi, a azami sis
float4 _DS_UfukGunes;       // rgb gunes tarafindaki sis rengi, a yayilma ussu
float4 _DS_GunesYon;        // isigin geldigi yon
float4 _DS_BulutGolge;      // x guc, y olcek, zw kayma
float4 _DS_YerKutu;         // xy arazi kosesi (xz), z 1/boy, w 1: yukseklik dokusu var
float4 _DS_YerKot;          // x taban kotu, y yukseklik carpani
float4 _DS_EzmeKutu;        // xy kose, z 1/boy, w acik
float3 _LightDirection; float3 _LightPosition;
TEXTURE2D(_DS_Gurultu);     // R fbm, G ince fbm, B buyuk leke, A Worley
TEXTURE2D(_DS_YerYuk);      // arazi yuksekligi
TEXTURE2D(_DS_Ezme);        // R ezilme/iz, G taze iz

float4 DSGurultu(float2 uv) { return SAMPLE_TEXTURE2D(_DS_Gurultu, sampler_LinearRepeat, uv); }
float4 DSGurultuL(float2 uv, float mip) { return SAMPLE_TEXTURE2D_LOD(_DS_Gurultu, sampler_LinearRepeat, uv, mip); }
float DSZar(float2 p) { p = frac(p * float2(.1031, .1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 7.13); }

float DSYerKotu(float2 xz)
{
    float2 uv = (xz - _DS_YerKutu.xy) * _DS_YerKutu.z;
    return SAMPLE_TEXTURE2D_LOD(_DS_YerYuk, sampler_LinearClamp, uv, 0).r * _DS_YerKot.y + _DS_YerKot.x;
}
float2 DSEzme(float2 xz)
{
    if (_DS_EzmeKutu.w < .5) return 0;
    return SAMPLE_TEXTURE2D_LOD(_DS_Ezme, sampler_LinearClamp, (xz - _DS_EzmeKutu.xy) * _DS_EzmeKutu.z, 0).rg;
}

// ------------------------------------------------------------ ruzgar
/// ws: nesne konumu, salin: govde salinimi (m), titre: yaprak titremesi (m), rast: kose rastgeleligi
float3 RuzgarSapma(float3 ws, float salin, float titre, float rast)
{
    float t = _Time.y * 1.3 * _DS_Ruzgar.w; float2 d = _DS_Ruzgar.xy;
    float g = sin(t * .9 + dot(ws.xz, d) * .09) * .5 + .5; g = g * .7 + .3 * sin(t * 2.3 + ws.x * .31 + ws.z * .22);
    float3 o = 0; o.xz = d * (g * .9 + .25) * salin;
    o += float3(sin(t * 5.1 + rast * 40 + ws.x), sin(t * 4.3 + rast * 60 + ws.z) * .6, cos(t * 4.7 + rast * 50 + ws.y)) * titre;
    return o * _DS_Ruzgar.z;
}

// ------------------------------------------------------------ gok ufku ve sis
half3 DSUfuk(float3 V)
{
    float2 v = normalize(V.xz + 1e-5), l = normalize(_DS_GunesYon.xz + 1e-5);
    half g = saturate(dot(v, l) * .5 + .5);
    return lerp(_DS_UfukRenk.rgb, _DS_UfukGunes.rgb, pow(g, _DS_UfukGunes.a));
}
float3 DSSis(float3 c, float3 ws, float4 cs)
{
    if (_DS_Sis.x <= 0) return BlendDistanceFog(c, cs);
    float3 d = ws - _WorldSpaceCameraPos; float L = max(length(d), .01);
    float q = _DS_Sis.x * L; float od = q * q / (1 + q * 1.55);
    float dy = d.y * _DS_Sis.y;
    float f = abs(dy) > .01 ? (1 - exp(-dy)) / dy : 1 - dy * .5;
    od += _DS_Sis.w * exp(-_DS_Sis.y * max(_WorldSpaceCameraPos.y - _DS_Sis.z, -4)) * f * max(0, L - 10);
    half3 r = DSUfuk(d) * lerp(half3(.60, .74, .94), half3(1, 1, 1), saturate(od * .42 + _DS_Sis.w * 60));   // orta uzaklikta mavimsi hava
    return lerp(c, r, (1 - exp(-od)) * _DS_UfukRenk.a);
}
half DSBulutGolge(float3 ws)
{
    if (_DS_BulutGolge.x <= 0) return 1;
    float2 p = (ws.xz - _DS_GunesYon.xz / max(_DS_GunesYon.y, .15) * ws.y) * _DS_BulutGolge.y + _DS_BulutGolge.zw;
    half b = SAMPLE_TEXTURE2D_LOD(_DS_Gurultu, sampler_LinearRepeat, p, 2).r;
    return 1 - _DS_BulutGolge.x * smoothstep(.47, .60, b);
}

// ------------------------------------------------------------ kar ve islaklik
static const half3 KAR_RENK = half3(.58, .63, .71), KAR_GOLGE = half3(.42, .49, .61);
/// Yukari bakan yuzeyde kar orani. ek: ek yukseklik/oyuk bilgisi (-1..1)
half DSKarOranK(float3 ws, float3 N, half ek, float kar)
{
    if (kar <= .001) return 0;
    float n = DSGurultuL(ws.xz * .11, 0).r * .55 + DSGurultuL(ws.xz * .83 + ws.y * .37, 0).g * .45;
    float e = N.y + (n - .5) * .85 + ek * .30;
    float esik = lerp(1.25, .18, kar);
    return smoothstep(esik, esik + .20, e);
}
half DSKarOran(float3 ws, float3 N, half ek) { return DSKarOranK(ws, N, ek, _DS_Kar); }
void DSKarla(inout half3 al, inout float3 N, inout half pur, inout half metal, inout half ao, half k, float3 ws)
{
    if (k <= .001) return;
    float n = DSGurultu(ws.xz * .61).g;
    half3 kar = lerp(KAR_GOLGE, KAR_RENK, saturate(n * 1.2));
    float2 e = float2(n - DSGurultu(ws.xz * .61 + float2(.006, 0)).g, n - DSGurultu(ws.xz * .61 + float2(0, .006)).g);
    al = lerp(al, kar, k); N = normalize(lerp(N, normalize(float3(e.x * 1.2, 1, e.y * 1.2)), k * .72)); metal *= 1 - k; ao = lerp(ao, max(ao, .85), k);
    half pul = step(.985, DSZar(floor(ws.xz * 90) + floor(ws.y * 90))) * saturate(1 - distance(ws, _WorldSpaceCameraPos) / 14);
    pur = lerp(pur, .26 + .5 * pul, k);
}
void DSIslat(inout half3 al, inout half pur, float3 N, half gozenek)
{
    if (_DS_Islak <= .001) return;
    half w = _DS_Islak * saturate(.45 + .55 * N.y);
    al *= lerp(1, .58, w * gozenek); pur = lerp(pur, max(pur, .72), w * .85);
}

// ------------------------------------------------------------ aydinlatma
half4 DSIsik(float4 posCS, float3 posWS, float3 N, half3 albedo, half metal, half pur, half ao, half3 isima)
{
    InputData inputData = (InputData)0;
    inputData.positionWS = posWS; inputData.positionCS = posCS; inputData.normalWS = N; inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(posWS);
    inputData.shadowCoord = TransformWorldToShadowCoord(posWS, false); inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(posCS);
    inputData.shadowMask = half4(1, 1, 1, 1); inputData.bakedGI = SampleSH(N); inputData.preExposureMultiplier = GetPreExposureMultiplier();
    SurfaceData s = (SurfaceData)0; s.albedo = albedo; s.metallic = metal; s.smoothness = pur; s.occlusion = ao; s.alpha = 1; s.normalTS = half3(0, 0, 1);
    BRDFData brdf = InitializeBRDFData(s, false, false), kaplama = CreateEmptyBRDFData();
    AmbientOcclusionFactor aoF = CreateAmbientOcclusionFactor(inputData, s, false);
    Light L = GetMainLight(inputData, inputData.shadowMask, aoF, true, false);
    L.color *= DSBulutGolge(posWS);
    float3 r = GlobalIllumination(brdf, kaplama, 0, inputData.bakedGI, aoF.indirectAmbientOcclusion, posWS, N, inputData.viewDirectionWS, inputData.normalizedScreenSpaceUV, false, true);
    r += LightingPhysicallyBased(brdf, kaplama, L, N, inputData.viewDirectionWS, 0, true, false);
#if defined(_ADDITIONAL_LIGHTS)
    uint pixelLightCount = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(pixelLightCount)
        Light e = GetAdditionalLight(lightIndex, inputData, inputData.shadowMask, aoF, false, false);
        r += LightingPhysicallyBased(brdf, kaplama, e, N, inputData.viewDirectionWS, 0, true, false);
    LIGHT_LOOP_END
#endif
    r += isima;
    return half4(inputData.preExposureMultiplier * DSSis(r, posWS, posCS), 1);
}
/// Yaprak ve ot icin ucuz aydinlatma: sarilmis yayinik isik, geriden gecen isik, SH ortam; yansima yok.
half4 DSBitkiIsik(float4 posCS, float3 posWS, float3 N, half3 al, half golge, half ao, half gecir, half parla)
{
    Light L = GetMainLight(); half3 gun = L.color * golge;
    float3 V = GetWorldSpaceNormalizeViewDir(posWS);
    half nl = dot(N, L.direction), sar = saturate(nl * .72 + .28);
    half arka = pow(saturate(dot(V, -L.direction)), 4) * .85 + saturate(-nl) * .32;
    float3 r = al * (SampleSH(N) * ao + gun * sar * lerp(.55, 1, ao));
    r += al * half3(1.15, 1.10, .50) * gun * arka * gecir * ao;
    float3 H = normalize(L.direction + V); r += gun * parla * pow(saturate(dot(N, H)), 18) * .22 * ao;
#if defined(_ADDITIONAL_LIGHTS)
    InputData inputData = (InputData)0; inputData.positionWS = posWS; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(posCS);
    uint pixelLightCount = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(pixelLightCount)
        Light e = GetAdditionalLight(lightIndex, posWS);
        r += al * e.color * e.distanceAttenuation * saturate(dot(N, e.direction) * .6 + .4) * ao;
    LIGHT_LOOP_END
#endif
    return half4(GetPreExposureMultiplier() * DSSis(r, posWS, posCS), 1);
}
half DSGolgeAl(float3 ws)
{
    half g = MainLightShadow(TransformWorldToShadowCoord(ws, false), ws, half4(1, 1, 1, 1), _MainLightOcclusionProbes, true, false);
    return g * DSBulutGolge(ws);
}
/// Kose golgelendiricisinde tek ornekli golge (ot icin).
half DSGolgeKose(float3 ws)
{
#if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
    float4 k = TransformWorldToShadowCoord(ws, false);
    half g = SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, k.xyz);
    g = BEYOND_SHADOW_FAR(k) ? 1 : lerp(1, g, GetMainLightShadowParams().x);
    return lerp(g, 1, GetMainLightShadowFade(ws)) * DSBulutGolge(ws);
#else
    return DSBulutGolge(ws);
#endif
}
float4 DSGolge(float3 posWS, float3 N)
{
#if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 L = normalize(_LightPosition - posWS);
#else
    float3 L = _LightDirection;
#endif
    return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(posWS, N, L)));
}
/// Alfa kesimi: MSAA acikken kenari yumusatan kaplama degeri, degilse sert kesim.
half DSKes(half a, half esik)
{
    if (_AlphaToMaskAvailable != 0)
    {
        half k = saturate((a - esik) / max(fwidth(a), .001) + .5);
        clip(k - .004); return k;
    }
    clip(a - esik); return 1;
}
#endif
