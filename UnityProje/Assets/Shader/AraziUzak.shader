Shader "DS/AraziUzak"
{
    // Oyun alani disindaki tepeler ve siradaglar: tek orgu, egim + yukseklikle ot / orman / kaya / kar.
    Properties
    {
        [NoScaleOffset] _KatmanA("Albedo+yukseklik", 2DArray) = "" {}
        [NoScaleOffset] _KatmanN("Normal+puruzsuzluk+ao", 2DArray) = "" {}
        [NoScaleOffset] _UfukNormal("Ufuk normali", 2D) = "gray" {}
        _Kutu("Ufuk kosesi, 1/boy", Vector) = (0,0,1,0)
        _KayaTon("Kaya tonu", Color) = (1,1,1,1)
        _ToprakTon("Toprak tonu", Color) = (1,1,1,1)
        _UzakTon("Uzak orman tonu", Color) = (.045,.065,.030,1)
        _CimUzak("Cim halkasi", Float) = 90
        _KarCizgi("Kar cizgisi", Float) = 180
        _Orman("Orman orani", Float) = .5
    }
    SubShader
    {
        Tags { "Queue"="Geometry-90" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #pragma target 4.5
        #include "Arazi.hlsl"
        struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; };   // c.rgb cimen rengi, a orman
        struct G { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; half4 c : COLOR; };
        G vert(A v) { G o; o.ws = TransformObjectToWorld(v.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(v.n); o.c = v.c; return o; }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            half4 frag(G i) : SV_Target
            {
                float3 ws = i.ws; half4 u = SAMPLE_TEXTURE2D(_UfukNormal, sampler_LinearClamp, (ws.xz - _Kutu.xy) * _Kutu.z); float3 N; N.xz = u.xy * 2 - 1; N.y = sqrt(saturate(1 - dot(N.xz, N.xz)));
                half4 n = DSGurultu(ws.xz * .0042), n2 = DSGurultu(ws.xz * .023 + ws.y * .011), n3 = DSGurultu(ws.xz * .11);
                // ince ayrinti: kayalikta sirt/olukla parcalanan yuzey
                float3 e = float3(n2.r - DSGurultu(ws.xz * .023 + ws.y * .011 + float2(.012, 0)).r, 0, n2.r - DSGurultu(ws.xz * .023 + ws.y * .011 + float2(0, .012)).r); float kay = smoothstep(.84, .70, N.y + (n2.r - .5) * .16);
                float3 Nd = normalize(N + e * lerp(2.0, 5.0, kay) + float3(n3.g - .5, 0, n3.r - .5) * .45 * kay);
                float3 w = pow(abs(N), 4); w /= w.x + w.y + w.z; float s = .021; half3 k = SAMPLE_TEXTURE2D_ARRAY(_KatmanA, sampler_KatmanA, ws.zy * s, K_KAYA).rgb * w.x + SAMPLE_TEXTURE2D_ARRAY(_KatmanA, sampler_KatmanA, ws.xz * s, K_KAYA).rgb * w.y + SAMPLE_TEXTURE2D_ARRAY(_KatmanA, sampler_KatmanA, ws.xy * s, K_KAYA).rgb * w.z;
                half tab = DSGurultu(float2(ws.y * .013 + n2.r * .25, n.r)).r;      // yatay tabakalar
                half3 ot = i.c.rgb * i.c.rgb * lerp(.62, 1.30, n.r * .5 + n3.g * .5); half3 kaya = k * _KayaTon.rgb * lerp(.55, 1.20, tab * .6 + n2.g * .4) * lerp(.55, 1.15, u.b);
                half or = saturate(i.c.a * 1.5 + (n2.r - .5) * 1.6 + (n3.a - .5) * .5) * smoothstep(.62, .80, N.y) * _Orman; half3 orman = _UzakTon.rgb * lerp(.45, 1.55, n3.a * .6 + n3.g * .4);
                half3 al = lerp(lerp(ot, orman, or), kaya, kay); Nd = normalize(Nd + float3(n3.r - .5, 0, n3.a - .5) * or * 1.4);
                // kar: yukseklik + egim; sirtlar ruzgarla acilir, oluklar dolar
                half kr = smoothstep(_KarCizgi - 40, _KarCizgi + 70, ws.y + (n2.r - .5) * 110 + (n.r - .5) * 90 + (.5 - u.a) * 60) * smoothstep(.50, .74, N.y + (n3.g - .5) * .34 + (n2.r - .5) * .22); kr = max(kr, DSKarOran(ws, N, 0) * (1 - or * .55));
                al = lerp(al, KAR_RENK, kr); return DSIsik(i.cs, ws, Nd, al, 0, lerp(.08, .25, kr), lerp(.55, 1, u.b) * lerp(1, .85, or), 0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fd
            half fd(G i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fn
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 fn(G i) : SV_Target { return half4(PackNormalWSToTexture(normalize(i.n)), 0); }
            ENDHLSL
        }
    }
}
