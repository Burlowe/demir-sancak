// Yere yapisan isaretler: secim halkasi (0), yol serit cizgisi (1), hedef isareti (2), yumusak leke (3). Yukseklik dokusuna oturur.
Shader "DS/DunyaIsaret"
{
    Properties { _Tur("Tur", Float) = 0 _Renk("Renk", Color) = (1,.8,.4,1) _Kal("Kalinlik", Float) = .1 _Yuk("Yukselti", Float) = .12 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-30" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off Offset -4, -4
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "DunyaOrtak.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Tur;
            half4 _Renk;
            float _Kal, _Yuk;
            CBUFFER_END
            struct A
            {
                float4 p : POSITION;
                float2 uv : TEXCOORD0;
            };
            struct G
            {
                float4 cs : SV_POSITION;
                float3 ws : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };
            G vert(A v)
            {
                G o;
                float3 w = TransformObjectToWorld(v.p.xyz);
                w.y = _Tur > .5 && _Tur < 1.5 ? w.y + _Yuk : max(DunyaYuk(w.xz), .05) + _Yuk;
                o.ws = w;
                o.cs = TransformWorldToHClip(w);
                o.uv = v.uv;
                return o;
            }
            half4 frag(G i) : SV_Target
            {
                float t = _Time.y;
                half a;
                half3 c = _Renk.rgb;
                float2 q = i.uv * 2 - 1;
                float r = length(q), aa = fwidth(r) * 1.2 + 1e-4;
                if (_Tur < .5)
                {
                    float d = abs(r - .88) - _Kal;
                    a = 1 - smoothstep(-aa, aa, d);
                    float d2 = abs(r - .88 + _Kal * 2.6) - _Kal * .28;
                    a = max(a, (1 - smoothstep(-aa, aa, d2)) * .55);
                    a = max(a, saturate(1 - abs(r - .88) / .20) * .20 * step(r, 1.1));
                    a = max(a, .07 * step(r, .88));
                    float ac = atan2(q.y, q.x) / TWO_PI * 24 + t * .35;
                    a *= .82 + .18 * smoothstep(.2, .4, abs(frac(ac) - .5));
                }
                else if (_Tur < 1.5)
                {
                    float s = i.uv.x;
                    float f = frac(s * .62 - t * .55);
                    half cz = smoothstep(.04, .12, f) * (1 - smoothstep(.62, .70, f));
                    float y = abs(i.uv.y);
                    float ay = fwidth(i.uv.y) * 1.2;
                    float en = .62 * (1 - .35 * smoothstep(.35, .66, f));
                    half ic = 1 - smoothstep(en - ay, en + ay, y);
                    half dis = 1 - smoothstep(en + .30 - ay, en + .30 + ay, y);
                    a = cz * dis;
                    c = lerp(c * .16, c, ic);
                    a *= lerp(.75, 1, ic);
                }
                else if (_Tur < 2.5)
                {
                    float2 k = float2(q.x + q.y, q.x - q.y) * .7071;
                    float d = min(max(abs(k.x) - .50, abs(k.y) - .085), max(abs(k.y) - .50, abs(k.x) - .085));
                    float ad = fwidth(d) * 1.2;
                    half ic = 1 - smoothstep(-ad, ad, d);
                    half ds = 1 - smoothstep(-ad, ad, d - .06);
                    float h = abs(r - (.80 + .10 * sin(t * 3))) - .03;
                    ds = max(ds, 1 - smoothstep(-aa, aa, h));
                    ic = max(ic, 1 - smoothstep(-aa, aa, h + .012));
                    a = ds;
                    c = lerp(c * .16, c, ic);
                }
                else a = pow(saturate(1 - r), 1.4);
                a *= _Renk.a;
                c *= .55 + .45 * saturate(dot(_MainLightColor.rgb, .33) + .4);
                half kn = DKenar(i.ws.xz);
                return half4(c * GetPreExposureMultiplier(), saturate(a) * (1 - kn));
            }
            ENDHLSL
        }
    }
}
