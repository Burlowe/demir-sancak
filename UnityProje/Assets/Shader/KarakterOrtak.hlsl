#ifndef DS_KARAKTER_ORTAK
#define DS_KARAKTER_ORTAK
// Asker, at, silah ve kalkanlarin ortak golgelendirme cekirdegi.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MotionVectorsCommon.hlsl"

float4 _DS_Ruzgar;              // xy yon, z guc, w zaman carpani
float _DS_Islak, _DS_Kar;       // 0-1: yagmur islakligi, kar ortusu
Texture2D<float4> _DS_PaletDoku; // satir: asker, sutun: renk anahtari (14: kir/yipranma, 15: at isaretleri)
float3 _LightDirection, _LightPosition;

TEXTURE2D_ARRAY(_AlbedoDizi); SAMPLER(sampler_AlbedoDizi);
TEXTURE2D_ARRAY(_NormalDizi); SAMPLER(sampler_NormalDizi);
CBUFFER_START(UnityPerMaterial)
half4 _Ton;
half4 _Toz;
half4 _Parla;
float _NormalGuc;
float _Cull;
CBUFFER_END

// Dilim ozellikleri; sira VarlikKur.Kar ile aynidir.
//  x kadifemsi kumas parlamasi, y deri alti isik, z sac/yele yansimasi, w kurk kenar isigi
static const half4 DILIM_ISIK[36] = {
    half4(0, 1, 0, 0),      half4(.1, 0, 1, .15),   half4(0, 0, 0, 0),      half4(.35, 0, 0, 0),    // ten sac goz kumas
    half4(.75, 0, 0, .10),  half4(.45, 0, 0, 0),    half4(.08, 0, 0, 0),    half4(.08, 0, 0, 0),    // yun kapitone deri kabarali
    half4(0, 0, 0, 0),      half4(0, 0, 0, 0),      half4(0, 0, 0, 0),      half4(0, 0, 0, 0),      // orgu levha dovme pul
    half4(0, 0, 0, 0),      half4(0, 0, 0, 0),      half4(0, 0, 0, 0),      half4(.2, 0, 0, 1),     // lamel pirinc ahsap kurk
    half4(.10, 0, .30, .12), half4(0, .15, 0, 0),   half4(.2, 0, 0, 0),     half4(.4, 0, 0, 0),     // at tuyu boynuz ip armaA
    half4(.4, 0, 0, 0),     half4(0, 0, 0, 0),      half4(0, 0, 0, 0),      half4(0, 0, 0, 0),      // armaB kalkanA A2 B
    half4(0, 0, 0, 0),      half4(0, 0, 0, 0),      half4(.5, 0, 0, 0),     half4(.05, 0, 0, 0),    // kalkanB2 A3 yama kayis
    half4(.4, 0, 0, 0),     half4(0, 0, 0, 0),      half4(0, 0, 0, 0),      half4(.8, 0, 0, .12),   // armaC kalkanC C2 orme
    half4(.35, 0, 0, 0),    half4(.25, 0, .15, 1),  half4(0, 0, 0, 0),      half4(0, 0, 0, 0) };    // keten post celik -
//  x kar tutma, y gozeneklilik (islaninca koyulasma), z savas kiri tutma, w iki renkli arma maskesi
static const half4 DILIM_HAVA[36] = {
    half4(0, .15, .8, 0),   half4(.35, .6, .5, 0),  half4(0, 0, 0, 0),      half4(1, 1, 1, 0),
    half4(1, 1, 1, 0),      half4(1, 1, 1, 0),      half4(.9, .6, 1, 0),    half4(.9, .6, 1, 0),
    half4(.8, .2, .8, 0),   half4(1, 0, .8, 0),     half4(1, 0, .8, 0),     half4(.9, .1, .8, 0),
    half4(.9, .1, .8, 0),   half4(1, 0, .6, 0),     half4(.9, .7, .6, 0),   half4(1.1, .8, .7, 0),
    half4(1, .5, .5, 0),    half4(.3, .2, .3, 0),   half4(.9, .9, .8, 0),   half4(1, 1, 1, 1),
    half4(1, 1, 1, 1),      half4(1, .4, .7, 1),    half4(1, .4, .7, 1),    half4(1, .4, .7, 1),
    half4(1, .4, .7, 1),    half4(1, .4, .7, 1),    half4(1, 1, 1, 0),      half4(.8, .6, .8, 0),
    half4(1, 1, 1, 1),      half4(1, .4, .7, 1),    half4(1, .4, .7, 1),    half4(1, 1, .5, 0),
    half4(1, 1, 1, 0),      half4(1.1, .8, .6, 0),  half4(.6, 0, 1, 0),     half4(0, 0, 0, 0) };

struct A
{
    float4 p : POSITION;
    float3 n : NORMAL;
    float4 t : TANGENT;
    half4 c : COLOR;            // rgb parca ici ton, a pisirilmis golge
    float2 uv : TEXCOORD0;
    float4 ek : TEXCOORD1;      // x dilim/255, y palet/255, z salinim, w bolge
    UNITY_VERTEX_INPUT_INSTANCE_ID
};
struct G
{
    float4 cs : SV_POSITION;
    float3 ws : TEXCOORD0;
    float3 n : TEXCOORD1;
    float4 t : TEXCOORD2;
    half4 c : COLOR;
    float3 uv : TEXCOORD3;                      // xy uv, z dilim
    nointerpolation half4 a : TEXCOORD4;        // x kir, y yipranma, z savas kiri, w hasar
    nointerpolation half4 b : TEXCOORD5;        // rgb ikinci renk (arma), w tohum
    float2 yer : TEXCOORD6;                     // x yerden yukseklik (yalniz govde, yoksa 9), y at isareti (akitma/seki) gucu
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

uint KDeger() { return unity_RendererUserValue; }
// bit 0-11 palet satiri, 12-16 savas kiri, 17-21 hiz, 22-26 hasar, 31 govde orgusu
float KBit(uint d, uint b, uint n) { return ((d >> b) & ((1u << n) - 1)) / (float)((1u << n) - 1); }

float3 KSalla(float3 ws, float sal, uint d, float yan)
{
    if (sal < .004) return ws;
    float3 m = TransformObjectToWorld(float3(0, 0, 0));
    float3 geri = -TransformObjectToWorldDir(float3(0, 0, 1));
    float hiz = KBit(d, 17, 5);
    float t = _Time.y * _DS_Ruzgar.w;
    float w = sin(t * (3.1 + hiz * 8) + ws.y * 5 + m.x * 1.7 + m.z * 2.3 + yan * 3);
    float2 r = _DS_Ruzgar.xy * _DS_Ruzgar.z;
    float3 o = 0;
    o.xz = r * (.045 + .035 * w);
    o += geri * hiz * (.42 + .07 * w);
    o.y = (hiz * hiz * .20 + .02 * hiz * w);
    return ws + o * sal * sal;
}

G KVert(A v)
{
    G o = (G)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    uint d = KDeger();
    int satir = d & 4095u;
    int dilim = (int)(v.ek.x * 255 + .5);
    int anahtar = (int)(v.ek.y * 255 + .5);
    o.ws = KSalla(TransformObjectToWorld(v.p.xyz), v.ek.z, d, v.uv.x);
    o.n = TransformObjectToWorldNormal(v.n);
    o.t = float4(TransformObjectToWorldDir(v.t.xyz), v.t.w * GetOddNegativeScale());
    o.cs = TransformWorldToHClip(o.ws);
    float3 r = _DS_PaletDoku.Load(int3(anahtar, satir, 0)).rgb;
    float4 ozel = _DS_PaletDoku.Load(int3(14, satir, 0));
    o.c = half4(v.c.rgb * r, v.c.a);
    o.uv = float3(v.uv, dilim);
    o.a = half4(ozel.x, ozel.y, KBit(d, 12, 5), KBit(d, 22, 5));
    o.b = half4(_DS_PaletDoku.Load(int3(1, satir, 0)).rgb, ozel.w);
    if (DILIM_HAVA[dilim].w > .5) o.c.rgb = _DS_PaletDoku.Load(int3(0, satir, 0)).rgb * v.c.rgb;
    o.yer = float2((d >> 31) != 0 ? v.p.y : 9, -1);
    if (dilim == 16)
    {
        // Blender'daki ek_veri: 10-60 akitma, 70 + 40 * bacak + 39 * yukseklik seki
        float4 isaret = _DS_PaletDoku.Load(int3(15, satir, 0));
        int kod = (int)(v.ek.w * 255 + .5);
        if (kod >= 70)
        {
            int bacak = (kod - 70) / 40;
            float h = (kod - 70 - bacak * 40) / 39.0;
            if (((int)(isaret.y * 15 + .5) >> bacak) & 1) o.yer.y = (h - .30 - .35 * frac(ozel.w * (7 + bacak * 3))) * 3;
        }
        else if (kod >= 10) o.yer.y = isaret.x > .01 ? ((kod - 10) / 50.0 + isaret.x - 1) * 3 : -1;
        o.b.x = isaret.z;
    }
    return o;
}

float KGurultu(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    float4 h = frac(sin(float4(dot(i, float2(127.1, 311.7)), dot(i + float2(1, 0), float2(127.1, 311.7)), dot(i + float2(0, 1), float2(127.1, 311.7)), dot(i + 1, float2(127.1, 311.7)))) * 43758.5453);
    return lerp(lerp(h.x, h.y, f.x), lerp(h.z, h.w, f.x), f.y);
}

float4 KGolgeCS(float3 ws, float3 N)
{
#if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 L = normalize(_LightPosition - ws);
#else
    float3 L = _LightDirection;
#endif
    // vekil orgu asil govdenin disina tasmasin diye hafifce iceri cekilir
    return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws - N * .010, N, L)));
}

struct KYuzey
{
    half3 albedo;
    half metal, pur, ao, kadife, deri, sac, kurk;
    float3 N, T, B;
};

// Deri alti isik, kumas parlamasi, sac ve kurk ekleri; dis isik kaynagi basina
half3 KEkIsik(KYuzey y, Light l, float3 V)
{
    half3 r = l.color * l.distanceAttenuation;
    half g = l.shadowAttenuation, nl = dot(y.N, l.direction), nv = saturate(dot(y.N, V));
    half3 e = 0;
    if (y.deri > 0)
    {
        half yum = saturate((nl + .45) / 1.45);
        e += y.albedo * half3(1, .34, .20) * (yum * yum - saturate(nl)) * step(saturate(nl), yum * yum) * r * lerp(.35, 1, g) * y.deri * .55;
    }
    if (y.kadife > 0)
    {
        half k = pow(1 - nv, 4);
        e += (y.albedo * .7 + .06) * k * saturate(nl * .6 + .4) * r * g * y.kadife * .55;
    }
    if (y.kurk > 0)
    {
        half k = pow(1 - nv, 2.2);
        e += (y.albedo + .02) * k * saturate(nl * .5 + .5) * r * lerp(.4, 1, g) * y.kurk * .85;
        e += y.albedo * (saturate(nl * .5 + .5) - saturate(nl)) * r * lerp(.3, 1, g) * y.kurk * .35;
    }
    if (y.sac > 0)
    {
        float3 H = normalize(l.direction + V);
        float t1 = dot(normalize(y.B + y.N * .10), H), t2 = dot(normalize(y.B - y.N * .16), H);
        half s1 = pow(sqrt(saturate(1 - t1 * t1)), 90), s2 = pow(sqrt(saturate(1 - t2 * t2)), 26);
        e += (s1 * .16 + s2 * .55 * y.albedo) * saturate(nl * .7 + .3) * r * g * y.sac * y.ao;
    }
    return e * y.ao;
}

half4 KIsik(float4 posCS, float3 ws, KYuzey y, half3 isima)
{
    InputData inputData = (InputData)0;
    inputData.positionWS = ws;
    inputData.positionCS = posCS;
    inputData.normalWS = y.N;
    inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(ws);
    inputData.shadowCoord = TransformWorldToShadowCoord(ws, false);
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(posCS);
    inputData.shadowMask = half4(1, 1, 1, 1);
    inputData.bakedGI = SampleSH(y.N);
    inputData.preExposureMultiplier = GetPreExposureMultiplier();
    SurfaceData s = (SurfaceData)0;
    s.albedo = y.albedo;
    s.metallic = y.metal;
    s.smoothness = y.pur;
    s.occlusion = y.ao;
    s.alpha = 1;
    s.normalTS = half3(0, 0, 1);
    s.emission = isima;

    BRDFData brdf = InitializeBRDFData(s, false, false);
    BRDFData cila = CreateEmptyBRDFData();
    half4 maske = CalculateShadowMask(inputData);
    AmbientOcclusionFactor ao = CreateAmbientOcclusionFactor(inputData, s, false);
    uint katman = GetMeshRenderingLayer();
    float3 V = inputData.viewDirectionWS;
    Light ana = GetMainLight(inputData, maske, ao, true, false);
    MixRealtimeAndBakedGI(ana, y.N, inputData.bakedGI);
    LightingData ld = CreateLightingData(inputData, s);
    ld.giColor = GlobalIllumination(brdf, cila, 0, inputData.bakedGI, ao.indirectAmbientOcclusion, ws, y.N, V, inputData.normalizedScreenSpaceUV, false, true);
    // ortam isiginda da kumas/kurk kenari
    half kenar = pow(1 - saturate(dot(y.N, V)), 3);
    ld.giColor += inputData.bakedGI * (y.albedo + .02) * kenar * (y.kadife * .35 + y.kurk * .8) * ao.indirectAmbientOcclusion;
    ld.giColor += inputData.bakedGI * y.albedo * half3(.10, .02, .01) * y.deri;
    ld.mainLightColor = LightingPhysicallyBased(brdf, cila, ana, y.N, V, 0, true, false) + KEkIsik(y, ana, V);
#if defined(_ADDITIONAL_LIGHTS)
    uint pixelLightCount = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(pixelLightCount)
        Light light = GetAdditionalLight(lightIndex, inputData, maske, ao, true, false);
        ld.additionalLightsColor += LightingPhysicallyBased(brdf, cila, light, y.N, V, 0, true, false) + KEkIsik(y, light, V);
    LIGHT_LOOP_END
#endif
    half4 c = CalculateFinalColor(ld, 1);
    c.rgb = inputData.preExposureMultiplier * BlendDistanceFog(c.rgb, posCS);
    c.a = 1;
    return c;
}

KYuzey KOku(G i, bool on)
{
    KYuzey y = (KYuzey)0;
    int dilim = (int)(i.uv.z + .5);
    half4 isik = DILIM_ISIK[dilim], hava = DILIM_HAVA[dilim];
    half4 a = SAMPLE_TEXTURE2D_ARRAY(_AlbedoDizi, sampler_AlbedoDizi, i.uv.xy, dilim);
    half4 m = SAMPLE_TEXTURE2D_ARRAY(_NormalDizi, sampler_NormalDizi, i.uv.xy, dilim);
    float3 n;
    n.xy = (m.xy * 2 - 1) * _NormalGuc;
    n.z = sqrt(saturate(1 - dot(n.xy, n.xy)));
    float3 N0 = normalize(i.n) * (on ? 1 : -1);
    y.T = normalize(i.t.xyz + 1e-5);
    y.B = i.t.w * cross(N0, y.T);
    y.N = normalize(n.x * y.T + n.y * y.B + n.z * N0);
    half3 vc = i.c.rgb * i.c.rgb;
    half3 al = a.rgb * vc * _Ton.rgb;
    if (dilim == 16)
    {
        // at donu: benek (kir atlar), akitma ve sekiler
        float2 q = i.uv.xy * 13;
        half bn = KGurultu(q) * .6 + KGurultu(q * 2.1 + 5) * .4;
        al *= 1 + i.b.r * (smoothstep(.34, .70, bn) * .34 - .15);
        half ak = saturate((i.yer.y + (KGurultu(i.uv.xy * 60) - .5) * .5) * 5);
        al = lerp(al, a.rgb * half3(.78, .75, .70), ak);
    }
#if DS_ARMA_MASKE
    // iki renkli arma: r govde golgesi, g ikinci renk, b acilan ahsap
    if (hava.w > .5)
    {
        half3 ikinci = i.b.rgb * i.b.rgb;
        al = lerp(vc, ikinci, a.g) * a.r;
        // a.b hasar sirasi: kalkan darbe aldikca boya buradan soyulur
        half soyuk = saturate((a.b - lerp(.86, .10, i.a.w)) * 6);
        al = lerp(al, half3(.36, .235, .13) * (.55 + .6 * a.r) * i.c.a, soyuk);
    }
#endif
    half ao = saturate(m.a) * i.c.a, met = m.b, pur = a.a;
    // uzakta halka/pul normalleri ortalanir; parlama titremesin diye puruzluluk artar
    float kucuk = _AlbedoDizi.CalculateLevelOfDetailUnclamped(sampler_AlbedoDizi, i.uv.xy);
    pur *= lerp(1, .62, saturate((kucuk - 1.5) * .30) * step(.3, met + (dilim == 5)));

    // buyuk olcekli kir, camur ve yipranma
    float2 gu = i.uv.xy * 1.7 + i.b.w * 17;
    half g1 = KGurultu(gu * 2.3), g2 = KGurultu(gu * 9.1), gr = g1 * .65 + g2 * .35;
    half camur = saturate((.62 - i.yer.x) * 1.5) * saturate(gr * 1.9 - .35);
    half kir = saturate(i.a.x * (.30 + .55 * saturate(1.2 - i.c.a) + camur) * (.45 + gr) + camur * i.a.x * .8);
    if (dilim == 2) kir = 0;
    half3 toprak = _Toz.rgb * _Toz.rgb * 1.6;
    al = lerp(al, toprak * (.55 + .5 * gr), kir * .75);
    met *= 1 - kir * .85;
    pur *= 1 - kir * .55;
    // metalde pas ve matlasma
    half pas = met * i.a.y * saturate(gr * 2.2 - .85 + (1 - ao) * .5);
    al = lerp(al, half3(.17, .085, .045), pas * .8);
    met *= 1 - pas * .7;
    pur *= 1 - pas * .5;
    // savasta biriken is, toz ve siyrik (kan yok: V1'in stilize dili)
    half is_ = saturate((i.a.z * 1.10 - g1 * .80 - g2 * .40) * 4) * hava.z * step(.02, i.a.z);
    al = lerp(al, al * half3(.34, .29, .25) + half3(.020, .015, .010), is_ * .80);
    pur = lerp(pur, .16, is_ * .6);
    met *= 1 - is_ * .5;
    // yagmur
    half sulu = _DS_Islak * saturate(.55 + .45 * N0.y + .3 * gr);
    al *= lerp(1, .52, sulu * hava.y);
    pur = lerp(pur, max(pur, .72), sulu * (.45 + .3 * (1 - hava.y)));
    // kar: yalniz yukari bakan yuzeyler, yuzlere asla
    half egim = saturate((N0.y - .22) * 1.55);
    half tane = gr * .55 + KGurultu(gu * 43) * .45;                       // iri obek + ince tane: serpme kar, ortu degil
    half kar = saturate((egim * (.35 + .65 * _DS_Kar) + saturate(y.N.y) * .22 - tane * .62 - .30 - (1 - i.c.a) * .25) * 3.2);
    kar *= hava.x * saturate(_DS_Kar * 4) * saturate(i.yer.x * 3 - .4) * .80;
    al = lerp(al, half3(.62, .67, .74), saturate(kar));
    met *= 1 - saturate(kar);
    pur = lerp(pur, .30, saturate(kar));
    y.N = normalize(lerp(y.N, N0, saturate(kar) * .35));

    y.albedo = al;
    y.metal = met;
    y.pur = pur;
    y.ao = ao;
    half kapali = 1 - saturate(kar + kir * .6);
    y.kadife = isik.x * kapali;
    y.deri = isik.y * (1 - is_ * .5);
    y.sac = isik.z * kapali;
    y.kurk = isik.w * kapali;
    return y;
}
#endif
