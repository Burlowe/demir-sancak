# Karakter doku dizileri (Karakter_A: albedo+puruzsuzluk, Karakter_N: normal xy + metal + golge).
# Kullanim: python karakter_doku.py <proje koku> [cozunurluk=2048] [yalniz dilim ...]
import sys, os, zlib, struct, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from doku_lib import *
from concurrent.futures import ProcessPoolExecutor

N = int(os.environ.get('DN', '2048'))
K = N / 1024.                       # piksel birimli etkiler 1024'e gore yazildi


def bul(a, s):
    return bulanik(a, s * K)


def nor(h, g):
    return normal(h, g * K)


def kenar(m, s=1.):
    return bul(np.asarray(m, float), s)


def gri(x):
    return np.dstack([x, x, x])


def paket(alb, pur, h, guc, metal=0., ao=None, aos=6, aok=2.2):
    """albedo+puruzsuzluk, normal xy+metal+golge"""
    f = lambda x: np.broadcast_to(np.asarray(x, float), (N, N))
    nx, ny = nor(h, guc)
    ao = np.clip(1 - np.clip(bul(h, aos) - h, 0, 1) * aok, .15, 1) if ao is None else ao
    return np.dstack([np.clip(alb, 0, 1), np.clip(f(pur), 0, 1)]), np.dstack([nx, ny, np.clip(f(metal), 0, 1), f(ao)])


def cizik(n, seed, L=(20, 190), kal=1, guc=(.3, 1), egri=0.):
    """rastgele ince cizikler (0-1)"""
    r = np.random.RandomState(seed)
    c = np.zeros((N, N))
    for _ in range(n):
        x, y = r.rand(2) * N
        a = r.rand() * np.pi
        t = np.arange(int(r.randint(*L) * K))
        b = a + egri * r.uniform(-1, 1) * t / max(len(t), 1)
        px, py = x + np.cumsum(np.cos(b)), y + np.cumsum(np.sin(b))
        g = r.uniform(*guc)
        for o in range(max(1, int(round(kal * K)))):
            i, j = (py + o).astype(int) % N, px.astype(int) % N
            c[i, j] = np.maximum(c[i, j], g)
    return c


# ------------------------------------------------------------------ ten, sac, goz
def skin():
    u, v = izgara(N)
    a, _, k = worley(u, v, 150, 3)
    gozenek = np.clip(1 - a / .30, 0, 1) * (.35 + .65 * k)
    g, ince = fbm(u, v, 6, 5, 1), fbm(u, v, 48, 3, 6)
    cizgi = np.clip(1 - np.abs(fbm(u, v, 30, 3, 9, fy=44)) * 7, 0, 1)
    leke, kizil = fbm(u, v, 9, 4, 8), fbm(u, v, 5, 3, 14)
    h = g * .30 + ince * .22 - gozenek * .30 - cizgi * .07
    t = .94 + g * .05 + ince * .02 - gozenek * .05
    kz = np.clip(kizil, -.2, 1)
    alb = np.dstack([t, t * (.965 - .045 * kz - .02 * leke), t * (.945 - .05 * kz)])
    return paket(alb, .40 + g * .08 + leke * .06 - gozenek * .10, h, 2.6, 0, ao=1 - gozenek * .12)


def hair():
    u, v = izgara(N)
    w = u + .020 * fbm(u, v, 3, 3, 5) + .004 * fbm(u, v, 12, 2, 6)
    tel = fbm(w, v, 150, 2, 2, fy=2)
    ince = fbm(w, v, 60, 3, 9, fy=2)
    tutam = fbm(w, v, 12, 3, 4, fy=1)
    h = tel * .7 + ince * .7 + tutam * 1.1
    t = np.clip(.66 + tel * .34 + ince * .26 + tutam * .34, .12, 1)
    ao = np.clip(.72 + ince * .5 + tutam * .55, .2, 1)
    return paket(gri(t), .34 + tel * .22, h, 11, 0, ao=ao)


def eye():
    u, v = izgara(N)
    x, y = u - .5, v - .5
    r = np.hypot(x, y)
    a = (np.arctan2(y, x) / (2 * np.pi)) % 1
    akt = boya(yumusak(.17, .5, r), renk(.90, .88, .85), renk(.74, .55, .50))
    damar = np.clip(np.abs(fbm(u, v, 10, 4, 5)) * -14 + 1, 0, 1) * yumusak(.22, .42, r)
    akt = akt * (1 - .35 * damar[..., None]) + renk(.62, .16, .13) * .35 * damar[..., None]
    lif = fbm(a, r, 80, 3, 3, fy=3)
    halka = np.exp(-((r - .098) / .016) ** 2)
    iris = boya(np.clip(.45 + lif * .9 + halka * .35, 0, 1), renk(.17, .105, .055), renk(.50, .35, .19))
    m = 1 - yumusak(.160, .170, r)
    alb = akt * (1 - m[..., None]) + iris * m[..., None]
    alb = alb * (1 - .80 * np.exp(-((r - .166) / .011) ** 2))[..., None]
    alb = alb * (yumusak(.060, .070, r) * .975 + .025)[..., None]
    return paket(alb, .94, np.zeros_like(u), 1, 0, ao=np.ones_like(u))


# ------------------------------------------------------------------ kumaslar
def dokuma(u, v, f, seed=0):
    x, y = u * f, v * f
    a, b = np.abs(np.sin(np.pi * x)), np.abs(np.sin(np.pi * y))
    c = (np.floor(x) + np.floor(y)) % 2
    r = np.random.RandomState(seed)
    ip = r.rand(f)[np.floor(x).astype(int) % f] * (c > .5) + r.rand(f)[np.floor(y).astype(int) % f] * (c <= .5)
    return np.where(c > .5, a * (.55 + .45 * b), b * (.55 + .45 * a)), ip


def kirisik_doku(u, v, f, seed):
    """kumasta kalan yumusak kirisik cizgileri (0-1)"""
    a = np.clip(1 - np.abs(fbm(u, v, f, 3, seed)) * 7, 0, 1) ** 1.6
    b = np.clip(1 - np.abs(fbm(u, v, f + 3, 3, seed + 7, fy=max(2, f - 3))) * 7, 0, 1) ** 1.6
    return bul(np.maximum(a, b * .8) * yumusak(-.25, .35, fbm(u, v, 3, 3, seed + 3)), 2.5)


def cloth():
    u, v = izgara(N)
    d, ip = dokuma(u, v, 128, 4)
    g, k = fbm(u, v, 4, 5, 7), fbm(u, v, 30, 3, 2)
    solma = yumusak(-.1, .5, fbm(u, v, 3, 4, 21))
    kr = kirisik_doku(u, v, 6, 61)
    t = np.clip(.76 + d * .07 + (ip - .5) * .05 + g * .10 + k * .07 + solma * .05 - kr * .05, 0, 1)
    return paket(gri(t), .12 + d * .04, d * .20 + g * 1.4 + k * .22 + kr * .85, 4.6, 0, aok=1.1)


def linen():
    u, v = izgara(N)
    d, ip = dokuma(u, v, 72, 9)
    dugum = yumusak(.35, .7, fbm(u, v, 90, 2, 3, fy=20)) + yumusak(.35, .7, fbm(u, v, 20, 2, 5, fy=90))
    g = fbm(u, v, 5, 5, 1)
    t = np.clip(.72 + d * .15 + (ip - .5) * .16 + g * .13 - dugum * .06, 0, 1)
    return paket(np.dstack([t, t * .985, t * .955]), .12, d * .7 + g * .7 + dugum * .4, 5, 0, aok=1.3)


def wool():
    u, v = izgara(N)
    d, ip = dokuma(u, v, 92, 5)
    tuy = fbm(u, v, 110, 3, 5)
    g = fbm(u, v, 5, 4, 1)
    bon = yumusak(.42, .66, fbm(u, v, 40, 2, 13))
    kr = kirisik_doku(u, v, 5, 81)
    t = np.clip(.72 + d * .07 + (ip - .5) * .04 + tuy * .19 + g * .12 + bon * .06 - kr * .04, 0, 1)
    return paket(gri(t), .05, d * .28 + tuy * .75 + bon * .8 + g * .8 + kr * .8, 5, 0, aok=1.4)


def knit():
    """duz orgu (V ilmekleri)"""
    u, v = izgara(N)
    f, fy = 18, 26
    x, y = u * f, v * fy
    lx = (x % 1) - .5
    yy = (y + np.abs(lx) * 1.25) % 1
    kol = np.exp(-((np.abs(lx) - .25) / .17) ** 2)
    ilmek = np.sqrt(np.clip(1 - ((yy - .5) / .52) ** 2, 0, 1))
    tuy = fbm(u, v, 120, 3, 5)
    buk = np.sin((yy * 3.2 + np.sign(lx) * lx * 6) * 2 * np.pi) * .10
    h = kol * (.6 + ilmek * .9 + buk) + tuy * .22
    t = np.clip(.40 + .42 * kol * (.45 + .55 * ilmek) + tuy * .20 + fbm(u, v, 4, 3, 2) * .08, 0, 1)
    return paket(gri(t), .05, h, 9, 0, aos=8, aok=.9)


def gambeson():
    u, v = izgara(N)
    f = 9
    x = u * f
    p = np.abs(np.sin(np.pi * x)) ** .55
    dik = np.exp(-((x - np.round(x)) / .035) ** 2)
    ilmek = dik * (np.sin(v * 2 * np.pi * 64) > -.15)
    buzgu = np.sin(v * 2 * np.pi * 32 + 3 * fbm(u, v, 9, 2, 6)) * np.exp(-(np.abs(x - np.round(x)) / .22) ** 2)
    kir = fbm(u, v, 12, 4, 3, fy=34)
    d, ip = dokuma(u, v, 144, 2)
    h = p * 3.3 + buzgu * .32 + kir * .45 * p + d * .10 - ilmek * .5
    t = np.clip(.57 + p * .24 + d * .07 + (ip - .5) * .05 + kir * .11 - ilmek * .05 - dik * .14 + buzgu * .035 + fbm(u, v, 4, 4, 9) * .11, 0, 1)
    return paket(gri(t), .11, h, 8.5, 0, aos=11, aok=.65)


def patch():
    """yamali kaba kumas: farkli tonlu parcalar ve iri dikis"""
    u, v = izgara(N)
    d, ip = dokuma(u, v, 60, 3)
    g, tuy = fbm(u, v, 5, 5, 4), fbm(u, v, 90, 3, 8)
    t = .62 + d * .12 + (ip - .5) * .12 + g * .16 + tuy * .10
    h = d * .5 + g * .8
    ton = np.ones((N, N, 3)) * renk(.96, .94, .90)
    r = np.random.RandomState(12)
    for i in range(9):
        cx, cy = r.rand(2)
        w, k, a = r.uniform(.09, .17), r.uniform(.08, .15), r.uniform(-.5, .5)
        dx, dy = (u - cx + .5) % 1 - .5, (v - cy + .5) % 1 - .5
        X, Y = dx * np.cos(a) + dy * np.sin(a), -dx * np.sin(a) + dy * np.cos(a)
        e = np.maximum(np.abs(X) / w, np.abs(Y) / k) + .03 * fbm(u, v, 14, 2, i)
        m = kenar(e < 1, 1.2)
        s = (np.abs(e - .90) < .035) * (np.sin(np.where(np.abs(X) / w > np.abs(Y) / k, Y, X) * 2 * np.pi * 46) > 0)
        c = np.array([r.uniform(.92, 1.05), 1, r.uniform(.85, 1.02)]) * r.choice([.55, .74, .9, 1.05])
        ton = ton * (1 - m[..., None]) + c * m[..., None]
        h = h + m * 1.1
        t = t - np.exp(-((e - 1.02) / .05) ** 2) * .20 - s * .18
        h = h - s * .9
    return paket(ton * np.clip(t, .05, 1)[..., None], .08, h, 6, 0, aok=1.3)


def rope():
    u, v = izgara(N)
    x = (u + v * 16) % 1
    p = np.sin(np.pi * x)
    k = fbm(u, v, 80, 2, 3)
    ip = np.sin((u * 6 - v * 16) * 2 * np.pi) * .12
    t = np.clip(.46 + .40 * p + k * .16 + ip * .5, 0, 1)
    return paket(np.dstack([t, t * .92, t * .8]), .10, p * 3 + k * .5 + ip, 9, 0)


# ------------------------------------------------------------------ deri
def leather(seed=3, f=58, kat=1.):
    u, v = izgara(N)
    a, b, _ = worley(u, v, f, seed + 1)
    a2, b2, _ = worley(u, v, f * 2 + 5, seed + 5)
    c, c2 = yumusak(0, .20, b - a), yumusak(0, .22, b2 - a2)
    g, z = fbm(u, v, 5, 6, seed), fbm(u, v, 3, 3, seed + 9)
    kiv = np.clip(1 - np.abs(fbm(u, v, 7, 4, seed + 20, fy=11)) * 9, 0, 1) * kat
    asin = yumusak(.12, .5, fbm(u, v, 6, 5, seed + 31))
    ciz = bul(cizik(60, seed + 2, (20, 120), 1, (.2, .8)), .8)
    h = c * .40 + c2 * .16 + g * .9 - kiv * .9 - ciz * .5
    t = np.clip(.66 + g * .22 + (c - 1) * .06 + (c2 - 1) * .04 + z * .10 - kiv * .10 + asin * .13 + ciz * .12, 0, 1)
    alb = np.dstack([t, t * (.935 + asin * .02), t * (.87 + asin * .03)])
    return paket(alb, np.clip(.40 + g * .20 - asin * .16 - kiv * .1, 0, 1), h, 5, 0, aok=1.5)


def strap():
    A, M = leather(11, 70, .5)
    u, v = izgara(N)
    # kayis uv'si: u boyunca kenar dikisi
    return A, M


def studded():
    u, v = izgara(N)
    A, M = leather(3)
    f = 7
    x, y = u * f, v * f
    x2 = x + .5 * (np.floor(y) % 2)
    d = np.hypot((x2 % 1) - .5, (y % 1) - .5) / .150
    m = d < 1
    kub = np.sqrt(np.clip(1 - d * d, 0, 1))
    halka = np.exp(-((d - 1.18) / .16) ** 2)
    g = fbm(u, v, 5, 6, 3)
    nx, ny = nor(kub * 8 + g * 3 * (~m) - halka * 1.5, 1.5)
    mm = kenar(m, .8)
    k = np.random.RandomState(4).rand(f, f)[np.floor(y).astype(int) % f, np.floor(x2).astype(int) % f]
    alb = A[..., :3] * .80 * (1 - mm[..., None]) + renk(.72, .66, .56) * (mm * (.62 + .3 * kub + .15 * (k - .5)))[..., None]
    ao = np.clip(M[..., 3] * (1 - .60 * np.exp(-((d - 1.08) / .25) ** 2) * (1 - mm)), 0, 1)
    nx, ny = np.where(m, nx, (nx + M[..., 0]) * .5), np.where(m, ny, (ny + M[..., 1]) * .5)
    return np.dstack([alb, karis(A[..., 3], .60, mm)]), np.dstack([nx, ny, mm, ao])


# ------------------------------------------------------------------ zirhlar
def mail():
    f = 22
    h = np.zeros((N, N))
    kim = np.zeros((N, N))
    c = N / f
    R, w = c * .47, c * .118
    rr = int(c * .75)
    yy, xx = np.mgrid[-rr:rr + 1, -rr:rr + 1].astype(float)
    rs = np.random.RandomState(3)
    for j in range(2 * f):
        eg = 1 if j % 2 else -1
        for i in range(f):
            cx = (i + (.5 if j % 2 else 0)) * c + rs.uniform(-.02, .02) * c
            cy = j * c / 2 + rs.uniform(-.02, .02) * c
            ix, iy = int(cx), int(cy)
            X, Y = xx - (cx - ix), yy - (cy - iy)
            d = np.abs(np.hypot(X, Y * 1.12) - R)
            yuv = np.sqrt(np.clip(w * w - d * d, 0, None)) / w
            percin = np.exp(-((X - R * .9 * eg) ** 2 + (Y + R * .2) ** 2) / (w * .75) ** 2) * .5
            z = np.where(d < w, yuv + eg * .5 * X / R + .22 * Y / R + 1.0 + percin, 0)
            I = np.ix_(np.arange(iy - rr, iy + rr + 1) % N, np.arange(ix - rr, ix + rr + 1) % N)
            y1 = z > h[I]
            kim[I] = np.where(y1, rs.rand(), kim[I])
            h[I] = np.maximum(h[I], z)
    u, v = izgara(N)
    g = fbm(u, v, 5, 4, 2)
    m = kenar(h > .05, .7)
    t = np.clip(.10 + .27 * h + g * .08 + (kim - .5) * .10, .03, .92)
    ao = np.clip(.14 + .52 * h, .08, 1)
    pas = yumusak(.25, .6, fbm(u, v, 7, 4, 44)) * .5
    alb = np.dstack([t, t * .985, t * .955]) * (.25 + .75 * m[..., None])
    alb = alb * (1 - pas[..., None]) + np.dstack([t * .78, t * .58, t * .42]) * pas[..., None]
    return paket(alb, np.clip(.40 + .20 * h + g * .1 - pas * .2, 0, .8), h, 5.5, .25 + .75 * m - pas * .3, ao=ao)


def plate():
    u, v = izgara(N)
    g, ince = fbm(u, v, 4, 6, 4), fbm(u, v, 3, 3, 9, fy=170)
    ez = fbm(u, v, 7, 2, 21)
    ciz = np.clip(bul(cizik(230, 5, (20, 190), 1, (.25, 1), .4), .6) * 1.7, 0, 1)
    a, b, _ = worley(u, v, 60, 17)
    cukur = np.clip(1 - a / .16, 0, 1) * (fbm(u, v, 9, 3, 2) > .12)
    pas = yumusak(.22, .60, fbm(u, v, 6, 6, 33))
    is_ = yumusak(-.05, .5, fbm(u, v, 3, 4, 71))
    t = np.clip(.70 + g * .10 + ince * .05 + ciz * .12 - cukur * .16 - is_ * .08, 0, 1)
    alb = np.dstack([t, t * .985, t * .965])
    alb = alb * (1 - .30 * pas[..., None]) + renk(.30, .20, .13) * .30 * pas[..., None]
    return paket(alb, np.clip(.70 + g * .12 - pas * .24 - ciz * .16 - cukur * .3 - is_ * .08, 0, 1), ez * 2.0 + g * .5 - ciz * .35 - cukur * 1.2, 2.8, 1 - pas * .32 - cukur * .3, aok=.5)


def steel():
    """namlu celigi: v boyunca bileme izi, soguk ve parlak"""
    u, v = izgara(N)
    bile = fbm(u, v, 170, 3, 3, fy=3)
    genis = fbm(u, v, 14, 3, 6, fy=2)
    desen = np.sin((fbm(u, v, 5, 4, 12) * 5 + v * 6) * 2 * np.pi) * .5
    ciz = np.clip(bul(cizik(150, 9, (15, 130), 1, (.3, 1)), .6) * 1.6, 0, 1)
    leke = yumusak(.28, .6, fbm(u, v, 8, 5, 41))
    t = np.clip(.76 + bile * .035 + genis * .05 + desen * .014 + ciz * .07 - leke * .12, 0, 1)
    alb = np.dstack([t * .975, t * .985, t])
    return paket(alb, np.clip(.74 + bile * .06 - ciz * .14 - leke * .22, 0, 1), bile * .10 - ciz * .3 + fbm(u, v, 5, 2, 8) * .6, 2.2, 1 - leke * .25, aok=.4)


def hammered():
    u, v = izgara(N)
    a, b, k = worley(u, v, 22, 6)
    g = fbm(u, v, 5, 5, 4)
    ciz = np.clip(bul(cizik(90, 15, (15, 110), 1, (.3, 1)), .7) * 1.5, 0, 1)
    isli = yumusak(.05, .55, fbm(u, v, 5, 5, 19))
    h = -np.clip(1 - a, 0, 1) ** 2 * 1.4 + g * .4 - ciz * .3
    t = np.clip(.48 + (k - .5) * .07 + g * .11 + a * .08 + ciz * .12 - isli * .12, 0, 1)
    return paket(np.dstack([t, t * .97, t * .94]), np.clip(.54 + g * .14 - isli * .16, 0, 1), h, 6, .95 - isli * .15, aok=.6)


def scale():
    u, v = izgara(N)
    f, fy = 12, 14
    h = np.zeros_like(u)
    kim = h.copy()
    kn = h.copy()
    g = fbm(u, v, 5, 5, 4)
    r = np.random.RandomState(3).rand(fy * 2, f)
    for k in (2, 1, 0, -1):
        y = v * fy
        j = np.floor(y).astype(int) + k
        x = u * f + .5 * (j % 2)
        lx = (x % 1) - .5
        i = np.floor(x).astype(int) % f
        t = 1.0 - (y - j)
        s = np.where(t < .95, np.abs(lx) / .5, np.hypot(lx / .5, (t - .95) / .75))
        m = (s < .96) & (t > -.6) & (t < 1.8)
        sirt = np.exp(-(lx / .07) ** 2) * .16
        z = np.where(m, 1.0 + .75 * t + .45 * np.sqrt(np.clip(1 - s * s, 0, 1)) + sirt, 0)
        y1 = z > h
        h = np.where(y1, z, h)
        kim = np.where(y1, r[j % (fy * 2), i], kim)
        kn = np.where(y1, np.exp(-((s - .88) / .06) ** 2), kn)
    t = np.clip(.38 + .15 * (h - 1) + (kim - .5) * .20 + g * .11 + kn * .16, .05, 1)
    ao = np.clip(np.clip(1 - np.clip(bul(h, 7) - h, 0, 1), .15, 1), .2, 1)
    return paket(np.dstack([t, t * .97, t * .92]), np.clip(.50 + (kim - .5) * .16 + g * .12 + kn * .08, 0, 1), h, 13, .95, ao=ao)


def lamellar():
    u, v = izgara(N)
    f, fy = 14, 6
    x, y = u * f, v * fy
    lx, ly = (x % 1) - .5, y % 1
    j, i = np.floor(y).astype(int), np.floor(x).astype(int)
    k = np.random.RandomState(8).rand(fy, f)[j % fy, i % f]
    g = fbm(u, v, 6, 5, 4)
    kose = np.maximum(np.abs(lx) / .47, np.where(ly < .22, np.hypot(lx / .47, (.22 - ly) / .20), 0))
    m = kose < 1
    kn = np.exp(-((kose - .90) / .06) ** 2)
    h = np.where(m, 1.2 - .8 * ly + .5 * np.sqrt(np.clip(1 - (np.abs(lx) / .47) ** 2, 0, 1)) + .25 * (x % 1), .1)
    ip = np.zeros_like(u)
    for yy in (.42, .52):
        ip = np.maximum(ip, np.exp(-((ly - yy) / .022) ** 2) * (np.abs(lx) < .34))
    ip = np.maximum(ip, np.exp(-((np.abs(lx) - .22) / .035) ** 2) * (ly > .80))
    h = h + ip * .55
    ciz = np.clip(bul(cizik(120, 25, (10, 60), 1, (.3, 1)), .7) * 1.4, 0, 1)
    t = np.clip(.47 + (k - .5) * .16 + g * .11 - .13 * ly + kn * .14 + ciz * .08, .05, 1)
    alb = np.dstack([t, t * .95, t * .86]) * (.22 + .78 * m[..., None])
    alb = alb * (1 - ip[..., None]) + renk(.40, .13, .085) * (ip * (.75 + .25 * np.sin(x * 40)))[..., None]
    return paket(alb, np.clip(.56 + g * .14 - ciz * .1, 0, 1) * (1 - ip * .7), h, 12, np.clip(.95 * m - ip, 0, 1), aos=7, aok=1.1)


def brass():
    u, v = izgara(N)
    g = fbm(u, v, 6, 6, 3)
    x, y = u * 8 * np.pi, v * 8 * np.pi
    motif = np.sin(x + 1.6 * np.sin(y)) * np.sin(y + 1.6 * np.sin(x))
    kab = yumusak(.05, .30, np.abs(motif))
    nokta = np.exp(-(np.hypot(np.sin(x * 2), np.sin(y * 2)) / .34) ** 2) * (1 - kab)
    ciz = np.clip(bul(cizik(80, 35, (10, 80), 1, (.3, 1)), .7) * 1.4, 0, 1)
    h = kab * 1.3 + nokta * .7 + g * .3 - ciz * .3
    pat = (1 - kab) * yumusak(-.2, .5, fbm(u, v, 7, 4, 9))
    t = np.clip(.68 + .22 * kab + g * .14 - .10 - pat * .25 + ciz * .08, 0, 1)
    return paket(np.dstack([t, t * (.80 - pat * .06), t * (.46 - pat * .04)]), np.clip(.60 + g * .18 - pat * .25, 0, 1), h, 6, 1 - pat * .3, aok=1.6)


# ------------------------------------------------------------------ ahsap, kurk, at
def wood():
    u, v = izgara(N)
    w = u + .025 * fbm(u, v, 3, 3, 4, fy=2)
    s, ince = fbm(w, v, 26, 4, 2, fy=2), fbm(w, v, 160, 2, 9, fy=4)
    hal = np.sin(2 * np.pi * (w * 10 + 1.4 * fbm(u, v, 3, 2, 15, fy=1)))
    yag = yumusak(-.1, .6, fbm(u, v, 4, 4, 51))
    ciz = np.clip(bul(cizik(70, 45, (15, 90), 1, (.3, 1)), .8) * 1.4, 0, 1)
    t = np.clip(.64 + s * .30 + ince * .15 + hal * .06 - yag * .14 - ciz * .12, 0, 1)
    return paket(np.dstack([t, t * .895, t * .77]), .30 + yag * .18, s * .8 + ince * .6 - ciz * .7, 7, 0)


def tutam(u, v, f, fy, seed):
    """kurk tutamlari: her tutam dipte koyu, ucta acik; komsular ust uste biner"""
    r = np.random.RandomState(seed)
    satir, tek = r.rand(fy), r.rand(fy, f)
    o, en = np.zeros_like(u), np.full_like(u, -9.)
    uu, vv = u * f + .35 * fbm(u, v, 5, 3, seed + 1), v * fy
    for k in range(-1, 3):
        j = np.floor(vv).astype(int) + k
        x = uu + .5 * (j % 2) + satir[j % fy] * .4
        i = np.floor(x).astype(int)
        q = tek[j % fy, i % f]
        t = np.clip((j + 1 + q * .5 - vv) / 1.9, 0, 1)        # 0 dip, 1 uc (asagi)
        g = .60 * (1 - t ** 1.6) + .04
        m = (np.abs((x % 1) - .5 + (q - .5) * .3 * t) < g) & (t > 0) & (t < 1)
        d = np.where(m, t + (1 - np.abs((x % 1) - .5) / .6) * .25 - k * .01, -9)
        y1 = d > en
        o = np.where(y1, t * (.75 + .5 * q), o)
        en = np.maximum(en, d)
    return kenar(np.clip(o, 0, 1), 1.5)


def fur():
    u, v = izgara(N)
    w = u + .035 * fbm(u, v, 9, 3, 4)
    s, t2 = fbm(w, v, 110, 3, 2, fy=11), fbm(w, v, 16, 3, 6, fy=7)
    uc = tutam(u, v, 13, 7, 8)
    h = s + t2 * .8 + uc * 1.5
    t = np.clip(.40 + s * .42 + t2 * .26 + uc * .42, .06, 1)
    return paket(gri(t), .08, h, 11, 0, aos=8, aok=.9)


def wolf():
    """uzun post: kirli beyaz uclu, koyu dipli tutamlar"""
    u, v = izgara(N)
    w = u + .05 * fbm(u, v, 6, 3, 4)
    s, t2 = fbm(w, v, 120, 3, 12, fy=6), fbm(w, v, 14, 3, 16, fy=4)
    uc = tutam(u, v, 9, 4, 18)
    h = s + t2 * .9 + uc * 2.0
    t = np.clip(.28 + s * .40 + t2 * .22 + uc * .66, .05, 1)
    alb = np.dstack([t, t * (.95 + .03 * uc), t * (.86 + .10 * uc)])
    return paket(alb, .07, h, 11, 0, aos=10, aok=.8)


def coat():
    u, v = izgara(N)
    w = u + .012 * fbm(u, v, 8, 2, 5)
    s = fbm(w, v, 170, 2, 2, fy=40)
    g = fbm(u, v, 4, 5, 6)
    kas = fbm(u, v, 7, 3, 16)
    t = np.clip(.84 + s * .16 + g * .10 + kas * .05, 0, 1)
    return paket(gri(t), np.clip(.44 + g * .14 + kas * .10, 0, 1), s * .5 + g * .3, 3.6, 0, aok=.8)


def horn():
    u, v = izgara(N)
    s, k = fbm(u, v, 3, 4, 4, fy=46), fbm(u, v, 60, 3, 7, fy=4)
    t = np.clip(.72 + s * .26 + k * .10, 0, 1)
    return paket(np.dstack([t, t * .97, t * .92]), .42 + s * .1, s + k * .3, 4, 0)


# ------------------------------------------------------------------ armalar: r golge, g ikinci renk, b hasar sirasi
KULE = [(-.30, -.52), (.30, -.52), (.30, -.42), (.21, -.36), (.21, .16), (.33, .26), (.33, .54), (.20, .54), (.20, .42), (.07, .42), (.07, .54), (-.07, .54), (-.07, .42), (-.20, .42), (-.20, .54), (-.33, .54), (-.33, .26), (-.21, .16), (-.21, -.36), (-.30, -.42)]
KURT = [(-.52, .10), (-.60, -.02), (-.50, -.12), (-.30, -.12), (-.18, -.17), (-.34, -.22), (-.44, -.24), (-.36, -.33), (-.16, -.34), (.00, -.30), (.02, -.44), (-.06, -.58), (.14, -.48), (.24, -.60), (.30, -.44), (.46, -.50), (.44, -.32), (.60, -.30), (.50, -.14), (.64, -.04), (.50, .06), (.58, .22), (.42, .24), (.38, .40), (.30, .60), (.17, .42), (.06, .37), (.02, .56), (-.08, .36), (-.14, .27), (-.28, .20), (-.40, .17)]


def kule(x, y):
    m = cokgen(x, y, KULE)
    kapi = ((np.abs(x) < .085) & (y > -.52) & (y < -.24)) | (np.hypot(x, y + .24) < .085)
    pen = (np.abs(x) < .03) & (np.abs(y - .02) < .10)
    tas = ((np.abs(((y + .36) * 9) % 1 - .5) > .455) & (np.abs(x) < .20) & (y > -.34) & (y < .14))
    return m * (1 - kapi) * (1 - pen) * (1 - tas * .75)


def kurt(x, y):
    m = cokgen(x, y, KURT)
    g = np.hypot((x + .13) / 1.7, (y - .13)) < .045
    dis = cokgen(x, y, [(-.44, -.12), (-.38, -.19), (-.34, -.12)]) + cokgen(x, y, [(-.32, -.12), (-.27, -.19), (-.22, -.13)])
    m = np.clip(m * (1 - g) + dis, 0, 1)
    yele = np.abs(np.sin((x * .9 + y * .45) * 16)) < .16
    return m * (1 - yele * ((x > .10) & (y < .22)) * .8)


def kuzgun(x, y):
    """kanat acmis kuzgun, basi saga donuk"""
    ax = np.abs(x)
    govde = cokgen(x, y, [(-.10, .26), (-.135, .05), (-.11, -.16), (-.045, -.30), (.045, -.30), (.11, -.16), (.135, .05), (.10, .26), (.05, .34), (-.05, .34)])
    kanat = np.zeros_like(x)
    # omuzdan uca kivrilan kanat; alt kenari tuy tuy
    ust = .30 + .20 * np.sin(np.clip((ax - .06) / .54, 0, 1) * np.pi * .62) - .30 * np.clip(ax - .38, 0, 1) ** 1.0
    tuy = np.clip((ax - .08) * 9.5, 0, 6)
    alt = -.16 - .34 * np.sin(np.clip((ax - .08) / .52, 0, 1) * np.pi * .55) + .34 * np.clip(ax - .30, 0, 1) + .085 * np.abs((tuy % 1) - .5)
    kanat = ((ax > .08) & (ax < .62) & (y < ust) & (y > alt)).astype(float)
    ayrik = (np.abs((tuy % 1)) < .10) & (y < ust - .20) & (ax > .12)
    kanat = kanat * (1 - ayrik)
    omuz = np.abs(y - (ust - .15)) < .014
    kanat = kanat * (1 - (omuz & (ax > .16)) * 1.)
    bas = (np.hypot(x - .02, y - .42) < .105).astype(float)
    gaga = cokgen(x, y, [(.08, .50), (.30, .44), (.27, .385), (.09, .355)])
    goz = np.hypot(x - .055, y - .445) < .020
    kuy = cokgen(x, y, [(-.05, -.26), (-.17, -.56), (-.09, -.52), (-.05, -.60), (0, -.54), (.05, -.60), (.09, -.52), (.17, -.56), (.05, -.26)])
    pen = np.zeros_like(x)
    for s in (-1, 1):
        for a in (-.09, 0, .09):
            pen = np.maximum(pen, cokgen(x - s * .20, y + .40, [(-.015, .10), (.015, .10), (a + .012, -.05), (a - .012, -.05)]))
    return np.clip(govde + kanat + bas + gaga + kuy + pen, 0, 1) * (1 - goz)


ARMA = dict(kule=kule, kurt=kurt, kuzgun=kuzgun)


def arma(u, v, tip, cx=.5, cy=.5, s=.42):
    return ARMA[tip]((u - cx) / s, (v - cy) / s)


def kumas_arma(m):
    """dokuma kumasa islenmis arma"""
    u, v = izgara(N)
    m = np.clip(kenar(np.clip(m, 0, 1), 1.0), 0, 1)
    d, ip = dokuma(u, v, 150, 4)
    g = fbm(u, v, 4, 5, 7)
    ks = np.clip(np.abs(kenar(m, 3) - .5), 0, .5)
    dik = np.exp(-(ks / .10) ** 2) * (m < .5)
    sat = np.sin((u + v) * 2 * np.pi * 110) * .5 + .5
    t = np.clip(.83 + d * .07 + (ip - .5) * .05 + g * .12 - dik * .20 + m * (sat - .5) * .08, 0, 1)
    return paket(np.dstack([t, m, np.zeros_like(m)]), .13 + m * .16, d * .18 + g * 1.1 + m * 1.6 + m * sat * .22, 4, 0, aok=.8)


def bannerA():
    u, v = izgara(N)
    ser = ((np.abs(u - .5) > .40) & (np.abs(u - .5) < .435)) | ((v > .93) & (v < .95))
    m = arma(u, v, 'kule', .5, .60, .52) + ser
    for cx in (.22, .78):
        m = np.maximum(m, (np.abs(u - cx) + np.abs(v - .16) * .8) < .05)
    return kumas_arma(m)


def bannerB():
    u, v = izgara(N)
    zig = np.abs(((v * 10) % 1) - .5) * .08
    ser = (np.abs(u - .5) > .385 + zig) & (np.abs(u - .5) < .42 + zig)
    m = arma(u, v, 'kurt', .5, .58, .56) + ser
    return kumas_arma(np.maximum(m, np.abs(np.hypot(u - .5, v - .58) - .345) < .012))


def bannerC():
    u, v = izgara(N)
    x, y = np.abs(u - .5), v
    org = np.abs(x - .415 - .016 * np.sin(y * 2 * np.pi * 9)) < .008
    org |= np.abs(x - .415 + .016 * np.sin(y * 2 * np.pi * 9)) < .008
    m = arma(u, v, 'kuzgun', .5, .58, .54) + org + (np.abs(np.hypot(u - .5, v - .58) - .365) < .009)
    return kumas_arma(m)


def kalkan_yuz(m, tahta=8, sert=.36, kaplama=.0):
    """boyali kalkan yuzu. b kanali: hasar sirasi (buyuk deger once soyulur)"""
    u, v = izgara(N)
    m = np.clip(kenar(np.clip(m, 0, 1), 1.1), 0, 1)
    s = fbm(u, v, 5, 5, 3, fy=2)
    lif = fbm(u, v, 60, 3, 6, fy=3)
    ciz = np.maximum(cizik(60, 9, (30, 230), 3, (.45, 1)), cizik(120, 19, (12, 90), 1, (.3, .9)))
    ciz = np.clip(bul(ciz, .9) * 1.3, 0, 1)
    ek = np.exp(-((((u * tahta) % 1) - .5) / .018) ** 2)
    ek = np.roll(ek, int(N / tahta / 2), 1)
    kab = np.clip(fbm(u, v, 9, 5, 27) * .9 + .32 + ek * .35, 0, 1)
    r = np.random.RandomState(7)
    yarik = np.zeros((N, N))
    for _ in range(16):
        cx, cy, a = r.rand(), r.rand(), r.uniform(-.7, .7)
        dx, dy = u - cx, v - cy
        X, Y = dx * np.cos(a) + dy * np.sin(a), -dx * np.sin(a) + dy * np.cos(a)
        yarik = np.maximum(yarik, np.clip(1.15 - np.sqrt((X / .10) ** 2 + (Y / .012) ** 2), 0, 1) * r.uniform(.5, 1))
    hasar = np.clip(np.maximum(np.maximum(ciz * .98, yarik * .92), kab * .62), 0, 1)
    t = np.clip(.84 + s * .16 + lif * .07 - ek * .42 - yarik * .06, 0, 1)
    h = s * .6 + lif * .35 - ciz * 1.3 - ek * 2.2 - yarik * .6 + m * .35
    return paket(np.dstack([t, m, hasar]), np.clip(sert + s * .12 - hasar * .10, 0, 1), h, 4, 0, aok=.8)


def shieldA():
    u, v = izgara(N)
    c = (u > .5) ^ (v > .5)
    k = arma(u, v, 'kule', .5, .52, .40)
    return kalkan_yuz(np.where(c, k, 1 - k), 7)


def shieldA2():
    u, v = izgara(N)
    hac = (np.abs(u - .5) < .085) | (np.abs(v - .60) < .065)
    ince = ((np.abs(np.abs(u - .5) - .115) < .010) | (np.abs(np.abs(v - .60) - .090) < .008)) & ~hac
    return kalkan_yuz(hac * 1. + ince, 6)


def shieldA3():
    u, v = izgara(N)
    cer = (np.abs(u - .5) > .40) | (v < .06) | (v > .94)
    ser = np.abs(np.abs(u - .5) - .355) < .010
    return kalkan_yuz(np.maximum(arma(u, v, 'kule', .5, .62, .44), cer | ser) + ((np.abs(u - .5) + np.abs(v - .22) * .7) < .10), 6)


def shieldB():
    u, v = izgara(N)
    r = np.hypot(u - .5, v - .5)
    a = np.arctan2(v - .5, u - .5)
    m = arma(u, v, 'kurt', .5, .5, .50) * (r < .37) + (np.abs(r - .395) < .016) + ((np.abs(r - .445) < .022) & (np.sin(a * 24) > 0))
    return kalkan_yuz(m, 9, .42)


def shieldB2():
    u, v = izgara(N)
    r = np.hypot(u - .5, v - .5)
    a = np.arctan2(v - .5, u - .5)
    return kalkan_yuz((np.sin(a * 6 + r * 9) > 0) & (r < .44) & (r > .12), 1, .42)


def shieldC():
    u, v = izgara(N)
    r = np.hypot(u - .5, v - .5)
    a = np.arctan2(v - .5, u - .5)
    dis = (r > .405) & (r < .455) & (np.abs(((a / (2 * np.pi) * 20) % 1) - .5) < .27)
    return kalkan_yuz(arma(u, v, 'kuzgun', .5, .50, .60) * (r < .375) + (np.abs(r - .392) < .009) + dis, 8)


def shieldC2():
    u, v = izgara(N)
    r = np.hypot(u - .5, v - .5)
    a = np.arctan2(v - .5, u - .5) + 1.5 * (r - .25)
    dilim = np.sin(a * 4) > 0
    m = np.where(r < .40, dilim, 0) * 1.
    return kalkan_yuz(np.where(np.abs(r - .40) < .010, 1, m), 9)


DILIM = ['skin', 'hair', 'eye', 'cloth', 'wool', 'gambeson', 'leather', 'studded', 'mail', 'plate', 'hammered', 'scale', 'lamellar', 'brass',
         'wood', 'fur', 'coat', 'horn', 'rope', 'bannerA', 'bannerB', 'shieldA', 'shieldA2', 'shieldB', 'shieldB2', 'shieldA3', 'patch', 'strap',
         'bannerC', 'shieldC', 'shieldC2', 'knit', 'linen', 'wolf', 'steel']
SUTUN = 7


def uret(a):
    ad, kok = a
    A, M = globals()[ad]()
    b = lambda x: (np.clip(x, 0, 1) * 255 + .5).astype(np.uint8)
    A, M = b(A), b(M)
    os.makedirs(f'{kok}/Loglar/doku', exist_ok=True)
    np.save(f'{kok}/Loglar/doku/{ad}_{N}.npy', np.stack([A, M]))
    k = max(1, N // 1024)
    png_yaz(f'{kok}/Blender/dokular/{ad}_A.png', A[::k, ::k, :3] / 255.)
    png_yaz(f'{kok}/Blender/dokular/{ad}_M.png', M[::k, ::k] / 255.)
    return ad


def png_satirlar(yol, w, h, satir_uret):
    """dev PNG'yi satir bloklariyla yazar (RGBA8)"""
    def p(t, d):
        return struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d) & 0xffffffff)
    with open(yol, 'wb') as o:
        o.write(b'\x89PNG\r\n\x1a\n' + p(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6, 0, 0, 0)))
        z = zlib.compressobj(1)
        for blok in satir_uret:
            s = blok.reshape(len(blok), w * 4)
            f = s.copy()
            f[:, 4:] -= s[:, :-4]
            ham = np.concatenate([np.ones((len(s), 1), np.uint8), f], 1)
            d = z.compress(ham.tobytes())
            if d:
                o.write(p(b'IDAT', d))
        o.write(p(b'IDAT', z.flush()) + p(b'IEND', b''))


def sayfa(kok, i, ek):
    """dilimler sol ustten baslayarak dizilir"""
    sat = -(-len(DILIM) // SUTUN)

    def bloklar():
        for r in range(sat):
            b = np.zeros((N, SUTUN * N, 4), np.uint8)
            for c in range(SUTUN):
                k = r * SUTUN + c
                if k < len(DILIM):
                    b[:, c * N:(c + 1) * N] = np.load(f'{kok}/Loglar/doku/{DILIM[k]}_{N}.npy', mmap_mode='r')[i]
            b = b[::-1]
            for y in range(0, N, 256):
                yield b[y:y + 256]
    png_satirlar(f'{kok}/UnityProje/Assets/Dokular/Karakter_{ek}.png', SUTUN * N, sat * N, bloklar())


if __name__ == '__main__':
    kok = sys.argv[1]
    yalniz = [a for a in sys.argv[2:] if a in DILIM]
    with ProcessPoolExecutor(int(os.environ.get('IS', '6'))) as ex:
        for ad in ex.map(uret, [(a, kok) for a in (yalniz or DILIM)]):
            print('DILIM', ad, flush=True)
    if not yalniz or '--sayfa' in sys.argv:
        sayfa(kok, 0, 'A')
        sayfa(kok, 1, 'N')
        print('SAYFA', N, SUTUN, -(-len(DILIM) // SUTUN))
    # onizleme
    s = 256
    ads = yalniz or DILIM
    kol = 8
    o = np.zeros((-(-len(ads) // kol) * s * 2, kol * s, 3))
    H = o.shape[0]
    for k, ad in enumerate(ads):
        D = np.load(f'{kok}/Loglar/doku/{ad}_{N}.npy', mmap_mode='r')
        r, c = divmod(k, kol)
        a = max(1, N // 1024) * 2
        y = H - (r + 1) * s * 2
        o[y + s:y + 2 * s, c * s:(c + 1) * s] = D[0][:s * a:a, :s * a:a, :3] / 255.
        o[y:y + s, c * s:(c + 1) * s] = D[1][:s * a:a, :s * a:a, :3] / 255.
    png_yaz(f'{kok}/Blender/onizleme/dokular_karakter.png', o)
