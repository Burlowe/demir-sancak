"""Pencere, panel, dugme, sekme, cubuk ve yuva resimleri. 1 arayuz birimi = 2 piksel (4K'da birebir)."""
from arayuz_cizim import *

MESE0, MESE1 = renk('#17110c'), renk('#33251a')
DEMIR0, DEMIR1 = renk('#1d1d1f'), renk('#56534f')
ALTIN0, ALTIN1, ALTIN2 = renk('#5c4320'), renk('#b88f4b'), renk('#f0d596')
KIRMIZI0, KIRMIZI1 = renk('#43100d'), renk('#8e2a20')
PARSOMEN0, PARSOMEN1 = renk('#b9a075'), renk('#e2d0a8')


def karis(a, b, t):
    return a + (b - a) * t[..., None]


def golge_a(a):
    """Dogrusal renk uzayinda karistirilinca goze a kadar koyu gelen alfa."""
    return 1 - (1 - np.clip(a, 0, 1)) ** 2.2


# ---------------------------------------------------------------- dosenen dokular
def mese(n=1024):
    """Koyu mese: yatay damar, seyrek tahta derzi. Uzerinde yazi okunacagi icin karsitligi dusuk."""
    y = (np.arange(n) + .5) / n
    tahta = 4
    r = np.zeros((n, n), np.float32)
    ton = np.zeros((n, n), np.float32)
    for i in range(tahta):
        a, b = i * n // tahta, (i + 1) * n // tahta
        damar = gurultu(n, n, 3, 5, 40 + i * 7, fy=34)
        ince = gurultu(n, n, 6, 3, 90 + i * 5, fy=150)
        halka = np.sin((y[:, None] * 46 + gurultu(n, n, 2, 4, 20 + i, fy=5) * 5) * 6.28)
        r[a:b] = (damar * .55 + ince * .35 + halka * .10)[a:b]
        ton[a:b] = [-.10, .06, -.02, .10][i]
    d = np.abs(((y * tahta) % 1) - .5) * 2
    derz = yum(.972, .995, d)[:, None] * np.ones((1, n), np.float32)
    isik = yum(.94, .97, d)[:, None] * (1 - derz) * (((y * tahta) % 1) < .5)[:, None]
    t = np.clip(.46 + r * .62 + ton, 0, 1)
    c = karis(MESE0, MESE1, t)
    c = c * (1 - derz * .62)[..., None] + (isik * .035)[..., None]
    return c


def parsomen(n=1024):
    leke = gurultu(n, n, 2, 4, 3)
    lif = gurultu(n, n, 26, 3, 8, fy=9)
    ince = gurultu(n, n, 90, 2, 12, fy=90)
    t = np.clip(.62 + leke * .55 + lif * .12 + ince * .10, 0, 1)
    c = karis(PARSOMEN0, PARSOMEN1, t)
    koyu = yum(.34, .62, gurultu(n, n, 5, 5, 31))
    return c * (1 - koyu * .10)[..., None]


def demir(n=512):
    dov = gurultu(n, n, 9, 3, 5)
    ince = gurultu(n, n, 60, 2, 9)
    t = np.clip(.32 + dov * .30 + ince * .16, 0, 1)
    return karis(DEMIR0, renk('#35322f'), t)


def dose_kaydet(c, y):
    os.makedirs(os.path.dirname(y), exist_ok=True)
    Image.fromarray((np.clip(c, 0, 1) * 255 + np.random.RandomState(1).rand(*c.shape)).astype(np.uint8), 'RGB').save(y)


def kes(c, w, h):
    """Dokudan parca alir (gerekirse tekrar eder)."""
    k = np.tile(c, (h // c.shape[0] + 1, w // c.shape[1] + 1, 1))
    return k[:h, :w]


# ---------------------------------------------------------------- kabartma yardimcilari
def bant(t, d, dis, kal, koyu, acik, dok=None, egim=1.0):
    """d uzakliginda, dis..dis-kal arasinda isikli metal bant (dis eksi degerdir)."""
    m = A(d - dis) * A(-(d - (dis - kal)))
    gy, gx = np.gradient(d)
    yon = -(gx * .55 + gy * .83)          # isik sol ustten
    u = np.clip((dis - d) / kal, 0, 1)    # 0 dis kenar, 1 ic kenar
    prof = np.cos(u * np.pi)              # dis kenar isiga, ic kenar golgeye
    s = np.clip(.5 + .5 * yon * prof * egim, 0, 1)
    if dok is not None:
        s = np.clip(s + dok, 0, 1)
    t.kat(karis(koyu, acik, s), m)
    return m


def altin_ip(t, d, x, kal=2.4, a=1.0, toh=2):
    """Altin iplik: ince, hafif bukumlu cizgi."""
    h, w = d.shape
    X, Y = np.meshgrid(np.arange(w), np.arange(h))
    bukum = .5 + .5 * np.sin((X + Y) * .9)
    gy, gx = np.gradient(d)
    yon = np.clip(.55 - (gx * .4 + gy * .6) * .45, 0, 1)
    c = karis(ALTIN0, ALTIN1, np.clip(yon + bukum * .25, 0, 1))
    c = karis(c, ALTIN2, np.clip(yon - .55, 0, 1) * bukum)
    t.kat(renk('#0a0705'), hat(d - x, kal + 3) * .55 * a)
    t.kat(c, hat(d - x, kal) * a)


def percin(t, x, y, r=7, koyu=ALTIN0, acik=ALTIN2):
    h, w = t.a.shape
    X, Y = np.meshgrid(np.arange(w) + .5, np.arange(h) + .5)
    q = np.hypot(X - x, Y - y)
    t.kat(renk('#080604'), np.clip(1 - np.abs(q - r) / 4, 0, 1) * .7)
    s = np.clip(.45 - ((X - x) * .5 + (Y - y) * .8) / r * .55, 0, 1)
    t.kat(karis(koyu, acik, s), A(q - r))
    t.kat(renk('#fff6dc'), np.clip(1 - np.hypot(X - x + r * .35, Y - y + r * .4) / (r * .45), 0, 1) * .5)


def elmas(t, x, y, r, koyu=ALTIN0, acik=ALTIN2):
    h, w = t.a.shape
    X, Y = np.meshgrid(np.arange(w) + .5, np.arange(h) + .5)
    q = np.abs(X - x) + np.abs(Y - y)
    t.kat(renk('#080604'), A((q - r - 3) * .7) * .8)
    s = np.clip(np.where(Y < y, .85, .35) - np.where(X > x, .22, 0), 0, 1)
    t.kat(karis(koyu, acik, s.astype(np.float32)), A((q - r) * .7))


# ---------------------------------------------------------------- pencere
def pencere_cerceve():
    """Mese pencerenin demir kusagi: 384 px, kenar 128. Ortasi bos."""
    n = 384
    t = Tuval(n)
    d = kesik(n, n, 26, 2)
    g = gurultu(n, n, 24, 3, 4) * .20
    ic = d + 30
    # ice dusen golge
    t.kat(renk('#050302'), golge_a(np.clip(1 - np.maximum(-ic, 0) / 46, 0, 1) ** 2 * .55) * A(ic))
    bant(t, d, 0, 30, DEMIR0 * .8, DEMIR1, g, .9)
    t.kat(renk('#070505'), hat(d + 1, 3) * .9)
    t.kat(renk('#070505'), hat(d + 30, 3.5) * .9)
    altin_ip(t, d, -20.5, 3)
    altin_ip(t, d, -38, 2, .75)
    # kose levhalari
    for sx in (0, 1):
        for sy in (0, 1):
            m = Maske(n, olcek=n)
            p = [(4, 28), (28, 4), (96, 4), (104, 12), (96, 22), (72, 26), (54, 42), (42, 54), (26, 72), (22, 96), (12, 104), (4, 96)]
            p = [((n - a) if sx else a, (n - b) if sy else b) for a, b in p]
            m.sekil(p)
            k = m.al()
            kb = bulanik(k, 3)
            t.kat(renk('#040302'), golge_a(np.clip(kb * 1.1, 0, .75)) * (1 - k))
            gy, gx = np.gradient(bulanik(k, 1.6))
            s = np.clip(.40 + g * 1.1 - (gx * .7 + gy) * 3.0, 0, 1)
            t.kat(karis(ALTIN0 * .55, ALTIN1 * 1.05, s), k)
            m2 = Maske(n, olcek=n)
            m2.cizgi(p + [p[0]], 2.2)
            t.kat(ALTIN2, m2.al() * .42 * k)
            for a, b in ((34, 34), (86, 13), (13, 86)):
                percin(t, (n - a) if sx else a, (n - b) if sy else b, 6 if a == 34 else 4.2)
    return t


def levha():
    """Baslik levhasi: 640x120, yatay kenar 150."""
    w, h = 640, 120
    t = Tuval(w, h)
    m = Maske(w, h, olcek=w)
    y0, y1 = 14, 102
    p = [(34, y0), (w - 34, y0), (w - 12, (y0 + y1) / 2), (w - 34, y1), (34, y1), (12, (y0 + y1) / 2)]
    m.sekil(p)
    k = m.al()
    t.kat(renk('#030201'), golge_a(bulanik(k, 7) * .8) * (1 - k))
    X, Y = np.meshgrid(np.arange(w), np.arange(h))
    g = gurultu(w, h, 40, 3, 6, fy=8)
    s = np.clip(.62 - (Y - y0) / (y1 - y0) * .55 + g * .22, 0, 1)
    t.kat(karis(renk('#1c1713'), renk('#4a3a2a'), s), k)
    d = -bulanik(k, .6)
    for pay, kal, al in ((3, 4.5, 1), (12, 1.8, .7)):
        q = [(34 + pay * .5, y0 + pay), (w - 34 - pay * .5, y0 + pay), (w - 12 - pay * 1.2, (y0 + y1) / 2), (w - 34 - pay * .5, y1 - pay), (34 + pay * .5, y1 - pay), (12 + pay * 1.2, (y0 + y1) / 2)]
        c = Maske(w, h, olcek=w).cizgi(q + [q[0]], kal).al()
        ss = np.clip(.80 - (Y - y0) / (y1 - y0) * .62, 0, 1)
        t.kat(karis(ALTIN0, ALTIN2 * .92, ss), c * al)
    for x in (12 + 2, w - 14):
        elmas(t, x, (y0 + y1) / 2, 12)
    return t


def golge(n=192, r=10, b=26):
    d = kutu(n, n, r, b * 1.9)
    m = np.clip(1 - np.maximum(d, -1) / (b * 1.7), 0, 1) ** 2
    t = Tuval(n)
    t.kat(renk('#000000'), golge_a(m * .62))
    return t


# ---------------------------------------------------------------- paneller
def panel(dolgu0, dolgu1, kenar0, kenar1, n=128, r=7, ip=None, doku=None, ic_golge=.5, kal=3.0, isima=None, alfa=1.0, kose=True):
    """Icerik paneli: 128 px, kenar 40."""
    t = Tuval(n)
    d = kutu(n, n, r, 2)
    Y = np.arange(n)[:, None] / n * np.ones((1, n))
    g = gurultu(n, n, 10, 4, 7, fy=26) if doku is None else doku
    t.kat(karis(dolgu0, dolgu1, np.clip(.66 - Y * .42 + g * .34, 0, 1).astype(np.float32)), A(d) * alfa)
    if ic_golge:
        t.kat(renk('#000000'), golge_a(np.clip(1 + d / 15, 0, 1) ** 2 * ic_golge) * A(d))
    if isima is not None:
        t.kat(isima, np.clip(1 + d / 26, 0, 1) ** 2 * .55 * A(d))
    gy, gx = np.gradient(d)
    s = np.clip(.52 - (gx * .5 + gy * .8) * .42, 0, 1)
    t.kat(renk('#060403'), hat(d + .6, kal + 1.6) * .85)
    t.kat(karis(kenar0, kenar1, s), hat(d + 2.2, kal))
    if ip is not None:
        t.kat(ip, hat(d + 9.5, 1.4) * .6)
    if kose:
        for x in (11.5, n - 11.5):
            for y in (11.5, n - 11.5):
                elmas(t, x, y, 5.5, kenar0 * .8, np.clip(kenar1 * 1.15, 0, 1))
    return t


def dugme(dolgu0, dolgu1, kenar0, kenar1, basik=False, isik=None, mat=1.0, w=192, h=112):
    """Dugme: 192x112 px, kenar 44. Ince demir cerceve, icinde altin iplik."""
    t = Tuval(w, h)
    d = kesik(w, h, 13, 6)
    t.kat(renk('#000000'), golge_a(np.clip(1 - np.maximum(kesik(w, h - 4, 13, 6)[np.clip(np.arange(h) - 3, 0, h - 5)], 0) / 6, 0, 1) ** 1.5 * .55) * A(-d))
    Y = np.arange(h)[:, None] / h * np.ones((1, w))
    g = gurultu(w, h, 6, 4, 13, fy=22)
    egr = (.22 + Y * .40) if basik else (.80 - Y * .62)
    t.kat(karis(dolgu0, dolgu1, np.clip(egr + g * .34 * mat, 0, 1).astype(np.float32)), A(d))
    if not basik:
        t.kat(renk('#ffffff'), np.clip(1 - np.abs(Y * h - 13) / 5, 0, 1) * A(d + 8) * .055)
    else:
        t.kat(renk('#000000'), golge_a(np.clip(1 - (Y * h - 6) / 20, 0, 1) ** 2 * .5) * A(d))
    if isik is not None:
        X = np.arange(w)[None, :] / w * np.ones((h, 1))
        t.kat(isik, np.clip(1 - np.hypot((X - .5) * 1.7, (Y - .55) * 1.5) * 1.25, 0, 1) * A(d) * .34)
    gy, gx = np.gradient(d)
    s = np.clip(.52 - (gx * .5 + gy * .85) * (.44 if not basik else -.3), 0, 1)
    t.kat(renk('#050302'), hat(d + .5, 3.5) * .95)
    t.kat(karis(kenar0, kenar1, s), hat(d + 3.4, 3.2))
    t.kat(renk('#050302'), hat(d + 6, 1.8) * .6)
    return t


def sekme(dolgu0, dolgu1, kenar0, kenar1, secili, w=192, h=104):
    """Sekme: ust koseler pahli, alt kenar acik (secilide panele baglanir)."""
    t = Tuval(w, h)
    d = kesik(w, h * 2, 16, 5)[:h]
    Y = np.arange(h)[:, None] / h * np.ones((1, w))
    g = gurultu(w, h, 6, 4, 13, fy=20)
    t.kat(karis(dolgu0, dolgu1, np.clip((.85 - Y * .55) + g * .3, 0, 1).astype(np.float32)), A(d))
    gy, gx = np.gradient(d)
    s = np.clip(.52 - (gx * .5 + gy * .85) * .44, 0, 1)
    t.kat(renk('#050302'), hat(d + .5, 3.5) * .95)
    t.kat(karis(kenar0, kenar1, s), hat(d + 3.4, 3.4 if secili else 2.6))
    if secili:
        t.kat(ALTIN2, np.clip(1 - np.abs(Y * h - 9) / 2.4, 0, 1) * A(d + 9) * .75)
    else:
        t.kat(renk('#000000'), golge_a(np.clip((Y - .55) / .45, 0, 1) ** 2 * .55) * A(d))
    return t


def yuva(n=192):
    """Esya yuvasi zemini: icbukey, koyu."""
    t = Tuval(n)
    d = kutu(n, n, 12, 4)
    X, Y = np.meshgrid((np.arange(n) + .5) / n, (np.arange(n) + .5) / n)
    g = gurultu(n, n, 5, 4, 19)
    m = np.clip(1.05 - np.hypot(X - .5, Y - .46) * 1.35 + g * .22, 0, 1)
    t.kat(karis(renk('#0f0b08'), renk('#3a2d22'), m.astype(np.float32)), A(d))
    t.kat(renk('#000000'), golge_a(np.clip(1 + d / 26, 0, 1) ** 2 * .62) * A(d))
    gy, gx = np.gradient(d)
    s = np.clip(.42 + (gx * .5 + gy * .8) * .36, 0, 1)
    t.kat(renk('#040302'), hat(d + .5, 3.4))
    t.kat(karis(renk('#221d18'), renk('#6a5f52'), s), hat(d + 3.4, 3.4))
    return t


def yuva_kenar(c, parilti=0.0, n=192, kal=5.0):
    """Kalite cercevesi: yuvanin ustune gelir, ortasi saydam."""
    t = Tuval(n)
    d = kutu(n, n, 12, 4)
    c = renk(c)
    if parilti:
        t.kat(c, np.clip(1 + (d + 4) / 34, 0, 1) ** 2.2 * parilti * A(d + 4))
    gy, gx = np.gradient(d)
    s = np.clip(.55 - (gx * .5 + gy * .8) * .42, 0, 1)
    t.kat(renk('#050302'), hat(d + 5, kal + 3) * .8)
    t.kat(karis(c * .50, np.clip(c * 1.22, 0, 1), s), hat(d + 5, kal))
    if parilti > .3:
        for x in (15, n - 15):
            for y in (15, n - 15):
                elmas(t, x, y, 8, c * .5, np.clip(c * 1.35, 0, 1))
    return t


def cubuk_zemin(w=128, h=48):
    t = Tuval(w, h)
    d = kutu(w, h, 6, 2)
    Y = np.arange(h)[:, None] / h * np.ones((1, w))
    t.kat(karis(renk('#070504'), renk('#1c1511'), Y.astype(np.float32)), A(d))
    t.kat(renk('#4a3c2c'), hat(d + 1.6, 2.2) * .95)
    return t


def cubuk_dolu(w=64, h=48):
    """Boyanabilir (acik gri) dolgu: ust isik, alt golge."""
    t = Tuval(w, h)
    Y = (np.arange(h)[:, None] + .5) / h * np.ones((1, w))
    v = .80 + .20 * np.exp(-((Y - .26) / .15) ** 2) - .34 * yum(.45, 1, Y)
    t.kat(np.repeat(v[..., None], 3, 2).astype(np.float32), np.ones((h, w)))
    return t


def ince_kutu(n=96, r=6):
    """Metin kutusu / oyuk alan."""
    t = Tuval(n)
    d = kutu(n, n, r, 2)
    Y = np.arange(n)[:, None] / n * np.ones((1, n))
    t.kat(karis(renk('#0b0806'), renk('#1a130e'), Y.astype(np.float32)), A(d))
    t.kat(renk('#000000'), golge_a(np.clip(1 + d / 12, 0, 1) ** 2 * .6) * A(d))
    gy, gx = np.gradient(d)
    s = np.clip(.42 + (gx * .5 + gy * .8) * .36, 0, 1)
    t.kat(karis(renk('#2c241c'), renk('#7a6546'), s), hat(d + 1.8, 2.4))
    return t


def muhur(koyu, acik, isaret, n=160):
    """Mum muhur: kapatma dugmesi."""
    t = Tuval(n)
    X, Y = np.meshgrid(np.arange(n) + .5 - n / 2, np.arange(n) + .5 - n / 2)
    a = np.arctan2(Y, X)
    r = 60 + 3.5 * np.sin(a * 5 + .6) + 2.6 * np.sin(a * 9 + 2) + 1.6 * np.sin(a * 3)
    q = np.hypot(X, Y)
    m = A(q - r)
    t.kat(renk('#000000'), golge_a(np.clip(1 - (np.hypot(X, Y - 5) - r) / 11, 0, 1) ** 2 * .55) * (1 - m))
    h = np.clip((r - q) / 13, 0, 1) ** .6
    h = h - .34 * A(q - 40) + .10 * A(q - 38) + gurultu(n, n, 5, 3, 3) * .05
    if isaret is not None:
        h = h + isaret * .42
    h = bulanik(h.astype(np.float32), 1.3)
    gy, gx = np.gradient(h)
    s = np.clip(.46 - (gx * .6 + gy * .9) * 4.2 + h * .14, 0, 1)
    t.kat(karis(koyu, acik, s), m)
    t.kat(renk('#ffd9c8'), np.clip(s - .84, 0, 1) * 2.4 * m)
    return t


def carpi(n=160):
    return Maske(n).cizgi([(39, 39), (61, 61)], 7).cizgi([(61, 39), (39, 61)], 7).al()


def ayrac(w=768, h=40):
    """Yatay sus cizgisi, ortasinda dugum (kenar 340)."""
    t = Tuval(w, h)
    X, Y = np.meshgrid(np.arange(w) + .5, np.arange(h) + .5)
    u = np.abs(X - w / 2) / (w / 2)
    kal = 1.5 + 1.8 * (1 - u)
    m = A(np.abs(Y - h / 2) - kal / 2) * yum(1, .72, u)
    s = np.clip(.75 - (Y - h / 2) * .2, 0, 1)
    t.kat(karis(ALTIN0, ALTIN1, s.astype(np.float32)), m)
    for x, r in ((w / 2, 14), (w / 2 - 34, 7), (w / 2 + 34, 7), (w / 2 - 54, 4), (w / 2 + 54, 4)):
        elmas(t, x, h / 2, r)
    return t


def kol(n=96, uzer=False):
    """Surgu topuzu: yuvarlak demir, altin halka."""
    t = Tuval(n)
    X, Y = np.meshgrid(np.arange(n) + .5 - n / 2, np.arange(n) + .5 - n / 2)
    q = np.hypot(X, Y)
    t.kat(renk('#000000'), golge_a(np.clip(1 - (np.hypot(X, Y - 4) - 36) / 9, 0, 1) ** 2 * .6))
    s = np.clip(.5 - (X * .5 + Y * .8) / 60, 0, 1)
    t.kat(karis(ALTIN0, ALTIN2, s), A(q - 38))
    t.kat(renk('#0a0705'), A(q - 31))
    t.kat(karis(renk('#2c2119'), renk('#7c5d38') if uzer else renk('#5a4531'), s), A(q - 29))
    t.kat(ALTIN2 if uzer else ALTIN1, A(np.abs(X) + np.abs(Y) - 11))
    return t


def onay(dolu, n=96):
    t = Tuval(n)
    d = kutu(n, n, 8, 8)
    t.kat(renk('#0d0907'), A(d))
    t.kat(renk('#000000'), golge_a(np.clip(1 + d / 14, 0, 1) ** 2 * .6) * A(d))
    gy, gx = np.gradient(d)
    s = np.clip(.5 - (gx * .5 + gy * .8) * .4, 0, 1)
    t.kat(karis(ALTIN0, ALTIN1, s), hat(d + 2.4, 4.4))
    if dolu:
        m = Maske(n).sekil('M22 50 L32 41 L44 55 L70 22 L82 31 L46 76 Z').al()
        t.kat(renk('#000000'), bulanik(m, 2) * .6)
        t.kat(karis(ALTIN1, ALTIN2, np.clip(1 - np.arange(n)[:, None] / n * np.ones((1, n)), 0, 1).astype(np.float32)), m)
    return t


def serit_bildirim(w=512, h=96):
    """Bildirim seridi: parsomen, sagi kirlangic kuyruk (yatay kenar 90)."""
    t = Tuval(w, h)
    m = Maske(w, h, olcek=w).sekil([(8, 8), (w - 8, 8), (w - 34, h / 2), (w - 8, h - 14), (8, h - 14)]).al()
    t.kat(renk('#000000'), golge_a(np.roll(bulanik(m, 5), 4, 0) * .7) * (1 - m))
    p = kes(parsomen(512), w, h)
    Y = np.arange(h)[:, None] / h * np.ones((1, w))
    t.kat(p * (1.06 - Y * .22)[..., None], m)
    ic = bulanik(m, 4)
    t.kat(renk('#5a3d1e'), (1 - np.clip((ic - .5) * 2.4, 0, 1)) * m * .75)
    q = [(16, 15), (w - 27, 15), (w - 46, h / 2), (w - 27, h - 21), (16, h - 21)]
    t.kat(renk('#6e4c26'), Maske(w, h, olcek=w).cizgi(q + [q[0]], 1.6).al() * .7)
    return t


def parsomen_cerceve(n=256):
    """Parsomen yapraginin yanik kenari ve cift murekkep cizgisi (kenar 90, ortasi bos)."""
    t = Tuval(n)
    d = kutu(n, n, 3, 0)
    g = gurultu(n, n, 9, 5, 21)
    t.kat(renk('#3d2611'), np.clip(1 + (d + g * 5) / 34, 0, 1) ** 2.2 * .78)
    t.kat(renk('#160c05'), np.clip(1 + (d + g * 2) / 7, 0, 1) ** 1.4 * .85)
    t.kat(renk('#5b3a1b'), hat(d + 22, 2.4) * .85)
    t.kat(renk('#5b3a1b'), hat(d + 29, 1.2) * .7)
    for sx in (0, 1):
        for sy in (0, 1):
            m = Maske(n, olcek=n)
            for l in ('M22 62 C22 40 40 22 62 22', 'M22 48 C36 48 48 36 48 22', 'M29 74 C44 70 52 60 50 50 C48 42 38 44 40 52', 'M74 29 C70 44 60 52 50 50'):
                p = [((n - a) if sx else a, (n - b) if sy else b) for a, b in egri(l)]
                m.cizgi(p, 2.0)
            t.kat(renk('#5b3a1b'), m.al() * .85)
    return t


def hud_zemin(n=288):
    """Savas gostergelerinin arkasina cok yumusak koyuluk (kenar 136): kutu gibi gorunmez."""
    t = Tuval(n)
    d = kutu(n, n, 60, 118)
    t.kat(renk('#080604'), golge_a(np.clip(1 - np.maximum(d + 14, 0) / 118, 0, 1) ** 2.0 * .50))
    return t


def uret(D):
    m = mese()
    dose_kaydet(m, D + 'doku_mese.png')
    dose_kaydet(parsomen(), D + 'doku_parsomen.png')
    dose_kaydet(demir(), D + 'doku_demir.png')
    pencere_cerceve().kaydet(D + 'cerceve_pencere.png')
    levha().kaydet(D + 'levha.png')
    golge().kaydet(D + 'golge.png')
    parsomen_cerceve().kaydet(D + 'cerceve_parsomen.png')
    hud_zemin().kaydet(D + 'hud_zemin.png')
    K0, K1 = renk('#3b2d1c'), renk('#9a7a48')
    panel(renk('#17110d'), renk('#261c15'), K0, K1).kaydet(D + 'panel.png')
    panel(renk('#3a2410'), renk('#6b4619'), renk('#8a6528'), ALTIN2, isima=renk('#c48a35')).kaydet(D + 'panel_secili.png')
    panel(renk('#b9a378'), renk('#e0cea6'), renk('#4d3519'), renk('#8b6a3c'), ic_golge=.16).kaydet(D + 'panel_acik.png')
    # liste satiri: sade, susleme yok
    panel(renk('#1c1510'), renk('#2b2018'), renk('#2e241a'), renk('#5c4a33'), ic_golge=.25, kal=2.2, kose=False).kaydet(D + 'kart.png')
    panel(renk('#2a1e14'), renk('#40301f'), renk('#5a4527'), renk('#a5834f'), ic_golge=.15, kal=2.2, kose=False).kaydet(D + 'kart_uzer.png')
    panel(renk('#3a2410'), renk('#6a4519'), renk('#8a6528'), ALTIN2, ic_golge=.1, kal=2.6, kose=False, isima=renk('#c48a35')).kaydet(D + 'kart_secili.png')
    panel(renk('#130e0b'), renk('#1e1611'), ALTIN0, ALTIN1, ic_golge=.35, kal=2.6, ip=renk('#6b5230')).kaydet(D + 'ipucu.png')
    # dugmeler
    B0, B1 = renk('#1f1610'), renk('#4b3724')
    dugme(B0, B1, renk('#4a3820'), renk('#ae8a50')).kaydet(D + 'dugme.png')
    dugme(renk('#2b1e13'), renk('#6a4d2e'), renk('#7a5c2e'), ALTIN2, isik=renk('#e0a850')).kaydet(D + 'dugme_uzer.png')
    dugme(renk('#150e09'), renk('#33241a'), renk('#4a3820'), renk('#8f703f'), basik=True).kaydet(D + 'dugme_bas.png')
    dugme(renk('#55350f'), renk('#a87327'), renk('#a27a35'), renk('#fbe6b0'), isik=renk('#ffd27a')).kaydet(D + 'dugme_secili.png')
    dugme(renk('#1a1715'), renk('#2c2724'), renk('#2c2620'), renk('#4b443b')).kaydet(D + 'dugme_pasif.png')
    dugme(KIRMIZI0, KIRMIZI1, renk('#7a5c2e'), renk('#e6c680')).kaydet(D + 'dugme_ana.png')
    dugme(renk('#5c1712'), renk('#b63a2b'), renk('#a27a35'), renk('#fbe6b0'), isik=renk('#ff9a70')).kaydet(D + 'dugme_ana_uzer.png')
    dugme(renk('#2e0a08'), renk('#631b15'), renk('#7a5c2e'), renk('#c8a65f'), basik=True).kaydet(D + 'dugme_ana_bas.png')
    sekme(renk('#17110d'), renk('#33261b'), renk('#33281b'), renk('#7a6240'), False).kaydet(D + 'sekme.png')
    sekme(renk('#241910'), renk('#4b3825'), renk('#5a4527'), renk('#b8945a'), False).kaydet(D + 'sekme_uzer.png')
    sekme(renk('#4a3014'), renk('#8a5f24'), renk('#a27a35'), ALTIN2, True).kaydet(D + 'sekme_secili.png')
    # yuvalar ve kalite cerceveleri
    yuva().kaydet(D + 'yuva.png')
    for i, (c, p) in enumerate((('#7d7467', 0), ('#b9b4aa', 0), ('#6fae58', .22), ('#5b93d8', .30), ('#f0a93c', .46))):
        yuva_kenar(c, p).kaydet(D + 'kalite_%d.png' % i)
    yuva_kenar('#ffe9b8', .35, kal=7).kaydet(D + 'yuva_secili.png')
    yuva_kenar('#d9bd84', .12, kal=4).kaydet(D + 'yuva_uzer.png')
    yuva_kenar('#ffd98a', 0, kal=8).kaydet(D + 'secim.png')
    cubuk_zemin().kaydet(D + 'cubuk_zemin.png')
    cubuk_dolu().kaydet(D + 'cubuk_dolu.png')
    ince_kutu().kaydet(D + 'oyuk.png')
    x = carpi()
    muhur(renk('#3a0b08'), renk('#b03326'), x).kaydet(D + 'muhur.png')
    muhur(renk('#5a130d'), renk('#dc4a37'), x).kaydet(D + 'muhur_uzer.png')
    muhur(renk('#3a0b08'), renk('#b03326'), None).kaydet(D + 'muhur_bos.png')
    ayrac().kaydet(D + 'ayrac.png')
    kol().kaydet(D + 'surgu_kol.png')
    kol(uzer=True).kaydet(D + 'surgu_kol_uzer.png')
    onay(False).kaydet(D + 'onay_bos.png')
    onay(True).kaydet(D + 'onay_dolu.png')
    serit_bildirim().kaydet(D + 'bildirim.png')
    # genel maskeler
    n = 256
    X, Y = np.meshgrid(np.arange(n) + .5 - n / 2, np.arange(n) + .5 - n / 2)
    q = np.hypot(X, Y)
    beyaz(A(q - 124), D + 'daire.png')
    beyaz(A(np.abs(q - 116) - 6), D + 'halka.png')
    beyaz(np.clip(1 - q / 126, 0, 1) ** 1.6, D + 'parilti.png')
    a = np.arctan2(-Y, X)
    k = np.clip(1 - np.abs(a - np.pi / 2) / .55, 0, 1)
    beyaz(A(np.abs(q - 100) - 11 * np.clip(k * 1.6, 0, 1)) * np.clip(k * 4, 0, 1), D + 'yay_ok.png')
    X, Y = np.meshgrid((np.arange(512) + .5) / 512, (np.arange(8) + .5) / 8)
    beyaz(golge_a(np.clip(1 - X, 0, 1) ** 1.4), D + 'gecis.png')
    X, Y = np.meshgrid((np.arange(8) + .5) / 8, (np.arange(512) + .5) / 512)
    beyaz(golge_a(np.clip(Y, 0, 1) ** 1.6), D + 'gecis_dik.png')
    w = 1024
    X, Y = np.meshgrid((np.arange(w) + .5) / w * 2 - 1, (np.arange(w) + .5) / w * 2 - 1)
    beyaz(yum(.50, 1.38, np.hypot(X, Y)), D + 'vinyet.png')
    X, Y = np.meshgrid((np.arange(512) + .5) / 256 - 1, (np.arange(64) + .5) / 32 - 1)
    beyaz(np.clip(1 - np.abs(X), 0, 1) ** .8 * np.clip(1.2 - np.abs(Y), 0, 1), D + 'serit.png')
    s = Maske(256).sekil('M50 8 L92 70 H68 V48 L50 40 L32 48 V70 H8 Z')
    beyaz(s.al(), D + 'ok_isaret.png')


if __name__ == '__main__':
    import sys
    uret(sys.argv[1])
