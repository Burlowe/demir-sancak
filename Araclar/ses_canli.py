# Canli sesleri: insan (kaynak-suzgec, LF girtlak darbesi + formant), kalabalik, at ve cevre hayvanlari.
import numpy as np
from ses_temel import *
from ses_carpma import kipler, patlama, norm, tahta

# Yetiskin erkek formantlari (Hz). Bagirmada F1 yukselir.
UNLU = dict(
    a=(720, 1240, 2520, 3500, 4450), e=(540, 1760, 2480, 3450, 4400), i=(300, 2180, 2950, 3600, 4500),
    I=(360, 1420, 2380, 3400, 4400), o=(480, 880, 2460, 3350, 4350), O=(420, 1480, 2280, 3350, 4350),
    u=(330, 780, 2380, 3300, 4300), U=(310, 1720, 2260, 3300, 4300), m=(260, 1050, 2150, 3250, 4300))
BANT = np.array([85, 105, 150, 210, 260])

# Konusmacilar: ses yolu boyu (buyuk = kalin tini), konusma perdesi, puruz
KISI = [(1.00, 116, .30), (1.07, 97, .45), (.95, 136, .20), (1.11, 88, .50), (.98, 126, .38), (1.04, 106, .26), (.93, 146, .30)]


def _lf(te, tp, ta, n=2048):
    """Bir periyotluk LF girtlak akisi turevi; toplami sifir olacak sekilde cozulur."""
    t = np.arange(n) / n
    eps = 1 / ta
    for _ in range(60):
        eps = (1 - np.exp(-eps * (1 - te))) / ta
    geri = -(np.exp(-eps * (t - te)) - np.exp(-eps * (1 - te))) / (eps * ta)
    lo, hi = -30.0, 80.0
    for _ in range(60):
        al = (lo + hi) / 2
        ac = -np.exp(al * (t - te)) * np.sin(np.pi * t / tp) / np.sin(np.pi * te / tp)
        y = np.where(t < te, ac, geri)
        lo, hi = (al, hi) if y.sum() > 0 else (lo, al)
    return y


GIRTLAK = np.stack([_lf(.78, .56, .090), _lf(.62, .46, .022), _lf(.50, .385, .0055)])   # nefesli, normal, gergin


def girtlak(r, f, gergin, puruz=.3, nefes=.1):
    """f (Hz) egrisinden ses teli kaynagi. gergin 0-2: nefesli -> bagirma. puruz: cevrim titremesi ve catallanma."""
    n = len(f)
    t2 = np.arange(2 * n) / 2
    f2 = np.interp(t2, np.arange(n), f)
    sal = np.interp(t2 / SR * 90, np.arange(n * 90 // SR + 3), r.normal(size=n * 90 // SR + 3))
    f2 = f2 * (1 + (.006 + .022 * puruz) * sal)
    ph = np.cumsum(f2) / (2 * SR)
    cev = ph.astype(int)
    p = (ph - cev) * 2047
    k = p.astype(int)
    g2 = np.interp(t2, np.arange(n), np.broadcast_to(gergin, n))
    alt = np.clip(g2, 0, 1)
    ust = np.clip(g2 - 1, 0, 1)
    d = GIRTLAK[:, k] + (GIRTLAK[:, k + 1] - GIRTLAK[:, k]) * (p - k)
    x = d[0] * (1 - alt) + d[1] * (alt - ust) + d[2] * ust
    m = cev.max() + 2
    genlik = 1 + (.05 + .22 * puruz) * r.normal(size=m)
    catal = np.clip(alcak(beyaz(r, n), 7) * 60, 0, 1)            # ara ara periyot ikilenmesi: kaba bagirma
    genlik = genlik[cev] * (1 - .55 * puruz * (cev % 2) * np.interp(t2, np.arange(n), catal))
    acik = np.where(ph - cev < .55, 1.0, .35)
    x = x * genlik + beyaz(r, 2 * n) * acik * np.interp(t2, np.arange(n), np.broadcast_to(nefes, n)) * .30
    X = np.fft.rfft(x)
    return np.fft.irfft(X[:n // 2 + 1], n) / 2


def formant_yanit(F, B):
    """F: |t| x 5 formant dizisi. 5,5 kHz ustundeki kutuplar sabittir: bes formantta kesilen ses yolunun tizini geri verir."""
    sabit = np.arange(5500, 60000, 1000)

    def yanit(t, f, te=None):
        jf = f[None, :]
        H = np.ones((len(t), len(f)), complex)
        for k in range(F.shape[1]):
            Fk = np.interp(t, F_t, F[:, k])[:, None]
            H *= Fk ** 2 / (Fk ** 2 - jf ** 2 + 1j * jf * B[k])
        for fk in sabit:
            H *= fk ** 2 / (fk ** 2 - f ** 2 + 1j * f * fk * .10)
        return H
    F_t = np.arange(len(F)) / 200
    return yanit


def konus(r, kisi, parca, bagir=1.0, son=.05, bant_k=1.0):
    """parca: [(t sn, unlu, perde Hz, guc 0-1, nefes 0-1)]. Formant, perde ve guc noktalar arasinda kayar."""
    boy, _, puruz = KISI[kisi % len(KISI)]
    puruz = np.clip(puruz * r.uniform(.8, 1.3), 0, 1)
    ts = [p[0] for p in parca]
    s = ts[-1] + son
    n = ornek(s)
    t = np.arange(n) / SR
    f = np.exp(np.interp(t, ts, [np.log(p[2]) for p in parca]))
    f *= 1 + .010 * np.sin(2 * np.pi * r.uniform(4.6, 6.2) * t) * np.clip((t - .25) / .2, 0, 1)
    guc = np.interp(t, ts, [p[3] for p in parca])
    guc = alcak(np.concatenate([guc, np.zeros(400)]), 70)[:n]
    nef = np.interp(t, ts, [p[4] for p in parca])
    x = girtlak(r, f, .9 + 1.05 * bagir * np.clip(guc, 0, 1) - nef * .8, puruz * (.4 + .6 * bagir), .06 + nef * 1.5)
    tk = np.arange(int(s * 200) + 2) / 200
    F = np.stack([np.exp(np.interp(tk, ts, [np.log(UNLU[p[1]][k]) for p in parca])) for k in range(5)], 1) / boy
    F[:, 0] *= 1 + .16 * bagir
    y = zamanli_suz(np.concatenate([x * guc, np.zeros(ornek(.05))]), formant_yanit(F, BANT * bant_k), 512)
    y = suz(y, [('tepe', 2900, 1.2, 3.0 * bagir), ('raf', 3600, .7, 4.5 * bagir), ('alcak', 11500, .7)])      # bagirmada tizler guclenir
    return bant(y / (np.abs(y).max() + 1e-9), 95, 9500)


def soluk(r, kisi, s, guc=1.0, unlu='a'):
    """Sesli olmayan nefes: genis formantlardan gecen gurultu."""
    F = np.array([UNLU[unlu]] * 2) / KISI[kisi % len(KISI)][0]
    n = ornek(s)
    x = zamanli_suz(beyaz(r, n), formant_yanit(F, BANT * 2.6), 512)
    x = yuksek(x, 380)
    return x / (np.abs(x).max() + 1e-9) * noktali(n, [(0, 0), (.25, 1), (.6, .55), (1, 0)]) * guc


def _hafif_dis(r, x):
    return yanki(doyur(x, 1.35), 'acik', 1.0, r.randint(1, 4))


# ---------------------------------------------------------------- tek kisi tepkileri (r, i): i = cesit no
def efor(r, i):
    """Vururken cikan kisa guc sesi: 'hah', 'hih', 'hup'."""
    k = i % len(KISI)
    p = KISI[k][1] * r.uniform(1.45, 1.95)
    u = ['a', 'I', 'e', 'a', 'o'][i % 5]
    s = r.uniform(.15, .25)
    x = konus(r, k, [(0, u, p * .8, 0, 1), (.022, u, p * .92, .35, .8), (.055, u, p * 1.12, 1, .12), (s * .7, u, p, .75, .15), (s, u, p * .68, 0, .7)], .75, .03)
    return _hafif_dis(r, topla(x, soluk(r, k, .09, .16), geciktir(soluk(r, k, .16, .12), s * .85)))


def aci(r, i):
    """Yaralanma: ani, kisa, dusen perdeli 'agh', 'oh', 'ahh'."""
    k = (i * 3 + 1) % len(KISI)
    p = KISI[k][1] * r.uniform(1.9, 2.6)
    u1, u2 = [('a', 'a'), ('a', 'I'), ('e', 'a'), ('a', 'o'), ('o', 'I')][i % 5]
    s = r.uniform(.28, .50)
    x = konus(r, k, [(0, u1, p * .82, 0, .5), (.018, u1, p * .95, .9, .1), (.07, u1, p * 1.08, 1, .05), (s * .55, u2, p * .84, .7, .15), (s, u2, p * .55, 0, .7)], 1.0, .03)
    return _hafif_dis(r, topla(x, geciktir(soluk(r, k, r.uniform(.18, .3), .14), s * .9)))


def olum(r, i):
    """Son nefes: guclu baslar, perde ve guc duser, solukla biter."""
    k = (i * 2) % len(KISI)
    p = KISI[k][1] * r.uniform(1.8, 2.5)
    u = [('a', 'a', 'I'), ('a', 'o', 'u'), ('e', 'a', 'I'), ('o', 'a', 'a'), ('a', 'I', 'I')][i % 5]
    s = r.uniform(.60, 1.05)
    x = konus(r, k, [(0, u[0], p * .85, 0, .4), (.03, u[0], p * 1.02, 1, .05), (s * .22, u[0], p * 1.1, .95, .08), (s * .5, u[1], p * .80, .62, .25), (s * .8, u[2], p * .52, .28, .6), (s, u[2], p * .40, 0, 1)], 1.0, .05)
    return _hafif_dis(r, topla(x, geciktir(soluk(r, k, .45, .16, 'I'), s * .80)))


def kelime(r, k, ad, p):
    """Kisa bagirislar. Unsuzler guc cukurlari ve gurultu patlamalariyla verilir."""
    if ad == 'ha':
        return konus(r, k, [(0, 'a', p * .8, 0, 1), (.05, 'a', p * .9, .3, .8), (.09, 'a', p * 1.1, 1, .05), (.27, 'a', p, .85, .05), (.36, 'a', p * .7, 0, .5)])
    if ad == 'hu':
        return konus(r, k, [(0, 'u', p * .8, 0, 1), (.05, 'u', p * .9, .3, .8), (.10, 'u', p * 1.05, 1, .05), (.30, 'u', p * .95, .8, .05), (.40, 'u', p * .7, 0, .5)])
    if ad == 'hey':
        return konus(r, k, [(0, 'e', p * .8, 0, 1), (.05, 'e', p, .4, .7), (.10, 'e', p * 1.15, 1, .05), (.26, 'e', p * 1.1, .9, .05), (.38, 'i', p * .9, .5, .1), (.46, 'i', p * .7, 0, .5)])
    if ad == 'evet':
        x = konus(r, k, [(0, 'e', p * .95, 0, .2), (.03, 'e', p, .9, .05), (.12, 'e', p, .8, .05), (.155, 'u', p * .95, .28, .3), (.19, 'u', p * .95, .28, .3), (.225, 'e', p * 1.15, 1, .05), (.36, 'e', p * 1.05, .9, .05), (.385, 'e', p, 0, .2)])
        return topla(x, geciktir(patlama(r, .05, 2200, 7000, .0006, .010) * .05, .43))
    if ad == 'haydi':
        return konus(r, k, [(0, 'a', p * .8, 0, 1), (.05, 'a', p, .4, .7), (.09, 'a', p * 1.15, 1, .05), (.24, 'a', p * 1.15, .9, .05), (.31, 'i', p * 1.05, .7, .05), (.345, 'i', p, .10, .1), (.38, 'i', p, .10, .1), (.40, 'I', p * 1.02, .9, .05), (.56, 'I', p * .9, .7, .1), (.66, 'I', p * .7, 0, .5)])
    if ad == 'hucum':                                           # h-u-c-u-m, son hece uzun
        x = konus(r, k, [(0, 'U', p * .8, 0, 1), (.05, 'U', p * .95, .5, .6), (.09, 'U', p * 1.05, .9, .05), (.20, 'U', p * 1.05, .8, .05), (.235, 'i', p, .08, .1), (.28, 'i', p, .08, .2), (.31, 'u', p * 1.2, 1, .05), (.85, 'u', p * 1.22, .95, .05), (1.0, 'm', p * 1.05, .4, .05), (1.22, 'm', p * .8, 0, .1)])
        return topla(x, geciktir(patlama(r, .06, 2200, 6000, .004, .014) * .06, .262))
    return konus(r, k, [(0, 'a', p * .75, 0, .9), (.06, 'a', p, .6, .4), (.16, 'a', p * 1.25, 1, .03), (.75, 'a', p * 1.3, 1, .03), (1.05, 'a', p * 1.1, .7, .1), (1.3, 'a', p * .75, 0, .6)])


def yanit(r, i):
    """Askerin emre karsiligi."""
    k = i % len(KISI)
    ad = ['ha', 'hey', 'evet', 'hu', 'haydi'][i % 5]
    return _hafif_dis(r, kelime(r, k, ad, KISI[k][1] * r.uniform(1.7, 2.1)))


def nara(r, i):
    """Komutan narasi: uzun, vadide yankilanan."""
    k = [1, 3, 0, 5][i % 4]
    ad = ['aah', 'hucum', 'aah', 'haydi'][i % 4]
    x = kelime(r, k, ad, KISI[k][1] * r.uniform(2.2, 2.6))
    return yanki(doyur(x, 1.6), 'vadi', 1.0, 1 + i % 3)


def kacis(r, i):
    """Bozulan askerin panik bagirisi."""
    k = (i * 2 + 1) % len(KISI)
    p = KISI[k][1] * r.uniform(2.2, 2.7)
    s = r.uniform(.45, .8)
    x = konus(r, k, [(0, 'a', p * .9, 0, .6), (.05, 'a', p * 1.15, 1, .1), (s * .3, 'a', p * 1.22, .9, .12), (s * .5, ['a', 'e', 'o'][i % 3], p * 1.05, .7, .2), (s * .75, 'a', p * 1.18, .8, .2), (s, 'a', p * .8, 0, .8)], 1.0)
    return _hafif_dis(r, x)


def gul(r, k, p, n, u='a'):
    """'ha ha ha': perde ve guc azalarak."""
    o = np.zeros(ornek(n * .24 + .5))
    t = 0.0
    for j in range(n):
        g = 1 - .6 * j / n
        q = p * (1.18 - .30 * j / n) * r.uniform(.96, 1.05)
        x = konus(r, k, [(0, u, q * .9, 0, 1), (.035, u, q, .4, .9), (.06, u, q * 1.05, 1, .15), (.12, u, q * .97, .6, .3), (.16, u, q * .85, 0, .9)], .35, .02)
        koy(o, x, ornek(t), g)
        t += r.uniform(.165, .205) * (1 + .15 * j / n)
    return o


def kahkaha(r, i):
    """Uzaktan duyulan kisa gulusme: bir ya da birkac kisi."""
    o = np.zeros(ornek(2.2))
    for j in range(1 + i % 3 + (i > 3)):
        k = r.randint(len(KISI))
        x = gul(r, k, KISI[k][1] * r.uniform(1.45, 2.0), r.randint(4, 8), r.choice(['a', 'e', 'a', 'o']))
        koy(o, x, ornek(j * r.uniform(.05, .35)), r.uniform(.55, 1))
    return yanki(alcak(o, 3600), 'avlu', 1.2, 1 + i % 3)


# ---------------------------------------------------------------- kalabalik
def havuz(r, yap, adet):
    return [yap(r, i) for i in range(adet)]


def dagit(r, s, sesler, adet, an, tiz=(1300, 3400), perde=(.86, 1.16), stereo=False, donel=False):
    """Ses havuzundan cok sayida kopyayi farkli uzaklik, perde ve yonle dagitir."""
    n = ornek(s)
    kat = [np.zeros((n, 2)) for _ in range(4)]                  # dort uzaklik katmani: tek tek suzmekten hizli
    for _ in range(adet):
        x = hizla(sesler[r.randint(len(sesler))], r.uniform(*perde))
        q = r.randint(4)
        yon = r.uniform(.08, .92) if stereo else .5
        g = r.uniform(.25, 1) * (1 - .14 * q)
        k = ornek(max(0, an(r)))
        ekle_ = koy_donel if donel else koy
        ekle_(kat[q][:, 0], x, k, g * np.cos(yon * np.pi / 2))
        ekle_(kat[q][:, 1], x, k, g * np.sin(yon * np.pi / 2))
    o = np.zeros((n, 2))
    for q in range(4):
        kes = tiz[1] * (tiz[0] / tiz[1]) ** (q / 3)
        for c in range(2):
            o[:, c] += alcak(kat[q][:, c], kes, 1, donel)
    return o if stereo else o[:, 0]


def yigin_kukreme(r, s, unlu, p, egri):
    """Yuzlerce sesin eridigi govde: formantlardan gecen, yavas dalgalanan gurultu + sik ses telleri."""
    n = ornek(s)
    x = np.zeros(n)
    for _ in range(14):
        f = p * r.uniform(.72, 1.35) * (1 + .05 * alcak(beyaz(r, n), 5) * 40)
        x += girtlak(r, f * noktali(n, [(0, .85), (.2, 1.06), (.7, 1), (1, .8)]), 1.4, .7, .35)
    F = np.array([UNLU[unlu]] * 2)
    y = zamanli_suz(x + beyaz(r, n) * x.std() * .5, formant_yanit(F, BANT * 2.4), 1024)
    return norm(y) * noktali(n, egri) * (.8 + .4 * alcak(beyaz(r, n), 9) * 25)


def _ordu(r, i, sozler, adet, s, yay_, egri, unlu='a', p=205, yk='vadi'):
    hav = [kelime(r, j % len(KISI), sozler[j % len(sozler)], KISI[j % len(KISI)][1] * r.uniform(1.8, 2.4)) for j in range(14)]
    a = dagit(r, s, hav, adet, yay_, (1100, 3600))
    b = yigin_kukreme(r, s, unlu, p, egri)
    return yanki(doyur(norm(a) + b * .42, 1.5), yk, 1.1, 1 + i % 3)


def nara_ordu(r, i):
    """Butun birligin tek agizdan narasi."""
    return _ordu(r, i, ['aah', 'hey', 'aah', 'ha'], 90, 2.6, lambda q: abs(q.normal(.08, .10)), [(0, 0), (.08, .8), (.35, 1), (.6, .6), (1, 0)])


def hucum_kukre(r, i):
    """Hucum kukremesi: 4,5 sn, dalga dalga."""
    return _ordu(r, i, ['aah', 'haydi', 'aah', 'hey', 'hucum'], 230, 5.0, lambda q: q.beta(1.3, 2.2) * 3.9, [(0, 0), (.10, .8), (.3, 1), (.65, .8), (1, 0)], 'a', 215)


def zafer_tezahurat(r, i):
    """Zafer: once dagitik sevinc, sonra birlikte 'hey! hey! hey!'."""
    s = 6.2
    hav = [kelime(r, j % len(KISI), ['aah', 'hey', 'haydi', 'ha'][j % 4], KISI[j % len(KISI)][1] * r.uniform(1.9, 2.5)) for j in range(14)]
    heyler = [kelime(r, j % len(KISI), 'hey', KISI[j % len(KISI)][1] * r.uniform(1.9, 2.3)) for j in range(10)]
    a = dagit(r, s, hav, 150, lambda q: q.beta(1.2, 2.6) * 4.5, (1200, 3800))
    b = np.zeros(ornek(s))
    for k in range(4):
        b += dagit(r, s, heyler, 46, lambda q, t=1.9 + k * .82: t + q.normal(0, .035), (1200, 3800))
    return yanki(doyur(norm(a) * .8 + norm(b) + yigin_kukreme(r, s, 'e', 210, [(0, 0), (.08, .9), (.5, .7), (.8, .5), (1, 0)]) * .4, 1.5), 'vadi', 1.0, 1 + i)


def bozgun(r, i):
    """Bozulan ordu: karisik, panik, dagilan bagirislar."""
    hav = havuz(r, kacis, 10) + havuz(r, aci, 3)
    s = 3.6
    a = dagit(r, s, hav, 64, lambda q: q.beta(1.2, 1.9) * 3.0, (1000, 3400), (.9, 1.25))
    b = yigin_kukreme(r, s, 'a', 235, [(0, 0), (.15, .7), (.6, .6), (1, 0)])
    return yanki(doyur(norm(a) + b * .25, 1.4), 'vadi', 1.0, 1 + i % 3)


def mirilti_kisi(r, k, s, neseli=.0):
    """Anlamsiz konusma: rastgele heceler, cumle ezgisi. Uzaktan konusma sanilir."""
    parca = []
    t = 0.0
    p0 = KISI[k][1] * (1 + .35 * neseli)
    while t < s:
        cumle = r.uniform(.8, 2.2)
        t1 = t
        while t < min(s, t1 + cumle):
            u = r.choice(['a', 'e', 'i', 'I', 'o', 'u', 'U', 'O'], p=[.27, .20, .14, .12, .10, .08, .05, .04])
            p = p0 * (1.16 - .28 * (t - t1) / cumle) * r.uniform(.93, 1.09)
            h = r.uniform(.11, .20)
            parca += [(t, u, p, r.uniform(.05, .25), .2), (t + h * .35, u, p * 1.02, r.uniform(.6, 1), .08), (t + h * .8, u, p * .98, .6, .1)]
            t += h
        parca += [(t + .03, 'a', p0 * .85, 0, .3)]
        t += r.uniform(.25, .9)
        parca += [(t, 'a', p0, 0, .3)]
    return konus(r, k, parca, .12 + .3 * neseli, .05)


# ---------------------------------------------------------------- at
AT_F = np.array([[520, 1130, 1780, 2650, 3700]] * 2, float)


def _at_sesi(r, s, f, guc, puruz, nefes, parlak=1.0):
    n = ornek(s)
    x = girtlak(r, f, 1.0 + .95 * parlak * guc, puruz, nefes) * guc
    y = zamanli_suz(x, formant_yanit(AT_F * r.uniform(.94, 1.06), np.array([170, 200, 240, 300, 380])), 512)
    y = suz(y, [('raf', 1500, .7, 5.0), ('yuksek', 420, .7), ('alcak', 9500, .7)])
    return bant(y / (np.abs(y).max() + 1e-9), 220, 9000)[:n]


def kisneme(r, i=0):
    """Kisneme: tize firlayan, 10-13 Hz titreyen, homurtuyla inen ses."""
    s = r.uniform(1.25, 1.75)
    n = ornek(s)
    t = np.arange(n) / SR
    tep = r.uniform(950, 1300)
    f = noktali(n, [(0, tep * .45), (.10, tep), (.35, tep * .92), (.65, tep * .62), (.88, tep * .36), (1, tep * .28)])
    tit = r.uniform(10, 13)
    derin = noktali(n, [(0, 0), (.15, .4), (.4, 1), (1, .9)])
    f = f * (1 + .11 * derin * np.sin(2 * np.pi * tit * t))
    guc = noktali(n, [(0, 0), (.06, .9), (.35, 1), (.7, .65), (.9, .35), (1, 0)]) * (1 - .45 * derin * (.5 + .5 * np.sin(2 * np.pi * tit * t + 1.2)))
    x = _at_sesi(r, s, f, guc, .22, .10)
    return _hafif_dis(r, topla(geciktir(x, .05), at_soluk(r) * .22))


def at_aci(r, i=0):
    """Yaralanan at: kisa, sert ciglik."""
    s = r.uniform(.65, .95)
    n = ornek(s)
    t = np.arange(n) / SR
    tep = r.uniform(1150, 1500)
    f = noktali(n, [(0, tep * .6), (.08, tep), (.5, tep * .95), (1, tep * .5)]) * (1 + .05 * np.sin(2 * np.pi * 15 * t))
    guc = noktali(n, [(0, 0), (.05, 1), (.55, .9), (1, 0)])
    return _hafif_dis(r, _at_sesi(r, s, f, guc, .55, .22))


def at_soluk(r, i=0):
    """Burundan ufleme: dudak titremeli gurultu."""
    s = r.uniform(.55, .85)
    n = ornek(s)
    t = np.arange(n) / SR
    tit = np.cumsum(noktali(n, [(0, 36), (1, 21)])) / SR
    vur = (.5 + .5 * np.sin(2 * np.pi * tit)) ** 2.2
    x = bant(beyaz(r, n), 260, 2600)
    y = bant(beyaz(r, n), 90, 420)
    e = noktali(n, [(0, 0), (.12, 1), (.45, .75), (1, 0)])
    tm = noktali(n, [(0, .1), (.3, 1), (1, .8)])
    return (x / x.std() * .75 + y / y.std() * .5) * e * (1 - tm * .85 * (1 - vur))


def islik(r, i=0):
    """At cagirma isligi: iki heceli."""
    s = .80
    n = ornek(s)
    f = noktali(n, [[(0, 1650), (.14, 2350), (.36, 2250), (.46, 1900), (.55, 2050), (1, 2850)], [(0, 2500), (.10, 2750), (.36, 1950), (.46, 1900), (.55, 2300), (.75, 2900), (1, 2150)]][i % 2])
    ph = 2 * np.pi * np.cumsum(f * (1 + .004 * alcak(beyaz(r, n), 40) * 15)) / SR
    e = noktali(n, [(0, 0), (.05, 1), (.38, .9), (.45, .05), (.50, .9), (.9, 1), (1, 0)])
    x = (np.sin(ph) + .06 * np.sin(2 * ph)) * e + gezen_bant(beyaz(r, n), f, 9) * .22 * e
    return yanki(x, 'vadi', .8)


# ---------------------------------------------------------------- cevre hayvanlari (ortam donguleri icin)
def kus(r, tur):
    """Tur basina degismeyen motif; her cagrida kucuk farklarla."""
    def ceh(s, f0, f1, tit=0, der=0, g=1.0):
        t = zaman(s)
        f = f0 + (f1 - f0) * t / s + der * np.sin(2 * np.pi * tit * t)
        return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.sin(np.pi * t / s) ** .8 * g
    o = np.zeros(ornek(2.6))
    k = r.uniform(.97, 1.03)
    if tur == 'baskara':                                        # iki notali, tekrarli
        for j in range(r.randint(2, 5)):
            koy(o, ceh(.13, 4550 * k, 4400 * k), ornek(j * .34))
            koy(o, ceh(.15, 3500 * k, 3420 * k), ornek(j * .34 + .15))
    elif tur == 'ispinoz':                                      # hizlanan dusen dizi
        t = 0
        for j in range(11):
            koy(o, ceh(.055, (5200 - 210 * j) * k, (4100 - 190 * j) * k), ornek(t), .5 + .05 * j)
            t += .125 - .006 * j
        koy(o, ceh(.18, 3000 * k, 4300 * k, 24, 260), ornek(t))
    elif tur == 'tarla':                                        # tarla kusu: uzun, titrek
        t = 0
        while t < 1.9:
            s = r.uniform(.05, .16)
            koy(o, ceh(s, r.uniform(3300, 5200), r.uniform(3300, 5200), r.uniform(18, 40), r.uniform(50, 380)), ornek(t), r.uniform(.5, 1))
            t += s + r.uniform(.008, .04)
    elif tur == 'guguk':
        for j in range(r.randint(2, 4)):
            koy(o, ceh(.16, 690 * k, 680 * k), ornek(j * 1.0 % 2.2))
            koy(o, ceh(.24, 545 * k, 540 * k), ornek((j * 1.0 + .30) % 2.2))
    elif tur == 'baykus':
        for t, s in ((0, .30), (.62, .12), (.80, .55)):
            x = ceh(s, 395 * k, 375 * k, 7, 6)
            koy(o, x + .15 * bant(beyaz(r, len(x)), 300, 700) * np.sin(np.pi * np.arange(len(x)) / len(x)), ornek(t))
    elif tur == 'karga':
        for j in range(r.randint(2, 4)):
            s = r.uniform(.24, .33)
            n = ornek(s)
            f = 520 * k * noktali(n, [(0, .85), (.3, 1.05), (1, .82)])
            x = girtlak(r, f, 1.9, .95, .5) * noktali(n, [(0, 0), (.1, 1), (.7, .8), (1, 0)])
            y = zamanli_suz(x, formant_yanit(np.array([[1050, 1650, 2700, 3900, 5000]] * 2, float), BANT * 3), 512)
            koy(o, norm(y), ornek(j * .52 + r.uniform(0, .05)))
    elif tur == 'kartal':
        for j in range(3):
            koy(o, ceh(.36, 3100 * k, 2250 * k, 28, 60), ornek(j * .5), 1 - .2 * j)
    return o


def cekirge(r, s, f=4700):
    """Agustos bocegi / cirit: saniyede 14-18 kisa darbe."""
    t = zaman(s)
    v = (np.sin(2 * np.pi * r.uniform(14, 18) * t) > .1) * 1.0
    v = alcak(v, 160)
    ac = np.clip(t / .3, 0, 1) * np.clip((s - t) / .3, 0, 1)
    return np.sin(2 * np.pi * f * r.uniform(.96, 1.04) * t) * (.6 + .4 * np.sin(2 * np.pi * f * .012 * t)) * v * ac


def _hayvan(r, s, f, guc, F, gergin, puruz, nefes, k=2.0):
    n = ornek(s)
    x = girtlak(r, noktali(n, f), gergin, puruz, nefes) * noktali(n, guc)
    y = zamanli_suz(x, formant_yanit(np.array([F] * 2, float), BANT * k), 512)
    return norm(y)


def koyun(r):
    s = r.uniform(.6, 1.0)
    x = _hayvan(r, s, [(0, 255), (.2, 285), (1, 235)], [(0, 0), (.1, 1), (.8, .8), (1, 0)], (640, 1650, 2700, 3600, 4600), 1.5, .5, .2)
    return x * (1 - .45 * (.5 + .5 * np.sin(2 * np.pi * r.uniform(7, 9) * np.arange(len(x)) / SR)))


def inek(r):
    return _hayvan(r, r.uniform(1.4, 2.0), [(0, 105), (.25, 150), (.7, 165), (1, 120)], [(0, 0), (.15, .8), (.7, 1), (1, 0)], (330, 780, 1900, 2800, 3700), 1.1, .4, .12)


def kopek(r):
    o = np.zeros(ornek(1.6))
    for j in range(r.randint(2, 5)):
        x = _hayvan(r, .16, [(0, 330), (.25, 520), (1, 270)], [(0, 0), (.12, 1), (.5, .7), (1, 0)], (720, 1500, 2600, 3500, 4500), 1.9, .8, .35)
        koy(o, x, ornek(j * r.uniform(.24, .34)), r.uniform(.7, 1))
    return o


def horoz(r):
    s = 1.9
    n = ornek(s)
    f = [(0, 560), (.10, 760), (.13, 620), (.22, 860), (.27, 700), (.42, 1020), (.75, 930), (1, 600)]
    g = [(0, 0), (.04, .9), (.10, .8), (.13, .1), (.17, .9), (.23, .8), (.26, .1), (.32, 1), (.78, .9), (1, 0)]
    return _hayvan(r, s, f, g, (980, 1900, 3000, 4100, 5200), 1.8, .55, .2)[:n]


def tavuk(r):
    o = np.zeros(ornek(1.5))
    t = 0
    while t < 1.2:
        x = _hayvan(r, r.uniform(.05, .09), [(0, 430), (1, 340)], [(0, 0), (.2, 1), (1, 0)], (900, 1700, 2900, 4000, 5000), 1.5, .5, .3)
        koy(o, x, ornek(t), r.uniform(.4, 1))
        t += r.uniform(.12, .32)
    return o


def kurt(r):
    """Uzak kurt ulumasi."""
    s = r.uniform(3.0, 4.2)
    n = ornek(s)
    f = noktali(n, [(0, 260), (.12, 430), (.25, 505), (.7, 495), (.88, 430), (1, 330)]) * r.uniform(.92, 1.08)
    t = np.arange(n) / SR
    f = f * (1 + .008 * np.sin(2 * np.pi * 4.5 * t))
    ph = 2 * np.pi * np.cumsum(f) / SR
    x = np.sin(ph) + .28 * np.sin(2 * ph) + .10 * np.sin(3 * ph)
    return yanki(x * noktali(n, [(0, 0), (.15, .8), (.6, 1), (1, 0)]), 'vadi', 1.6)


def marti(r):
    o = np.zeros(ornek(2.2))
    for j in range(r.randint(2, 6)):
        x = _hayvan(r, .30, [(0, 880), (.3, 1250), (1, 840)], [(0, 0), (.15, 1), (.6, .8), (1, 0)], (1300, 2500, 3600, 4700, 5800), 1.6, .5, .25, 2.5)
        koy(o, x, ornek(j * r.uniform(.30, .38)), 1 - .1 * j)
    return o
