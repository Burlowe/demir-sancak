// Minyatur yuzeyi: doku dizisi + kose tonu + sahip rengi + pencere isigi + kar. Yapi, bitki ve figur golgelendiricileri kullanir.
#ifndef DS_DUNYA_MINYATUR
#define DS_DUNYA_MINYATUR
TEXTURE2D_ARRAY(_A);
SAMPLER(sampler_A);
TEXTURE2D_ARRAY(_N);
struct DYuzey
{
    half3 al;
    half3 N;
    half pur, ao;
    half3 isima;
    half yuk;
    half kar;
};

float3x3 DTeget(float3 N, float3 ws, float2 uv)
{
    float3 p1 = ddx(ws), p2 = ddy(ws);
    float2 u1 = ddx(uv), u2 = ddy(uv);
    float3 a = cross(p2, N), b = cross(N, p1);
    float3 T = a * u1.x + b * u2.x, B = a * u1.y + b * u2.y;
    float m = rsqrt(max(max(dot(T, T), dot(B, B)), 1e-12));
    return float3x3(T * m, B * m, N);
}
// kat: x katman, y kod. sa/sb: sahip renkleri. taban: iklim kari, tut: kar tutma
DYuzey DMinyatur(float3 ws, half3 n, half4 vc, float2 uv, float2 kat, half3 sa, half3 sb, half taban, half tut)
{
    vc = saturate(vc);   // MSAA disarı tasmasi eksi deger verebilir
    DYuzey y;
    int k = (int)round(kat.x), kod = (int)round(kat.y);
    half4 a = SAMPLE_TEXTURE2D_ARRAY(_A, sampler_A, uv, k), m = SAMPLE_TEXTURE2D_ARRAY(_N, sampler_A, uv, k);
    half3 N = normalize(n);
    half2 q = (m.xy * 2 - 1) * .9;
    half3 t = half3(q, sqrt(saturate(1 - dot(q, q))));
    y.N = normalize(mul(t, (half3x3)DTeget(N, ws, uv)));
    half3 ton = kod == 1 ? sa : kod == 2 ? sb : vc.rgb * vc.rgb;
    y.al = a.rgb * ton * (kod == 1 || kod == 2 ? 1.12 : 1.30);
    y.ao = vc.a * lerp(1, m.b, .7);
    y.pur = m.a;
    y.isima = 0;
    y.yuk = a.a;
    if (kod == 3)
    {
        half g = DHash(floor(ws.xz * 1.7) + floor(ws.y * 1.3));
        half ac = step(.30, g);
        y.isima = half3(1.0, .56, .20) * (5.2 * _DSD_Gece.x * ac * (.75 + .5 * g) * _DSD_Gece.y);
        y.al = lerp(half3(.055, .075, .10), half3(.30, .20, .10), _DSD_Gece.x * ac);
        y.pur = .75;
    }
    else if (kod == 4) y.isima = half3(1.0, .34, .07) * 3.0 * (.8 + .2 * sin(_Time.y * 9 + ws.x * 3));
    y.kar = 0;
    if (tut > 0 && kod != 5 && kod != 3)
    {
        y.kar = DKar(ws, N, taban, 0, a.a) * tut;
        if (y.kar > .001)
        {
            y.al = lerp(y.al, KAR_RENK, y.kar);
            y.N = normalize(lerp(y.N, N, y.kar * .7));
            y.pur = lerp(y.pur, .15, y.kar);
            y.ao = lerp(y.ao, sqrt(vc.a), y.kar);
        }
    }
    half isl = _DSD_Gece.w * (1 - y.kar) * saturate(N.y * .7 + .3) * (k == 16 ? .30 : 1);
    y.al *= 1 - .26 * isl;
    y.pur = lerp(y.pur, .70, isl * .8);
    return y;
}
half DTaban(float2 xz)
{
    half g = SAMPLE_TEXTURE2D_LOD(_DSD_BiyomDoku, sampler_LinearClamp, DunyaUV(xz), 0).g;
    return g * .92;
}
#endif
