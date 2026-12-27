Shader "DS/Su"
{
    // Dere: akis boyunca kayan dalga, derinlige gore renk, kiyi kopugu, yagmur halkasi; _Buz 1: donmus yuzey.
    Properties { _Sig("Sig", Color) = (.20,.27,.20,.50) _Derin("Derin", Color) = (.045,.105,.105,.95) _Akis("Akis (xz) hiz", Vector) = (1,0,0,0) _Buz("Buz", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex v
            #pragma fragment f
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Ortak.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Sig, _Derin; float4 _Akis; float _Buz;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct G { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float4 sp : TEXCOORD1; float2 uv : TEXCOORD2; };     // uv: x akis boyunca (m), y kiyidan kiyiya (-1..1)
            float D(float2 q) { float t = _Time.y; return DSGurultu(q * float2(.05, .11) - float2(t * .040, 0)).r * .60 + DSGurultu(q * float2(.13, .21) - float2(t * .095, t * .01)).r * .28 + DSGurultu(q * float2(.31, .43) - float2(t * .21, -t * .03)).r * .12; }
            G v(A i) { G o; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.sp = ComputeScreenPos(o.cs); o.uv = i.uv; return o; }
            half4 f(G i) : SV_Target
            {
                float2 q = i.uv * float2(1, 7.5); float e = .06, a = D(q), ax = a - D(q + float2(e, 0)), ay = a - D(q + float2(0, e)); float uz = saturate(1 - i.sp.w / 90); float g = .05 + .16 * uz; float3 N = normalize(float3(ax * g / e * .32, 1, ay * g / e * .32));
                float2 s = i.sp.xy / i.sp.w; float d = LinearEyeDepth(SampleSceneDepth(s), _ZBufferParams) - i.sp.w; float der = saturate(d * .62); half4 c = lerp(_Sig, _Derin, der); half pur = .95;
                if (_DS_Yagmur > .01) { float2 r = 0; [unroll] for (int k = 0; k < 2; k++) { float2 p = i.ws.xz * (k ? 2.3 : 1.7) + k * 5.1, cc = floor(p), ff = frac(p) - .5; float z = DSZar(cc + k), t = frac(_Time.y * 1.5 + z); float L = length(ff); r += ff / (L + .001) * sin((L - t * .45) * 60) * smoothstep(.09, 0, abs(L - t * .45)) * (1 - t); } N = normalize(N + float3(r.x, 0, r.y) * .35 * _DS_Yagmur * uz); }
                float kop = saturate(1 - d * 5) * smoothstep(.46, .70, a + saturate(1 - d * 11) * .12) * .75 + smoothstep(.60, .72, D(q * 1.7 + 3)) * .30 * (1 - der); half al = saturate(max(c.a * saturate(d * 5), kop));
                if (_Buz > .01) { half4 n = DSGurultu(i.ws.xz * .09), n2 = DSGurultu(i.ws.xz * .43); half cat = smoothstep(.030, .0, abs(n.r - .5)) * .6 + smoothstep(.022, 0, abs(n2.r - .48)) * .35; half3 bz = lerp(half3(.16, .26, .32), half3(.46, .57, .64), saturate(n2.g * .9 + der * -.3)) + cat * .25; half kr = smoothstep(.46, .66, n.b * .6 + n2.r * .5 + saturate(1 - d * 1.4) * .4); bz = lerp(bz, KAR_RENK, kr); c.rgb = lerp(c.rgb, bz, _Buz); al = lerp(al, 1, _Buz); N = normalize(lerp(N, float3((n2.g - .5) * .16, 1, (n2.r - .5) * .16), _Buz)); pur = lerp(pur, lerp(.86, .25, kr), _Buz); kop *= 1 - _Buz; }
                half4 o = DSIsik(i.cs, i.ws, N, lerp(c.rgb, half3(.72, .76, .76), kop), 0, lerp(pur, .3, kop), 1, 0); o.a = al; return o;
            }
            ENDHLSL
        }
    }
}
