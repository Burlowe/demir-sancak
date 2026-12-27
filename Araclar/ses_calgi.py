# Calgi sentezi (eklemeli): kopuz, kemence, kaval, boru, yaylilar, koro, dem, bendir, kos, tef, trampet, canlar.
import os
import sys
import numpy as np
from ses_temel import *
from ses_carpma import kipler, patlama, norm, tahta
from ses_canli import UNLU, BANT, KISI

_ADIM = dict(C=0, D=2, E=4, F=5, G=7, A=9, B=11)


def hz(ad):
    """'F#4', 'Bb3' -> frekans. La4 = 440."""
    i = 1
    y = _ADIM[ad[0]]
    while ad[i] in '#b':
        y += 1 if ad[i] == '#' else -1
        i += 1
    return 440 * 2 ** ((y + 12 * (int(ad[i:]) + 1) - 69) / 12)


def ezgi(metin):
    """'D4:1.5 E4*:.5 | -:3' -> [(vurus, perde Hz / None, sure, carpma mi)]. '|' yalniz okumak icindir."""
    o, v = [], 0.0
    for m in metin.replace('|', ' ').split():
        ad, _, s = m.partition(':')
        s = float(s or 1)
        o.append((v, None if ad == '-' else hz(ad.rstrip('*')), s, ad.endswith('*')))
        v += s
    return o


def _zarf(n, atak, birak):
    t = np.arange(n) / SR
    s = n / SR
    return np.sin(np.clip(t / atak, 0, 1) * np.pi / 2) ** 2 * np.sin(np.clip((s - t) / birak, 0, 1) * np.pi / 2) ** 2


def _harmonik(ph, g, zarf_us=None, e=None):
    """Sum g[k] sin(k ph); e verilirse ust harmonikler zarfin kuvvetiyle acilir (uflemeli parlakligi)."""
    o = np.zeros(len(ph))
    for k, a in enumerate(g, 1):
        if a < 1e-4:
            continue
        x = np.sin(k * ph + .7 * k * k)
        o += a * x * (e ** (1 + zarf_us * (k - 1)) if e is not None else 1)
    return o


# ---------------------------------------------------------------- telliler
def kopuz(r, f, s=2.6, guc=.7, parlak=1.0):
    """Cift telli mizrapli calgi: mizrap yeri tarak etkisi, harmonige gore sonum, tahta govde."""
    n = ornek(s)
    t = np.arange(n) / SR
    k = np.arange(1, int(min(34, 13000 / f)) + 1)
    p = r.uniform(.14, .21)
    g = np.abs(np.sin(np.pi * k * p)) / k ** 1.02 * np.exp(-k * (1.05 - guc) * .11 / parlak)
    b = .6 + .45 * (f / 220) ** .6 + .020 * k ** 1.7 * (f / 220) ** .5
    o = np.zeros(n)
    for det, gec_ in ((r.uniform(-1.5, 0), 0), (r.uniform(1.5, 4.5), r.uniform(.003, .008))):
        f1 = f * 2 ** (det / 1200)
        kay = 1 + .0022 * guc * np.exp(-t / .05)
        ph = 2 * np.pi * np.cumsum(f1 * kay) / SR
        x = np.zeros(n)
        for j in range(len(k)):
            m = min(n, ornek(6.5 / b[j]))                       # -56 dB altini hesaplama
            sert = np.sqrt(1 + .00012 * k[j] ** 2)              # tel sertligi: ust harmonikler hafif tizlesir
            x[:m] += g[j] * np.sin(k[j] * sert * ph[:m] + r.uniform(0, .5)) * np.exp(-t[:m] * b[j])
        o = topla(o, geciktir(x, gec_))[:n]
    miz = patlama(r, .03, 1500, 7000, .0003, .003) * .05 * guc + patlama(r, .03, 140, 420, .001, .009) * .10
    o = topla(o * np.clip(t / .0012, 0, 1), miz)[:n]
    o = suz(o, [('tepe', 118, 2.5, 4), ('tepe', 236, 2.2, 4), ('tepe', 440, 2, 3), ('tepe', 1150, 2, 2), ('raf', 4200, .7, -5)])
    return o * _zarf(n, .0005, min(.12, s * .3)) * (.35 + .65 * guc) * .5


def kemence(r, f, s, guc=.7, kay_=None, tit=1.0):
    """Yayli: testere benzeri kaynak + kutu tinlamalari + yay hisirtisi. kay_: onceki perde (portamento)."""
    n = ornek(s)
    t = np.arange(n) / SR
    vib = tit * .0085 * np.sin(2 * np.pi * (5.4 + r.uniform(-.3, .3)) * t + r.uniform(0, 1)) * np.clip((t - .22) / .30, 0, 1)
    bas = kay_ / f if kay_ else 2 ** (-.7 / 12)
    kayma = 1 + (bas - 1) * np.exp(-t / (.035 if kay_ else .022))
    f1 = f * kayma * (1 + vib + .0016 * alcak(beyaz(r, n), 9) * 40)
    ph = 2 * np.pi * np.cumsum(f1) / SR
    k = np.arange(1, int(min(32, 11500 / f)) + 1)
    x = _harmonik(ph, 1 / k ** (1.12 - .22 * guc))
    e = _zarf(n, .055, min(.10, s * .35)) * (.82 + .18 * np.sin(np.pi * np.clip(t / s, 0, 1)))
    hh = bant(beyaz(r, n), 1800, 7500) * (.6 + .4 * np.sin(ph))
    x = (x + hh * .05 * (1 + 2.5 * np.exp(-t / .04))) * e
    x = suz(x, [('yuksek', 180, .7), ('tepe', 290, 3, 5), ('tepe', 520, 3.5, 5), ('tepe', 900, 3, -4), ('tepe', 1300, 3, 4), ('tepe', 2600, 1.6, 6), ('alcak', 5200, .7)])
    return x * .33 * (.4 + .6 * guc)


def kaval(r, f, s, guc=.6, carp=False):
    """Uflemeli: az harmonik, ton cevresinde nefes, gec gelen vibrato; carp: usten carpma notasi."""
    n = ornek(s)
    t = np.arange(n) / SR
    v = np.clip((t - .28) / .35, 0, 1) * np.sin(2 * np.pi * (4.9 + r.uniform(-.3, .3)) * t)
    kay = 1 - .012 * np.exp(-t / .03) + .0055 * v
    if carp:
        kay = kay * np.where(t < .055, 2 ** (2 / 12), 1)
        kay = alcak(np.concatenate([np.full(300, kay[0]), kay]), 90)[300:] if n > 600 else kay
    ph = 2 * np.pi * np.cumsum(f * kay) / SR
    e = _zarf(n, .050, min(.09, s * .35)) * (1 + .10 * v)
    x = _harmonik(ph, [1, .42, .24, .09, .05, .025], .35, e)
    nef = suz(beyaz(r, n), [('bant', min(f, 5000), 5)]) * .55 + suz(beyaz(r, n), [('bant', min(2 * f, 9000), 7)]) * .25 + bant(beyaz(r, n), 2200, 9000) * .035
    x += nef * e * (.10 + .55 * np.exp(-t / .035)) * 1.5
    return x * .54 * (.45 + .55 * guc)


def boru(r, f, s, guc=.8, ad=2):
    """Dogal boru toplulugu: guc arttikca acilan harmonikler, dudak kaymasi, kucuk akort farklari."""
    n = ornek(s + .06)
    o = np.zeros(n)
    t = np.arange(n) / SR
    for j in range(ad):
        det = 2 ** (r.uniform(-7, 7) / 1200)
        kay = 1 - .045 * np.exp(-t / .020) + .0030 * np.sin(2 * np.pi * r.uniform(4.6, 5.6) * t) * np.clip((t - .35) / .3, 0, 1)
        kay = kay * (1 + .0025 * alcak(beyaz(r, n), 12) * 35)
        ph = 2 * np.pi * np.cumsum(f * det * kay) / SR
        e = _zarf(n, r.uniform(.028, .05), min(.13, s * .4)) * (.80 + .20 * np.exp(-t / .16)) * (1 + .03 * np.sin(2 * np.pi * 5 * t))
        k = np.arange(1, int(min(26, 9000 / f)) + 1)
        fk = f * k
        g = (fk / 420) ** .55 / (1 + (fk / (560 + 1150 * guc)) ** 2.6)
        x = _harmonik(ph, g / g.max(), .16, e)
        o = topla(o, geciktir(x, r.uniform(0, .014)))[:n]
    o += bant(beyaz(r, n), 500, 3000) * _zarf(n, .02, .05) * .02 * np.sqrt(ad)
    return suz(o, [('tepe', 480, 1.4, 3), ('tepe', 1200, 1.6, 3), ('alcak', 6500, .7)]) / ad ** .6 * .30 * (.35 + .65 * guc)


def yaylilar(r, f, s, guc=.5, atak=.45, ad=5):
    """Yayli toplulugu: uzun tutulan yumusak zemin."""
    n = ornek(s)
    t = np.arange(n) / SR
    k = np.arange(1, int(min(18, 6000 / f)) + 1)
    o = np.zeros(n)
    for _ in range(ad):
        det = 2 ** (r.uniform(-9, 9) / 1200)
        ph = 2 * np.pi * np.cumsum(f * det * (1 + .0035 * np.sin(2 * np.pi * r.uniform(4.4, 6) * t + r.uniform(0, 6)))) / SR + r.uniform(0, 6)
        o += _harmonik(ph, 1 / k ** 1.25)
    e = _zarf(n, min(atak, s * .4), min(atak * 1.2, s * .45))
    return suz(o * e, [('tepe', 300, 2, 3), ('tepe', 560, 2, 2), ('alcak', 1500 + 2200 * guc, .7)]) / np.sqrt(ad) * .28 * (.4 + .6 * guc)


def yay_kisa(r, f, s=.22, guc=.8):
    """Kisa yay vurusu (ostinato)."""
    n = ornek(s)
    t = np.arange(n) / SR
    k = np.arange(1, int(min(26, 7000 / f)) + 1)
    o = np.zeros(n)
    for _ in range(3):
        ph = 2 * np.pi * f * 2 ** (r.uniform(-8, 8) / 1200) * t + r.uniform(0, 6)
        o += _harmonik(ph, 1 / k ** (1.2 - .2 * guc))
    o = (o + bant(beyaz(r, n), 900, 5000) * .25) * _zarf(n, .008, s * .5) * np.exp(-t / (s * .6))
    return suz(o, [('tepe', 230, 2, 4), ('tepe', 700, 2, 3), ('alcak', 4200, .7)]) * .19 * guc


def koro(r, f, s, unlu='o', guc=.6, ad=5):
    """Erkek korosu: her ses ayri titrer; formant zarfi harmoniklere uygulanir."""
    n = ornek(s)
    t = np.arange(n) / SR
    o = np.zeros(n)
    k = np.arange(1, int(min(40, 5200 / f)) + 1)
    for j in range(ad):
        boy = KISI[j % len(KISI)][0]
        fk = f * k
        H = np.ones(len(k), complex)
        for q in range(5):
            F, B = UNLU[unlu][q] / boy, BANT[q] * 1.5
            H *= F * F / (F * F - fk ** 2 + 1j * fk * B)
        g = np.abs(H) / k ** 1.0
        f1 = f * 2 ** (r.uniform(-10, 10) / 1200) * (1 + .006 * np.sin(2 * np.pi * r.uniform(4.8, 6) * t + r.uniform(0, 6)) * np.clip(t / .5, 0, 1) - .02 * np.exp(-t / .06))
        ph = 2 * np.pi * np.cumsum(f1) / SR + r.uniform(0, 6)
        o += _harmonik(ph, g / g.max())
    o += bant(beyaz(r, n), 400, 2600) * .08
    return o * _zarf(n, min(.28, s * .35), min(.35, s * .4)) / np.sqrt(ad) * .20 * (.4 + .6 * guc)


def dem(r, f, s, donel_sure=None):
    """Tekerlekli keman / tulum demi: kok + besli, yavas degisen tini. donel_sure verilirse dikissiz."""
    n = ornek(s)
    t = np.arange(n) / SR
    o = np.zeros(n)
    for f0, g in ((f, 1), (f * 1.4983, .5), (f * 2, .4)):
        for det in (-.0011, .0013):
            f1 = f0 * (1 + det)
            if donel_sure:
                f1 = round(f1 * donel_sure) / donel_sure
            for k in range(1, 15):
                a = 1 / k ** 1.15 * (.6 + .4 * np.sin(2 * np.pi * t * round(1 + k * .7) / s + k * 1.7))
                o += g * a * np.sin(2 * np.pi * f1 * k * t + k * k)
    x = suz(o, [('tepe', 420, 1.5, 3), ('alcak', 2200, .7)], donel=bool(donel_sure))
    return x * .10 * (1 if donel_sure else _zarf(n, .6, .8))


# ---------------------------------------------------------------- vurmalilar
_ZAR = np.array([1, 1.594, 2.136, 2.296, 2.653, 2.918, 3.156, 3.501, 3.6, 4.06])


def zar(r, f, s, sonum, sert, g):
    """Gergin deri: dairesel zar kipleri, vurusta gerilip dusen perde."""
    n = ornek(s)
    t = np.arange(n) / SR
    kay = 1 + .16 * sert * np.exp(-t / .028)
    ph = 2 * np.pi * np.cumsum(f * kay) / SR
    o = np.zeros(n)
    for j, m in enumerate(_ZAR):
        a = (1 if j == 0 else sert * r.uniform(.25, .6) / (1 + j * .25))
        o += a * np.sin(m * ph + r.uniform(0, .4)) * np.exp(-t / (sonum / (1 + .75 * j)))
    return o * np.clip(t / .0015, 0, 1) * g


def bendir(r, tur='dum', g=1.0):
    if tur == 'dum':
        x = topla(zar(r, r.uniform(80, 86), .7, .17, .65, 1.3), patlama(r, .05, 300, 2600, .0006, .007) * .20)
    elif tur == 'tek':
        x = topla(zar(r, r.uniform(205, 222), .3, .045, 1.0, .75), patlama(r, .05, 900, 6500, .0003, .010) * .34)
    else:                                                       # ka: hafif parmak
        x = topla(zar(r, r.uniform(240, 262), .2, .025, .9, .42), patlama(r, .04, 1200, 6000, .0003, .008) * .20)
    vizilti = bant(beyaz(r, len(x)), 1800, 5200) * np.exp(-np.arange(len(x)) / SR / .09) * .02
    return (x + vizilti * (1 if tur == 'dum' else .4)) * g


def kos(r, g=1.0, f=None):
    """Buyuk savas davulu."""
    f = f or r.uniform(50, 55)
    return topla(zar(r, f, 1.5, .34, 1.1, .9), patlama(r, .12, 110, 1100, .001, .024) * .42, patlama(r, .04, 900, 5200, .0004, .007) * .24) * g


def davul_cubuk(r, g=1.0):
    """Davulun ince yuzune cubuk."""
    return topla(zar(r, r.uniform(168, 180), .25, .040, 1.0, .60), patlama(r, .05, 1300, 8000, .0002, .009) * .34) * g


def trampet(r, g=1.0):
    n = ornek(.24)
    kir = bant(beyaz(r, n), 1600, 8500) * np.exp(-np.arange(n) / SR / .055) * .42
    return topla(zar(r, r.uniform(188, 200), .24, .05, .9, .60), kir) * g


def tef(r, g=1.0, s=.22):
    """Tef zilleri."""
    f = r.uniform(4200, 9500, 14)
    x = kipler(r, s, f, r.uniform(.02, .07, 14), r.uniform(.3, 1, 14), .00005)
    return topla(x * .15, patlama(r, .08, 5000, 12000, .001, .022) * .11) * g


def zil_bag(r, g=1.0):
    """Cingirak demeti: tek silkme."""
    o = np.zeros(ornek(.4))
    for _ in range(9):
        f = r.uniform(2700, 5600)
        koy(o, kipler(r, .3, [f, f * 1.005, f * 1.97], [.06, .058, .03], [1, .7, .4], .00006), ornek(abs(r.normal(.012, .012))), r.uniform(.3, 1))
    return o * .12 * g


def cancik(r, f, s=2.4, g=1.0):
    """Akortlu kucuk can (metal cubuk / el cani)."""
    x = kipler(r, s, [f, f * 2.0, f * 2.76, f * 4.07, f * 5.4], np.array([.75, .42, .30, .16, .08]) * (880 / f) ** .4, [1, .32, .26, .12, .08], .00012)
    return x * .22 * g


def buyuk_can(r, f, g=1.0):
    kat = np.array([.5, 1, 1.2, 1.5, 2.0, 2.5, 2.67, 3.0, 4.1])
    fr = np.concatenate([f * kat, f * kat * 1.0016])
    return kipler(r, 6.5, fr, np.tile([2.8, 2.1, 1.6, 1.0, 1.1, .6, .5, .4, .25], 2), np.tile([.7, .8, .6, .3, .6, .25, .2, .2, .12], 2), .0005) * .06 * g


def orse_muzik(r, g=1.0):
    f = r.uniform(1150, 1200)
    return kipler(r, .8, [f, f * 1.004, f * 1.74, f * 2.9, f * 4.3], [.20, .19, .13, .08, .05], [1, .7, .7, .5, .3], .0001) * .20 * g


def takoz(r, g=1.0):
    return tahta(r, r.uniform(760, 840), .1, .05, .0003) * .60 * g


# ---------------------------------------------------------------- tuval
class Muzik:
    """Vurus tabanli stereo tuval. dongu=True ise kuyruklar basa sarar ve yanki donel hesaplanir."""

    def __init__(self, bpm, olcu, vurus, tohum, dongu=True, kuyruk=3.5):
        self.v = 60 / bpm
        self.olcu = olcu                                        # olcudeki vurus sayisi
        self.top = olcu * vurus
        self.dongu = dongu
        self.n = ornek(self.top * self.v + (0 if dongu else kuyruk))
        self.r = np.random.RandomState(tohum)
        self.kuru = np.zeros((self.n, 2))
        self.islak = np.zeros((self.n, 2))
        self.iz = {} if os.environ.get('SES_DENGE') else None   # calgi basina guc (denge olcumu)

    def koy(self, x, vurus, g=1.0, yon=.5, yk=.35, insan=.006):
        if self.iz is not None:
            ad = sys._getframe(1).f_locals
            ad = getattr(ad.get('calgi') or ad.get('yap'), '__name__', sys._getframe(1).f_code.co_name)
            if ad == '<lambda>':
                ad = 'ritim_' + str(sys._getframe(1).f_locals.get('c'))
            self.iz.setdefault(ad, []).append((vurus, len(x) / SR, float((k_agirlik(x * g) ** 2).sum())))
        t = vurus * self.v + self.r.uniform(-insan, insan)
        k = ornek(max(0, t)) if not self.dongu else ornek(t)
        for c, a in ((0, np.cos(yon * np.pi / 2)), (1, np.sin(yon * np.pi / 2))):
            (koy_donel if self.dongu else koy)(self.kuru[:, c], x, k, g * a * 1.414)
            (koy_donel if self.dongu else koy)(self.islak[:, c], x, k, g * a * yk * 1.414)

    def cal(self, calgi, nota, bas=0, g=1.0, yon=.5, yk=.35, guc=.7, bag=1.03, okt=1.0, **ek):
        """ezgi() metnini bir calgiyla calar. bas: baslangic vurusu; bag: nota boyu carpani; okt: perde carpani."""
        onceki = None
        for v, f, s, carp in ezgi(nota) if isinstance(nota, str) else nota:
            if f is None:
                onceki = None
                continue
            f *= okt
            sn = s * self.v * bag
            vur = guc * self.r.uniform(.90, 1.06) * (1.06 if v % self.olcu == 0 else 1)
            if calgi is kopuz:
                x = kopuz(self.r, f, max(1.1, min(2.8, sn * 1.8)), min(1, vur), **ek)
            elif calgi is kemence:
                x = kemence(self.r, f, sn, min(1, vur), onceki if onceki and .6 < onceki / f < 1.7 else None, **ek)
            elif calgi is kaval:
                x = kaval(self.r, f, sn, min(1, vur), carp, **ek)
            else:
                x = calgi(self.r, f, sn, guc=min(1, vur), **ek)
            self.koy(x, bas + v, g, yon, yk)
            onceki = f

    def bitir(self, k=1.15):
        o = self.kuru.copy()
        for c in range(2):
            ir = ir_al('salon', 21 + c)
            y = self.islak[:, c]
            o[:, c] += evris_donel(y, ir) if self.dongu else evris(y, ir)[:self.n]
        tep = np.percentile(np.abs(o), 99.95)
        return np.tanh(o / tep * k) / k                          # hafif bant doyumu: davul tepelerini yumusatir
