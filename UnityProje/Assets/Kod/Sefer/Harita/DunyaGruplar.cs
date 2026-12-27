using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Haritadaki birlikler: her grup buyuklugune gore 1-4 minyatur figur, sancak ve tozla cizilir.
/// Simulasyon konumu yumusatilarak izlenir; oyuncunun gorus menzili disindakiler erir.
/// </summary>
public sealed class DunyaGruplar
{
    public const int AZAMI_FIGUR = 4;

    public sealed class Gor
    {
        public Grup g;
        public int damga, asker, kur = -1, devlet = -1;
        public Vector2 p;
        public Vector3 yer;                                     // onculun ayak noktasi
        public float yon, hizi, faz, gorun, tozT;
        public int figurN;
        public readonly int[] figur = new int[AZAMI_FIGUR];
        public readonly bool[] atli = new bool[AZAMI_FIGUR];
        public readonly Vector2[] sira = new Vector2[AZAMI_FIGUR];
        public int sancakI = -1;
        public Transform bez;
        public MeshRenderer bezR;
        public Color a, b;
        public bool savasta;
        public Vector2 savasYon;
    }

    readonly DunyaGorunum d;
    readonly DunyaFigurler f;
    readonly Dictionary<int, Gor> sozluk = new Dictionary<int, Gor>();
    public readonly List<Gor> liste = new List<Gor>();
    readonly Stack<Transform> bezHavuz = new Stack<Transform>();
    readonly Transform kok;
    int damga;

    readonly int[] fAtli = new int[4], fYaya = new int[4], fYayb = new int[4], fSancak = new int[4], fLord = new int[3], fKervan = new int[3];
    readonly int fKoylu, fOkcu;
    readonly Vector3[] sancakUc = new Vector3[4];
    const float OLCEK = 1.18f;

    public DunyaGruplar(DunyaGorunum g, DunyaVeri v, DunyaFigurler fig)
    {
        d = g;
        f = fig;
        kok = new GameObject("Sancaklar").transform;
        kok.SetParent(g.transform, false);
        for (int k = 0; k < 4; k++)
        {
            fAtli[k] = f.No("f_atli" + k);
            fYaya[k] = f.No("f_yaya" + k);
            fYayb[k] = f.No("f_yayb" + k);
            fSancak[k] = f.No("f_sancak" + k);
            var n = v.NoktaBul("f_sancak" + k, "bayrak");
            sancakUc[k] = n != null ? n.p : new Vector3(.3f, 3, .2f);
            if (k == 3) continue;
            fLord[k] = f.No("f_lord" + k);
            fKervan[k] = f.No("f_kervan" + k);
        }
        fOkcu = f.No("f_atliy1");
        fKoylu = f.No("f_koylu");
    }

    public Gor Bul(int id) => sozluk.TryGetValue(id, out var g) ? g : null;

    static int Kademe(int n) => n < 14 ? 1 : n < 40 ? 2 : n < 90 ? 3 : 4;

    /// <summary>Figur dizilimi: buyukluk, tur ya da devlet degisince yeniden kurulur.</summary>
    void Diz(Gor v, int kad)
    {
        var g = v.g;
        int kr = Kultur(g);
        v.kur = kad;
        v.devlet = g.devlet;
        v.sancakI = -1;
        v.figurN = 0;
        void E(int tur, bool atli, float x, float z) { if (v.figurN == AZAMI_FIGUR) return; v.figur[v.figurN] = tur; v.atli[v.figurN] = atli; v.sira[v.figurN++] = new Vector2(x, z); }
        switch (g.tur)
        {
            case GrupTur.Oyuncu:
            case GrupTur.Lord:
                int lk = Mathf.Min(kr, 2);
                E(fLord[lk], true, 0, 0);
                v.sancakI = 1;
                E(fSancak[kr], true, 1.25f, -1.0f);
                if (kad >= 3) E(kr == 1 ? fOkcu : fYaya[kr], kr == 1, -1.25f, -1.25f);
                if (kad >= 4) E(kr == 1 ? fAtli[kr] : fYayb[kr], kr == 1, .15f, -2.55f);
                break;
            case GrupTur.Haydut:
                if (kad >= 3) { v.sancakI = 0; E(fSancak[3], true, 0, 0); }
                else E(fYayb[3], false, 0, 0);
                if (kad >= 2) E(fYaya[3], false, .95f, -.75f);
                if (kad >= 3) E(fYayb[3], false, -.95f, -.85f);
                if (kad >= 4) E(fAtli[3], true, .1f, -2.2f);
                break;
            case GrupTur.Kervan:
                E(fKervan[Mathf.Min(kr, 2)], true, 0, 0);
                if (kad >= 2) E(fAtli[Mathf.Min(kr, 2)], true, 1.55f, -.4f);
                if (kad >= 3) E(fYaya[Mathf.Min(kr, 2)], false, -1.4f, -1.0f);
                break;
            default:
                E(fKoylu, false, 0, 0);
                if (kad >= 2 || SeferMotoru.Say(g.askerler) > 6) E(fKoylu, false, .75f, -.55f);
                if (kad >= 3) E(fKoylu, false, -.65f, -.8f);
                break;
        }
        var s = d.SancakAl(g.devlet, g.tur == GrupTur.Oyuncu);
        d.Renkler(s, out v.a, out v.b);
        if (v.sancakI >= 0)
        {
            if (!v.bez)
            {
                v.bez = bezHavuz.Count > 0 ? bezHavuz.Pop() : SancakUret.Bez(s, .82f, 1.16f, kok).transform;
                v.bezR = v.bez.GetComponent<MeshRenderer>();
            }
            v.bezR.sharedMaterial = SancakUret.BezMat(s);
            v.bez.gameObject.SetActive(true);
        }
        else BezBirak(v);
    }

    int Kultur(Grup g)
    {
        if (g.tur == GrupTur.Haydut || g.devlet == SeferMotoru.HAYDUT) return 3;
        if (g.tur == GrupTur.Oyuncu) return d.motor.d.oyuncu.kultur;
        if (g.lord >= 0) { var l = d.motor.LordBul(g.lord); if (l != null) return l.kultur; }
        return g.devlet >= 0 && g.devlet < d.motor.d.devletler.Count ? d.motor.DevletAl(g.devlet).kultur : 0;
    }

    void BezBirak(Gor v)
    {
        if (!v.bez) return;
        v.bez.gameObject.SetActive(false);
        bezHavuz.Push(v.bez);
        v.bez = null;
    }

    /// <summary>Sancaklar degisince butun gruplar yeniden dizilir.</summary>
    public void Tazele() { foreach (var v in liste) v.kur = -1; }

    public void Guncelle(float dt, float hizCarpani)
    {
        damga++;
        var m = d.motor;
        var oy = m.OyuncuGrup;
        bool karli = Shader.GetGlobalFloat("_DS_Kar") > .4f;
        var gl = m.d.gruplar;
        for (int i = 0; i < gl.Count; i++)
        {
            var g = gl[i];
            if (g.silindi) continue;
            if (!sozluk.TryGetValue(g.id, out var v))
            {
                v = new Gor { p = g.konum, yon = g.yon, faz = (g.id * .37f) % 1 };
                sozluk[g.id] = v;
                liste.Add(v);
            }
            v.g = g;
            v.damga = damga;
            v.asker = SeferMotoru.Say(g.askerler) + (g.tur == GrupTur.Oyuncu ? 1 : 0);
            int kad = Kademe(v.asker);
            if (g.tur == GrupTur.Kervan) kad = v.asker < 8 ? 1 : v.asker < 25 ? 2 : 3;
            if (kad != v.kur || g.devlet != v.devlet) Diz(v, kad);
            Yurut(v, dt, g, oy);
        }
        for (int i = liste.Count - 1; i >= 0; i--)
        {
            var v = liste[i];
            if (v.damga != damga)
            {
                v.gorun -= dt * 2.5f;
                if (v.gorun <= 0)
                {
                    BezBirak(v);
                    sozluk.Remove(v.g.id);
                    liste[i] = liste[liste.Count - 1];
                    liste.RemoveAt(liste.Count - 1);
                    continue;
                }
            }
            Ciz(v, dt, karli);
        }
    }

    void Yurut(Gor v, float dt, Grup g, Grup oy)
    {
        var once = v.p;
        var fark = g.konum - v.p;
        if (fark.sqrMagnitude > 20 * 20) { v.p = g.konum; once = v.p; }
        else v.p += fark * (1 - Mathf.Exp(-dt * 9));
        float yol = (v.p - once).magnitude, h = dt > 1e-5f ? yol / dt : 0;
        v.hizi = Mathf.Lerp(v.hizi, h, 1 - Mathf.Exp(-dt * 6));
        v.savasta = g.durum == GrupDurum.Savasta;
        if (v.savasta && v.savasYon != Vector2.zero) v.yon = Mathf.MoveTowardsAngle(v.yon, Mathf.Atan2(v.savasYon.x, v.savasYon.y) * Mathf.Rad2Deg, dt * 360);
        else if (yol > .0006f)
        {
            var y = v.p - once;
            float a = Mathf.Atan2(y.x, y.y) * Mathf.Rad2Deg;
            v.yon = Mathf.LerpAngle(v.yon, a, 1 - Mathf.Exp(-dt * 7));
        }
        // adim fazi yola bagli; hizlandirilmis zamanda bacaklar bulaniklasmasin
        bool at = v.atli[0];
        v.faz += Mathf.Min(yol / (at ? 2.3f : 1.15f) / OLCEK, dt * (at ? 2.6f : 2.3f));
        if (v.faz > 1000) v.faz -= 1000;
        // gorunurluk: menzil, yerlesim ici, sur ici
        float hedef = g.id == oy.id || g.gorunur ? 1 : 0;                       // menzil karari motorundur
        if (g.yerlesim >= 0) hedef = 0;
        else if (g.id != oy.id)
        {
            int y = d.YakinYer(v.p, out float u);
            if (y >= 0) { float r = d.veri.yaricap[y]; hedef *= Mathf.Clamp01((u - r * .42f) / (r * .22f)); }
        }
        v.gorun = Mathf.MoveTowards(v.gorun, hedef, dt * 2.2f);
    }

    void Ciz(Gor v, float dt, bool karli)
    {
        float rad = v.yon * Mathf.Deg2Rad, s = Mathf.Sin(rad), c = Mathf.Cos(rad);
        v.yer = d.Konum3(v.p);
        if (v.gorun < .02f)
        {
            if (v.bez) v.bezR.enabled = false;
            return;
        }
        float vurgu = d.ustGrup == v.g.id ? .85f : v.g.tur == GrupTur.Oyuncu ? .10f : 0;
        float buyut = OLCEK * d.FigurBuyut;
        for (int i = 0; i < v.figurN; i++)
        {
            var q = v.sira[i] * buyut;
            if (v.savasta) q *= 1.25f;
            var p2 = v.p + new Vector2(c * q.x + s * q.y, -s * q.x + c * q.y);
            var p = d.Konum3(p2);
            bool at = v.atli[i];
            float tempo = v.hizi < .12f ? 0 : at ? Mathf.Lerp(.5f, 1, Mathf.InverseLerp(2.2f, 4.4f, v.hizi)) : Mathf.Lerp(.42f, .72f, Mathf.InverseLerp(1, 4, v.hizi));
            float sap = v.savasta ? Mathf.Sin(Time.time * .9f + i * 2 + v.g.id) * 22 * Mathf.Deg2Rad : 0;
            f.Ekle(v.figur[i], p, rad + sap, v.faz + i * .29f + (at == v.atli[0] ? 0 : v.faz * .6f), tempo, buyut, v.gorun, v.a, v.b, v.savasta && i != v.sancakI ? 1 : 0, vurgu);
            if (i == v.sancakI && v.bez)
            {
                int k = Mathf.Min(3, Kultur(v.g));
                var uc = sancakUc[k] * buyut;
                v.bez.position = p + new Vector3(c * uc.x + s * uc.z, uc.y + (tempo > 0 ? Mathf.Sin((v.faz + i * .29f) * 12.566f) * .05f * buyut : 0), -s * uc.x + c * uc.z);
                // bez geriye ve ruzgara dogru dalgalanir
                var geri = new Vector2(-s, -c) * Mathf.Clamp01(v.hizi * .3f) + new Vector2(.8f, .6f) * .7f;
                v.bez.rotation = Quaternion.Euler(0, Mathf.Atan2(-geri.y, geri.x) * Mathf.Rad2Deg, 0);
                v.bez.localScale = Vector3.one * buyut;
                v.bezR.enabled = v.gorun > .45f;
            }
        }
        // toz
        if (v.hizi > 1.4f && v.gorun > .5f && d.kamera.uzak < 190)
        {
            v.tozT -= dt * Mathf.Min(v.hizi, 7) * (v.atli[0] ? 1.5f : .7f);
            if (v.tozT <= 0)
            {
                v.tozT = 1;
                var g = v.p - new Vector2(s, c) * (.9f + Random.value * 1.8f);
                d.efekt.Toz(d.Konum3(g), v.atli[0] ? 1.15f : .7f, karli);
            }
        }
    }

    /// <summary>Isina en yakin grup (id) ya da -1.</summary>
    public int Sec(Ray r, float tolerans)
    {
        int en = -1;
        float e = 1e9f;
        foreach (var v in liste)
        {
            if (v.gorun < .35f || v.g.tur == GrupTur.Oyuncu || v.damga != damga) continue;
            var o = v.yer + Vector3.up * 1.2f - new Vector3(Mathf.Sin(v.yon * Mathf.Deg2Rad), 0, Mathf.Cos(v.yon * Mathf.Deg2Rad)) * (v.figurN > 1 ? .7f : 0);
            float t = Vector3.Dot(o - r.origin, r.direction), u = (r.GetPoint(t) - o).magnitude, s = Mathf.Max(1.5f + .35f * v.figurN, tolerans);
            if (u < s && u / s + t * .0001f < e) { e = u / s + t * .0001f; en = v.g.id; }
        }
        return en;
    }
}
