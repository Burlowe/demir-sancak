"""V2 bitki dokulari: yaprakli dal kumeleri, igne yaprak, kabuk, cicek, ot. 1024x1024 RGBA dilimler.
Kullanim: python Araclar/doku_yaprak.py [ad ...]     cikti: Blender/dokular/cevre/b_<ad>.png
Kabuk dilimlerinde alfa = yukseklik (golgelendirici kabartma icin kullanir), digerlerinde kesim maskesi."""
import os
import sys
from concurrent.futures import ProcessPoolExecutor
import numpy as np
from scipy import ndimage as nd
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from doku_cevre_lib import png_yaz, izgara, yumusak, worley, renk, gurultu, yuz_kir

KOK = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
CIKTI = f'{KOK}/Blender/dokular/cevre'
B = 1024
SS = 2          # kenar yumusatma icin ust ornekleme
M = B * SS


class Kart:
    """Saydam tuval. Koordinatlar 0..1 (u sag, v yukari)."""

    def __init__(s):
        s.c = np.zeros((M, M, 3), np.float32)
        s.a = np.zeros((M, M), np.float32)

    def pencere(s, x, y, R):
        x0, x1 = max(0, int((x - R) * M)), min(M, int((x + R) * M) + 1)
        y0, y1 = max(0, int((y - R) * M)), min(M, int((y + R) * M) + 1)
        if x0 >= x1 or y0 >= y1:
            return None
        yy, xx = np.mgrid[y0:y1, x0:x1].astype(np.float32)
        return slice(y0, y1), slice(x0, x1), (xx + .5) / M - x, (yy + .5) / M - y

    def yaz(s, I, m, c):
        s.c[I] = np.where(m[..., None], c, s.c[I])
        s.a[I] = np.where(m, 1, s.a[I])

    def yaprak(s, x, y, a, L, en, c, bicim='sivri', r=None):
        """(x,y) sapin dibi, a yon. bicim: sivri, mese, dis, yuvarlak"""
        p = s.pencere(x + np.cos(a) * L / 2, y + np.sin(a) * L / 2, L * .75)
        if p is None:
            return
        I = p[:2]
        X, Y = p[2] + np.cos(a) * L / 2, p[3] + np.sin(a) * L / 2
        t, w = (X * np.cos(a) + Y * np.sin(a)) / L, (-X * np.sin(a) + Y * np.cos(a)) / L
        k = r.uniform(-.12, .12)
        w = w - k * np.sin(t * 2.6)
        q = np.clip(t, 0, 1)
        if bicim == 'mese':
            g = en * .5 * np.sin(np.pi * q ** 1.15) ** .7 * (.74 + .30 * np.abs(np.sin(q * np.pi * 3.6 + .3)))
        elif bicim == 'dis':
            g = en * .5 * np.sin(np.pi * q ** .72) ** .85 * (.95 + .07 * ((q * 11) % 1))
        elif bicim == 'yuvarlak':
            g = en * .5 * np.sin(np.pi * q ** .85) ** .6
        else:
            g = en * .5 * np.sin(np.pi * q ** .8)
        m = (t > .02) & (t < 1) & (np.abs(w) < g)
        sap = (t > -.12) & (t <= .06) & (np.abs(w) < .014)
        o = np.clip(np.abs(w) / np.maximum(g, 1e-4), 0, 1)
        ana = np.exp(-(w / .012) ** 2)
        yan = np.exp(-((((t - np.abs(w) * .9) * 7) % 1 - .5) / .10) ** 2) * (o < .92)
        yari = np.sign(w) * np.sign(np.cos(a + .6))
        ton = .90 + .15 * yari * (.4 + .6 * o) - .10 * q + .22 * ana + .08 * yan - .22 * np.clip(o - .82, 0, 1) * 3
        s.yaz(I, m | sap, np.asarray(c)[None, None] * ton[..., None])

    def cizgi(s, pts, r0, r1, c):
        """Incelen egri dal."""
        P = np.asarray(pts, float)
        n = len(P)
        for i in range(n - 1):
            a, b = P[i], P[i + 1]
            ra, rb = r0 + (r1 - r0) * i / (n - 1), r0 + (r1 - r0) * (i + 1) / (n - 1)
            o, R = (a + b) / 2, np.hypot(*(b - a)) / 2 + max(ra, rb) * 1.5
            p = s.pencere(o[0], o[1], R)
            if p is None:
                continue
            d = b - a
            X, Y = p[2] + o[0] - a[0], p[3] + o[1] - a[1]
            t = np.clip((X * d[0] + Y * d[1]) / (d @ d + 1e-12), 0, 1)
            q = np.hypot(X - t * d[0], Y - t * d[1]) / (ra + (rb - ra) * t)
            yan = (X * d[1] - Y * d[0]) / (np.hypot(*d) + 1e-9) / max(ra, 1e-5)
            s.yaz(p[:2], q < 1, np.asarray(c)[None, None] * (.78 + .30 * np.clip(-yan * .7 + .3, 0, 1))[..., None])

    def bitir(s, taban=None):
        """Kucult, saydam bolgeleri yakin yaprak rengiyle doldur (mip kenar halesi olmasin)."""
        a = s.a.reshape(B, SS, B, SS).mean((1, 3))
        k = (s.c * s.a[..., None]).reshape(B, SS, B, SS, 3).mean((1, 3))
        c = k / np.maximum(a, 1e-3)[..., None]
        dolu = a > .02
        ix = nd.distance_transform_edt(~dolu, return_distances=False, return_indices=True)
        c = c[ix[0], ix[1]]
        yum = np.dstack([nd.gaussian_filter(c[..., i], 6) for i in range(3)])
        c = np.where(dolu[..., None], c, yum)
        return np.dstack([np.clip(c, 0, 1), a])


def oynat(c, r, ton=.03, par=.2):
    k = r.uniform(-ton, ton)
    return np.clip(np.array(c) * (1 + r.uniform(-par, par)) + np.array([k, k * .4, -k * .5]), 0, 1)


def kume(tohum, renkler, L, en, bicim, dal=(.30, .22, .15), adet=5, sik=1., sarkik=0., kisa=1.):
    """Alt ortadan cikan, dallanan yaprakli surgun kumesi."""
    r = np.random.RandomState(tohum)
    k = Kart()
    surgun = []
    for i in range(adet):
        a = np.pi / 2 + (i - (adet - 1) / 2) * (2.1 / adet) + r.uniform(-.12, .12)
        boy = (.80 - .20 * abs(i - (adet - 1) / 2) / (adet / 2)) * r.uniform(.9, 1.05) * kisa
        surgun.append(((.5 + (i - (adet - 1) / 2) * .012, .015), a, boy, .0085))
    parca = []
    while surgun:
        (x, y), a, boy, kal = surgun.pop(0)
        n = 16
        P = [(x, y)]
        q = a
        for j in range(n):
            q += r.uniform(-.09, .09) - sarkik * np.cos(q) * .035 * (1 if np.cos(q) > 0 else 1) * (j / n)
            P.append((P[-1][0] + np.cos(q) * boy / n, P[-1][1] + np.sin(q) * boy / n))
            if kal > .006 and j in (4, 7, 10) :
                for s in (-1, 1):
                    if r.rand() < .8 * sik:
                        surgun.append((P[-1], q + s * r.uniform(.55, .95), boy * r.uniform(.34, .5), kal * .55))
        k.cizgi(P, kal * .55, kal * .2, dal)
        m = max(4, int(boy / L * 3.2 * sik))
        for j in range(m):
            t = .16 + .84 * j / (m - 1)
            f = t * n
            i0 = min(int(f), n - 1)
            p = np.array(P[i0]) + (np.array(P[i0 + 1]) - np.array(P[i0])) * (f - i0)
            yon = np.arctan2(P[i0 + 1][1] - P[i0][1], P[i0 + 1][0] - P[i0][0])
            for s in (-1, 1):
                parca.append((p[0], p[1], yon + s * r.uniform(.5, 1.25) * (1 - .55 * t), L * r.uniform(.75, 1.15) * (1 - .25 * t)))
        parca.append((P[-1][0], P[-1][1], q, L * .9))
    sira = r.permutation(len(parca))
    for n, i in enumerate(sira):
        x, y, a, l = parca[i]
        d = n / len(parca)
        a -= sarkik * np.cos(a) * .6
        c = oynat(renkler[r.randint(len(renkler))], r, .02, .14) * (.58 + .48 * d)
        k.yaprak(x, y, a, l, en, c, bicim, r)
    return k.bitir()


def b_mese():
    return kume(1, [(.27, .37, .125), (.31, .42, .15), (.23, .33, .11), (.37, .45, .17)], .105, .56, 'mese', adet=6, sik=1.05)


def b_kayin():
    return kume(2, [(.30, .42, .14), (.36, .48, .17), (.26, .37, .125), (.42, .50, .20)], .088, .58, 'yuvarlak', adet=6, sik=1.1)


def b_hus():
    return kume(3, [(.39, .49, .17), (.45, .54, .21), (.34, .44, .15), (.51, .55, .22)], .064, .72, 'dis', (.24, .17, .13), 5, 1.0, .9)


def b_guz():
    return kume(4, [(.60, .37, .12), (.68, .50, .19), (.50, .27, .11), (.58, .44, .17), (.44, .39, .17), (.38, .38, .15)], .098, .60, 'mese', adet=6, sik=1.0)


def b_cali():
    return kume(5, [(.22, .33, .125), (.27, .38, .15), (.19, .29, .11), (.31, .40, .16)], .066, .50, 'sivri', adet=8, sik=1.1)


def b_kizil():
    """Bozkir calisi: gri yesil, seyrek, kucuk yaprakli."""
    return kume(6, [(.47, .47, .31), (.52, .51, .35), (.41, .42, .27), (.56, .50, .30)], .046, .36, 'sivri', (.42, .33, .24), 8, .85)


def igne_dal(k, r, P, L, renkler, uc, kal, dal=(.29, .21, .14), sik=1.):
    """Kisa ignelerle kapli surgun."""
    P = np.asarray(P)
    n = len(P)
    boy = np.hypot(*np.diff(P, axis=0).T).sum()
    k.cizgi(P, kal, kal * .4, dal)
    m = int(boy * M / 5.2 * sik)
    for j in range(m):
        t = (j + r.rand()) / m
        f = t * (n - 1)
        i = min(int(f), n - 2)
        p = P[i] + (P[i + 1] - P[i]) * (f - i)
        yon = np.arctan2(*(P[i + 1] - P[i])[::-1])
        for s in (-1, 1):
            a = yon + s * r.uniform(.45, 1.05)
            l = L * r.uniform(.8, 1.15) * (1 - .4 * t ** 4)
            c = oynat(renkler[r.randint(len(renkler))], r, .012, .16) * (.66 + .42 * t) + np.array(uc) * t ** 3
            q = p + np.array([np.cos(a), np.sin(a)]) * l
            k.cizgi([p, q], .0023, .0010, c)


def b_ladin():
    """Ladin dali ustten: ana eksen, aralikli yan surgunler, sik igneler."""
    r = np.random.RandomState(7)
    k = Kart()
    renkler = [(.155, .245, .13), (.18, .275, .145), (.13, .215, .12), (.20, .295, .155)]
    yan = 12
    for i in range(yan):
        t = .05 + .88 * i / (yan - 1)
        for s in (-1, 1):
            boy = .40 * (1 - t) ** .75 * (.62 + .38 * min(1, t * 5)) * r.uniform(.70, 1.12) + .05
            a = np.pi / 2 + s * (.92 - .34 * t) + r.uniform(-.13, .13)
            P = [(.5, t * .95)]
            for j in range(8):
                a -= s * .040 + r.uniform(-.05, .05)
                P.append((P[-1][0] + np.cos(a) * boy / 8, P[-1][1] + np.sin(a) * boy / 8))
            dolu = boy > .16
            if dolu:
                for j in (2, 4, 6):
                    for s2 in (-1, 1):
                        q = a + s2 * r.uniform(.50, .80)
                        b2 = boy * .32 * (1 - j / 10) * r.uniform(.7, 1.15)
                        igne_dal(k, r, [P[j], (P[j][0] + np.cos(q) * b2, P[j][1] + np.sin(q) * b2)], .021, [np.array(c) * .86 for c in renkler], (.07, .09, .02), .003)
            igne_dal(k, r, P, .023, renkler, (.08, .10, .02), .0042)
    igne_dal(k, r, [(.5, .0), (.5, .5), (.5, .97)], .026, renkler, (.07, .09, .02), .007)
    return k.bitir()


def b_cam():
    """Saricam puskulu: uclarda top top uzun igneler."""
    r = np.random.RandomState(8)
    k = Kart()
    renkler = [(.215, .315, .165), (.25, .355, .185), (.18, .275, .15), (.28, .375, .20)]
    uclar = []
    for i in range(7):
        a = np.pi / 2 + (i - 3) * .36 + r.uniform(-.08, .08)
        boy = .62 * r.uniform(.8, 1.08)
        P = [(.5, .01)]
        for j in range(8):
            a += r.uniform(-.09, .09)
            P.append((P[-1][0] + np.cos(a) * boy / 8, P[-1][1] + np.sin(a) * boy / 8))
            if j in (3, 5) and r.rand() < .9:
                uclar.append((P[-1], a + r.choice([-1, 1]) * r.uniform(.5, .9), .8))
        k.cizgi(P, .008, .004, (.44, .29, .18))
        uclar.append((P[-1], a, 1.0))
    r.shuffle(uclar)
    for n, (p, a, b) in enumerate(uclar):
        for j in range(230):
            t = r.rand()
            q = a + r.normal(0, .85) * (1.1 - .35 * t)
            o = np.array(p) - np.array([np.cos(a), np.sin(a)]) * .075 * (1 - t)
            l = .125 * b * r.uniform(.75, 1.1)
            c = oynat(renkler[r.randint(4)], r, .015, .18) * (.55 + .30 * n / len(uclar) + .28 * j / 230)
            k.cizgi([o, o + np.array([np.cos(q), np.sin(q)]) * l * .55, o + np.array([np.cos(q + .06), np.sin(q + .06)]) * l], .0021, .0009, c)
    return k.bitir()


def b_egrelti():
    """Tek egrelti yapragi: disli yan yaprakciklar."""
    r = np.random.RandomState(9)
    k = Kart()
    n = 24
    for i in range(n - 1, -1, -1):
        t = .10 + .88 * i / (n - 1)
        boy = .46 * np.sin(np.pi * min(1., t * .80 + .17)) ** .75 * (1 - .25 * t) + .012
        for s in (-1, 1):
            a = np.pi / 2 + s * (1.30 - .50 * t) + r.uniform(-.05, .05)
            c = oynat([(.25, .38, .125), (.30, .43, .15)][r.randint(2)], r, .015, .12) * (.80 + .30 * t)
            k.yaprak(.5, t * .95, a, boy, .17, c, 'dis', r)
            m = max(3, int(boy * 26))
            for j in range(m):
                q = (j + .4) / m
                o = (.5 + np.cos(a) * boy * q, t * .95 + np.sin(a) * boy * q)
                for s2 in (-1, 1):
                    k.yaprak(o[0], o[1], a + s2 * .85, .046 * np.sin(np.pi * (.25 + .7 * q)) + .006, .46, c * (1.0 + .10 * s2), 'sivri', r)
    k.cizgi([(.5, 0), (.5, .97)], .0065, .002, (.36, .38, .17))
    return k.bitir()


def b_kurudal():
    """Yapraksiz ince dallar (olu agac, kis calisi)."""
    r = np.random.RandomState(10)
    k = Kart()

    def dal(x, y, a, boy, kal, d):
        P = [(x, y)]
        for j in range(9):
            a += r.uniform(-.17, .17)
            P.append((P[-1][0] + np.cos(a) * boy / 9, P[-1][1] + np.sin(a) * boy / 9))
            if d < 3 and j > 1 and r.rand() < .62:
                dal(P[-1][0], P[-1][1], a + r.choice([-1, 1]) * r.uniform(.4, .95), boy * r.uniform(.38, .6), kal * .6, d + 1)
        k.cizgi(P, kal, kal * .35, oynat((.34, .28, .22), r, .015, .18))

    for i in range(6):
        dal(.5 + (i - 2.5) * .01, .01, np.pi / 2 + (i - 2.5) * .32, .74 * r.uniform(.8, 1.1), .0085, 0)
    return k.bitir()


def b_cicek():
    """Dort bolmeli cayir cicekleri: papatya, gelincik, peygamber cicegi, sari dugun cicegi."""
    r = np.random.RandomState(11)
    k = Kart()
    tur = [((.93, .92, .86), (.88, .68, .16), 13, .036, .30), ((.80, .13, .07), (.12, .08, .08), 5, .034, .95), ((.25, .32, .74), (.20, .16, .42), 11, .029, .34), ((.94, .77, .14), (.80, .58, .10), 5, .026, .85)]
    for q, (tac, orta, yap, R, en) in enumerate(tur):
        ox, oy = (q % 2) * .5, (q // 2) * .5
        for i in range(26):
            c = oynat((.29, .40, .15), r, .02, .2)
            a = np.pi / 2 + r.normal(0, .35)
            k.yaprak(ox + .25 + r.uniform(-.10, .10), oy + .008, a, r.uniform(.10, .24), .075, c, 'sivri', r)
        for i in range(8):
            x0, a = ox + .25 + r.uniform(-.05, .05), np.pi / 2 + r.uniform(-.42, .42)
            boy = r.uniform(.24, .41)
            P = [(x0, oy + .008)]
            for j in range(6):
                a += r.uniform(-.06, .06)
                P.append((P[-1][0] + np.cos(a) * boy / 6, P[-1][1] + np.sin(a) * boy / 6))
            k.cizgi(P, .0032, .0022, (.32, .42, .17))
            x, y = np.clip(P[-1][0], ox + .05, ox + .45), min(P[-1][1], oy + .45)
            eg = r.uniform(.55, .95)
            for j in range(yap):
                b = j / yap * 2 * np.pi + r.uniform(-.1, .1)
                L = R * (eg + (1 - eg) * abs(np.cos(b)))
                k.yaprak(x, y, b, L, en, oynat(tac, r, .01, .10), 'yuvarlak', r)
            k.cizgi([(x - .001, y), (x + .001, y)], .0085, .0085, orta)
    return k.bitir()


def b_ot():
    """Dort bolmeli uzun otlar: saz/kamis, basak, bozkir sorgucu, uzun cayir otu."""
    r = np.random.RandomState(12)
    k = Kart()

    def demet(ox, oy, adet, boy, w, c, egim, bas=None):
        for i in range(adet):
            x0, a = ox + .25 + r.uniform(-.11, .11), np.pi / 2 + r.normal(0, egim)
            b = r.uniform(*boy)
            P = [(x0, oy + .006)]
            for j in range(9):
                a += (a - np.pi / 2) * .10 + r.uniform(-.02, .02)
                P.append((np.clip(P[-1][0] + np.cos(a) * b / 9, ox + .012, ox + .488), min(P[-1][1] + np.sin(a) * b / 9, oy + .488)))
            k.cizgi(P, w, w * .25, oynat(c[r.randint(len(c))], r, .02, .18) * (.72 + .36 * i / adet))
            if bas and r.rand() < bas[1]:
                bas[0](P[-1], a)

    def kamis(p, a):
        k.cizgi([p, (p[0] + np.cos(a) * .001, max(p[1] - .075, 0))], .0078, .0078, oynat((.36, .235, .13), r, .01, .15))

    def basak(p, a):
        for j in range(11):
            for s in (-1, 1):
                q = np.array(p) - np.array([np.cos(a), np.sin(a)]) * j * .0085
                k.yaprak(q[0], q[1], a + s * .42, .021, .40, oynat((.80, .64, .32), r, .02, .14), 'sivri', r)
        k.cizgi([p, (p[0] + np.cos(a) * .035, min(p[1] + np.sin(a) * .035, .995))], .0012, .0006, (.84, .72, .42))

    def sorguc(p, a):
        for j in range(34):
            q = np.array(p) - np.array([np.cos(a), np.sin(a)]) * r.uniform(0, .13)
            b = a + r.normal(0, .30)
            k.cizgi([q, q + np.array([np.cos(b), np.sin(b)]) * r.uniform(.02, .05)], .0016, .0006, oynat((.86, .79, .62), r, .015, .12))

    demet(0, 0, 46, (.26, .46), .0050, [(.33, .41, .17), (.40, .46, .20), (.47, .46, .24)], .16, (kamis, .22))
    demet(.5, 0, 60, (.32, .43), .0032, [(.74, .60, .31), (.68, .54, .27), (.79, .67, .37)], .13, (basak, .62))
    demet(0, .5, 70, (.20, .42), .0030, [(.72, .64, .40), (.65, .57, .34), (.57, .52, .29)], .24, (sorguc, .40))
    demet(.5, .5, 64, (.20, .44), .0042, [(.34, .44, .16), (.41, .50, .20), (.30, .39, .14), (.55, .53, .27)], .24)
    return k.bitir()


def kabuk(tohum, c0, c1, fx, fy, derin, ek=None):
    from doku_cevre_lib import izgara
    u, v = izgara(B)
    g = gurultu(4, 6, tohum, B)
    w = u + .05 * gurultu(3, 5, tohum + 1, B)
    a, b, k = worley(w, v + .02 * gurultu(6, 4, tohum + 2, B), fx, tohum, fy=fy)
    lif, ince = gurultu(36, 4, tohum + 3, B, fy=7), gurultu(80, 3, tohum + 4, B)
    m = yumusak(.02, .45, b - a)
    h = np.clip(m * .62 + lif * .28 + (k - .5) * .16 + .18, 0, 1)
    t = np.clip(m * .75 + lif * .4 + g * .35 + ince * .2, 0, 1)
    c = renk(*c0) + (renk(*c1) - renk(*c0)) * t[..., None]
    if ek:
        c, h = ek(c, h, u, v, g)
    return np.dstack([np.clip(c, 0, 1), np.clip(h * derin + (1 - derin) * .5, .02, 1)])


def yosunlu(c, h, u, v, g):
    y = yumusak(.05, .5, gurultu(4, 6, 77, B)) * .55
    return c + (renk(.30, .345, .16) - c) * y[..., None], h


def b_kabuk():
    return kabuk(13, (.14, .105, .08), (.42, .345, .27), 11, 4, 1., yosunlu)


def b_kabukcam():
    def ek(c, h, u, v, g):
        s = yumusak(-.2, .5, g + .6 * gurultu(9, 4, 5, B))
        return c * (1 + s[..., None] * np.array([.12, .0, -.07])), h
    return kabuk(14, (.19, .125, .09), (.50, .365, .27), 7, 4, 1., ek)


def b_kabukhus():
    def ek(c, h, u, v, g):
        r = np.random.RandomState(5)
        t = np.clip(.86 + g * .16 + .08 * gurultu(60, 3, 6, B, fy=8), 0, 1)
        c = t[..., None] * renk(.90, .875, .83)
        for i in range(120):
            x, y, en, k = r.rand(), r.rand(), r.uniform(.02, .16), r.uniform(.002, .010)
            dx, dy = np.abs((u - x + .5) % 1 - .5), np.abs((v - y + .5) % 1 - .5)
            m = np.clip(1.4 - np.sqrt((dx / en) ** 2 + (dy / k) ** 2) + .5 * gurultu(40, 3, 9, B), 0, 1)
            c = c + (renk(.13, .115, .10) - c) * m[..., None]
        return c, .5 + .2 * g
    return kabuk(15, (.5, .5, .5), (.6, .6, .6), 6, 6, .7, ek)


def b_tas():
    """Kucuk cakil ve dal modelleri icin duz tas yuzeyi."""
    g, i = gurultu(5, 7, 16, B), gurultu(60, 4, 17, B)
    h0, k0, n0 = yuz_kir(6, 18, 1., B)
    t = np.clip(.5 + g * .5 + i * .25 + (n0 - .5) * .3, 0, 1)
    c = renk(.34, .33, .315) + (renk(.57, .55, .51) - renk(.34, .33, .315)) * t[..., None]
    return np.dstack([c, np.clip(.5 + g * .3 + h0 * .2, .02, 1)])


HEPSI = ['kabuk', 'kabukcam', 'kabukhus', 'tas', 'mese', 'kayin', 'hus', 'guz', 'cali', 'kizil', 'ladin', 'cam', 'egrelti', 'kurudal', 'cicek', 'ot']


def calistir(ad):
    A = globals()['b_' + ad]()
    png_yaz(f'{CIKTI}/b_{ad}.png', A)
    k = A.reshape(512, 2, 512, 2, 4).mean((1, 3))
    zemin = np.array([.55, .62, .70]) if ad[:3] not in ('kab', 'tas') else k[..., :3]
    m = k[..., 3:] if ad[:3] not in ('kab', 'tas') else 1
    png_yaz(f'{CIKTI}/onizleme/b_{ad}.png', k[..., :3] * m + zemin * (1 - m))
    return ad


if __name__ == '__main__':
    with ProcessPoolExecutor(5) as ex:
        for ad in ex.map(calistir, sys.argv[1:] or HEPSI):
            print('DOKU', ad, flush=True)
