"""Oyunun kendi ekran goruntusunden gravur (tarama cizgili, hafif renk yikamali) yukleme resmi.
Kullanim: python arayuz_gravur.py <goruntu.png> <cikti.png> [kar] [kirp=x0,y0,x1,y1 (0-1)]"""
import sys

from arayuz_cizim import *
from arayuz_govde import parsomen

W, H = 2560, 1440


def karla(r):
    """Yesil alanlari (cimen, agac ustu) kara cevirir: kis gravuru."""
    yesil = np.clip((r[..., 1] - np.maximum(r[..., 0] * .93, r[..., 2])) * 14, 0, 1)
    kahve = np.clip((r[..., 0] - r[..., 2] - .10) * 9, 0, 1) * np.clip((np.arange(H)[:, None] / H - .30) * 6, 0, 1)
    a = bulanik(np.maximum(yesil, kahve * .8), 1.6)[..., None]
    g = r.mean(2, keepdims=True)
    kar = np.clip(.66 + (g - .22) * .95, .30, 1) * np.array([.95, .98, 1.04], np.float32)
    return np.clip(r * (1 - a * .92) + kar * a * .92, 0, 1), a[..., 0]


def gravur(kay, kar=False, kirp=None):
    im = Image.open(kay).convert('RGB')
    if kirp:
        im = im.crop([int(q * s) for q, s in zip(kirp, im.size * 2)])
    im = im.resize((W, H), Image.LANCZOS)
    r = np.asarray(im, np.float32) / 255
    if kar:
        r, ortu = karla(r)
        # yakin cimen dokusu karin altinda kalsin
        ortu = np.clip(bulanik(ortu, 9) * 1.25, 0, 1)
        yumusak = np.dstack([bulanik(r[..., i], 16) for i in range(3)])
        yer = np.clip((np.arange(H)[:, None] / H - .34) * 9, 0, 1).astype(np.float32) * ortu
        r = r * (1 - yer * .74)[..., None] + yumusak * (yer * .74)[..., None]
    g = r @ np.array([.30, .55, .15], np.float32)
    # yerel karsitlik: buyuk olcekli isigi duzle
    o, s = bulanik(g, 90), 0
    s = np.sqrt(np.clip(bulanik((g - o) ** 2, 90), 1e-5, 1))
    t = np.clip(.60 + (g - o) / (s * 3.1) * .42 + (o - .4) * .5, 0, 1)
    t = bulanik(t, 1.3)
    if kar:
        t = np.clip(t + yer * .20 + ortu * .06, 0, 1)
    X, Y = np.meshgrid(np.arange(W), np.arange(H))
    yavas = bulanik(g, 14)
    gy, gx = np.gradient(yavas)
    kiv = gurultu(W, H, 6, 3, 4) * 9 + yavas * 34

    def tarama(a, per, esik0, esik1):
        """t koyulastikca kalinlasan paralel cizgiler"""
        u = (X * math.sin(a) + Y * math.cos(a) + kiv) / per
        d = np.abs(u - np.floor(u) - .5) * 2           # 0 cizgi ortasi, 1 aralik
        kal = np.clip((esik0 - t) / (esik0 - esik1), 0, 1) * .86
        return np.clip((kal - d) * per * .5 + .5, 0, 1) * (kal > .02)

    m = tarama(.12, 6.4, .80, .10)
    m = np.maximum(m, tarama(-.75, 6.8, .46, .02))
    m = np.maximum(m, tarama(1.2, 7.2, .26, -.06))
    # kenar cizgisi
    kenar = bulanik(g, 1.4) - bulanik(g, 3.6)
    m = np.maximum(m, np.clip(-kenar * 26 - .28, 0, 1))
    p = np.tile(parsomen(1024), (2, 3, 1))[:H, :W]
    # renk yikamasi: doygun renkler (sancak, cati) belirgin, gerisi hafif
    ort = r.mean(2, keepdims=True)
    doy = np.clip((r.max(2) - r.min(2)) * 1.5, 0, 1)
    yika = np.dstack([bulanik(r[..., i], 2.4) for i in range(3)])
    yika = np.clip(yika / np.maximum(yika.max(2, keepdims=True), .05), 0, 1)
    k = (.20 + .42 * bulanik(doy, 3))[..., None]
    c = p * (1 - k) + p * yika * 1.06 * k
    c = c * (1 - m * .86)[..., None] + renk('#2e1b0c') * (m * .86)[..., None]
    if kar:
        # soguk yikama ve iri, seyrek kar taneleri
        c = c * np.array([.955, .985, 1.05], np.float32)
        a = ((ortu * .30 + yer * .28) * (1 - m))[..., None]
        c = c * (1 - a) + np.array([.95, .955, .94], np.float32) * a
        rs = np.random.default_rng(5)
        tane = np.zeros((H, W), np.float32)
        for _ in range(520):
            x, y0, b = rs.integers(0, W), rs.integers(0, H), rs.uniform(2.2, 7)
            x0, x1, ya, yb = max(0, int(x - b * 2)), min(W, int(x + b * 2)), max(0, int(y0 - b * 2)), min(H, int(y0 + b * 2))
            u = np.hypot(X[ya:yb, x0:x1] - x, Y[ya:yb, x0:x1] - y0)
            tane[ya:yb, x0:x1] = np.maximum(tane[ya:yb, x0:x1], np.clip((b - u) / 1.6, 0, 1))
        c = c * (1 - tane * .95)[..., None] + np.array([.97, .96, .92], np.float32) * (tane * .95)[..., None]
    # kagit kenari: cizim ortada, kenarlarda parsomene karisir
    d = kutu(W, H, 40, 60)
    n = gurultu(W, H, 10, 5, 7)
    b = yum(-150, 30, d + n * 90)
    c = c * (1 - b)[..., None] + p * b[..., None]
    y = np.clip(1 + (kutu(W, H, 6, 0) + n * 50) / 120, 0, 1) ** 2.4 * .82
    c = c * (1 - y)[..., None] + renk('#3a220e') * y[..., None]
    return Image.fromarray((np.clip(c, 0, 1) * 255 + .5).astype(np.uint8))


if __name__ == '__main__':
    ek = sys.argv[3:]
    kr = next(([float(q) for q in e[5:].split(',')] for e in ek if e.startswith('kirp=')), None)
    gravur(sys.argv[1], 'kar' in ek, kr).save(sys.argv[2])
