Shader "DS/Huzme"
{
    // Agac araliklarindan suzulen isik huzmesi: gunes yonune yatik, kameraya donen saydam serit. Ornek: xyz yer, w genislik.
    Properties { _Guc("Guc", Float) = .10 _Uzun("Boy (m)", Float) = 17 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex v
            #pragma fragment f
            #include "Ortak.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Guc, _Uzun;
            CBUFFER_END
            StructuredBuffer<float4> _Ornek;
            struct A { float3 p : POSITION; float2 uv : TEXCOORD0; uint id : SV_InstanceID; };
            struct G { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; half g : TEXCOORD2; };
            G v(A i)
            {
                G o; float4 q = _Ornek[i.id]; float3 L = normalize(float3(_DS_GunesYon.x, max(_DS_GunesYon.y, .28), _DS_GunesYon.z)); float3 p = q.xyz + L * (i.uv.y * _Uzun - .5); float3 k = _WorldSpaceCameraPos - p; float3 x = normalize(cross(L, k)); p += x * (i.uv.x - .5) * q.w * (1 + i.uv.y * .5); o.ws = p; o.cs = TransformWorldToHClip(p); o.uv = i.uv;
                float u = length(_WorldSpaceCameraPos - q.xyz); float3 V = normalize(k); o.g = saturate((u - 4) * .12) * saturate((95 - u) * .03) * (.06 + .94 * pow(saturate(dot(V, -L) * .5 + .5), 3)) * (.6 + .4 * sin(_Time.y * .35 + q.x * 3)); return o;
            }
            half4 f(G i) : SV_Target
            {
                float x = abs(i.uv.x * 2 - 1); float toz = SAMPLE_TEXTURE2D(_DS_Gurultu, sampler_LinearRepeat, float2(i.uv.x * .35 + i.ws.x * .02, i.uv.y * .12 - _Time.y * .006)).r; float d = LinearEyeDepth(LoadSceneDepth(i.cs.xy), _ZBufferParams) - i.cs.w; half a = pow(saturate(1 - x), 2.4) * smoothstep(0, .12, i.uv.y) * smoothstep(1, .45, i.uv.y) * saturate(d * .5) * lerp(.35, 1.25, toz);
                return half4(_MainLightColor.rgb * a * i.g * _Guc * GetPreExposureMultiplier(), 0);
            }
            ENDHLSL
        }
    }
}
