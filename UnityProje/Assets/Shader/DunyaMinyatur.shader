// Yerlesimler, kopruler, gemiler ve esyalar (MeshRenderer). Sahip renkleri malzemede.
Shader "DS/DunyaMinyatur"
{
    Properties
    {
        [NoScaleOffset] _A("Albedo dizisi", 2DArray) = "" {}
        [NoScaleOffset] _N("Normal dizisi", 2DArray) = "" {}
        _SahipA("Sahip rengi A", Color) = (.17,.27,.50,1) _SahipB("Sahip rengi B", Color) = (.84,.85,.86,1) _Vurgu("Secim vurgusu", Color) = (0,0,0,0) _KarTut("Kar tutar", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #pragma target 4.5
        #include "DunyaOrtak.hlsl"
        #include "DunyaMinyatur.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _SahipA, _SahipB, _Vurgu;
        float _KarTut;
        CBUFFER_END
        struct A
        {
            float4 p : POSITION;
            float3 n : NORMAL;
            half4 c : COLOR;
            float2 uv : TEXCOORD0;
            float2 k : TEXCOORD1;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct G
        {
            float4 cs : SV_POSITION;
            float3 ws : TEXCOORD0;
            float3 n : TEXCOORD1;
            half4 c : COLOR;
            float2 uv : TEXCOORD2;
            nointerpolation float2 k : TEXCOORD3;
        };
        G vert(A v)
        {
            G o;
            UNITY_SETUP_INSTANCE_ID(v);
            o.ws = TransformObjectToWorld(v.p.xyz);
            o.n = TransformObjectToWorldNormal(v.n);
            o.cs = TransformWorldToHClip(o.ws);
            o.c = v.c;
            o.uv = v.uv;
            o.k = v.k;
            return o;
        }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            half4 frag(G i) : SV_Target
            {
                DYuzey y = DMinyatur(i.ws, i.n, i.c, i.uv, i.k, _SahipA.rgb, _SahipB.rgb, DTaban(i.ws.xz), _KarTut);
                half3 c = DKarKis(DIsik(i.cs, i.ws, y.N, y.al, y.pur, y.ao, 0), y.kar) + y.isima;
                half dip = saturate(1 - (i.ws.y - DunyaYuk(i.ws.xz)) * .55);
                half is = SAMPLE_TEXTURE2D(_DSD_BiyomDoku, sampler_LinearClamp, DunyaUV(i.ws.xz)).a;
                c += y.al * half3(1.0, .50, .17) * (is * _DSD_Gece.x * _DSD_Gece.y * (.35 + .75 * dip));
                half f = pow(1 - saturate(dot(y.N, GetWorldSpaceNormalizeViewDir(i.ws))), 2);
                c += _Vurgu.rgb * (_Vurgu.a * (.10 + .55 * f));
                return DSon(c, i.ws);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex vs
            #pragma fragment fs
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float4 vs(A v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                return DGolge(TransformObjectToWorld(v.p.xyz), TransformObjectToWorldNormal(v.n));
            }
            half4 fs() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fd
            #pragma multi_compile_instancing
            half fd(G i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fn
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 fn(G i) : SV_Target { return half4(PackNormalWSToTexture(normalize(i.n)), 0); }
            ENDHLSL
        }
    }
}
