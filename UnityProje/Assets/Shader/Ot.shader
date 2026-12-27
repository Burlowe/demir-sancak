Shader "DS/Ot"
{
    Properties { _Dip("Dip rengi", Color) = (.10,.14,.05,1) _Uc("Uc rengi", Color) = (.42,.50,.20,1) _Kuru("Kuru ton", Color) = (.55,.48,.26,1) _Boy("Boy", Float) = .42 _Uzak("Kaybolma", Float) = 70 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" }
        Cull Off
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Ortak.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Dip, _Uc, _Kuru; float _Boy, _Uzak;
            CBUFFER_END
            float4 _DS_Ezen[24]; int _DS_EzenSayi;
            struct A { float4 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct G { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; half4 c : COLOR; };
            G vert(A v)
            {
                G o; UNITY_SETUP_INSTANCE_ID(v); float3 k = TransformObjectToWorld(float3(0, 0, 0)); float rs = frac(sin(dot(k.xz, float2(12.9898, 78.233))) * 43758.5); float uz = distance(k, _WorldSpaceCameraPos); float sol = 1 - smoothstep(_Uzak * .62, _Uzak * (.72 + .28 * rs), uz);
                float3 p = v.p.xyz; float t = v.uv.y; float3 ws = TransformObjectToWorld(p * float3(1, _Boy * sol, 1)); float leke = sin(k.x * .13) * sin(k.z * .17 + 1.3) * .5 + .5;
                ws += RuzgarSapma(k, t * t * .20 * _Boy, t * .012, v.c.b);
                for (int e = 0; e < _DS_EzenSayi; e++) { float3 d = ws - _DS_Ezen[e].xyz; float m = saturate(1 - length(d.xz) / _DS_Ezen[e].w); ws.xz += normalize(d.xz + 1e-3) * m * .30 * t; ws.y -= m * t * _Boy * .75; }
                o.ws = ws; o.cs = TransformWorldToHClip(ws); o.n = normalize(TransformObjectToWorldNormal(float3(0, 1, 0)) + float3(p.x, 0, p.z) * .6); half3 uc = lerp(_Uc.rgb, _Kuru.rgb, saturate(leke * .8 + rs * .35 - .30)); o.c = half4(lerp(_Dip.rgb, uc, t) * (.85 + .3 * v.c.b), .35 + .65 * t); return o;
            }
            half4 frag(G i) : SV_Target
            {
                Light L = GetMainLight(TransformWorldToShadowCoord(i.ws, false)); float3 V = GetWorldSpaceNormalizeViewDir(i.ws); half g = pow(saturate(dot(V, -L.direction)), 4) * i.c.a * L.shadowAttenuation;
                return DSIsik(i.cs, i.ws, normalize(i.n), i.c.rgb, 0, .18, i.c.a, i.c.rgb * L.color * g * .55);
            }
            ENDHLSL
        }
    }
}
