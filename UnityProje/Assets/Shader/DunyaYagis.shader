// Yagmur ve kar: tamponsuz, kamera odagi cevresinde sarilan kutuda parcaciklar (RenderPrimitives).
Shader "DS/DunyaYagis"
{
    Properties { _Kar("0 yagmur 1 kar", Float) = 0 _Guc("Siddet", Range(0,1)) = 1 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+40" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "DunyaOrtak.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Kar, _Guc;
            CBUFFER_END
            float4 _Kutu;   // xyz merkez, w yari boy
            struct G
            {
                float4 cs : SV_POSITION;
                float2 uv : TEXCOORD0;
                half a : TEXCOORD1;
            };
            float3 H3(uint n)
            {
                n = (n << 13u) ^ n;
                n = n * (n * n * 15731u + 789221u) + 1376312589u;
                uint3 k = n * uint3(n, n * 16807u, n * 48271u);
                return float3(k & 0x7fffffffu) / float(0x7fffffff);
            }
            G vert(uint id : SV_VertexID)
            {
                G o;
                uint q = id / 6u, k = id % 6u;
                float2 u = float2(k == 1 || k == 2 || k == 4, k == 2 || k == 4 || k == 5);
                float3 h = H3(q), h2 = H3(q + 77777u);
                float R = _Kutu.w;
                float t = _Time.y;
                float3 hz = _Kar > .5 ? float3(_DS_Ruzgar.x * .05, -(.10 + .07 * h2.x), _DS_Ruzgar.y * .05) : float3(_DS_Ruzgar.x * .16, -(1.5 + .5 * h2.x), _DS_Ruzgar.y * .16);
                float3 p = h * 2 + hz * t;
                if (_Kar > .5) p.xz += float2(sin(t * .9 + h2.y * 40), cos(t * .7 + h2.z * 40)) * .022;
                float3 m = _Kutu.xyz / R;
                p = (frac((p - m) * .5) * 2 - 1) * R + _Kutu.xyz;
                float d = distance(p, _WorldSpaceCameraPos);
                float3 V = normalize(_WorldSpaceCameraPos - p);
                float px = d * .00052;
                float3 ws;
                if (_Kar > .5)
                {
                    float3 X = normalize(cross(float3(0, 1, 0), V)), Y = cross(V, X);
                    float s = max(px * 2.3, R * .0011) * (.7 + 1.1 * h2.z);
                    ws = p + (X * (u.x * 2 - 1) + Y * (u.y * 2 - 1)) * s;
                }
                else
                {
                    float3 Y = normalize(hz), X = normalize(cross(Y, V));
                    ws = p + X * (u.x * 2 - 1) * px * .85 + Y * (u.y - .5) * R * (.045 + .03 * h2.y);
                }
                o.cs = TransformWorldToHClip(ws);
                o.uv = u * 2 - 1;
                o.a = step(h2.y, _Guc) * smoothstep(1, .75, max(max(abs(p.x - _Kutu.x), abs(p.z - _Kutu.z)), abs(p.y - _Kutu.y)) / R) * smoothstep(R * .12, R * .35, d) * (1 - DKenar(p.xz) * .7);
                return o;
            }
            half4 frag(G i) : SV_Target
            {
                half3 l = SampleSH(half3(0, 1, 0)) + _MainLightColor.rgb * .45;
                half a = _Kar > .5 ? smoothstep(1, .35, length(i.uv)) * .88 : (1 - abs(i.uv.x)) * (1 - i.uv.y * i.uv.y) * .30;
                return half4((_Kar > .5 ? half3(1, 1, 1) : half3(.78, .86, .95)) * l * GetPreExposureMultiplier(), a * i.a);
            }
            ENDHLSL
        }
    }
}
