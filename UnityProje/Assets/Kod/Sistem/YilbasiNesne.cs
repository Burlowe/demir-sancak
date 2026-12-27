using System.Collections.Generic;
using UnityEngine;

/// <summary>Vurulabilen susleme: kardan adam (kar sacar, sonunda dagilir) ve cam agaci (karini doker). Carpistiricilari tetik oldugundan yolu kapatmaz.</summary>
public class YilbasiNesne : MonoBehaviour
{
    public bool agac;
    public float R = .5f, H = 1.8f;
    public string sapka;
    int cocuk;
    float sonDarbe = -9;
    float bekle, can = 4, araT;
    bool dagildi;
    /// <summary>Kardan adam yikildi mi.</summary>
    public bool Dagildi => dagildi;
    /// <summary>Simdiye dek alinan darbe sayisi.</summary>
    public int Darbe { get; private set; }
    static readonly List<Savasci> yakin = new List<Savasci>();
    static readonly List<YilbasiNesne> hepsi = new List<YilbasiNesne>();

    void OnEnable() => hepsi.Add(this);
    void OnDisable() => hepsi.Remove(this);

    /// <summary>a-b dogru parcasinin degdigi en yakin susleme (dik silindir). azami: bundan uzaktakiler sayilmaz. Mermi kodu fizik isini yerine bunu kullanabilir.</summary>
    public static bool Kes(Vector3 a, Vector3 b, float azami, out float oran, out YilbasiNesne nesne)
    {
        oran = azami;
        nesne = null;
        float dx = b.x - a.x, dz = b.z - a.z, L = Mathf.Max(1e-6f, dx * dx + dz * dz);
        for (int i = 0; i < hepsi.Count; i++)
        {
            var n = hepsi[i];
            if (n.dagildi) continue;
            var p = n.konum;
            float t = Mathf.Clamp01(((p.x - a.x) * dx + (p.z - a.z) * dz) / L);
            float ex = a.x + dx * t - p.x, ez = a.z + dz * t - p.z, y = a.y + (b.y - a.y) * t - p.y;
            float r = n.agac ? n.R * Mathf.Clamp01(1 - y / Mathf.Max(n.H, .1f)) * .7f : n.R * .85f;
            if (y < 0 || y > n.H || ex * ex + ez * ez > r * r || t >= oran) continue;
            oran = t;
            nesne = n;
        }
        return nesne;
    }

    Vector3 konum;

    void Start()
    {
        konum = transform.position;
        cocuk = transform.childCount;
        araT = (Mathf.Abs(transform.position.x * 7.3f) % 1) * .2f;
        bekle = agac ? 6 + Mathf.Abs(transform.position.z * 3.7f) % 40 : 0;
    }

    void Update()
    {
        if (dagildi) return;
        // saplanan ok (Mermiler ok orgusunu carptigi govdeye cocuk yapar)
        if (transform.childCount > cocuk)
        {
            var o = transform.GetChild(transform.childCount - 1);
            if (Time.time - sonDarbe > .1f) Vuruldu(o.position, -o.up, 1);      // Kes() ile bildirilmisse ikinci kez sayma
            cocuk = transform.childCount;
        }
        else cocuk = transform.childCount;
        araT -= Time.deltaTime;
        if (araT > 0) return;
        araT = .15f;
        if (agac) { AgacAdim(); return; }
        if (!Savas.I) return;
        Savas.I.izgara.Ara(transform.position, 1.7f, yakin);
        foreach (var s in yakin)
        {
            var d = s.Konum - transform.position;
            d.y = 0;
            float m = d.magnitude;
            if (s.Atli ? m < 1.35f && s.binek.hizi > 3 : m < .62f && s.hiz.magnitude > 4.2f) { Dagil((s.Atli ? s.binek.HizVek : s.hiz) * .6f); return; }
            if (s.eylem == Eylem.Vur && m < 1.5f && Vector3.Dot(s.Ileri, -d) > m * .55f) { Vuruldu(transform.position + Vector3.up * H * .6f, s.Ileri, 1.6f); return; }
        }
    }

    void AgacAdim()
    {
        bekle -= .15f;
        if (bekle > 0) return;
        bekle = Random.Range(22f, 60f);
        if (KameraTakip.Dinleyici(out var k) && (k - transform.position).sqrMagnitude < 1200) YilbasiEfekt.Dok(transform.position, R, H, 7);
    }

    /// <summary>Ok, kar topu ya da kilic darbesi. siddet 1 = ok.</summary>
    public void Vuruldu(Vector3 p, Vector3 yon, float siddet)
    {
        if (dagildi) return;
        Darbe++;
        sonDarbe = Time.time;
        YilbasiEfekt.Patlat(p, yon, .7f + siddet * .5f);
        Yilbasi.SesCal("kar_topu_isabet", p, .7f);
        if (agac)
        {
            YilbasiEfekt.Dok(transform.position, R, H, 26);
            Yilbasi.SesCal("can_kucuk", p, .6f);
            return;
        }
        can -= siddet;
        if (can <= 0) Dagil(yon * 2);
    }

    /// <summary>Kardan adam dagilir: kar patlamasi, sapkasi ucar, yerinde kar yigini kalir.</summary>
    public void Dagil(Vector3 hiz)
    {
        if (dagildi) return;
        dagildi = true;
        var y = Vector3.ClampMagnitude(hiz, 5);
        for (int i = 0; i < 4; i++) YilbasiEfekt.Patlat(transform.position + Vector3.up * H * (.2f + .22f * i), y * .5f + Vector3.up, 2.2f);
        if (!string.IsNullOrEmpty(sapka)) YilbasiEfekt.Savur(sapka, transform.position + Vector3.up * H * .92f, y * .7f + Vector3.up * 3);
        Yilbasi.SesCal("kar_topu_isabet", transform.position, 1);
        if (Random.value < .3f) Yilbasi.SesCal("kahkaha", transform.position + Vector3.up, .35f);
        foreach (var c in GetComponents<Collider>()) c.enabled = false;
        var g = GetComponent<LODGroup>();
        if (g) g.enabled = false;
        foreach (var r in GetComponentsInChildren<MeshRenderer>()) r.enabled = false;
        var k = YilbasiSus.Koy("kar_yigin_b", transform.position, Random.value * 360, R * 1.5f, transform.parent);
        if (k) k.name = "dagilan";
    }
}
