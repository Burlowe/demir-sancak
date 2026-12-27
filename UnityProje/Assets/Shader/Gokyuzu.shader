Shader "DS/Gokyuzu"
{
    // Gok: renk gecisi, gunes/ay diski ve halesi, yildizlar, pisirilmis hacimsel bulutlar (Gok.cs), ince yuksek bulut, kapali hava tavani.
    Properties
    {
        _Tepe("Tepe", Color) = (.16,.32,.62,1) _Ufuk("Ufuk", Color) = (.72,.78,.84,1) _Alt("Alt", Color) = (.42,.44,.44,1) _Gunes("Gunes", Color) = (1,.86,.62,1)
        [NoScaleOffset] _BulutDoku("Pisirilmis bulut", 2D) = "black" {}
        [NoScaleOffset] _Gurultu("Gurultu", 2D) = "black" {}
        _BulutIsik("Bulut aydinligi", Color) = (1,.97,.92,1) _BulutOrtam("Bulut golgesi", Color) = (.46,.54,.68,1)
        _GunesYon("Gunes yonu", Vector) = (.4,.5,.6,0) _AyYon("Ay yonu", Vector) = (-.3,.6,.4,0)
        _Hale("Hale", Float) = 1 _Gece("Gece", Range(0,1)) = 0 _Ince("Ince bulut", Range(0,1)) = .35 _Tavan("Kapali tavan", Range(0,1)) = 0 _Donus("Donus hizi", Float) = .0011 _Disk("Gunes diski", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex v
            #pragma fragment f
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BulutDoku); SAMPLER(sampler_BulutDoku); TEXTURE2D(_Gurultu);
            CBUFFER_START(UnityPerMaterial)
            half4 _Tepe, _Ufuk, _Alt, _Gunes, _BulutIsik, _BulutOrtam; float4 _GunesYon, _AyYon; float _Hale, _Gece, _Ince, _Tavan, _Donus, _Disk;
            CBUFFER_END
            float4 _DS_Sis, _DS_UfukRenk, _DS_UfukGunes, _DS_GunesYon;
            struct G { float4 p : SV_POSITION; float3 d : TEXCOORD0; };
            G v(float4 p : POSITION) { G o; o.p = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            float h(float2 p) { p = frac(p * float2(.1031, .1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 7.13); }
            half3 Ufuk(float3 V) { if (_DS_Sis.x <= 0) return _Ufuk.rgb; half g = saturate(dot(normalize(V.xz + 1e-5), normalize(_DS_GunesYon.xz + 1e-5)) * .5 + .5); return lerp(_DS_UfukRenk.rgb, _DS_UfukGunes.rgb, pow(g, _DS_UfukGunes.a)); }
            half3 Yildiz(float3 d)
            {
                float3 a = abs(d); float2 q = a.y > a.x && a.y > a.z ? d.xz / a.y : a.x > a.z ? d.yz / a.x + 3 : d.xy / a.z + 7; q *= 125; float2 c = floor(q); float r = h(c); float2 o = float2(h(c + 5.3), h(c + 9.1)) * .7 + .15; float m = smoothstep(.09 + .09 * r, .0, length(frac(q) - o)) * step(.915, r);
                float p = pow(saturate((r - .915) * 11.8), 4) * 2.4 + .20; return m * p * lerp(half3(.72, .82, 1), half3(1, .88, .70), h(c + 2.2)) * (.8 + .2 * sin(_Time.y * 3 + r * 90));
            }
            half3 Ay(float3 d, float3 A)
            {
                float g = dot(d, A); if (g < .9985) return pow(saturate(g), 900) * half3(.30, .36, .46) + pow(saturate(g), 40) * half3(.030, .040, .058); float3 x = normalize(cross(float3(0, 1, 0), A)), y = cross(A, x); float2 q = float2(dot(d, x), dot(d, y)) / .030; float r = length(q); float leke = SAMPLE_TEXTURE2D_LOD(_Gurultu, sampler_LinearRepeat, q * .16 + .3, 0).b; float ice = SAMPLE_TEXTURE2D_LOD(_Gurultu, sampler_LinearRepeat, q * .4, 0).r;
                return smoothstep(1.02, .97, r) * half3(1.35, 1.38, 1.40) * lerp(.50, 1.08, smoothstep(.36, .60, leke * .7 + ice * .3)) + pow(saturate(g), 900) * half3(.30, .36, .46);
            }
            half4 f(G i) : SV_Target
            {
                float3 d = normalize(i.d), L = normalize(_GunesYon.xyz); float u = saturate(d.y); half3 uf = Ufuk(d); half3 c = lerp(uf, _Tepe.rgb, 1 - exp(-u * 4.2)); c = lerp(c, _Tepe.rgb * .80, u * u * .5); float g = saturate(dot(d, L));
                c += _Gunes.rgb * (pow(g, 5) * .07 + pow(g, 40) * .16 + pow(g, 400) * .55) * _Hale * (1 - _Tavan * .8);
                if (_Gece > .01) c += (Yildiz(d) * saturate(u * 5) * (1 - _Tavan) + Ay(d, normalize(_AyYon.xyz)) * (1 - _Tavan * .92)) * _Gece;
                half3 disk = _Gunes.rgb * smoothstep(.99985, .99992, g) * 26 * _Disk * (1 - _Tavan);
                if (d.y > .002)
                {
                    // yuksek ince bulut
                    float2 q = d.xz / (d.y + .22); float2 k = q * .19 + _Time.y * .0010; float wx = SAMPLE_TEXTURE2D_LOD(_Gurultu, sampler_LinearRepeat, k * .7 + .4, 0).b; k += (wx - .5) * .35; float a = SAMPLE_TEXTURE2D_LOD(_Gurultu, sampler_LinearRepeat, k * float2(.8, 1.5), 0).r, b = SAMPLE_TEXTURE2D_LOD(_Gurultu, sampler_LinearRepeat, k * float2(2.1, 4.6) + a * .2, 0).r; float m = smoothstep(.54, .84, a * .66 + b * .36) * _Ince * saturate(d.y * 5); c = lerp(c, _BulutIsik.rgb * 1.02 + _Gunes.rgb * pow(g, 12) * .5, m * .62);
                    // pisirilmis bulut kubbesi: yavas doner, kenari ince gurultuyle keskinlesir
                    float az = atan2(d.x, d.z) / 6.2831853 + _Time.y * _Donus * .01, el = pow(asin(u) / 1.5707963, .75); float2 uv = float2(az, el); float2 gx = ddx(d.xz), gy = ddy(d.xz); half4 t = SAMPLE_TEXTURE2D_LOD(_BulutDoku, sampler_BulutDoku, uv, 0);
                    float ek = SAMPLE_TEXTURE2D_LOD(_Gurultu, sampler_LinearRepeat, uv * float2(23, 7), 0).r - .5; half al = saturate(t.a + ek * .40 * t.a * (1 - t.a) * 2.2); al = smoothstep(.02, .95, al);
                    float faz = .72 + 1.9 * pow(g, 10) * (1 - t.a * .55) + .35 * pow(g, 3); half3 bc = _BulutIsik.rgb * t.r * faz * 1.75 + _BulutOrtam.rgb * (t.g * .92 + ek * .10); float uz = exp(-d.y * 13); bc = lerp(bc, uf, uz * .80); al *= smoothstep(.0, .07, d.y); c = lerp(c, bc, al); disk *= 1 - al;
                    if (_Tavan > .001) { float n1 = SAMPLE_TEXTURE2D_LOD(_Gurultu, sampler_LinearRepeat, q * .10 + _Time.y * .0012, 0).r, n2 = SAMPLE_TEXTURE2D_LOD(_Gurultu, sampler_LinearRepeat, q * .31 - _Time.y * .0017 + n1 * .1, 0).r; half3 tv = lerp(_BulutOrtam.rgb * .82, _BulutIsik.rgb * .92, saturate(n1 * .8 + n2 * .7 - .28)); c = lerp(c, lerp(tv, uf, exp(-d.y * 5.5)), _Tavan * .94); }
                }
                c += disk; c = lerp(c, lerp(uf, _Alt.rgb, saturate(-d.y * 4)), smoothstep(.004, -.03, d.y)); return half4(c * GetCurrentExposureMultiplier(), 1);
            }
            ENDHLSL
        }
    }
}
