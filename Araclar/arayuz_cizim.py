"""Arayuz cizim cekirdegi: SVG benzeri yollardan yumusak kenarli maske, renk katmanlari ve PNG yazimi.
Koordinatlar 0-100, y asagi dogru artar. Maskeler float32 (0-1), satir 0 = resmin ustu."""
import math
import os
import re

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

SS = 4  # ust ornekleme


# ---------------------------------------------------------------- yol okuma
def _bezier(p0, p1, p2, p3, n=18):
    t = np.linspace(0, 1, n + 1)[1:, None]
    p0, p1, p2, p3 = map(np.array, (p0, p1, p2, p3))
    q = (1 - t) ** 3 * p0 + 3 * (1 - t) ** 2 * t * p1 + 3 * (1 - t) * t ** 2 * p2 + t ** 3 * p3
    return [tuple(x) for x in q]


def yol(d):
    """'M x y L x y C .. Q .. Z' (mutlak; kucuk harf goreli) -> alt yollar listesi."""
    parca = re.findall(r'[MmLlCcQqZzHhVv]|-?\d*\.?\d+', d)
    i, alt, sim, bas, cik, k = 0, [], (0., 0.), (0., 0.), [], ''

    def al():
        nonlocal i
        v = float(parca[i])
        i += 1
        return v

    while i < len(parca):
        if re.match(r'[A-Za-z]', parca[i]):
            k = parca[i]
            i += 1
        g = k.islower()
        ox, oy = sim if g else (0, 0)
        K = k.upper()
        if K == 'M':
            if len(alt) > 2:
                cik.append(alt)
            sim = bas = (ox + al(), oy + al())
            alt = [sim]
            k = 'l' if g else 'L'
        elif K == 'L':
            sim = (ox + al(), oy + al())
            alt.append(sim)
        elif K == 'H':
            sim = (ox + al(), sim[1])
            alt.append(sim)
        elif K == 'V':
            sim = (sim[0], oy + al())
            alt.append(sim)
        elif K == 'C':
            a, b, c = (ox + al(), oy + al()), (ox + al(), oy + al()), (ox + al(), oy + al())
            alt += _bezier(sim, a, b, c)
            sim = c
        elif K == 'Q':
            a, c = (ox + al(), oy + al()), (ox + al(), oy + al())
            b1 = (sim[0] + 2 / 3 * (a[0] - sim[0]), sim[1] + 2 / 3 * (a[1] - sim[1]))
            b2 = (c[0] + 2 / 3 * (a[0] - c[0]), c[1] + 2 / 3 * (a[1] - c[1]))
            alt += _bezier(sim, b1, b2, c)
            sim = c
        elif K == 'Z':
            sim = bas
            if len(alt) > 2:
                cik.append(alt)
            alt = [sim]
    if len(alt) > 2:
        cik.append(alt)
    return cik


def ayna(noktalar, x=50):
    return [(2 * x - a, b) for a, b in noktalar]


def cember(x, y, rx, ry=None, n=72):
    ry = rx if ry is None else ry
    return [(x + rx * math.cos(t * 2 * math.pi / n), y + ry * math.sin(t * 2 * math.pi / n)) for t in range(n)]


def yildiz(x, y, r1, r2, n=5, don=-90):
    s = []
    for i in range(n * 2):
        a, r = math.radians(don + i * 180 / n), r1 if i % 2 == 0 else r2
        s.append((x + r * math.cos(a), y + r * math.sin(a)))
    return s


def dondur(noktalar, aci, x=50, y=50):
    c, s = math.cos(math.radians(aci)), math.sin(math.radians(aci))
    return [(x + (a - x) * c - (b - y) * s, y + (a - x) * s + (b - y) * c) for a, b in noktalar]


def olcekle(noktalar, k, x=50, y=50, dx=0, dy=0):
    return [(x + (a - x) * k + dx, y + (b - y) * k + dy) for a, b in noktalar]


# ---------------------------------------------------------------- maske
class Maske:
    """Ust orneklemeli 0/1 tuval; ekle/cikar islemleri sirayla uygulanir."""

    def __init__(self, n=256, h=None, olcek=100.0):
        self.w, self.h = n, h or n
        self.k = n * SS / olcek
        self.im = Image.new('L', (self.w * SS, self.h * SS), 0)
        self.c = ImageDraw.Draw(self.im)

    def _p(self, l):
        return [(x * self.k, y * self.k) for x, y in l]

    def sekil(self, d, dolu=255):
        """Yol metni, nokta listesi ya da nokta listeleri."""
        l = yol(d) if isinstance(d, str) else ([d] if isinstance(d[0], tuple) else d)
        for a in l:
            self.c.polygon(self._p(a), fill=dolu)
        return self

    def sil(self, d):
        return self.sekil(d, 0)

    def daire(self, x, y, r, ry=None, dolu=255):
        return self.sekil(cember(x, y, r, ry), dolu)

    def cizgi(self, l, kal, dolu=255):
        """Yuvarlak uclu kalin cizgi (nokta listesi)."""
        p, r = self._p(l), kal * self.k / 2
        self.c.line(p, fill=dolu, width=max(1, int(round(r * 2))), joint='curve')
        for x, y in p:
            self.c.ellipse((x - r, y - r, x + r, y + r), fill=dolu)
        return self

    def al(self, bulan=0):
        im = self.im
        if bulan:
            im = im.filter(ImageFilter.GaussianBlur(bulan * SS))
        im = im.resize((self.w, self.h), Image.LANCZOS)
        return np.asarray(im, np.float32) / 255


def egri(d):
    """Acik bir bezier egrisini nokta listesine cevirir (son noktayi kapatmaz)."""
    r = yol(d + ' l .01 .01')
    return r[0][:-1]


def bulanik(m, s):
    """Gauss bulanikligi (disarisi sifir)."""
    p = int(s * 4) + 2
    k = np.pad(m.astype(np.float32), p)
    fy, fx = np.fft.fftfreq(k.shape[0])[:, None], np.fft.rfftfreq(k.shape[1])[None]
    r = np.fft.irfft2(np.fft.rfft2(k) * np.exp(-2 * (np.pi * s) ** 2 * (fx * fx + fy * fy)), s=k.shape)
    return r[p:-p, p:-p].astype(np.float32)


# ---------------------------------------------------------------- renk
def renk(h):
    h = h.lstrip('#')
    return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)], np.float32)


class Tuval:
    """RGBA katman birlestirici (duz alfa)."""

    def __init__(self, w, h=None):
        h = h or w
        self.w, self.h = w, h
        self.c = np.zeros((h, w, 3), np.float32)
        self.a = np.zeros((h, w), np.float32)

    def kat(self, ren, m):
        """ren: '#rrggbb', (3,) ya da (h,w,3); m: maske"""
        if isinstance(ren, str):
            ren = renk(ren)
        ren = np.broadcast_to(np.asarray(ren, np.float32), self.c.shape)
        m = np.clip(m, 0, 1)
        o = m + self.a * (1 - m)
        self.c = (ren * m[..., None] + self.c * (self.a * (1 - m))[..., None]) / np.maximum(o, 1e-5)[..., None]
        self.a = o
        return self

    def isik(self, m, k):
        """Var olan rengi k carpaniyla aydinlatir/karartir (m kadar)."""
        self.c = np.clip(self.c * (1 + (k - 1) * np.clip(m, 0, 1))[..., None], 0, 1)
        return self

    def kaydet(self, yol_):
        os.makedirs(os.path.dirname(yol_), exist_ok=True)
        x = np.dstack([self.c, self.a])
        Image.fromarray((np.clip(x, 0, 1) * 255 + .5).astype(np.uint8), 'RGBA').save(yol_, compress_level=6)


def beyaz(m, yol_):
    os.makedirs(os.path.dirname(yol_), exist_ok=True)
    a = np.full(m.shape + (4,), 255, np.uint8)
    a[..., 3] = (np.clip(m, 0, 1) * 255 + .5).astype(np.uint8)
    Image.fromarray(a, 'RGBA').save(yol_, compress_level=6)


# ---------------------------------------------------------------- gurultu ve uzaklik
def gurultu(w, h, f, okt=5, toh=0, fy=None, kaz=.5):
    """Dikissiz (doseme) fbm, yaklasik -1..1"""
    fy = fy or max(1, round(f * h / w))
    r = np.zeros((h, w), np.float32)
    g, top = 1.0, 0
    for i in range(okt):
        r += g * _perlin(w, h, f << i, fy << i, toh + i * 17)
        top += g
        g *= kaz
    return r / top


def _perlin(w, h, fx, fy, toh):
    rs = np.random.RandomState(toh)
    a = rs.rand(fy, fx) * 2 * np.pi
    gx, gy = np.cos(a).astype(np.float32), np.sin(a).astype(np.float32)
    x, y = np.meshgrid((np.arange(w) + .5) / w * fx, (np.arange(h) + .5) / h * fy)
    x0, y0 = np.floor(x).astype(int), np.floor(y).astype(int)
    dx, dy = (x - x0).astype(np.float32), (y - y0).astype(np.float32)

    def d(ix, iy, ox, oy):
        return gx[iy % fy, ix % fx] * ox + gy[iy % fy, ix % fx] * oy

    s = dx ** 3 * (dx * (dx * 6 - 15) + 10)
    t = dy ** 3 * (dy * (dy * 6 - 15) + 10)
    a0, b0 = d(x0, y0, dx, dy), d(x0 + 1, y0, dx - 1, dy)
    c0, e0 = d(x0, y0 + 1, dx, dy - 1), d(x0 + 1, y0 + 1, dx - 1, dy - 1)
    return ((a0 + (b0 - a0) * s) * (1 - t) + (c0 + (e0 - c0) * s) * t) * 1.5


def kutu(w, h, r=0, pay=0):
    """Yuvarlak kose dikdortgenin isaretli uzakligi (piksel, ic eksi)."""
    x, y = np.meshgrid(np.arange(w) + .5, np.arange(h) + .5)
    qx, qy = np.abs(x - w / 2) - (w / 2 - pay - r), np.abs(y - h / 2) - (h / 2 - pay - r)
    return (np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r).astype(np.float32)


def kesik(w, h, k, pay=0):
    """Koseleri pahli (kesik) dikdortgen uzakligi."""
    x, y = np.meshgrid(np.arange(w) + .5, np.arange(h) + .5)
    qx, qy = np.abs(x - w / 2) - (w / 2 - pay), np.abs(y - h / 2) - (h / 2 - pay)
    return np.maximum(np.maximum(qx, qy), (qx + qy + k) / math.sqrt(2)).astype(np.float32)


def A(d):
    """Uzakliktan 1 piksel yumusak doluluk"""
    return np.clip(.5 - d, 0, 1)


def hat(d, kal):
    """Uzaklik egrisi uzerinde kal genisliginde cizgi"""
    return A(np.abs(d) - kal / 2)


def yum(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)
