Shader "Hidden/DS/Ezme"
{
    // Ezilme haritasi: 0. gecis yavas geri kalkma, 1. gecis askerlerin bastigi yerleri isler (R).
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            Blend Zero SrcAlpha
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex v
            #pragma fragment f
            float _Solma;
            float4 v(uint id : SV_VertexID) : SV_POSITION { return float4(float2((id << 1) & 2, id & 2) * 2 - 1, 0, 1); }
            float4 f() : SV_Target { return float4(0, 0, 0, _Solma); }
            ENDHLSL
        }
        Pass
        {
            BlendOp Max Blend One One
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex v
            #pragma fragment f
            StructuredBuffer<float4> _Basilan;      // xz dunya, z yaricap, w guc
            float4 _DS_EzmeKutu;
            struct G { float4 p : SV_POSITION; float2 q : TEXCOORD0; float g : TEXCOORD1; };
            G v(uint id : SV_VertexID)
            {
                static const float2 K[6] = { float2(-1, -1), float2(1, -1), float2(1, 1), float2(-1, -1), float2(1, 1), float2(-1, 1) }; G o; float4 b = _Basilan[id / 6]; o.q = K[id % 6]; float2 uv = (b.xy + o.q * b.z - _DS_EzmeKutu.xy) * _DS_EzmeKutu.z; o.p = float4(uv * 2 - 1, 0, 1);
                #if UNITY_UV_STARTS_AT_TOP
                o.p.y = -o.p.y;
                #endif
                o.g = b.w; return o;
            }
            float4 f(G i) : SV_Target { float a = saturate(1 - dot(i.q, i.q)); return float4(sqrt(a) * i.g, a * i.g, 0, 0); }
            ENDHLSL
        }
    }
}
