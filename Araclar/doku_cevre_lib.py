"""Cevre dokulari icin ortak araclar: sarmal (dikissiz) damga birlestirme, tas dizimi, yuzey paketleme."""
import os
import numpy as np
from scipy import ndimage as nd
from doku_lib import png_yaz, izgara, yumusak, karis, perlin, fbm, worley, renk

N = 2048


def gurultu(f, okt=5, tohum=0, n=N, fy=None, kaz=.5):
    """Dikissiz fbm, yaklasik -1..1. Ust oktavlar tam cozunurlukte, altlar kucuk izgarada hesaplanip buyutulur."""
    fy = fy or f
    top, agirlik, son = 0, 0, np.zeros((n, n), np.float32)
    for i in range(okt):
        gx, gy = f << i, fy << i
        m = min(n, max(128, int(max(gx, gy) * 10)))
        m = n if m > n // 2 else 2 ** int(np.ceil(np.log2(m)))
        u, v = izgara(m)
        a = perlin(u, v, gx, gy, tohum + i * 17).astype(np.float32)
        if m != n:
            a = nd.zoom(np.pad(a, 2, mode='wrap'), n / m, order=1, mode='nearest', grid_mode=True)
            k = 2 * n // m
            a = a[k:k + n, k:k + n]
        top = top + a * kaz ** i
        agirlik += kaz ** i
    return (top / agirlik).astype(np.float32)


def bulanik(a, s):
    return nd.gaussian_filter(a, s, mode='wrap')


def normal_xy(h, guc):
    """h piksel cinsinden yukseklik; egimden normal."""
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * .5 * guc
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * .5 * guc
    l = 1 / np.sqrt(dx * dx + dy * dy + 1)
    return -dx * l * .5 + .5, -dy * l * .5 + .5


def oyuk(h, olcekler=((3, .5), (12, .8), (40, .8)), k=.12):
    """Cok olcekli oyuk karartmasi: komsularindan alcak yerler koyulasir."""
    a = np.ones_like(h)
    for s, g in olcekler:
        a *= np.clip(1 - np.clip(bulanik(h, s) - h, 0, None) * k * g, .25, 1)
    return a


def esle(h):
    a, b = np.percentile(h, .5), np.percentile(h, 99.5)
    return np.clip((h - a) / (b - a + 1e-6), 0, 1)


def hsv_oynat(c, r, ton=.02, parlak=.15):
    """Rastgele kucuk renk oynamasi (parlaklik + sicak/soguk kayma)."""
    c = np.array(c, float) * (1 + r.uniform(-parlak, parlak))
    k = r.uniform(-ton, ton)
    return np.clip(c + np.array([k, 0, -k]), 0, 1)


class Tuval:
    """Yukseklik tamponlu dikissiz tuval: parcalar en yuksek olan ustte kalacak sekilde basilir."""

    def __init__(s, taban, h, n=N):
        s.n = n
        s.c = np.broadcast_to(np.asarray(taban, np.float32), (n, n, 3)).astype(np.float32).copy()
        s.h = np.broadcast_to(np.asarray(h, np.float32), (n, n)).astype(np.float32).copy()
        s.m = np.zeros((n, n), np.float32)

    def bas(s, x, y, hp, maske, renk_, z=0., m=0., golge=.0):
        """hp: parca yuksekligi (px), maske: bool; renk_: (h,w,3) ya da 3'lu."""
        H, W = hp.shape
        ix = (np.arange(W) + int(x) - W // 2) % s.n
        iy = (np.arange(H) + int(y) - H // 2) % s.n
        I = np.ix_(iy, ix)
        eski = s.h[I]
        yeni = hp + z
        ust = maske & (yeni > eski)
        s.h[I] = np.where(ust, yeni, eski)
        c = np.broadcast_to(np.asarray(renk_, np.float32), (H, W, 3))
        s.c[I] = np.where(ust[..., None], c, s.c[I] * (1 - golge * (maske & ~ust)[..., None]))
        s.m[I] = np.where(ust, m, s.m[I])


def cakil_sekil(r, R, koseli=.5):
    """Tek cakil: yukseklik + maske + yuzey tonu."""
    k = int(R * 1.5) + 2
    y, x = np.mgrid[-k:k + 1, -k:k + 1].astype(np.float32)
    a = r.uniform(0, np.pi)
    e = r.uniform(.62, .95)
    X, Y = (x * np.cos(a) + y * np.sin(a)) / R, (-x * np.sin(a) + y * np.cos(a)) / (R * e)
    d = np.hypot(X, Y)
    for i in range(r.randint(3, 7)):
        t = r.uniform(0, 2 * np.pi)
        d = np.maximum(d, (X * np.cos(t) + Y * np.sin(t)) / r.uniform(.72, .98)) if r.rand() < koseli else d
    m = d < 1
    h = np.sqrt(np.clip(1 - d ** 2.4, 0, 1))
    egim = X * r.uniform(-.25, .25) + Y * r.uniform(-.25, .25)
    return h * R * .55 * (1 + egim), m, np.clip(.86 + .16 * h + egim * .2, 0, 1.15)


def cakil_serp(t, r, adet, R0, R1, renkler, gomuk=.35, us=2.0, koseli=.5, m=0.):
    for _ in range(adet):
        R = R0 + (R1 - R0) * r.rand() ** us
        h, k, ton = cakil_sekil(r, R, koseli)
        x, y = r.rand(2) * t.n
        yer = t.h[int(y), int(x)]
        c = hsv_oynat(renkler[r.randint(len(renkler))], r, .015, .22)
        t.bas(x, y, h - R * .55 * gomuk, k, c * ton[..., None], yer, m, .25)


def yaprak_sekil(r, L, en=.42, lob=0):
    """Yatan yaprak: mizrak ya da loplu; damar, kivrik kenar."""
    k = int(L * .62) + 2
    y, x = np.mgrid[-k:k + 1, -k:k + 1].astype(np.float32)
    a = r.uniform(0, 2 * np.pi)
    X, Y = (x * np.cos(a) + y * np.sin(a)) / L + .5, (-x * np.sin(a) + y * np.cos(a)) / L
    Y = Y + .12 * r.uniform(-1, 1) * np.sin(X * 3)
    g = en * .5 * np.sin(np.pi * np.clip(X, 0, 1) ** .8) ** .8
    if lob:
        g = g * (.72 + .38 * np.abs(np.sin(X * np.pi * lob)))
    m = (X > 0) & (X < 1) & (np.abs(Y) < g)
    w = np.abs(Y) / np.maximum(g, 1e-3)
    damar = np.exp(-(Y / .012) ** 2) + .6 * np.exp(-(((np.abs(Y) * 1.0 - X) * 9 % 1 - .5) / .08) ** 2) * (w < .9)
    h = (1.6 + w * w * L * .05 * r.uniform(.3, 1.6)) * m
    return h, m, np.clip(.92 - .22 * damar + .12 * w * np.sign(Y), .4, 1.2)


def cizgi_sekil(r, L, W, bukum=.25, uc=.2):
    """Ince kivrik cizgi (ot yapragi, igne, dal)."""
    k = int(L * .55) + 3
    y, x = np.mgrid[-k:k + 1, -k:k + 1].astype(np.float32)
    a = r.uniform(0, 2 * np.pi)
    X, Y = x * np.cos(a) + y * np.sin(a), -x * np.sin(a) + y * np.cos(a)
    t = X / L + .5
    Y = Y - (t - .5) ** 2 * 4 * L * bukum * r.uniform(-1, 1) * .5
    w = W * (uc + (1 - uc) * np.sin(np.pi * np.clip(t, 0.02, 1) ** .55))
    m = (t > 0) & (t < 1) & (np.abs(Y) < w)
    q = np.clip(np.abs(Y) / np.maximum(w, .2), 0, 1)
    return np.sqrt(1 - q * q) * W + t * W * 1.5, m, .78 + .34 * t - .16 * np.exp(-(q / .25) ** 2)


def cizgi_serp(t, r, adet, L, W, renkler, bukum=.25, kaldir=0., cesit=48, uc=.2, z=None):
    """Onceden cizilmis kalip kumesinden hizli serpme."""
    kalip = [cizgi_sekil(r, r.uniform(*L), r.uniform(*W), bukum, uc) for _ in range(cesit)]
    xy = r.rand(adet, 2) * t.n
    for i in range(adet):
        h, m, ton = kalip[r.randint(cesit)]
        x, y = xy[i]
        yer = t.h[int(y), int(x)] * .5 + kaldir * i / adet if z is None else z + kaldir * i / adet
        c = hsv_oynat(renkler[r.randint(len(renkler))], r, .02, .2)
        t.bas(x, y, h, m, c * ton[..., None], yer, 0, .10)


def yuz_kir(f, tohum, egim=1., n=N, titreme=.9, bozma=.02):
    """Kirik kaya yuzeyi: her Worley hucresi rastgele egimli bir duzlem. (yukseklik, kenar uzakligi, hucre no)"""
    r = np.random.RandomState(tohum)
    px, py = r.rand(f, f), r.rand(f, f)
    ex, ey, ez = r.uniform(-1, 1, (f, f)), r.uniform(-1, 1, (f, f)), r.rand(f, f)
    u, v = izgara(n)
    u = (u + bozma * gurultu(f, 4, tohum + 3, n)) * f
    v = (v + bozma * gurultu(f, 4, tohum + 9, n)) * f
    ix, iy = np.floor(u).astype(int), np.floor(v).astype(int)
    d1 = np.full(u.shape, 9., np.float32)
    d2, h, kim = d1.copy(), np.zeros_like(d1), np.zeros_like(d1)
    for j in (-1, 0, 1):
        for i in (-1, 0, 1):
            a, b = (iy + j) % f, (ix + i) % f
            qx = ix + i + .5 + (px[a, b] - .5) * titreme - u
            qy = iy + j + .5 + (py[a, b] - .5) * titreme - v
            d = np.sqrt(qx * qx + qy * qy)
            on = d < d1
            d2 = np.where(on, d1, np.minimum(d2, d))
            h = np.where(on, (ex[a, b] * qx + ey[a, b] * qy) * egim + ez[a, b], h)
            kim = np.where(on, ez[a, b], kim)
            d1 = np.where(on, d, d1)
    return h.astype(np.float32), (d2 - d1).astype(np.float32), kim.astype(np.float32)


def tas_dizi(r, n, sira, kol, oyna_h=.35, oyna_w=.45):
    """Sarmal tas dizimi: [(x0, y0, w, h)] piksel. Sira yukseklikleri ve tas genislikleri degisken."""
    hs = 1 + r.uniform(-oyna_h, oyna_h, sira)
    hs = hs / hs.sum() * n
    y, taslar = 0., []
    for j in range(sira):
        adet = max(2, int(round(kol * r.uniform(.8, 1.25))))
        ws = 1 + r.uniform(-oyna_w, oyna_w, adet)
        ws = ws / ws.sum() * n
        x = r.uniform(0, n)
        for w in ws:
            taslar.append((x, y, w, hs[j]))
            x += w
        y += hs[j]
    return taslar


def tas_bas(t, r, x0, y0, w, h, derz, yuvarlak, kabart, c, puruz, ton_h=.22, pah=9., cik=0.):
    """Tek kesme tas: yuvarlak koseli kutu, pahli kenar, hafif egik ve puruzlu yuz."""
    W, H = int(w) + 2, int(h) + 2
    y, x = np.mgrid[0:H, 0:W].astype(np.float32)
    px, py = int(x0 + w / 2), int(y0 + h / 2)
    ix = (np.arange(W) + px - W // 2) % t.n
    iy = (np.arange(H) + py - H // 2) % t.n
    boz = puruz[np.ix_((iy * 3) % t.n, (ix * 3) % t.n)] * 5 + puruz[np.ix_(iy, ix)] * 7
    ax, ay = w / 2 - derz, h / 2 - derz
    dx, dy = np.abs(x - W / 2) - ax + yuvarlak, np.abs(y - H / 2) - ay + yuvarlak
    d = np.hypot(np.maximum(dx, 0), np.maximum(dy, 0)) + np.minimum(np.maximum(dx, dy), 0) - yuvarlak + boz
    m = d < 0
    kenar = 1 - np.clip(-d / pah, 0, 1)
    egx, egy = r.uniform(-.05, .05, 2)
    hh = kabart * (1 - kenar ** 2.2) + (x - W / 2) * egx + (y - H / 2) * egy + cik
    hh = hh + puruz[np.ix_((iy + 311) % t.n, (ix + 97) % t.n)] * 5
    ton = np.clip(1 + puruz[np.ix_((iy * 2 + 71) % t.n, (ix * 2) % t.n)] * ton_h + kenar * .06 - .08 * kenar ** 6, .3, 1.5)
    t.bas(px, py, np.maximum(hh, .4), m, np.asarray(c)[None, None] * ton[..., None], 0)


def paketle(t, puruz_ters, guc=1., ao_k=.05, metal=0., ao=None, ton_ao=.35):
    """Tuval -> (albedo+puruzsuzluk, normal xy + metal + ao)."""
    nx, ny = normal_xy(t.h, guc)
    a = oyuk(t.h, k=ao_k) if ao is None else ao
    alb = np.clip(t.c * (1 - ton_ao * (1 - a))[..., None], 0, 1)
    f = lambda x: np.broadcast_to(np.asarray(x, np.float32), t.h.shape)
    return np.dstack([alb, f(puruz_ters)]), np.dstack([nx, ny, f(metal), a])


def arazi_paketle(t, puruz_ters, guc=1., ao_k=.05, ton_ao=.35):
    """Arazi katmani: A = albedo + yukseklik, N = normal xy + puruzsuzluk + ao."""
    A, M = paketle(t, 0, guc, ao_k, 0, None, ton_ao)
    A[..., 3] = esle(t.h)
    M[..., 2] = np.broadcast_to(np.asarray(puruz_ters, np.float32), t.h.shape)
    return A, M
