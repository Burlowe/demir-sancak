Shader "DS/YilbasiParilti"
{
    // Mum alevi, fener halesi ve senlik atesi: tek orguye toplanmis, kameraya donen toplamsal kareler.
    // Kose = isik merkezi; uv = kose (-1..1); uv1 = (boy, tur, rastgele). tur: 0 alev, 1 hale, 2 buyuk ates, 3 genis soluk hale
    Properties { _Guc("Guc", Float) = 1  _Renk("Renk", Color) = (1,.56,.20,1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "IgnoreProjector"="True" }
        Pass
        {
            Name "Parilti" Tags { "LightMode"="UniversalForward" } Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex v
            #pragma fragment f
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Yilbasi.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Guc; half4 _Renk;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; float3 u1 : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct G { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; nointerpolation float3 k : TEXCOORD2; };
            float gr(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); float4 h = frac(sin(float4(dot(i, float2(127.1, 311.7)), dot(i + float2(1, 0), float2(127.1, 311.7)), dot(i + float2(0, 1), float2(127.1, 311.7)), dot(i + 1, float2(127.1, 311.7)))) * 43758.5); return lerp(lerp(h.x, h.y, f.x), lerp(h.z, h.w, f.x), f.y); }
            G v(A i)
            {
                G o; UNITY_SETUP_INSTANCE_ID(i); float3 c = TransformObjectToWorld(i.p.xyz); float ol = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20));
                float b = i.u1.x * ol; float3 d = _WorldSpaceCameraPos - c; float L = max(length(d), .01); d /= L;
                float rast = frac(i.u1.z + YbZar(floor(c * 3) + 1.3)); float3 sag = normalize(cross(float3(0, 1, 0), d) + 1e-5), yuk = cross(d, sag);
                bool dik = i.u1.y < .5 || (i.u1.y > 1.5 && i.u1.y < 2.5); if (dik) yuk = float3(0, 1, 0);
                float2 q = i.uv; if (dik) q.y += .82;
                float en = i.u1.y < .5 ? .42 : 1;
                c += d * min(dik ? b * .15 : b * .42, L * .5);                // hale kendi fenerinin icine gomulmesin
                o.ws = c + (sag * q.x * en + yuk * q.y) * b * .5; o.cs = TransformWorldToHClip(o.ws); o.uv = i.uv; o.k = float3(i.u1.y, rast, L / max(b, .01)); return o;
            }
            half4 f(G i) : SV_Target
            {
                float t = _Time.y + i.k.y * 40; half tit = YbTitre(i.k.y), gece = _DS_YbGece; half3 c = 0;
                if (i.k.x < .5)
                {
                    float y = i.uv.y * .5 + .5; float x = i.uv.x + (sin(t * 5.3 + y * 3) * .16 + sin(t * 11 + y * 5) * .07) * y * y; y /= .86 + .12 * tit;
                    float w = sqrt(saturate(y * 3.2)) * pow(saturate(1 - y), .72) * .74; float a = saturate(1 - abs(x) / max(w, .001)); a = smoothstep(0, .55, a) * step(.001, y);
                    half ic = smoothstep(.25, .9, a) * saturate(1.15 - y * .8);
                    c = (lerp(half3(1, .36, .06), half3(1, .80, .38), ic) * 2.6 + half3(.10, .20, .8) * saturate(.22 - y) * 3) * a * lerp(.55, 1.5, gece) * 1.5;
                }
                else if (i.k.x < 1.5) { half r = length(i.uv), a = saturate(1 - r); a = a * a * (.20 + .80 * a * a); c = _Renk.rgb * a * tit * lerp(.05, .52, gece); }
                else if (i.k.x < 2.5)
                {
                    float2 q = i.uv; float y = q.y * .5 + .5; q.x += (gr(float2(i.k.y * 9, y * 2.2 - t * 1.6)) - .5) * .8 * y;
                    float n = gr(float2(q.x * 2.6 + i.k.y * 31, y * 2.4 - t * 2.2)) * .6 + gr(float2(q.x * 5.5, y * 5 - t * 3.6 + i.k.y * 13)) * .4;
                    float w = pow(saturate(y * 5), .5) * pow(saturate(1 - y), .8) * .95; float a = saturate(1 - abs(q.x) / max(w, .001)); a = smoothstep(.12, .75, a * .75 + (n - .42) * 1.1 - y * .22);
                    c = lerp(half3(1, .20, .02), half3(1, .72, .26), saturate(a * 1.3 - y * .7)) * a * 1.35 * lerp(.8, 1, gece);
                }
                else { half r = length(i.uv), a = saturate(1 - r); c = _Renk.rgb * a * a * a * lerp(.0, .16, gece) * (.75 + .25 * tit); }
                half3 s = YbSis(1, i.ws, i.cs) - YbSis(0, i.ws, i.cs);        // sis gecirgenligi
                return half4(c * saturate(s) * _Guc * GetPreExposureMultiplier() * _Renk.a, 0);
            }
            ENDHLSL
        }
    }
}
