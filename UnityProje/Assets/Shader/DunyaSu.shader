// Deniz (_Tur 0) ve nehir (_Tur 1). Derinlik arazi yukseklik dokusundan gelir; kiyida kopuk dalgalari, karda ince buz kenari.
Shader "DS/DunyaSu"
{
    Properties
    {
        _Tur("0 deniz 1 nehir", Float) = 0
        [NoScaleOffset] _Su("Su normali", 2D) = "bump" {}
        [NoScaleOffset] _Mes("Mesafeler", 2D) = "white" {}
        _Sig("Sig", Color) = (.44,.66,.60,1) _Orta("Orta", Color) = (.17,.41,.45,1) _Derin("Derin", Color) = (.07,.22,.31,1) _Kopuk("Kopuk", Color) = (.93,.96,.95,1)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-60" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "DunyaOrtak.hlsl"
            TEXTURE2D(_Su);
            SAMPLER(sampler_Su);
            TEXTURE2D(_Mes);
            CBUFFER_START(UnityPerMaterial)
            float _Tur;
            half4 _Sig, _Orta, _Derin, _Kopuk;
            CBUFFER_END
            struct A
            {
                float4 p : POSITION;
                float2 uv : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
            };
            struct G
            {
                float4 cs : SV_POSITION;
                float3 ws : TEXCOORD0;
                float4 uv : TEXCOORD1;
            };
            G vert(A v)
            {
                G o;
                o.ws = TransformObjectToWorld(v.p.xyz);
                o.cs = TransformWorldToHClip(o.ws);
                o.uv = float4(v.uv, v.uv1);
                return o;
            }
            half4 S(float2 p) { return SAMPLE_TEXTURE2D(_Su, sampler_Su, p); }
            half4 frag(G i) : SV_Target
            {
                float3 ws = i.ws;
                float2 xz = ws.xz;
                float t = _Time.y;
                float2 uv = DunyaUV(xz);
                half4 g = Gur(xz * .013), g3 = Gur(xz * .11);
                // + = denize dogru
                float dip = SAMPLE_TEXTURE2D(_DSD_YukDoku, sampler_LinearClamp, uv).r * 100 - 10;
                float der = ws.y - dip;
                half4 me = SAMPLE_TEXTURE2D(_Mes, sampler_LinearClamp, uv);
                float kiyi = 32 - me.b * 64;
                half3 c;
                half al, kop, pur = .92;
                half3 N;
                half uzak = _DSD_Gece.z;
                if (_Tur < .5)
                {
                    half2 a = S(xz * .036 + t * float2(.0060, .0035)).xy + S(xz * .083 + t * float2(-.0080, .0062)).xy + S(xz * .21 + t * float2(.017, -.011)).xy * (1 - uzak * .7) - 1.0 - .5 * (1 - uzak * .7);
                    N = normalize(half3(a.x * .34, 1, a.y * .34));
                    c = lerp(_Sig.rgb, _Orta.rgb, smoothstep(.15, 2.4, der + (g.g - .5) * .9));
                    c = lerp(c, _Derin.rgb, smoothstep(2.0, 7.5, der + (g.r - .5) * 2.2));
                    c *= .92 + .16 * g.r;
                    al = smoothstep(.0, .34, der) * .55 + smoothstep(.3, 2.2, der) * .43;
                    // kiyiya yuruyen kopuk seritleri
                    float f = kiyi * .30 - t * .16 + g3.g * .55 + g.g * .8;
                    half se = smoothstep(.70, .95, frac(f)) * smoothstep(1, .96, frac(f));
                    half kd = S(xz * .15 + t * .008).a;
                    half yk = 1 - smoothstep(1.5, 13, kiyi + (g.r - .5) * 7);
                    kop = se * yk * smoothstep(.28, .62, kd + yk * .35) * .85;
                    kop = max(kop, (1 - smoothstep(.06, .42 + .16 * sin(t * .8 + g.r * 20), der)) * smoothstep(.25, .55, kd + .22));
                    // acik denizde seyrek kopuklu dalga
                    half ck = S(xz * .055 + t * float2(.012, .006)).b * S(xz * .031 - t * .006).b;
                    kop = max(kop, smoothstep(.66, .84, ck) * smoothstep(.45, .8, S(xz * .19 + t * .01).b) * .30 * smoothstep(3, 9, kiyi));
                }
                else
                {
                    // uv.x: boyunca (birim), uv.y: enine -1..1, uv1.x: egim/hiz, uv1.y: agizda soluma
                    float y = i.uv.y, hiz = 1.1 + i.uv.z * 3;
                    float2 p = float2(y * 1.7, i.uv.x * .30);
                    float a0 = frac(t * .22), a1 = frac(t * .22 + .5);
                    half w = abs(a0 * 2 - 1);
                    half4 s0 = S(p * float2(.5, 1) - float2(0, a0 * hiz * .55)), s1 = S(p * float2(.5, 1) + .37 - float2(0, a1 * hiz * .55));
                    half4 s = lerp(s0, s1, w);
                    half4 q = lerp(S(p * float2(1.3, 2.3) - float2(0, a0 * hiz)), S(p * float2(1.3, 2.3) + .61 - float2(0, a1 * hiz)), w);
                    half2 a = s.xy + q.xy - 1;
                    N = normalize(half3(a.x * .36, 1, a.y * .36));
                    c = lerp(_Sig.rgb, _Orta.rgb, smoothstep(.10, 1.0, der));
                    c *= .9 + .25 * s.b;
                    al = smoothstep(.0, .30, der) * .86;
                    half ken = 1 - smoothstep(.0, .34, der);
                    kop = ken * smoothstep(.35, .7, q.a + s.a * .5) * .7;
                    kop = max(kop, smoothstep(.30, 1.0, i.uv.z * (s.a * 1.3 + q.a * .5)) * .75);
                    al *= i.uv.w;
                    kop *= i.uv.w;
                }
                // karda kiyida ince buz
                half buz = 0;
                half kar = saturate(max(SAMPLE_TEXTURE2D(_DSD_BiyomDoku, sampler_LinearClamp, uv).g * .8, _DS_Kar));
                if (kar > .01)
                {
                    half gen = _Tur < .5 ? 1.1 : .55;
                    buz = (1 - smoothstep(gen * .45, gen, der + (g3.r - .5) * .9 + (g3.g - .5) * .5)) * smoothstep(.15, .6, kar) * (_Tur < .5 ? 1 : i.uv.w);
                    half cat = smoothstep(.04, .10, g3.b);
                    c = lerp(c, half3(.70, .83, .90) * (.82 + .18 * cat), buz * .85);
                    al = max(al, buz * smoothstep(0, .06, der) * .90);
                    N = normalize(lerp(N, half3(0, 1, 0), buz * .8));
                    kop *= 1 - buz * .8;
                    pur = lerp(pur, .55, buz);
                }
                c *= 1 - .45 * _DSD_Gece.x;
                c = lerp(c, _Kopuk.rgb * (1 - .4 * _DSD_Gece.x), kop);
                al = saturate(max(al, kop));
                Light L = GetMainLight(TransformWorldToShadowCoord(ws, false));
                half b = DBulutGolge(ws);
                half sh = lerp(.45, 1, L.shadowAttenuation) * b;
                half3 V = GetWorldSpaceNormalizeViewDir(ws);
                half nv = saturate(dot(N, V));
                half fr = .03 + .62 * pow(1 - nv, 4);
                half3 gok = SampleSH(half3(N.x * .5, 1, N.z * .5));
                gok = lerp(gok, dot(gok, half3(.3, .6, .1)).xxx, .25);
                half3 o = c * (SampleSH(half3(0, 1, 0)) + L.color * saturate(N.y * L.direction.y + (N.x * L.direction.x + N.z * L.direction.z) * 1.6) * sh);
                o = lerp(o, gok, fr * (1 - kop) * (1 - buz * .6));
                half3 H = normalize(L.direction + V);
                half nh = saturate(dot(N, H));
                o += L.color * sh * (pow(nh, 420) * 3.2 + pow(nh, 60) * .16) * (1 - kop) * pur;
                al = saturate(al + pow(nh, 420) * sh);
                o = DSis(o, ws);
                half kn = DKenar(xz);
                return half4(o * GetPreExposureMultiplier(), max(al, kn));
            }
            ENDHLSL
        }
    }
}
