// Parcacik puflari: duman/toz (0: normalli, isikli), alev/kor (1: toplamali), bulut (2: genis, yakinda kaybolan).
Shader "DS/DunyaDuman"
{
    Properties { [NoScaleOffset] _Doku("2x2 puf: xy normal, z yukseklik, w alfa", 2D) = "white" {} _Tur("Tur", Float) = 0 [Enum(UnityEngine.Rendering.BlendMode)] _Hedef("Dst", Float) = 10 _Isik("Parlaklik", Float) = 1 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha [_Hedef] ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "DunyaOrtak.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_Doku);
            SAMPLER(sampler_Doku);
            CBUFFER_START(UnityPerMaterial)
            float _Tur, _Hedef, _Isik;
            CBUFFER_END
            struct A
            {
                float4 p : POSITION;
                half4 c : COLOR;
                float2 uv : TEXCOORD0;
                float2 ek : TEXCOORD1;
            };
            struct G
            {
                float4 cs : SV_POSITION;
                half4 c : COLOR;
                float2 uv : TEXCOORD0;
                float3 ws : TEXCOORD1;
                float4 sp : TEXCOORD2;
                float2 r : TEXCOORD3;
            };
            G vert(A v)
            {
                G o;
                o.ws = TransformObjectToWorld(v.p.xyz);
                o.cs = TransformWorldToHClip(o.ws);
                o.c = v.c;
                o.uv = v.uv;
                o.sp = ComputeScreenPos(o.cs);
                o.r = v.ek;
                return o;
            }
            half4 frag(G i) : SV_Target
            {
                half4 d = SAMPLE_TEXTURE2D(_Doku, sampler_Doku, i.uv);
                half a = d.a * i.c.a;
                float2 s = i.sp.xy / i.sp.w;
                float z = LinearEyeDepth(SampleSceneDepth(s), _ZBufferParams) - i.sp.w;
                a *= saturate(z * (_Tur > 1.5 ? .12 : 1.4));
                half3 c = i.c.rgb;
                if (_Tur > .5 && _Tur < 1.5)
                {
                    half h = d.a * d.b;
                    c = c * (.5 + 2.6 * h * h) * _Isik;
                    a = saturate(a * 1.3);
                    return half4(DSis(c, i.ws) * GetPreExposureMultiplier(), a);
                }
                half2 q = d.xy * 2 - 1;
                float3 V = GetWorldSpaceNormalizeViewDir(i.ws);
                float3 R = normalize(cross(float3(0, 1, 0), V)), U = cross(V, R);
                half3 N = normalize(R * q.x * 1.4 + U * q.y * 1.4 + V * .7);
                half nl = saturate(dot(N, _MainLightPosition.xyz) * .62 + .42);
                c *= SampleSH(N) * 1.05 + _MainLightColor.rgb * nl * .85;
                if (_Tur > 1.5)
                {
                    a *= smoothstep(240, 420, _DSD_Odak.z);
                    c *= 1.45;
                }
                return half4(DSis(c, i.ws) * GetPreExposureMultiplier(), a);
            }
            ENDHLSL
        }
    }
}
