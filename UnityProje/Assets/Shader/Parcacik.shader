Shader "DS/Parcacik"
{
    // _Tur: 0 duman/toz, 1 kivilcim, 2 halka, 3 duz, 4 yaprak/kar tanesi, 5 alev, 6 su damlasi halkasi
    Properties { _Tur("Tur", Float) = 0 _Ton("Ton", Color) = (1,1,1,1) [Enum(UnityEngine.Rendering.BlendMode)] _Kaynak("Src", Float) = 5 [Enum(UnityEngine.Rendering.BlendMode)] _Hedef("Dst", Float) = 10 [Enum(UnityEngine.Rendering.CompareFunction)] _ZT("ZTest", Float) = 4 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend [_Kaynak] [_Hedef] ZWrite Off Cull Off ZTest [_ZT]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex v
            #pragma fragment f
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Ortak.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Ton; float _Tur, _Kaynak, _Hedef, _ZT;
            CBUFFER_END
            struct A { float4 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct G { float4 cs : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; half3 i : TEXCOORD2; float2 rs : TEXCOORD3; };
            G v(A i)
            {
                G o; UNITY_SETUP_INSTANCE_ID(i); o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.c = i.c * _Ton; o.uv = i.uv; Light L = GetMainLight();
                o.i = L.color * (.30 + .30 * saturate(L.direction.y)) * DSGolgeKose(o.ws) + SampleSH(float3(0, 1, 0)) * .85; o.rs = frac(i.c.rg * 37.3 + i.c.a * 11.7); return o;
            }
            half4 f(G i) : SV_Target
            {
                float2 q = i.uv * 2 - 1; float r = length(q); half a; half3 c = i.c.rgb; float yum = 1;
                if (_Tur < .5 || _Tur > 4.5 && _Tur < 5.5) { float d = LinearEyeDepth(LoadSceneDepth(i.cs.xy), _ZBufferParams) - i.cs.w; yum = saturate(d * 2.2) * saturate((i.cs.w - .35) * 1.6); }
                if (_Tur < .5)
                {
                    float2 u = i.uv * .34 + i.rs; float g = SAMPLE_TEXTURE2D(_DS_Gurultu, sampler_LinearRepeat, u).r * .62 + SAMPLE_TEXTURE2D(_DS_Gurultu, sampler_LinearRepeat, u * 2.3 + .2).g * .38; a = saturate(1 - r); a = smoothstep(0, .62, a) * smoothstep(.34, .66, g + a * .30); c *= i.i * lerp(.82, 1.12, saturate(.5 - q.y * .35 + (g - .5) * 1.2));
                }
                else if (_Tur < 1.5) { a = pow(saturate(1 - r), 1.6); c *= 1 + 5 * pow(saturate(1 - r), 4); }
                else if (_Tur < 2.5) { a = smoothstep(.80, .87, r) * smoothstep(1, .95, r) + .16 * step(r, .85) * (.6 + .4 * sin(_Time.y * 4)); }
                else if (_Tur < 3.5) a = 1;
                else if (_Tur < 4.5) { float2 w = abs(float2(q.x * 1.7, q.y)); a = smoothstep(1, .82, w.x + w.y * w.y); c *= i.i * (.85 + .3 * step(q.x, 0)); }
                else if (_Tur < 5.5) { float g = SAMPLE_TEXTURE2D(_DS_Gurultu, sampler_LinearRepeat, i.uv * float2(.45, .30) + i.rs - float2(0, _Time.y * .45)).r; float k = saturate(1 - r) + (g - .5) * .95; a = smoothstep(.16, .60, k) * saturate(1.25 - i.uv.y * .4); c = lerp(half3(1, .20, .035), half3(1, .72, .30), smoothstep(.35, .95, k)) * i.c.rgb * 3.2; }
                else { a = smoothstep(.62, .80, r) * smoothstep(1, .86, r); c *= i.i; }
                a *= yum; return half4(DSSis(c, i.ws, i.cs) * GetPreExposureMultiplier(), a * i.c.a);
            }
            ENDHLSL
        }
    }
}
