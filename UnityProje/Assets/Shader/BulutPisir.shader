Shader "Hidden/DS/BulutPisir"
{
    // Hacimsel bulutlari bir kez ust yarim kureye pisirir (Gok.cs). Cikis: R dogrudan isik, G ortam isigi, B yogunluk kenari, A ortuculuk. Boylece kare basina yalniz tek doku okunur.
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex v
            #pragma fragment f
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE3D(_Gurultu3); TEXTURE2D(_Gurultu2);
            float4 _Dilim;      // x,y: hedefteki u araligi
            float4 _Bulut;      // x kapalilik, y yogunluk, z taban (m), w tavan (m)
            float4 _Isik;       // isigin geldigi yon, w tohum
            float4 _Sekil;      // x yatay olcek, y asindirma, z yigin (kumulus) 0-1, w adim
            struct G { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            G v(uint id : SV_VertexID) { G o; o.uv = float2((id << 1) & 2, id & 2); o.p = float4(o.uv * 2 - 1, 0, 1); o.uv.y = 1 - o.uv.y; o.uv.x = lerp(_Dilim.x, _Dilim.y, o.uv.x); return o; }
            static const float R = 600000;      // egrilik: ufka dogru bulutlar alcalir
            float Yuk(float3 p) { return (length(p + float3(0, R, 0)) - R - _Bulut.z) / (_Bulut.w - _Bulut.z); }
            float Yogunluk(float3 p, bool ince)
            {
                float h = Yuk(p); if (h < 0 || h > 1) return 0; float2 q = p.xz * _Sekil.x + _Isik.w; float2 hava = SAMPLE_TEXTURE2D_LOD(_Gurultu2, sampler_LinearRepeat, q * .23, 1).rb; float ort = saturate((hava.x * .62 + hava.y * .52 - (1 - _Bulut.x)) / max(_Bulut.x * .62, .05));
                float tavan = lerp(.35, 1, ort) ; float prof = saturate(h / .10) * saturate((tavan - h) / (tavan * lerp(.75, .45, _Sekil.z))); float3 s = float3(p.x, p.y * 1.15, p.z) * _Sekil.x * 2.1 + _Isik.w; float4 n = SAMPLE_TEXTURE3D_LOD(_Gurultu3, sampler_LinearRepeat, s, 0);
                float d = saturate(n.r * .95 + ort * 1.35 - .98 + (n.g - .5) * .30) * prof * saturate(ort * 4); if (d <= 0) return 0;
                if (ince) { float4 e = SAMPLE_TEXTURE3D_LOD(_Gurultu3, sampler_LinearRepeat, s * 4.7 + n.g * .15, 0), e2 = SAMPLE_TEXTURE3D_LOD(_Gurultu3, sampler_LinearRepeat, s * 13.1, 0); float k = lerp(e.b, 1 - e.b, saturate(1 - h * 3)) * .65 + e2.a * .35; d = saturate(d - (1 - k) * _Sekil.y * (1 - d * .8)); }
                return d * _Bulut.y;
            }
            float2 Kabuk(float3 d, float r) { float b = d.y * R, c = R * R - (R + r) * (R + r); float k = b * b - c; float s = sqrt(max(k, 0)); return float2(-b - s, -b + s); }
            float4 f(G i) : SV_Target
            {
                float el = pow(i.uv.y, 1.3333) * 1.5707963, az = i.uv.x * 6.2831853; float3 d = float3(cos(el) * sin(az), sin(el), cos(el) * cos(az)); float t0 = Kabuk(d, _Bulut.z).y, t1 = Kabuk(d, _Bulut.w).y; float uz = min(t1 - t0, 9000); int N = (int)_Sekil.w; float adim = uz / N, t = t0 + adim * lerp(.25, .75, InterleavedGradientNoise(i.p.xy, 0));
                float3 L = normalize(_Isik.xyz); L = normalize(float3(L.x, max(L.y, .16), L.z)); float gec = 1; float3 top = 0;
                for (int k = 0; k < N && gec > .012; k++)
                {
                    float3 p = d * t; float y = Yogunluk(p, true);
                    if (y > .0005)
                    {
                        float od = 0, s = 45; float3 q = p; [unroll] for (int j = 0; j < 6; j++) { q += L * s; od += Yogunluk(q, j < 3) * s; s *= 1.7; }
                        float h = saturate(Yuk(p)); float isik = exp(-od * .34) * .74 + exp(-od * .07) * .26; isik *= 1 - .42 * exp(-y * 260 - h * .5); float ortam = lerp(.40, 1, h) * (1 - .30 * saturate(y * 40 - .2)); float a = 1 - exp(-y * adim * .9); top.r += gec * a * isik; top.g += gec * a * ortam; top.b += gec * a * h; gec *= 1 - a;
                    }
                    t += adim;
                }
                float A = 1 - gec; return float4(top / max(A, 1e-3), A);
            }
            ENDHLSL
        }
        Pass
        {
            // 1. gecis: 3x3 yumusatma (adim titremesinden kalan tanecik)
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex v
            #pragma fragment f
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Kaynak); float4 _Kaynak_TexelSize;
            struct G { float4 p : SV_POSITION; };
            G v(uint id : SV_VertexID) { G o; o.p = float4(float2((id << 1) & 2, id & 2) * 2 - 1, 0, 1); return o; }
            float4 f(G i) : SV_Target
            {
                int2 b = int2(_Kaynak_TexelSize.zw), q = int2(i.p.xy); float4 t = 0; float w = 0;
                [unroll] for (int y = -1; y <= 1; y++) [unroll] for (int x = -1; x <= 1; x++) { float k = (2 - abs(x)) * (2 - abs(y)); int2 r = int2((q.x + x + b.x) % b.x, clamp(q.y + y, 0, b.y - 1)); float4 c = LOAD_TEXTURE2D(_Kaynak, r); t += float4(c.rgb * c.a, c.a) * k; w += k; }
                return float4(t.rgb / max(t.a, 1e-3), t.a / w);
            }
            ENDHLSL
        }
    }
}
