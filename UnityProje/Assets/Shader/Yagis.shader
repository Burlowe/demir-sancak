Shader "DS/Yagis"
{
    // Yagmur, kar ve sicramalar: hazir dortgen orgusu kameranin cevresindeki kutuda sarmal olarak akar, islemci maliyeti yok. Kose: xy dortgen kosesi, z no. _Kip 0 yagmur, 1 kar, 2 yerde sicrama
    Properties { _Kip("Kip", Float) = 0 _Miktar("Miktar", Range(0,1)) = 1 _Renk("Renk", Color) = (.75,.80,.88,.30) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+50" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex v
            #pragma fragment f
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Ortak.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Renk; float _Kip, _Miktar;
            CBUFFER_END
            struct G { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; float3 ws : TEXCOORD1; };
            float3 Sar(float3 p, float3 kutu, float3 k) { return k + (frac((p - k) / kutu + .5) - .5) * kutu; }
            G v(float3 p : POSITION)
            {
                G o = (G)0; float no = p.z; float3 r = frac(no * float3(.7548777, .5698403, .8191725) + .13); float r2 = frac(no * .3819660); if (r2 > _Miktar) { o.cs = float4(0, 0, -10, 1); return o; }
                float3 k = _WorldSpaceCameraPos; float t = _Time.y; float3 rz = float3(_DS_Ruzgar.x, 0, _DS_Ruzgar.y) * _DS_Ruzgar.z; half3 isik = SampleSH(float3(0, 1, 0)) + _MainLightColor.rgb * .22; float a = _Renk.a;
                if (_Kip < .5)
                {
                    float3 kutu = float3(26, 16, 26); float hiz = 13 + 5 * r2; float3 yon = normalize(float3(0, -1, 0) * hiz + rz * 3.2); float3 q = Sar(r * kutu + yon * hiz * t, kutu, k + float3(0, 3, 0)); float3 yan = normalize(cross(yon, k - q)); float boy = .34 + .26 * r2; q += yon * p.y * boy + yan * p.x * .0036 * (1 + distance(q, k) * .10); o.ws = q; a *= saturate(distance(q, k) * .5 - .4) * saturate(1 - distance(q, k) / 14); if (_DS_YerKutu.w > .5 && q.y < DSYerKotu(q.xz)) a = 0;
                }
                else if (_Kip < 1.5)
                {
                    float3 kutu = float3(30, 15, 30); float hiz = .85 + .55 * r2; float3 q = r * kutu + (float3(0, -hiz, 0) + rz * .9) * t; q.xz += float2(sin(t * 1.1 + no), cos(t * .9 + no * 1.7)) * .35; q = Sar(q, kutu, k + float3(0, 2, 0)); float u = distance(q, k); float3 z = normalize(k - q), x = normalize(cross(float3(0, 1, 0), z)), y = cross(z, x); q += (x * p.x + y * (p.y - .5) * 2) * (.011 + .013 * r2) * (1 + u * .035); o.ws = q; a *= saturate(u * .7 - .5) * saturate(1.15 - u / 15);
                }
                else
                {
                    float2 kutu = 22; float z = frac(t * 1.9 + r2 * 7.1), dn = floor(t * 1.9 + r2 * 7.1); float2 xz = frac(r.xz + dn * float2(.618, .381)) * kutu; xz = k.xz + (frac((xz - k.xz) / kutu + .5) - .5) * kutu; float3 q = float3(xz.x, DSYerKotu(xz) + .02, xz.y); float3 yk = normalize(float3(k.x - q.x, 0, k.z - q.z)), x = float3(yk.z, 0, -yk.x); float b = .035 + .075 * z; q += x * p.x * b + float3(0, p.y * b * 1.5, 0); o.ws = q; a *= (1 - z) * saturate(1 - distance(q, k) / 12); if (_DS_YerKutu.w < .5) a = 0;
                }
                o.cs = TransformWorldToHClip(o.ws); o.uv = p.xy; o.c = half4(_Renk.rgb * isik, a); return o;
            }
            half4 f(G i) : SV_Target
            {
                half a = i.c.a; if (_Kip < .5) a *= (1 - i.uv.x * i.uv.x) * saturate(i.uv.y * 4) * saturate((1 - i.uv.y) * 3); else if (_Kip < 1.5) { float r = length(float2(i.uv.x, i.uv.y * 2 - 1)); a *= smoothstep(1, .35, r); } else { float x = abs(i.uv.x), y = i.uv.y; a *= smoothstep(.16, 0, abs(y - x * x * .9 - .05)) * smoothstep(1, .6, x); }
                return half4(DSSis(i.c.rgb, i.ws, i.cs) * GetPreExposureMultiplier(), a);
            }
            ENDHLSL
        }
    }
}
