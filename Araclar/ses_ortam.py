# Dikissiz ortam donguleri ve savas yataklari. Her sey donel uretilir: gurultu FFT ile donel, olaylar sondan basa sarar.
import numpy as np
from ses_temel import *
from ses_carpma import (kipler, patlama, norm, tahta, celik, kilic, kalkan, vurus, orse, ates_tane, gicirti, nal_vurus,
                        sikke, cingirak, can_kucuk, levha)
from ses_canli import (kus, cekirge, koyun, inek, kopek, horoz, tavuk, kurt, marti, havuz, dagit, efor, aci, yanit, kelime,
                       mirilti_kisi, gul, at_soluk, kisneme, kacis, yigin_kukreme, KISI)


class Sahne:
    """Donel stereo tuval: kuru ve yankili iki yol."""

    def __init__(self, sure, tohum, yanki_ad='acik'):
        self.n = ornek(sure)
        self.s = sure
        self.r = np.random.RandomState(tohum)
        self.kuru = np.zeros((self.n, 2))
        self.islak = np.zeros((self.n, 2))
        self.yanki_ad = yanki_ad

    def koy(self, x, t, g=1.0, yon=.5, islak=0.0):
        """yon 0 sol - 1 sag; islak: yanki yoluna giden pay (uzaklik hissi)."""
        k = ornek(t)
        for c, a in ((0, np.cos(yon * np.pi / 2)), (1, np.sin(yon * np.pi / 2))):
            koy_donel(self.kuru[:, c], x, k, g * a)
            if islak:
                koy_donel(self.islak[:, c], x, k, g * a * islak)

    def serp(self, yap, adet, g=(.3, 1), islak=.5, yon=(.05, .95), tiz=None, ara=0.0):
        """Olaylari donguye aralikli serper; ara: en kucuk aralik orani (0 rastgele, 1 esit)."""
        r = self.r
        bas = r.uniform(0, self.s)
        for k in range(adet):
            t = bas + (k + r.uniform(0, 1 - ara)) * self.s / adet
            x = yap(r)
            if tiz:
                x = alcak(x, r.uniform(*tiz))
            self.koy(norm(x), t % self.s, r.uniform(*g), r.uniform(*yon), islak)

    def yatak(self, x, g):
        """Stereo surekli katman (n x 2)."""
        self.kuru += x / (x.std() + 1e-9) * g

    def bitir(self):
        o = self.kuru.copy()
        for c in range(2):
            o[:, c] += evris_donel(self.islak[:, c], ir_al(self.yanki_ad, 11 + c))
        return o


# ---------------------------------------------------------------- surekli katmanlar
def ruzgar(S, lo=70, hi=520, us=1.0, esinti=5, derin=.65, islik_g=0.0):
    """Ruzgar: esinti hem gucu hem parlakligi degistirir. Iki kanal ortak esintiyi paylasir."""
    e = dalga_yavas(S.r, S.n, esinti, .5)
    o = np.zeros((S.n, 2))
    for c in range(2):
        a = bant(renkli(S.r, S.n, us), lo, hi, 1, True)
        b = bant(renkli(S.r, S.n, us), hi, hi * 4, 1, True)
        ek = .8 * e + .2 * dalga_yavas(S.r, S.n, 14, .4)
        a = yuksek(a, 105, 1, True)                              # kulagi yoran alt ugultuyu kes
        o[:, c] = a / a.std() * (1 - derin + derin * ek) + b / b.std() * .5 * ek ** 2
        if islik_g:
            f = 420 + 380 * ek
            x = beyaz(S.r, S.n)
            y = suz(x, [('bant', 620, 14)], True) * ek + suz(x, [('bant', 910, 16)], True) * ek ** 2
            o[:, c] += y / y.std() * islik_g * ek * (f / 600)
    return o, e


def yaprak(S, e, lo=2400, hi=9500, k=2.2):
    """Yaprak / ot hisirtisi: esintiyi izler, kucuk hizli dalgalanmalar tasir."""
    o = np.zeros((S.n, 2))
    for c in range(2):
        x = bant(beyaz(S.r, S.n), lo, hi, 1, True)
        titre = np.abs(bant(beyaz(S.r, S.n), 3, 14, 1, True))
        o[:, c] = x * (.12 + e ** k) * (.4 + titre / titre.mean() * .6)
    return o


def su_akisi(S, parlak=1.0):
    """Dere: surekli hisirti + yuzlerce kabarcik."""
    o = np.zeros((S.n, 2))
    for c in range(2):
        a = bant(beyaz(S.r, S.n), 350, 2400 * parlak, 1, True)
        o[:, c] = a / a.std() * (.8 + .3 * dalga_yavas(S.r, S.n, 22, .3))
    r = S.r
    for _ in range(int(S.s * 26)):
        f, s = r.uniform(420, 1900), r.uniform(.015, .05)
        t = zaman(s)
        x = np.sin(2 * np.pi * (f * t + f * r.uniform(2, 8) * t * t)) * np.exp(-t / (s * .4)) * np.clip(t / .002, 0, 1)
        koy_donel(o[:, r.randint(2)], x, r.randint(S.n), r.uniform(.2, 1.4))
    return o


def konusma_yatagi(S, kisi, tiz=(700, 2400), neseli=.2, bol=5.0):
    """Anlasilmayan kalabalik konusmasi."""
    hav = [mirilti_kisi(S.r, j % len(KISI), bol, neseli) for j in range(9)]
    o = dagit(S.r, S.s, hav, int(kisi * S.s / bol), lambda q: q.uniform(0, S.s), tiz, (.92, 1.22), True, True)
    for c in range(2):
        o[:, c] = suz(o[:, c], [('yuksek', 170, .7), ('raf', 1100, .7, 7)], True)             # konusma netligi
    return o


def ates(S, sik=9.0):
    """Ates: alcak ugultu + citirti."""
    o = np.zeros((S.n, 2))
    for c in range(2):
        a = bant(renkli(S.r, S.n, 1), 60, 480, 1, True)
        t = np.abs(bant(beyaz(S.r, S.n), 4, 11, 1, True))
        b = bant(beyaz(S.r, S.n), 900, 5200, 1, True)
        o[:, c] = a / a.std() * (.5 + .5 * t / t.mean()) * .9 + b / b.std() * .10 * (t / t.mean())
    r = S.r
    for _ in range(int(S.s * sik)):
        x = ates_tane(r)
        t0 = r.randint(S.n)
        for _ in range(1 + (r.uniform() < .25) * r.randint(1, 5)):
            koy_donel(o[:, r.randint(2)], x, t0, min(9, r.pareto(2.2) * 2.2 + .5))
            t0 += ornek(r.uniform(.01, .09))
    return np.tanh(o / 14) * 14


# ---------------------------------------------------------------- ortamlar
def ortam_ova():
    S = Sahne(48, 101)
    w, e = ruzgar(S, 70, 460, 1.0, 5, .55)
    S.yatak(w, .05)
    S.yatak(yaprak(S, e, 3000, 9000), .016)
    S.serp(lambda r: kus(r, 'tarla'), 9, (.034, .102), .5)
    S.serp(lambda r: kus(r, 'baskara'), 5, (.020, .060), .8)
    S.serp(lambda r: kus(r, 'kartal'), 1, (.034, .051), 1.6)
    S.serp(lambda r: cekirge(r, 2.4), 6, (.007, .017), .1)
    return S.bitir()


def ortam_orman():
    S = Sahne(48, 102, 'avlu')
    w, e = ruzgar(S, 60, 380, 1.2, 4, .55)
    S.yatak(w, .040)
    S.yatak(yaprak(S, e, 1700, 8000, 1.6), .030)
    S.yatak(su_akisi(S, .7), .012)
    for tur, n, g in (('ispinoz', 7, (.034, .12)), ('baskara', 6, (.026, .085)), ('guguk', 3, (.034, .06)), ('tarla', 3, (.017, .05))):
        S.serp(lambda r, tur=tur: kus(r, tur), n, g, 1.0)
    S.serp(lambda r: patlama(r, .05, 500, 3200, .0005, .006), 6, (.017, .051), 1.2)       # kopan dal
    S.serp(lambda r: gicirti(r, .8, (210, 330), (8, 22)), 3, (.010, .024), 1.0)          # agac gicirtisi
    return S.bitir()


def ortam_kale():
    S = Sahne(48, 103, 'avlu')
    w, _ = ruzgar(S, 55, 330, 1.3, 5, .55, .10)
    S.yatak(w, .050)
    S.serp(lambda r: gicirti(r, .9, (180, 300), (9, 24)), 4, (.036, .090), 1.4, tiz=(900, 1800))
    S.serp(orse, 9, (.018, .050), 2.0, (.7, .9), (1800, 3000))
    S.serp(lambda r: tahta(r, 120, .4), 5, (.036, .090), 1.8, tiz=(500, 1100))
    S.serp(lambda r: kus(r, 'karga'), 3, (.027, .063), 1.5)
    S.serp(lambda r: kosum_uzak(r), 4, (.014, .036), 1.5)
    S.yatak(bayrak(S), .012)
    return S.bitir()


def kosum_uzak(r):
    return topla(*[geciktir(kipler(r, .2, [f, f * 1.5], [.03, .02], [1, .5]), r.uniform(0, .4)) for f in r.uniform(1800, 3600, 5)])


def bayrak(S):
    """Ruzgarda cirpan sancak bezi."""
    o = np.zeros((S.n, 2))
    for c in range(2):
        x = bant(renkli(S.r, S.n, .6), 180, 1600, 1, True)
        v = np.maximum(0, bant(beyaz(S.r, S.n), 3, 9, 1, True))
        o[:, c] = x * (v / v.mean()) ** 1.6 * (.2 + dalga_yavas(S.r, S.n, 6, .4))
    return o


def ortam_kar():
    S = Sahne(48, 104)
    w, e = ruzgar(S, 60, 620, .9, 6, .6, .16)
    S.yatak(w, .055)
    S.yatak(yaprak(S, e, 3800, 12000, 2.6), .010)                                         # savrulan kar taneleri
    S.serp(lambda r: kus(r, 'karga'), 3, (.028, .060), 1.6)
    S.serp(kurt, 1, (.024, .032), 1.5, tiz=(700, 1000))
    return S.bitir()


def ortam_bozkir():
    S = Sahne(48, 105)
    w, e = ruzgar(S, 80, 700, .8, 5, .6, .04)
    S.yatak(w, .050)
    S.yatak(yaprak(S, e, 3400, 9000, 2.0), .024)
    S.serp(lambda r: cekirge(r, 3.6, 5100), 9, (.007, .022), .1)
    S.serp(lambda r: kus(r, 'tarla'), 5, (.022, .072), .5)
    S.serp(lambda r: kus(r, 'kartal'), 2, (.036, .063), 1.8)
    S.serp(lambda r: kisneme(r), 1, (.018, .025), 2.0, tiz=(1200, 1600))
    return S.bitir()


def ortam_yagmur():
    S = Sahne(48, 106)
    r = S.r
    o = np.zeros((S.n, 2))
    for c in range(2):
        a = bant(beyaz(r, S.n), 900, 9500, 1, True)
        b = bant(renkli(r, S.n, 1), 90, 700, 1, True)
        o[:, c] = a / a.std() * (.8 + .35 * dalga_yavas(r, S.n, 7, .6)) + b / b.std() * .45
    S.yatak(o, .05)
    damla = [topla(patlama(r, .02, 1200, 8000, .0003, r.uniform(.001, .004)), kipler(r, .04, [r.uniform(700, 2600)], [.006], [.5], .0002)) for _ in range(40)]
    for _ in range(1500):
        S.koy(damla[r.randint(40)], r.uniform(0, S.s), r.pareto(3) * .035 + .012, r.uniform(0, 1), .05)
    for t in (9.0, 31.0):                                                                # uzak gok gurultusu
        n = ornek(6)
        x = bant(renkli(r, n, 1.6), 35, 170) * noktali(n, [(0, 0), (.06, 1), (.2, .45), (.32, .8), (.55, .3), (1, 0)])
        S.koy(norm(x), t, .10, r.uniform(.3, .7), .6)
    return S.bitir()


def ortam_gece():
    S = Sahne(48, 107)
    w, _ = ruzgar(S, 60, 300, 1.4, 4, .6)
    S.yatak(w, .030)
    for f, g in ((4300, .012), (4650, .009), (3900, .007)):                              # uc ayri cirit bocegi
        yon = S.r.uniform(.1, .9)
        t = np.arange(S.n) / SR
        kat = round(S.s * 2.3) / S.s
        zarf = np.clip(np.sin(2 * np.pi * kat * t + S.r.uniform(0, 6)) * 3, 0, 1) * (.5 + .5 * np.sign(np.sin(2 * np.pi * round(29 * S.s) / S.s * t)))
        x = np.sin(2 * np.pi * round(f * S.s) / S.s * t) * alcak(zarf, 130, 1, True)
        S.kuru += np.stack([x * np.cos(yon * np.pi / 2), x * np.sin(yon * np.pi / 2)], 1) * g
    S.serp(lambda r: kus(r, 'baykus'), 3, (.034, .068), 1.8, tiz=(900, 1500))
    S.serp(kurt, 1, (.031, .041), 1.4, tiz=(700, 1100))
    S.serp(kopek, 1, (.017, .024), 2.0, tiz=(900, 1300))
    return S.bitir()


def ortam_dunya():
    """Sefer haritasi: yuksekten bakis; genis ruzgar, uzak kuslar, cok hafif sancak."""
    S = Sahne(56, 108, 'vadi')
    w, e = ruzgar(S, 55, 420, 1.1, 5, .55, .05)
    S.yatak(w, .045)
    S.yatak(yaprak(S, e, 3000, 8000), .006)
    S.serp(lambda r: kus(r, 'kartal'), 3, (.024, .050), 1.8)
    S.serp(lambda r: kus(r, 'tarla'), 4, (.008, .024), 1.6)
    S.serp(lambda r: can_kucuk(r), 2, (.006, .012), 2.0, tiz=(1500, 2200))
    return S.bitir()


def dunya_deniz():
    S = Sahne(48, 109)
    r = S.r
    o = np.zeros((S.n, 2))
    t = np.arange(S.n) / S.n * 2 * np.pi
    for f, faz, yon in ((6, 0, .3), (5, 1.7, .7), (4, 3.9, .5)):                         # farkli periyotlu dalgalar
        d = (.5 + .5 * np.sin(f * t + faz + .5 * np.sin(2 * t))) ** 2.6
        k = np.roll(d, ornek(.9)) ** 2
        for c, a in ((0, np.cos(yon * np.pi / 2)), (1, np.sin(yon * np.pi / 2))):
            x = bant(renkli(r, S.n, 1.1), 70, 900, 1, True)
            y = bant(beyaz(r, S.n), 900, 7500, 1, True)
            o[:, c] += (x / x.std() * d + y / y.std() * k * .55) * a
    surekli = np.stack([bant(renkli(r, S.n, .8), 120, 4500, 1, True) for _ in range(2)], 1)     # dalgalar arasinda da deniz duyulur
    S.yatak(o / o.std() + .42 * surekli / surekli.std(), .06)
    S.serp(marti, 5, (.022, .064), 1.0)
    return S.bitir()


def dunya_sehir():
    """Haritada sehre yaklasinca: uzak kalabalik, ors, can."""
    S = Sahne(48, 110, 'avlu')
    S.yatak(konusma_yatagi(S, 22, (450, 1300)), .034)
    w, _ = ruzgar(S, 60, 300, 1.3)
    S.yatak(w, .018)
    S.serp(orse, 16, (.016, .044), 1.8, (.6, .8), (1500, 2600))
    S.serp(kopek, 2, (.020, .040), 1.8, tiz=(1000, 1800))
    S.serp(lambda r: buyuk_can(r, 233), 2, (.060, .072), 1.4, (.35, .45), (1200, 1500), .8)
    return S.bitir()


def buyuk_can(r, f):
    """Kule cani."""
    kat = np.array([.5, 1, 1.2, 1.5, 2.0, 2.5, 2.67, 3.0, 4.1, 5.4])
    f = np.concatenate([f * kat, f * kat * 1.0018])
    return kipler(r, 6.0, f, np.tile([2.6, 1.9, 1.5, 1.0, 1.0, .6, .5, .4, .25, .15], 2), np.tile([.7, .7, .6, .3, .6, .25, .2, .2, .15, .1], 2), .0006)


def ortam_koy():
    S = Sahne(48, 111)
    w, e = ruzgar(S, 70, 420, 1.0, 4, .6)
    S.yatak(w, .026)
    S.yatak(yaprak(S, e, 2500, 8000), .010)
    S.serp(tavuk, 12, (.031, .104), .6)
    S.serp(koyun, 6, (.031, .091), 1.0, tiz=(1500, 3000))
    S.serp(inek, 2, (.052, .091), 1.2, tiz=(900, 1500))
    S.serp(horoz, 2, (.052, .091), 1.5, tiz=(2200, 3400))
    S.serp(kopek, 2, (.031, .065), 1.4, tiz=(1300, 2600))
    S.serp(lambda r: topla(tahta(r, 300, .2), geciktir(tahta(r, 420, .15) * .5, .16)), 9, (.039, .091), 1.2, (.65, .8), (1400, 2400))
    S.serp(lambda r: kus(r, 'baskara'), 6, (.021, .078), .8)
    S.yatak(konusma_yatagi(S, 3, (700, 1700)), .006)
    return S.bitir()


def ortam_pazar():
    """Sehir pazari: yogun konusma, satici bagirislari, para, araba, demirci."""
    S = Sahne(48, 112, 'avlu')
    r = S.r
    S.yatak(konusma_yatagi(S, 30, (900, 3000), .35), .052)
    satici = [kelime(r, j % 7, ['hey', 'haydi', 'evet', 'aah'][j % 4], KISI[j % 7][1] * r.uniform(1.4, 1.8)) for j in range(8)]
    S.serp(lambda q: satici[q.randint(8)], 11, (.036, .100), 1.1, tiz=(1800, 3600))
    S.serp(lambda q: topla(*[geciktir(sikke(q) * q.uniform(.3, 1), q.uniform(0, .3)) for _ in range(5)]), 8, (.012, .036), .6)
    S.serp(orse, 14, (.020, .048), 1.5, (.75, .92), (2200, 3600))
    S.serp(lambda q: nal_vurus(q, 'tas'), 26, (.016, .048), 1.0, (.1, .45), (1800, 3600))
    S.serp(lambda q: gicirti(q, 1.1, (200, 420), (12, 34)), 5, (.020, .048), 1.0)
    S.serp(tavuk, 5, (.016, .040), .8)
    S.serp(kopek, 1, (.028, .040), 1.4, tiz=(1500, 2500))
    S.serp(lambda q: gul(q, q.randint(7), 190, 5), 3, (.024, .048), 1.1, tiz=(1500, 2800))
    return S.bitir()


def ortam_meyhane():
    S = Sahne(48, 113, 'oda')
    r = S.r
    S.yatak(konusma_yatagi(S, 20, (1100, 3200), .6), .055)
    S.yatak(ates(S, 5), .016)
    S.serp(lambda q: gul(q, q.randint(7), KISI[q.randint(7)][1] * q.uniform(1.4, 1.9), q.randint(4, 8), q.choice(['a', 'e', 'o'])), 9, (.045, .120), 1.2, tiz=(1800, 3600))
    S.serp(lambda q: topla(tahta(q, 420, .15), kipler(q, .1, [980, 1720], [.02, .012], [.4, .2])), 22, (.022, .075), 1.0)   # tahta kupa
    S.serp(lambda q: topla(tahta(q, 130, .3), gicirti(q, .4, (240, 420), (14, 40)) * .3), 6, (.022, .060), 1.0)            # sandalye
    return S.bitir()


def ortam_kamp():
    """Ordu kampi / haydut kampi: ates, atlar, alcak konusma, bileme."""
    S = Sahne(48, 114)
    w, _ = ruzgar(S, 60, 340, 1.2)
    S.yatak(w, .020)
    S.yatak(ates(S, 8), .030)
    S.yatak(konusma_yatagi(S, 6, (800, 2200), .2), .020)
    S.serp(at_soluk, 5, (.024, .060), .8)
    S.serp(bileme, 6, (.020, .044), .9, (.6, .85))
    S.serp(lambda q: kosum_uzak(q), 6, (.012, .028), .8)
    return S.bitir()


def bileme(r):
    """Bileme tasinda kilic: iki cekis."""
    o = np.zeros(ornek(1.5))
    ir = norm(celik(r, .6, .0002))
    for j in range(2):
        n = ornek(.55)
        x = bant(beyaz(r, n), 2300, 9000) * noktali(n, [(0, 0), (.2, .8), (.8, 1), (1, 0)])
        koy(o, norm(evris(x, ir)[:n]), ornek(j * .75))
    return o


def ates_citirti():
    S = Sahne(30, 115, 'oda')
    S.yatak(ates(S, 10), .06)
    return S.bitir()


# ---------------------------------------------------------------- savas yataklari
def _savas_havuzu(r):
    s = [norm(kilic(r)) * .85 for _ in range(7)] + [norm(kalkan(r, a)) * .8 for a in ('kilic', 'balta', 'topuz', 'mizrak')]
    s += [norm(vurus(r, a, b)) * .7 for a in ('kilic', 'balta', 'topuz') for b in ('zincir', 'plaka')]
    return s + [norm(levha(r, 1)) * .5 for _ in range(2)]


def savas_ugultu():
    """Uzak savas: tizleri erimis yuzlerce carpisma, kukreyen kalabalik, nal ugultusu."""
    S = Sahne(48, 121, 'vadi')
    r = S.r
    v = [norm(x) for x in havuz(r, efor, 6) + havuz(r, aci, 7) + havuz(r, yanit, 5) + havuz(r, kacis, 4)]
    S.yatak(dagit(r, S.s, _savas_havuzu(r), 950, lambda q: q.uniform(0, S.s), (650, 2100), (.8, 1.15), True, True), .040)
    S.yatak(dagit(r, S.s, v, 620, lambda q: q.uniform(0, S.s), (600, 1900), (.85, 1.2), True, True), .034)
    for c in range(2):
        g = bant(renkli(r, S.n, 1.2), 40, 240, 1, True) * (.6 + .6 * dalga_yavas(r, S.n, 9, .3))
        k = bant(renkli(r, S.n, .6), 380, 1300, 1, True) * (.5 + .7 * dalga_yavas(r, S.n, 12, .2))
        S.kuru[:, c] += g / g.std() * .018 + k / k.std() * .012
    S.islak += S.kuru * .5
    return S.bitir()


def savas_yakin():
    """Yakin carpisma katmani: secilebilen vuruslar, bagirislar; yogun anda ugultunun ustune biner."""
    S = Sahne(44, 122, 'acik')
    r = S.r
    v = [norm(x) for x in havuz(r, efor, 7) + havuz(r, aci, 8) + havuz(r, yanit, 5)]
    S.yatak(dagit(r, S.s, _savas_havuzu(r), 520, lambda q: q.uniform(0, S.s), (2400, 7000), (.88, 1.12), True, True), .050)
    S.yatak(dagit(r, S.s, v, 270, lambda q: q.uniform(0, S.s), (1800, 5000), (.9, 1.15), True, True), .030)
    S.islak += S.kuru * .5
    return S.bitir()


def ordu_mirilti():
    """Savastan once bekleyen ordu: alcak konusma, kosum, zirh, at, tek tuk emir."""
    S = Sahne(48, 123)
    r = S.r
    S.yatak(konusma_yatagi(S, 26, (550, 1700), .1), .040)
    S.serp(lambda q: levha(q, 1, .0006), 26, (.011, .036), .9, tiz=(1500, 3600))
    S.serp(kosum_uzak, 18, (.011, .032), .8, tiz=(2500, 5000))
    S.serp(at_soluk, 6, (.022, .054), .9)
    S.serp(lambda q: kisneme(q), 1, (.040, .054), 1.6, tiz=(1800, 2400))
    emir = [kelime(r, j, ['hey', 'evet', 'hu'][j % 3], KISI[j][1] * 1.7) for j in range(5)]
    S.serp(lambda q: emir[q.randint(5)], 5, (.025, .054), 1.5, tiz=(1300, 2400))
    S.yatak(bayrak(S), .008)
    return S.bitir()


HEPSI = dict(ortam_ova=ortam_ova, ortam_orman=ortam_orman, ortam_kale=ortam_kale, ortam_kar=ortam_kar, ortam_bozkir=ortam_bozkir,
             ortam_yagmur=ortam_yagmur, ortam_gece=ortam_gece, ortam_dunya=ortam_dunya, dunya_deniz=dunya_deniz, dunya_sehir=dunya_sehir,
             ortam_koy=ortam_koy, ortam_pazar=ortam_pazar, ortam_meyhane=ortam_meyhane, ortam_kamp=ortam_kamp, ates_citirti=ates_citirti,
             savas_ugultu=savas_ugultu, savas_yakin=savas_yakin, ordu_mirilti=ordu_mirilti)
