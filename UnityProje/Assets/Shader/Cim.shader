Shader "DS/Cim"
{
    // Yordamsal cim: her hucre (4 m) ayni yaprak orgusunu cizer; konum, renk ve yogunluk kose golgelendiricisinde arazi dokularindan gelir. Kose: x yaprak no, y boy (0-1), z yan (-1..1)
    Properties
    {
        [NoScaleOffset] _Renk("Cimen rengi + yogunluk", 2D) = "gray" {}
        [NoScaleOffset] _Tur("R boy carpani, G uzun ot, B kuruluk", 2D) = "gray" {}
        _Kutu("Arazi kosesi, 1/boy", Vector) = (0,0,1,0)
        _Boy("Boy (m)", Float) = .30
        _En("En (m)", Float) = .0075
        _Uc("Uc acikligi", Float) = 1.55
        _Dip("Dip koyulugu", Float) = .42
    }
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Ortak.hlsl"
            TEXTURE2D(_Renk); TEXTURE2D(_Tur);
            CBUFFER_START(UnityPerMaterial)
            float4 _Kutu; float _Boy, _En, _Uc, _Dip;
            CBUFFER_END
            StructuredBuffer<float4> _Ornek;    // xz hucre kosesi, z hucre boyu
            int _OrnekBas; float4 _CimAyar;     // x menzil, y yakin yogunluk (yaprak/m2), z genislik carpani, w yogunluk carpani
            struct A { float3 p : POSITION; uint id : SV_InstanceID; };
            struct G { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; half4 c : COLOR; };
            float Yog(float u) { float t = u / _CimAyar.x; return _CimAyar.y * saturate(1 - t) * (.10 + .90 * exp(-u * .062)); }
            G Yok() { G o = (G)0; o.cs = float4(0, 0, -10, 1); return o; }
            G vert(A v)
            {
                float4 h = _Ornek[_OrnekBas + v.id]; float no = v.p.x; float2 t0 = h.xy + no * float2(.754877, .569840); float2 r = float2(DSZar(t0 * 1.37 + 3.1), DSZar(t0.yx * 1.91 + 7.7)); float2 xz = h.xy + r * h.z;
                // tutamlanma: yapraklarin bir kismi en yakin tutam merkezine cekilir
                float2 tm = floor(xz / .42); float2 mer = (tm + .2 + .6 * float2(DSZar(tm + 1.3), DSZar(tm + 6.1))) * .42; float cek = DSZar(tm + 2.7); xz = lerp(xz, mer, .62 * cek);
                float2 uv = (xz - _Kutu.xy) * _Kutu.z; if (any(uv < 0) || any(uv > 1)) return Yok(); half4 rn = SAMPLE_TEXTURE2D_LOD(_Renk, sampler_LinearClamp, uv, 0), tr = SAMPLE_TEXTURE2D_LOD(_Tur, sampler_LinearClamp, uv, 0);
                float u = distance(float3(xz.x, _WorldSpaceCameraPos.y, xz.y), _WorldSpaceCameraPos); float yog = Yog(u) * _CimAyar.w * h.z * h.z; float sira = no + .5; float zar = DSZar(t0 + 11.3);
                if (sira > yog || zar > saturate((rn.a - .16) * 1.30) * (1 - .62 * _DS_Kar * _DS_Kar)) return Yok();
                float buyu = saturate((yog - sira) / (yog * .22 + 1)); float en = _En * (1 + u * .075) * _CimAyar.z * lerp(.75, 1.35, DSZar(t0 + 4.4)); float boy = _Boy * (.55 + .75 * DSZar(t0 + 8.8)) * (.70 + .5 * cek) * tr.r * 2 * buyu; boy *= lerp(1, 2.1, tr.g * step(.55, DSZar(t0 + 13.7)));
                float3 k = float3(xz.x, DSYerKotu(xz), xz.y); float2 ez = DSEzme(xz); boy *= 1 - ez.x * .62; float kar = _DS_Kar; boy *= 1 - kar * lerp(.42, .72, DSZar(t0 + 21)); 
                float a = DSZar(t0 + 17.1) * 6.2831853; float2 d = float2(cos(a), sin(a)); float t = v.p.y; float eg = lerp(.18, .75, DSZar(t0 + 19.9)) + ez.x * 1.4 + kar * .4;
                // ruzgar dalgasi
                float2 rd = _DS_Ruzgar.xy; float dalga = DSGurultuL(xz * .016 - rd * _Time.y * .035 * _DS_Ruzgar.w, 0).r; dalga = saturate((dalga - .34) * 2.6); float tit = sin(_Time.y * 6.5 + zar * 40) * .06; float2 yat = d * eg * .55 + rd * (dalga * .85 + .10 + tit) * _DS_Ruzgar.z * (1 - ez.x);
                float3 y = normalize(float3(yat.x * t, 1, yat.y * t)); float3 orta = k + float3(yat.x * t * t, t * (1 - .22 * dot(yat, yat) * t), yat.y * t * t) * boy; float3 bak = normalize(_WorldSpaceCameraPos - k); float3 yan = normalize(lerp(float3(-d.y, 0, d.x), normalize(cross(y, bak)), .55));
                float3 ws = orta + yan * v.p.z * en * (1 - t * .85); ws.y -= .015; G o; o.ws = ws; o.cs = TransformWorldToHClip(ws);
                float3 egn = float3(d.x, 0, d.y) * .35 + yan * v.p.z * .55; o.n = normalize(float3(0, 1, 0) + egn + float3(yat.x, 0, yat.y) * .25);
                // renk: dipte zemin rengi, ucta acik; uzakta zemine yaklasir
                half3 c = rn.rgb; half rs = DSZar(t0 + 23.5); half3 kuru = half3(.34, .27, .12); c = lerp(c, kuru * (dot(c, half3(.3, .6, .1)) / .25 + .25), saturate(tr.b * .8 + (rs - .80) * 1.6)); c *= lerp(.82, 1.22, rs) * lerp(.86, 1.12, cek);
                half uz = saturate(u / _CimAyar.x); half uc = lerp(_Dip, _Uc, pow(t, 1.15)); c *= lerp(uc, 1.02, uz * .75); half isl = _DS_Islak; c *= 1 - isl * .28; c = lerp(c, KAR_RENK, saturate(kar * 1.25 * (t * .9 + .12) - rs * .35 + uz * .15 * kar));
                half ao = lerp(.40 + .60 * t, 1, uz * .7); o.c = half4(c, ao); 
                o.n = normalize(lerp(o.n, float3(0, 1, 0), uz * .5)); half g = DSGolgeKose(k + float3(0, .10, 0)); o.c.a = ao; o.n *= .25 + .75 * g; return o;     // golge normal boyunda tasinir
            }
            half4 frag(G i) : SV_Target
            {
                float L = length(i.n); half g = saturate((L - .25) / .75); return DSBitkiIsik(i.cs, i.ws, i.n / max(L, .01), i.c.rgb, g, i.c.a, .62, .28 + _DS_Islak * .16);
            }
            ENDHLSL
        }
    }
}
