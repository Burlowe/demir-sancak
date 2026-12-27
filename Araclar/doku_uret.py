# Butun oyun dokularini uretir. Kullanim: python doku_uret.py <proje_koku>
import sys, os, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from doku_lib import *
from concurrent.futures import ProcessPoolExecutor
N = 1024

def paket(alb, puruz_ters, h, guc, metal, ao=None, aos=6, aok=2.2):
    """albedo+pürüzsüzlük, normal xy+metal+ao"""
    n = h.shape[0]; f = lambda x: np.broadcast_to(x, (n, n))
    nx, ny = normal(h, guc); ao = oyuk(h, aos, aok) if ao is None else ao
    return np.dstack([alb, f(puruz_ters)]), np.dstack([nx, ny, f(metal), f(ao)])
gri = lambda x: np.dstack([x, x, x])

# ---------- karakter ----------
def skin():
    u, v = izgara(N); a, b, _ = worley(u, v, 90, 3); g = fbm(u, v, 6, 5, 1); h = (b - a) * .25 + g * .1
    t = .90 + g * .09 + (b - a) * .05
    alb = np.dstack([t, t * (.985 - .03 * fbm(u, v, 5, 3, 8)), t * .97]); return paket(alb, .38 + g * .1, h, 5, 0)
def hair():
    u, v = izgara(N); w = u + .012 * fbm(u, v, 3, 3, 5)
    s = fbm(w, v, 90, 3, 2, fy=2); k = fbm(w, v, 18, 3, 4, fy=2); h = s * .5 + k * .6
    t = np.clip(.68 + s * .38 + k * .32, .15, 1); return paket(gri(t), np.clip(.35 + s * .3, 0, 1), h, 14, 0)
def eye():
    u, v = izgara(N); x, y = u - .5, v - .5; r = np.hypot(x, y); a = np.arctan2(y, x)
    t = (a / (2 * np.pi)) % 1
    akt = boya(yumusak(.2, .5, r), renk(.93, .91, .88), renk(.82, .66, .60))
    cizgi = fbm(t, r, 60, 2, 3, fy=4)
    iris = boya(np.clip(.5 + cizgi * .9, 0, 1), renk(.20, .13, .07), renk(.46, .32, .17))
    m = 1 - yumusak(.155, .168, r); alb = akt * (1 - m[..., None]) + iris * m[..., None]
    alb *= (1 - .7 * np.exp(-((r - .165) / .012) ** 2))[..., None]
    alb *= (yumusak(.062, .072, r))[..., None] * .97 + .03
    return paket(alb, .93, np.zeros_like(u), 1, 0, ao=np.ones_like(u))
def dokuma(u, v, f):
    x, y = u * f, v * f; a = np.abs(np.sin(np.pi * x)); b = np.abs(np.sin(np.pi * y)); c = (np.floor(x) + np.floor(y)) % 2
    return np.where(c > .5, a * (.6 + .4 * b), b * (.6 + .4 * a))
def cloth():
    u, v = izgara(N); d = dokuma(u, v, 96); g = fbm(u, v, 4, 5, 7); k = fbm(u, v, 24, 3, 2)
    t = np.clip(.78 + d * .13 + g * .14 + k * .08, 0, 1); return paket(gri(t), .16, d * .5 + g * .8, 5, 0, aok=1.4)
def wool():
    u, v = izgara(N); d = dokuma(u, v, 48); k = fbm(u, v, 80, 3, 5); g = fbm(u, v, 5, 4, 1)
    t = np.clip(.74 + d * .14 + k * .22 + g * .12, 0, 1); return paket(gri(t), .08, d * .6 + k * .7, 5, 0)
def gambeson():
    u, v = izgara(N); f = 9; x = u * f; p = np.abs(np.sin(np.pi * x)) ** .55
    yy = np.abs(np.sin(np.pi * v * 5)) ** .25
    pf = p * .85 + .15 * p * yy; kir = fbm(u, v, 12, 4, 3, fy=30); d = dokuma(u, v, 110)
    dik = np.exp(-((x - np.round(x)) / .035) ** 2) * (np.sin(v * 2 * np.pi * 70) > -.2)
    h = pf * 3.2 + kir * .35 * p + d * .10 - dik * .4
    t = np.clip(.60 + pf * .27 + d * .07 + kir * .13 - dik * .12 + fbm(u, v, 4, 4, 9) * .12, 0, 1)
    return paket(gri(t), .12, h, 9, 0, aos=10, aok=.7)
def leather():
    u, v = izgara(N); a, b, _ = worley(u, v, 60, 4); c = yumusak(0, .22, b - a); g = fbm(u, v, 5, 6, 3); z = fbm(u, v, 3, 3, 12)
    h = c * .5 + g * .7; t = np.clip(.72 + g * .28 + (c - 1) * .2 + z * .1, 0, 1)
    alb = np.dstack([t, t * .93, t * .86]); return paket(alb, np.clip(.36 + g * .25, 0, 1), h, 5, 0)
def studded():
    u, v = izgara(N); A, M = leather(); f = 7; x = u * f; y = v * f; x2 = x + .5 * (np.floor(y) % 2)
    d = np.hypot((x2 % 1) - .5, (y % 1) - .5) / .155; m = np.clip(1 - d, 0, 1) > 0; hh = np.sqrt(np.clip(1 - d * d, 0, 1))
    g = fbm(u, v, 5, 6, 3); nx, ny = normal(hh * 9 + g * 3 * (~m), 1.5); mm = yumusat(m.astype(float), .8)
    alb = A[..., :3] * .82 * (1 - mm[..., None]) + renk(.80, .74, .62) * mm[..., None] * (.8 + .2 * hh[..., None])
    ao = np.clip(1 - .55 * np.exp(-((d - 1.1) / .25) ** 2) * (1 - mm), 0, 1)
    return np.dstack([alb, karis(A[..., 3], .62, mm)]), np.dstack([nx, ny, mm, ao])
def mail():
    n = N; f = 22; h = np.zeros((n, n)); c = n / f; R, w = c * .47, c * .125; rr = int(c * .75)
    yy, xx = np.mgrid[-rr:rr + 1, -rr:rr + 1].astype(float)
    for j in range(2 * f):
        eg = 1 if j % 2 else -1
        for i in range(f):
            cx = (i + (.5 if j % 2 else 0)) * c; cy = j * c / 2
            ix, iy = int(cx), int(cy); X, Y = xx - (cx - ix), yy - (cy - iy)
            d = np.abs(np.hypot(X, Y * 1.12) - R); z = np.where(d < w, np.sqrt(np.clip(w * w - d * d, 0, None)) / w + eg * .5 * X / R + .22 * Y / R + 1.0, 0)
            I = np.ix_(np.arange(iy - rr, iy + rr + 1) % n, np.arange(ix - rr, ix + rr + 1) % n); h[I] = np.maximum(h[I], z)
    u, v = izgara(n); g = fbm(u, v, 5, 4, 2); m = yumusat((h > .05).astype(float), .7)
    t = np.clip(.12 + .30 * h + g * .10, .03, .92); ao = np.clip(.18 + .52 * h, .1, 1)
    alb = np.dstack([t, t * .985, t * .955]) * (.35 + .65 * m[..., None]); return paket(alb, np.clip(.35 + .20 * h + g * .1, 0, .8), h, 5.5, .25 + .75 * m, ao=ao)
def plate():
    u, v = izgara(N); g = fbm(u, v, 4, 6, 4); ince = fbm(u, v, 3, 3, 9, fy=128); ez = fbm(u, v, 7, 2, 21)
    r = np.random.RandomState(5); ciz = np.zeros((N, N))
    for _ in range(170):
        x, y = r.rand(2) * N; a = r.rand() * np.pi; L = r.randint(20, 190); t = np.arange(L)
        ciz[(y + np.sin(a) * t).astype(int) % N, (x + np.cos(a) * t).astype(int) % N] += r.uniform(.3, 1)
    ciz = np.clip(bulanik(ciz, .7) * 1.6, 0, 1); pas = yumusak(.18, .55, fbm(u, v, 6, 6, 33))
    t = np.clip(.72 + g * .10 + ince * .06 - ciz * .16, 0, 1); alb = np.dstack([t, t * .985, t * .965])
    alb = alb * (1 - .35 * pas[..., None]) + renk(.30, .21, .14) * .35 * pas[..., None]
    return paket(alb, np.clip(.68 + g * .14 - pas * .25 - ciz * .18, 0, 1), ez * 2.2 + g * .5 - ciz * .3, 3, 1 - pas * .35, aok=.5)
def hammered():
    u, v = izgara(N); a, b, k = worley(u, v, 22, 6); g = fbm(u, v, 5, 5, 4); h = -np.clip(1 - a, 0, 1) ** 2 * 1.4 + g * .4
    t = np.clip(.50 + (k - .5) * .07 + g * .12 + a * .08, 0, 1); alb = np.dstack([t, t * .97, t * .94]); return paket(alb, np.clip(.52 + g * .16, 0, 1), h, 6, .95, aok=.6)
def scale():
    u, v = izgara(N); f = 12; fy = 14; h = np.zeros_like(u); kim = h.copy(); g = fbm(u, v, 5, 5, 4); r = np.random.RandomState(3).rand(fy * 2, f)
    for k in (2, 1, 0, -1):   # alttan uste: ust siranin ucu alttakini orter
        y = v * fy; j = np.floor(y).astype(int) + k; ly = y - j   # sira tabani j, pul asagi dogru sarkar
        x = u * f + .5 * (j % 2); lx = (x % 1) - .5; i = np.floor(x).astype(int) % f
        t = (1.0 - ly)  # 0 ust, buyuk alt
        s = np.where(t < .95, np.abs(lx) / .5, np.hypot(lx / .5, (t - .95) / .75)); m = (s < .96) & (t > -.6) & (t < 1.8)
        z = 1.0 + .75 * t + .45 * np.sqrt(np.clip(1 - s * s, 0, 1)); z = np.where(m, z, 0)
        y1 = z > h; h = np.where(y1, z, h); kim = np.where(y1, r[j % (fy * 2), i], kim)
    t = np.clip(.42 + .16 * (h - 1) + (kim - .5) * .2 + g * .12, .05, 1); ao = np.clip(oyuk(h, 7, 1.0), .2, 1)
    alb = np.dstack([t, t * .97, t * .92]); return paket(alb, np.clip(.50 + (kim - .5) * .16 + g * .12, 0, 1), h, 14, .95, ao=ao)
def lamellar():
    u, v = izgara(N); f, fy = 14, 6; x = u * f; y = v * fy; lx = (x % 1) - .5; ly = y % 1; j = np.floor(y).astype(int); i = np.floor(x).astype(int)
    r = np.random.RandomState(8).rand(fy, f); k = r[j % fy, i % f]; g = fbm(u, v, 6, 5, 4)
    kose = np.maximum(np.abs(lx) / .47, np.where(ly < .22, np.hypot(lx / .47, (.22 - ly) / .20), 0)); m = kose < 1
    h = np.where(m, 1.2 - .8 * ly + .5 * np.sqrt(np.clip(1 - (np.abs(lx) / .47) ** 2, 0, 1)) + .25 * (x % 1), .1)
    ip = np.zeros_like(u)
    for yy in (.42, .52): ip = np.maximum(ip, np.exp(-((ly - yy) / .022) ** 2) * (np.abs(lx) < .34))
    ip = np.maximum(ip, np.exp(-((np.abs(lx) - .22) / .035) ** 2) * (ly > .80)); h = h + ip * .55
    t = np.clip(.52 + (k - .5) * .16 + g * .12 - .15 * ly, .05, 1); alb = np.dstack([t, t * .95, t * .86]) * (.25 + .75 * m[..., None])
    alb = alb * (1 - ip[..., None]) + renk(.42, .14, .09) * ip[..., None]
    return paket(alb, np.clip(.55 + g * .15, 0, 1) * (1 - ip * .7), h, 12, np.clip(.95 * m - ip, 0, 1), aos=7, aok=1.1)
def brass():
    u, v = izgara(N); g = fbm(u, v, 6, 6, 3); x, y = u * 4 * 2 * np.pi, v * 4 * 2 * np.pi
    motif = np.sin(x + 1.6 * np.sin(y)) * np.sin(y + 1.6 * np.sin(x)); kab = yumusak(.05, .3, np.abs(motif)); h = kab * 1.3 + g * .3
    t = np.clip(.72 + .22 * kab + g * .16 - .12, 0, 1); alb = np.dstack([t, t * .80, t * .46]); return paket(alb, np.clip(.58 + g * .2, 0, 1), h, 6, 1, aok=1.6)
def wood():
    u, v = izgara(N); w = u + .025 * fbm(u, v, 3, 3, 4, fy=2); s = fbm(w, v, 26, 4, 2, fy=2); ince = fbm(w, v, 120, 2, 9, fy=4)
    hal = np.sin(2 * np.pi * (w * 10 + 1.4 * fbm(u, v, 3, 2, 15, fy=1))); t = np.clip(.68 + s * .3 + ince * .14 + hal * .06, 0, 1)
    alb = np.dstack([t, t * .90, t * .78]); return paket(alb, .30, s * .8 + ince * .5, 7, 0)
def fur():
    u, v = izgara(N); w = u + .03 * fbm(u, v, 9, 3, 4); s = fbm(w, v, 70, 3, 2, fy=9); t2 = fbm(w, v, 16, 3, 6, fy=7); h = s + t2 * 1.2
    t = np.clip(.62 + s * .4 + t2 * .42, .1, 1); return paket(gri(t), .10, h, 12, 0)
def coat():
    u, v = izgara(N); s = fbm(u + .01 * fbm(u, v, 8, 2, 5), v, 110, 2, 2, fy=30); g = fbm(u, v, 4, 5, 6)
    t = np.clip(.86 + s * .15 + g * .12, 0, 1); return paket(gri(t), np.clip(.40 + g * .16, 0, 1), s * .5 + g * .3, 4, 0)
def horn():
    u, v = izgara(N); s = fbm(u, v, 3, 4, 4, fy=40); t = np.clip(.75 + s * .3, 0, 1); return paket(gri(t), .45, s, 4, 0)
def rope():
    u, v = izgara(N); x = (u * 1 + v * 16) % 1; p = np.sin(np.pi * x); k = fbm(u, v, 60, 2, 3); t = np.clip(.5 + .38 * p + k * .15, 0, 1)
    return paket(np.dstack([t, t * .92, t * .8]), .12, p * 3 + k * .4, 9, 0)
def strap():
    A, M = leather(); return A, M

# ---- armalar ----
KULE = [(-.30, -.52), (.30, -.52), (.30, -.42), (.21, -.36), (.21, .16), (.33, .26), (.33, .54), (.20, .54), (.20, .42), (.07, .42), (.07, .54), (-.07, .54), (-.07, .42), (-.20, .42), (-.20, .54), (-.33, .54), (-.33, .26), (-.21, .16), (-.21, -.36), (-.30, -.42)]
KURT = [(-.52, .10), (-.60, -.02), (-.50, -.12), (-.30, -.12), (-.18, -.17), (-.34, -.22), (-.44, -.24), (-.36, -.33), (-.16, -.34), (.00, -.30), (.02, -.44), (-.06, -.58), (.14, -.48), (.24, -.60), (.30, -.44), (.46, -.50), (.44, -.32), (.60, -.30), (.50, -.14), (.64, -.04), (.50, .06), (.58, .22), (.42, .24), (.38, .40), (.30, .60), (.17, .42), (.06, .37), (.02, .56), (-.08, .36), (-.14, .27), (-.28, .20), (-.40, .17)]
def arma(u, v, tip, cx=.5, cy=.5, s=.42):
    x, y = (u - cx) / s, (v - cy) / s
    if tip == 'kule':
        m = cokgen(x, y, KULE); kapi = ((np.abs(x) < .085) & (y > -.52) & (y < -.24)) | (np.hypot(x, y + .24) < .085); pen = ((np.abs(x) < .03) & (np.abs(y - .02) < .10)); m = m * (1 - kapi) * (1 - pen)
    else:
        m = cokgen(x, y, KURT); g = np.hypot((x + .13) / 1.7, (y - .13)) < .045; dis = cokgen(x, y, [(-.44, -.12), (-.38, -.19), (-.34, -.12)]) + cokgen(x, y, [(-.32, -.12), (-.27, -.19), (-.22, -.13)]); m = np.clip(m * (1 - g) + dis, 0, 1)
        yele = np.abs(np.sin((x * .9 + y * .45) * 16)) < .16; m = m * (1 - yele * ((x > .10) & (y < .22)) * .8)
    return m
AC, AG = renk(28, 48, 98), renk(206, 210, 214); BC, BG = renk(142, 26, 24), renk(226, 172, 58)
def kumas_arma(alb, m, sm=.14, ek=0):
    u, v = izgara(N); d = dokuma(u, v, 128); g = fbm(u, v, 4, 5, 7); alb = alb * np.clip(.86 + d * .12 + g * .16, 0, 1.1)[..., None]
    return paket(alb, sm, d * .4 + g * .8 + m * 1.2, 4, 0, aok=.8)
def bannerA():
    u, v = izgara(N); al = np.ones((N, N, 3)) * AC; ser = ((np.abs(u - .5) > .40) & (np.abs(u - .5) < .435)) | ((v > .93) & (v < .95)); m = np.clip(yumusat(arma(u, v, 'kule', .5, .60, .52), 1) + yumusat(ser * 1., 1), 0, 1)
    for cx in (.22, .78): m = np.maximum(m, yumusat(((np.abs(u - cx) + np.abs(v - .16) * .8) < .05) * 1., 1))
    return kumas_arma(boya(m, AC, AG), m)
def bannerB():
    u, v = izgara(N); zig = np.abs(((v * 10) % 1) - .5) * .08; ser = (np.abs(u - .5) > .385 + zig) & (np.abs(u - .5) < .42 + zig); m = np.clip(yumusat(arma(u, v, 'kurt', .5, .58, .56), 1) + yumusat(ser * 1., 1), 0, 1)
    m = np.maximum(m, yumusat((np.abs(np.hypot(u - .5, v - .58) - .345) < .012) * 1., 1)); return kumas_arma(boya(m, BC, BG), m)
def kalkan_taban(alb, m, ahsap=True):
    u, v = izgara(N); s = fbm(u, v, 5, 5, 3, fy=2 if ahsap else 5); r = np.random.RandomState(9); ciz = np.zeros((N, N))
    for _ in range(46):
        x, y = r.rand(2) * N; a = r.rand() * np.pi; L = r.randint(30, 210); t = np.arange(L)
        for o in range(3): ciz[(y + np.sin(a) * t + o).astype(int) % N, (x + np.cos(a) * t).astype(int) % N] = 1
    ciz = np.clip(bulanik(ciz, 1.0), 0, 1); tah = np.exp(-(((u * 7) % 1 - .5) / .02) ** 2) * (1 if ahsap else 0)
    alb = alb * np.clip(.88 + s * .28 - tah * .3, 0, 1.1)[..., None]; alb = alb * (1 - ciz[..., None] * .75) + renk(.52, .40, .26) * ciz[..., None] * .75
    return paket(alb, np.clip(.36 + s * .15, 0, 1), s * .6 - ciz * 1.6 - tah * 1.8 + m * .5, 4, 0, aok=.8)
def shieldA():
    u, v = izgara(N); dik = (u > .5); ust = v > .5; c = dik ^ ust; alb = np.where(c[..., None], AC, AG); m1 = arma(u, v, 'kule', .5, .52, .40); m1 = yumusat(m1, 1); ic = np.where(c[..., None], AG, AC)
    return kalkan_taban(alb * (1 - m1[..., None]) + ic * m1[..., None], m1)
def shieldA2():
    u, v = izgara(N); m = yumusat(((np.abs(u - .5) < .09) | (np.abs(v - .60) < .08)) * 1., 1); return kalkan_taban(boya(m, AC, AG), m)
def shieldB():
    u, v = izgara(N); r = np.hypot(u - .5, v - .5); m = np.clip(arma(u, v, 'kurt', .5, .5, .50) + (np.abs(r - .40) < .018), 0, 1); m = yumusat(m, 1); return kalkan_taban(boya(m, BC, BG), m)
def shieldB2():
    u, v = izgara(N); r = np.hypot(u - .5, v - .5); a = np.arctan2(v - .5, u - .5); m = ((np.sin(a * 6 + r * 9) > 0) & (r < .44) & (r > .12)) * 1.; m = yumusat(m, 1); return kalkan_taban(boya(m, BC * .55, BG * .92), m, False)
def surcoatA():
    u, v = izgara(N); f = 2; m = np.zeros_like(u)
    for i in range(2):
        for j in range(2):
            t = 'k' if (i + j) % 2 else ''
            m = np.maximum(m, arma(u, v, 'kule', .25 + .5 * i, .25 + .5 * j, .20) if t else 0)
    m = yumusat(np.clip(m, 0, 1), 1); return kumas_arma(boya(m, AC * 1.05, AG), m * .5)
def surcoatB():
    u, v = izgara(N); x, y = u * 4, v * 4; e = np.abs((x % 1) - .5) + np.abs((y % 1) - .5); m = ((e < .13) | (np.abs(e - .5) < .045)) * 1.; m = yumusat(m, 1); return kumas_arma(boya(m, BC, BG), m * .5)
KARAKTER = ['skin', 'hair', 'eye', 'cloth', 'wool', 'gambeson', 'leather', 'studded', 'mail', 'plate', 'hammered', 'scale', 'lamellar', 'brass', 'wood', 'fur', 'coat', 'horn', 'rope', 'bannerA', 'bannerB', 'shieldA', 'shieldA2', 'shieldB', 'shieldB2', 'surcoatA', 'surcoatB', 'strap']

# ---------- cevre ----------
def tas_duvar(sira, kol, seed, derz=.05, renkler=((.62, .59, .53), (.48, .46, .43)), cik=1.0):
    u, v = izgara(N); w1 = fbm(u, v, 7, 3, seed) * .012; w2 = fbm(u, v, 7, 3, seed + 5) * .012
    y = (v + w1) * sira; j = np.floor(y).astype(int) % sira; r = np.random.RandomState(seed); ly = y % 1
    kay = r.rand(sira); bol = r.rand(sira, kol) * .55; x = ((u + w2) * kol + kay[j]); i = np.floor(x).astype(int); lx = x % 1
    # derz konumlarini oynat
    b0 = bol[j, i % kol] - .27; b1 = bol[j, (i + 1) % kol] - .27; sol = lx < b0; sag = lx > 1 + b1
    kim_i = np.where(sol, i - 1, np.where(sag, i + 1, i)) % kol
    dx = np.minimum(np.abs(lx - b0), np.abs(1 + b1 - lx)); dx = np.where(sol, b0 - lx, np.where(sag, lx - 1 - b1, dx)) * sira / kol * (1 if sira >= kol else sira / kol) * (kol / sira) / 1
    dy = np.minimum(ly, 1 - ly); d = np.minimum(dx * (sira / kol) ** 0 * 1.6, dy); m = yumusak(derz * .5, derz * 1.9, d + fbm(u, v, 24, 3, seed + 2) * .03)
    k = r.rand(sira, kol)[j, kim_i]; k2 = r.rand(sira, kol)[j, kim_i]; g = fbm(u, v, 8, 6, seed + 3); ince = fbm(u, v, 50, 3, seed + 4)
    h = m * (2.2 + k * .9 * cik) + g * 1.1 * m + ince * .45; t = np.clip(.80 + g * .38 + ince * .14 + (k - .5) * .34, .1, 1.3)
    alb = boya(k2, renk(*renkler[0]), renk(*renkler[1])) * t[..., None]; alb = alb * m[..., None] + renk(.34, .31, .27) * (1 + g[..., None]) * (1 - m[..., None])
    yos = yumusak(.12, .5, fbm(u, v, 4, 6, seed + 9)) * .45; alb = alb * (1 - yos[..., None]) + renk(.27, .30, .17) * yos[..., None] * t[..., None]
    return paket(np.clip(alb, 0, 1), np.clip(.14 + g * .1, 0, 1), h, 7, 0, aos=8, aok=.55)
def stonewall(): return tas_duvar(9, 5, 11)
def stoneblock(): return tas_duvar(5, 3, 23, .035, ((.60, .58, .54), (.50, .47, .42)), .6)
def stonefloor(): return tas_duvar(6, 6, 31, .04, ((.52, .49, .44), (.42, .40, .37)), .5)
def cobble():
    u, v = izgara(N); a, b, k = worley(u, v, 12, 5, titreme=.8); m = yumusak(.05, .32, b - a); g = fbm(u, v, 8, 5, 2); h = m * 3 + np.clip(1 - a, 0, 1) * 1.5 + g * .6
    t = np.clip(.75 + g * .4 + (k - .5) * .35, .1, 1.2); alb = renk(.47, .44, .40) * t[..., None] * m[..., None] + renk(.27, .22, .16) * (1 - m[..., None]); return paket(alb, np.clip(.2 + g * .1, 0, 1), h, 8, 0, aok=.5)
def rooftile():
    u, v = izgara(N); f, fy = 8, 9; y = v * fy; j = np.floor(y).astype(int); ly = y % 1; x = u * f + .5 * (j % 2); lx = (x % 1) - .5; i = np.floor(x).astype(int) % f; k = np.random.RandomState(4).rand(fy, f)[j % fy, i]; g = fbm(u, v, 8, 5, 3)
    h = (1 - ly) * 3.4 + np.sqrt(np.clip(1 - (lx / .5) ** 2, 0, 1)) * 1.4 + k * .5 + g * .4; t = np.clip(.72 + (k - .5) * .5 + g * .4 - .25 * ly, .1, 1.2); alb = np.dstack([t * .60, t * .33, t * .23]); return paket(alb, .2, h, 6, 0, aok=.5)
def planks():
    u, v = izgara(N); f = 6; x = u * f; i = np.floor(x).astype(int); lx = x % 1; r = np.random.RandomState(2); k = r.rand(f)[i % f]; ofs = r.rand(f)[i % f]; s = fbm(u, (v + ofs) % 1, 36, 4, 2, fy=2); ince = fbm(u, v, 128, 2, 7, fy=5)
    m = yumusak(0, .05, np.minimum(lx, 1 - lx)); t = np.clip(.68 + s * .42 + ince * .15 + (k - .5) * .28, .05, 1.2); alb = np.dstack([t * .60, t * .46, t * .33]) * (.25 + .75 * m[..., None])
    for yy in (.08, .58): d = np.hypot((lx - .5) / f, v - yy - .0) * 100; c = (d < .75); alb[c] = renk(.16, .14, .13)
    return paket(alb, .2, m * 3 + s * 1.2 + ince * .5 + k * .8, 7, 0, aok=.5)
def beam():
    A, M = wood(); A = A.copy(); A[..., :3] *= renk(.52, .39, .28); A[..., 3] = .16; return A, M
def bark():
    u, v = izgara(N); w = u + .04 * fbm(u, v, 4, 4, 3); a, b, k = worley(w, v, 16, 6, fy=5); m = yumusak(.02, .38, b - a); s = fbm(w, v, 40, 4, 2, fy=8); h = m * 4 + s * 1.6; t = np.clip(.42 + m * .38 + s * .35, .05, 1.1); return paket(np.dstack([t * .50, t * .40, t * .32]), .1, h, 8, 0, aok=.4)
def rock():
    u, v = izgara(N); g = fbm(u, v, 4, 7, 3); a, b, k = worley(u + .05 * fbm(u, v, 4, 4, 6), v + .05 * fbm(u, v, 4, 4, 9), 5, 4); cat = yumusak(0, .10, b - a); kt = np.sin((v + .12 * fbm(u, v, 3, 4, 8)) * 2 * np.pi * 9) * .5; ince = fbm(u, v, 40, 4, 12)
    h = g * 4 + cat * 1.4 + kt * .9 + ince * .8; t = np.clip(.72 + g * .55 + (cat - 1) * .3 + ince * .2 + kt * .08, .1, 1.3); alb = boya(np.clip(.5 + g, 0, 1), renk(.40, .38, .36), renk(.56, .53, .48)) * t[..., None]
    yos = yumusak(.1, .45, fbm(u, v, 5, 6, 44)) * .4; alb = alb * (1 - yos[..., None]) + renk(.33, .35, .20) * yos[..., None]; return paket(alb, np.clip(.16 + g * .1, 0, 1), h, 6, 0, aos=9, aok=.45)
def canvas():
    A, M = cloth(); A = A.copy(); u, v = izgara(N); k = fbm(u, v, 4, 5, 77); A[..., :3] = np.clip(A[..., :3] * renk(1, .97, .90) * (1 + .15 * k[..., None]), 0, 1); return A, M
def thatch():
    u, v = izgara(N); w = u + .05 * fbm(u, v, 6, 3, 4); s = fbm(w, v, 100, 3, 2, fy=6); y = (v * 6) % 1; t = np.clip(.62 + s * .5 - .25 * y, .05, 1.1); return paket(np.dstack([t * .78, t * .64, t * .40]), .08, s * 2 + (1 - y) * 2.4, 8, 0, aok=.5)
def iron():
    u, v = izgara(N); g = fbm(u, v, 8, 6, 3); t = np.clip(.30 + g * .16, 0, 1); pas = yumusak(.0, .4, fbm(u, v, 6, 6, 8)); alb = np.dstack([t, t * .97, t * .94]) * (1 - pas[..., None] * .7) + renk(.30, .17, .10) * pas[..., None] * .7; return paket(alb, np.clip(.42 - pas * .25, 0, 1), g * 2, 5, .85 - pas * .5, aok=.6)
def plaster():
    u, v = izgara(N); g = fbm(u, v, 5, 7, 3); a, b, _ = worley(u + .03 * g, v + .03 * g, 4, 8); c = np.exp(-((b - a) / .012) ** 2) * .5; t = np.clip(.86 + g * .24 - c * .4, 0, 1.1); return paket(np.dstack([t * .82, t * .76, t * .64]), .1, g * 1.5 - c * 2, 5, 0, aok=.6)
CEVRE = ['stonewall', 'stoneblock', 'stonefloor', 'cobble', 'rooftile', 'planks', 'beam', 'bark', 'rock', 'canvas', 'thatch', 'iron', 'plaster', 'rope', 'bannerA', 'bannerB']

# ---------- arazi ----------
def ot_zemin(c0, c1, c2, seed):
    u, v = izgara(N); g = fbm(u, v, 5, 6, seed); a = fbm(u + .02 * fbm(u, v, 20, 2, 3), v, 110, 3, seed + 1, fy=60); b = fbm(u, v + .02 * fbm(u, v, 20, 2, 5), 60, 3, seed + 2, fy=110); s = np.maximum(a, b)
    k = np.clip(.45 + s * 1.1 + g * .3, 0, 1); alb = boya(k, renk(*c0), renk(*c1)); alb = alb + (renk(*c2) - alb) * (yumusak(.05, .5, fbm(u, v, 9, 5, seed + 7)) * .55)[..., None]; return alb * np.clip(.75 + s * .7, .3, 1.2)[..., None], s * 2.2 + g, .1
def t_grass(): return ot_zemin((.115, .155, .050), (.330, .385, .140), (.375, .355, .170), 1)
def t_dry(): return ot_zemin((.235, .200, .095), (.520, .455, .235), (.430, .420, .200), 11)
def t_forest():
    u, v = izgara(N); a, b, k = worley(u + .03 * fbm(u, v, 9, 3, 2), v, 34, 5); g = fbm(u, v, 6, 6, 9); s = fbm(u, v, 90, 3, 4, fy=40); pal = np.array([[.26, .17, .09], [.34, .24, .12], [.20, .14, .08], [.17, .19, .08], [.30, .20, .13]]); c = pal[(k * 4.99).astype(int)]
    return c * np.clip(.75 + s * .6 + g * .5 + (b - a) * .3, .2, 1.4)[..., None], (1 - a) * 1.6 + s + g, .1
def t_dirt():
    u, v = izgara(N); g = fbm(u, v, 5, 7, 5); a, b, k = worley(u + fbm(u, v, 30, 3, 21) * .014, v + fbm(u, v, 30, 3, 23) * .014, 44, 7); tas = yumusak(.40, .20, a) * (k > .84) * .7; s = fbm(u, v, 60, 3, 3); t = np.clip(.8 + g * .5 + s * .25, .2, 1.3); alb = renk(.36, .27, .18) * t[..., None]; alb = alb * (1 - tas[..., None]) + renk(.40, .335, .255) * tas[..., None] * (.8 + .3 * k[..., None]); return alb, g * 2 + tas * 1.2 + s * .6, .12
def t_rock():
    A, _ = rock(); u, v = izgara(N); g = fbm(u, v, 4, 7, 3); return A[..., :3], g * 4 + fbm(u, v, 40, 4, 12), .14
def t_path():
    u, v = izgara(N); g = fbm(u, v, 5, 7, 8); s = fbm(u, v, 70, 3, 3); alb = renk(.42, .345, .25) * np.clip(.86 + g * .42 + s * .16, .3, 1.3)[..., None]; h = g * 1.6 + s * .5
    q1, q2 = fbm(u, v, 40, 3, 21) * .012, fbm(u, v, 40, 3, 23) * .012
    for f, sd, es in ((56, 9, .86), (100, 4, .80), (150, 6, .7)):
        a, b, k = worley(u + q1, v + q2, f, sd); m = yumusak(.38, .20, a) * (k > es) * .75; alb = alb * (1 - m[..., None]) + renk(.44, .39, .31) * (m * (.70 + .45 * (k - es) / (1 - es)))[..., None]; h = h + m * .8
    return alb, h, .1
def t_mud():
    u, v = izgara(N); g = fbm(u, v, 5, 7, 15); s = fbm(u, v, 30, 4, 3); t = np.clip(.8 + g * .5 + s * .2, .2, 1.3); return renk(.24, .18, .12) * t[..., None], g * 3 + s, np.clip(.35 - g * .5, .1, .7)
def t_cobble():
    A, _ = cobble(); u, v = izgara(N); a, b, k = worley(u, v, 12, 5, titreme=.8); return A[..., :3], yumusak(.05, .32, b - a) * 3 + np.clip(1 - a, 0, 1) * 1.5, .2
ARAZI = ['t_grass', 't_dry', 't_forest', 't_dirt', 't_rock', 't_path', 't_mud', 't_cobble']

# ---------- yapraklar (alfa kesmeli) ----------
def damga(im, al, x, y, a, L, W, c, n):
    """yaprak: uzun elips, hafif sivri"""
    R = int(L + 2); x0, y0 = int(x), int(y); ys = np.arange(max(0, y0 - R), min(n, y0 + R)); xs = np.arange(max(0, x0 - R), min(n, x0 + R))
    if len(ys) == 0 or len(xs) == 0: return
    X, Y = np.meshgrid(xs - x, ys - y); t = (X * np.cos(a) + Y * np.sin(a)) / L; w = (-X * np.sin(a) + Y * np.cos(a)) / W
    m = (t > 0) & (t < 1) & (np.abs(w) < np.sin(np.pi * np.clip(t, 0, 1) ** .75)); I = np.ix_(ys, xs); s = .80 + .25 * w * np.sign(np.cos(a)) + .15 * t - .25 * np.exp(-(w / .12) ** 2)
    im[I] = np.where(m[..., None], np.array(c) * s[..., None], im[I]); al[I] = np.where(m, 1, al[I])
def yay(im, al):
    """seffaf bolgeleri komsu renkle doldur"""
    k = im * al[..., None]; w = al.copy(); o = k.copy()
    for s in (2, 6, 20, 60):
        b = np.dstack([bulanik(k[..., i], s) for i in range(3)]); bw = bulanik(w, s)[..., None]; o = np.where((al[..., None] < .5) & (bw > .003), np.clip(b / np.maximum(bw, 1e-4), 0, 1), o)
        if s == 2: ilk = o
    ort = (k.sum((0, 1)) / max(w.sum(), 1)); bw = bulanik(w, 6)[..., None]; b = np.dstack([bulanik(k[..., i], 6) for i in range(3)])
    dol = (b + ort * .02) / (bw + .02); return np.where(al[..., None] > .5, im, np.clip(dol, 0, 1))
def f_pine():
    n = 1024; r = np.random.RandomState(1); im = np.zeros((n, n, 3)); al = np.zeros((n, n))
    def dal(x, y, a, L, kal):
        ad = int(L / 5)
        for i in range(ad):
            t = i / ad; px, py = x + np.cos(a) * L * t, y + np.sin(a) * L * t
            for s in (-1, 1):
                k = r.uniform(.75, 1.15); c = np.array([.17, .27, .13]) * k + np.array([.05, .06, 0]) * t; damga(im, al, px, py, a + s * r.uniform(.55, .95), 44 * (1 - .45 * t) * r.uniform(.8, 1.1), 3.4, c, n)
        damga(im, al, x, y, a, L, 4, [.26, .18, .12], n)
    for k in range(9):
        t = k / 9; y = 60 + 800 * t
        for s in (-1, 1): dal(512, y, np.pi / 2 + s * (1.05 - .35 * t), 400 * (1 - .62 * t), 1)
    dal(512, 20, np.pi / 2, 960, 1); return np.dstack([yay(im, al), al])
def f_leaf(seed, c, n=1024, ad=520, L=(60, 96)):
    r = np.random.RandomState(seed); im = np.zeros((n, n, 3)); al = np.zeros((n, n))
    for i in range(9): a = r.rand() * 6.28; damga(im, al, 512, 512, a, 400, 5, [.28, .20, .13], n)
    for i in range(ad):
        q = np.sqrt(r.rand()) * 415; a = r.rand() * 6.28; k = r.uniform(.62, 1.2) * (.72 + .4 * i / ad); LL = r.uniform(*L); damga(im, al, 512 + np.cos(a) * q, 512 + np.sin(a) * q, a + r.uniform(-1.2, 1.2), LL, LL * .30, np.array(c) * k + r.rand(3) * .03, n)
    return np.dstack([yay(im, al), al])
def f_oak(): return f_leaf(3, (.26, .36, .12))
def f_autumn(): return f_leaf(5, (.46, .33, .10))
def f_bush(): return f_leaf(8, (.20, .30, .12), ad=640, L=(40, 66))
def f_fern():
    n = 1024; r = np.random.RandomState(6); im = np.zeros((n, n, 3)); al = np.zeros((n, n))
    for k in range(7):
        a0 = np.pi / 2 + (k - 3) * .30; x, y = 512., 10.; a = a0
        for i in range(52):
            t = i / 52; L = 95 * np.sin(np.pi * min(1, t * .9 + .1)) * (1 - .3 * abs(k - 3) / 3) + 8
            for s in (-1, 1): damga(im, al, x, y, a + s * 1.1, L, 8, np.array([.22, .34, .12]) * r.uniform(.8, 1.15), n)
            x += np.cos(a) * 17; y += np.sin(a) * 17; a += (a0 - np.pi / 2) * .018
    return np.dstack([yay(im, al), al])
YAPRAK = ['f_pine', 'f_oak', 'f_autumn', 'f_bush', 'f_fern']

def is_(a):
    tur, ad, kok = a
    if tur == 'dizi':
        A, M = globals()[ad](); return ad, (np.clip(A, 0, 1) * 255 + .5).astype(np.uint8), (np.clip(M, 0, 1) * 255 + .5).astype(np.uint8)
    if tur == 'arazi':
        al, h, s = globals()[ad](); h = np.asarray(h); nx, ny = normal(h, 5); d = f'{kok}/UnityProje/Assets/Dokular/Arazi'
        png_yaz(f'{d}/{ad}_A.png', np.dstack([al, np.broadcast_to(s, h.shape)])); nz = np.sqrt(np.clip(1 - (nx * 2 - 1) ** 2 - (ny * 2 - 1) ** 2, 0, 1)) * .5 + .5; png_yaz(f'{d}/{ad}_N.png', np.dstack([nx, ny, nz])); return ad, None, None
    if tur == 'yaprak': png_yaz(f'{kok}/UnityProje/Assets/Dokular/Yaprak/{ad}.png', globals()[ad]()); return ad, None, None

def sayfa(liste, son, kol, yol):
    sat = -(-len(liste) // kol)
    for i, ek in ((0, 'A'), (1, 'N')):
        b = np.zeros((sat * N, kol * N, 4), np.uint8); b[..., :2] = 128 if ek == 'N' else 0
        for k, ad in enumerate(liste):
            r, c = divmod(k, kol); r2 = sat - 1 - r  # ilk dilim sol ustte
            b[r2 * N:(r2 + 1) * N, c * N:(c + 1) * N] = son[ad][i]
        png_yaz(f'{yol}_{ek}.png', b.astype(np.float32) / 255); print(yol, ek, kol, sat, len(liste))

if __name__ == '__main__':
    kok = sys.argv[1]; yalniz = set(sys.argv[2:])
    isler = [('dizi', a, kok) for a in dict.fromkeys(KARAKTER + CEVRE)] + [('arazi', a, kok) for a in ARAZI] + [('yaprak', a, kok) for a in YAPRAK]
    if yalniz: isler = [i for i in isler if i[1] in yalniz]
    son = {}
    with ProcessPoolExecutor(8) as ex:
        for ad, A, M in ex.map(is_, isler):
            if A is not None:
                son[ad] = (A, M); png_yaz(f'{kok}/Blender/dokular/{ad}_A.png', A[..., :3] / 255.); png_yaz(f'{kok}/Blender/dokular/{ad}_M.png', M / 255.)
    if not yalniz:
        sayfa(CEVRE, son, 4, f'{kok}/UnityProje/Assets/Dokular/Cevre')       # karakter sayfasi: Araclar/karakter_doku.py
    # onizleme: butun albedolar kucuk sayfa
    ads = list(son)
    if ads:
        s = 192; kol = 8; sat = -(-len(ads) // kol); o = np.zeros((sat * s, kol * 2 * s, 3))
        for k, ad in enumerate(ads):
            r, c = divmod(k, kol); A, M = son[ad]; st = N // s
            o[(sat - 1 - r) * s:(sat - r) * s, 2 * c * s:(2 * c + 1) * s] = A[:s * 3:3, :s * 3:3, :3] / 255.; o[(sat - 1 - r) * s:(sat - r) * s, (2 * c + 1) * s:(2 * c + 2) * s] = M[:s * 3:3, :s * 3:3, :3] / 255.
        png_yaz(f'{kok}/Blender/onizleme/dokular.png', o); print(ads)
