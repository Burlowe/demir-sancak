"""Renkli kucuk resimler: ticaret mallari, altin, erzak ve yilbasi suslemeleri."""
import math

from arayuz_cizim import *

KONTUR = '#1a100a'


class Resim:
    """Katman katman boyanan resim: her sekil konturlu ve soldan isikli."""

    def __init__(self, n=256, h=None):
        self.n, self.hh = n, h or n
        self.t = Tuval(n, self.hh)
        self.g = gurultu(n, self.hh, 7, 4, 5)

    def maske(self, f):
        m = Maske(self.n, self.hh)
        if callable(f):
            f(m)
        else:
            m.sekil(f)
        return m.al()

    def koy(self, f, c0, c1, kontur=2.6, doku=.16, isik=1.0, yon=(.55, .85)):
        """c0 golge, c1 isik rengi. Kenar egiminden yumusak hacim verir. Yalniz seklin kutusunda calisir."""
        z = self.n / 256
        if isinstance(f, str):
            f = yol(f)
        if callable(f):
            x0, y0, x1, y1 = 0, 0, self.n, self.hh
            k = self.maske(f)
        else:
            k0, pay = self.n / 100, int(16 * z) + 3
            xs, ys = [p[0] * k0 for l in f for p in l], [p[1] * k0 for l in f for p in l]
            x0, y0 = max(0, int(min(xs)) - pay), max(0, int(min(ys)) - pay)
            x1, y1 = min(self.n, int(max(xs)) + pay), min(self.hh, int(max(ys)) + pay)
            if x1 <= x0 or y1 <= y0:
                return self
            m = Maske(x1 - x0, y1 - y0, olcek=(x1 - x0) / k0)
            for l in f:
                m.sekil([(p[0] - x0 / k0, p[1] - y0 / k0) for p in l])
            k = m.al()
        d = (slice(y0, y1), slice(x0, x1))
        t = Tuval(x1 - x0, y1 - y0)
        t.c, t.a = self.t.c[d], self.t.a[d]
        if kontur:
            t.kat(KONTUR, np.clip(bulanik(k, kontur * z * .62) * 3.4, 0, 1))
        s = bulanik(k, z * 7)
        gy, gx = np.gradient(s)
        v = np.clip(.52 - (gx * yon[0] + gy * yon[1]) * 26 * isik * z + self.g[d] * doku, 0, 1)
        c0, c1 = renk(c0), renk(c1)
        t.kat(c0 + (c1 - c0) * v[..., None], k)
        self.t.c[d], self.t.a[d] = t.c, t.a
        return self

    def cizgi(self, l, kal, c, a=1.0):
        m = Maske(self.n, self.hh)
        for p in (l if isinstance(l[0], list) else [l]):
            m.cizgi(p, kal)
        self.t.kat(c, m.al() * a)
        return self

    def dus(self, x, y, rx, ry, a=.5):
        """Yere dusen golge."""
        m = Maske(self.n, self.hh).daire(x, y, rx, ry)
        self.t.kat('#000000', bulanik(m.al(), self.n / 256 * 5) * a)
        return self

    def kaydet(self, y):
        self.t.kaydet(y)


def bugday(r):
    r.dus(50, 90, 34, 6)
    for a in (-30, -15, 0, 15, 30):
        r.cizgi(dondur([(50, 92), (50, 34)], a, 50, 78), 3.4, '#8a6420')
        for i in range(6):
            y = 40 - i * 6.2
            for k in (-1, 1):
                p = dondur(yol('M0 3 C%s -1 %s -8 %s -11 C%s -7 %s -2 0 3 Z' % (k * 7, k * 8, k * 4, 0, 0))[0], 0, 0, 0)
                r.koy([dondur([(50 + u, y + v) for u, v in p], a, 50, 78)], '#a5741c', '#f6d377', 1.5, .1)
    r.koy('M34 64 C44 60 56 60 66 64 L65 73 C56 70 44 70 35 73 Z', '#6e2a1c', '#c2593b', 2)


def tuz(r):
    r.dus(50, 91, 40, 6)
    r.koy('M18 88 C10 66 18 44 32 34 H68 C82 44 90 66 82 88 C64 94 36 94 18 88 Z', '#8d7550', '#dcc79c')
    r.koy('M30 36 C26 26 34 18 50 18 C66 18 74 26 70 36 C58 42 42 42 30 36 Z', '#b9b7b2', '#ffffff', 2, .3)
    r.koy('M28 34 C40 42 60 42 72 34 L74 40 C60 49 40 49 26 40 Z', '#7a603c', '#c4aa78', 2)
    r.cizgi([[(36, 52), (33, 78)], [(64, 52), (67, 78)], [(50, 55), (50, 82)]], 1.4, '#6b5535', .5)
    for x, y in ((42, 24), (54, 21), (60, 28), (48, 30)):
        r.koy([yildiz(x, y, 4, 2.6, 4)], '#cfd4dc', '#ffffff', .8, 0)


def balik(r):
    r.dus(50, 86, 40, 6)
    for dy, c0, c1 in ((-20, '#5f6b70', '#b9c6c8'), (0, '#6d6250', '#cdbf9c'), (20, '#566268', '#adbcc0')):
        y = 50 + dy
        r.koy('M6 %s C18 %s 48 %s 70 %s L92 %s C88 %s 88 %s 92 %s L70 %s C48 %s 18 %s 6 %s Z' % (y, y - 15, y - 15, y - 4, y - 14, y - 4, y + 4, y + 14, y + 4, y + 15, y + 15, y), c0, c1, 2.4)
        r.cizgi(egri('M24 %s C28 %s 28 %s 24 %s' % (y - 9, y - 4, y + 4, y + 9)), 1.8, '#2c2a26', .7)
        r.cizgi([(30, y), (70, y)], 1.3, '#2c2a26', .5)
        r.koy([cember(15, y - 2.5, 2.2)], '#15110d', '#15110d', .5, 0)
    r.cizgi([(80, 8), (80, 94)], 3.4, '#7a5a30')


def odun(r):
    r.dus(50, 90, 44, 6)
    for x, y in ((22, 74), (50, 74), (78, 74), (36, 50), (64, 50), (50, 26)):
        r.koy([cember(x, y, 14.6)], '#4a3019', '#8d6236', 2.6)
        r.koy([cember(x, y, 11.6)], '#b98a50', '#efcf96', 1)
        for q in (8.6, 5.6, 2.6):
            c = cember(x + .6, y + .5, q, q * .94)
            r.cizgi(c + [c[0]], 1.1, '#8a5f31', .8)
        r.cizgi([(x, y), (x + 9, y - 4)], 1.1, '#6f4a24', .8)


def demir(r):
    r.dus(50, 88, 42, 7)
    for x, y in ((28, 70), (68, 70), (48, 46)):
        r.koy([[(x - 22, y + 14), (x - 14, y - 6), (x + 16, y - 6), (x + 24, y + 14)]], '#2f343b', '#7f8a97', 2.6)
        r.koy([[(x - 14, y - 6), (x - 8, y - 14), (x + 20, y - 14), (x + 16, y - 6)]], '#76828f', '#d5dde4', 1.2)
        r.koy([[(x + 16, y - 6), (x + 20, y - 14), (x + 28, y + 5), (x + 24, y + 14)]], '#20242a', '#59626d', 1.2)
        r.cizgi([(x - 9, y + 4), (x + 12, y + 4)], 1.6, '#1d2126', .6)


def kurk(r):
    r.dus(50, 92, 32, 5)
    p = []
    ana = yol('''M50 5 C56 5 60 11 60 17 C68 18 76 14 84 13 C88 18 84 26 76 30 C74 42 75 54 79 64 C88 66 94 74 92 82 C84 85 76 80 70 76 C64 82 58 86 55 95 C52 98 48 98 45 95
      C42 86 36 82 30 76 C24 80 16 85 8 82 C6 74 12 66 21 64 C25 54 26 42 24 30 C16 26 12 18 16 13 C24 14 32 18 40 17 C40 11 44 5 50 5 Z''')[0]
    rs = np.random.RandomState(4)
    for i, (x, y) in enumerate(ana):
        k = 1.7 if i % 2 else -1.2
        a = math.atan2(y - 50, x - 50)
        p.append((x + math.cos(a) * k, y + math.sin(a) * k))
    r.koy([p], '#3b2416', '#9b6a3f', 2.4, .5)
    l = []
    for _ in range(300):
        x, y = 50 + rs.randn() * 15, 48 + rs.randn() * 20
        a = math.atan2(y - 40, (x - 50) * 1.4) + rs.randn() * .3
        l.append([(x, y), (x + math.cos(a) * 4, y + math.sin(a) * 4)])
    k = r.maske([p])
    m = Maske(r.n)
    for q in l[::2]:
        m.cizgi(q, .9)
    r.t.kat('#c99a63', m.al() * k * .55)
    m = Maske(r.n)
    for q in l[1::2]:
        m.cizgi(q, .9)
    r.t.kat('#26150b', m.al() * k * .55)


def deri(r):
    r.dus(50, 88, 42, 6)
    for y, c0, c1 in ((70, '#5a2f16', '#b06a36'), (48, '#6b3a1c', '#c88346'), (27, '#4c2813', '#9c5b2e')):
        r.koy('M14 %s H82 V%s H14 Z' % (y - 11, y + 11), c0, c1, 2.4)
        r.koy([cember(83, y, 7.5, 11)], '#8a5228', '#e0a468', 2)
        for q in (.68, .36):
            c = cember(83, y, 7.5 * q, 11 * q)
            r.cizgi(c + [c[0]], 1.2, '#4a2811', .9)
        r.koy([cember(14, y, 5, 11)], c0, c1, 0)
    for x in (34, 60):
        r.cizgi([(x, 16), (x, 82)], 3.6, '#2a170c').cizgi([(x - .6, 16), (x - .6, 82)], 1.2, '#8b6a3d')


def yun(r):
    r.dus(50, 88, 34, 6)
    for x, y, q in ((34, 62, 24), (66, 64, 22), (50, 38, 24)):
        r.koy([cember(x, y, q)], '#a99d86', '#fbf5e6', 2.6)
        for i in range(-3, 4):
            a = i * 6.2
            c = [(x + a + (q - 3) * .42 * math.sin(t), y + (q - 3) * math.sqrt(max(0, 1 - (a / q) ** 2)) * math.cos(t)) for t in np.linspace(.12, math.pi - .12, 20)]
            r.cizgi(dondur(c, 32 + (x * 3) % 50, x, y), 1.4, '#8b7d63', .75)
    r.cizgi(egri('M72 82 C82 90 90 84 96 92'), 2.4, '#e9dfc8')


def kumas(r):
    r.dus(50, 90, 40, 6)
    r.koy('M12 28 C30 20 58 20 84 26 V70 C58 64 30 64 12 72 Z', '#4a123c', '#b0438c', 2.6)
    r.koy('M12 28 C10 36 10 64 12 72 C18 70 22 69 24 68 V25 C20 26 16 27 12 28 Z', '#350c2b', '#7d2a63', 1.2)
    r.koy('M84 26 C92 34 92 58 84 70 C80 60 80 38 84 26 Z', '#6b1c55', '#d873b4', 1.4)
    r.koy('M44 21 L68 22 V66 L72 92 C62 86 50 88 40 92 L44 65 Z', '#5d164a', '#cc5aa6', 2.2)
    for y in (31, 60):
        r.cizgi(egri('M24 %s C44 %s 64 %s 82 %s' % (y, y - 5, y - 4, y + 1)), 2.2, '#e8c06a')
    for x, y in ((34, 44), (56, 42), (76, 45), (56, 74)):
        r.koy([yildiz(x, y, 6, 2.6, 4)], '#c8953a', '#ffe7a8', .8, 0)
    r.cizgi([(43, 88), (71, 88)], 2.2, '#e8c06a')


def yukati(r):
    from arayuz_arma import at
    r.dus(50, 93, 34, 5)
    r.koy(at, '#4a2a16', '#b27a48', 2.6)
    r.koy('M22 47 C30 52 38 60 40 67 L36 68 C33 61 27 54 19 51 Z', '#3b1c10', '#8b4a2a', 1.4)
    r.koy('M35 27 C44 33 54 46 54 62 L50 63 C49 48 41 36 32 31 Z', '#3b1c10', '#8b4a2a', 1.4)
    r.koy([cember(37.5, 66, 3.4)], '#8a6420', '#f2cf7c', 1)
    r.koy('M52 74 C64 70 80 72 90 78 L82 96 H44 C44 86 47 79 52 74 Z', '#5d2018', '#b64a36', 2)
    r.cizgi(egri('M50 80 C62 76 76 77 87 83'), 1.8, '#e8c06a')


def ekmek(r):
    r.dus(50, 86, 42, 7)
    r.koy('M22 70 C16 40 30 20 46 24 C60 26 60 52 56 74 Z', '#7a5a2e', '#d8b87e', 2.4)
    r.koy('M34 24 C36 14 48 12 52 20 L48 28 H38 Z', '#7a5a2e', '#d8b87e', 2)
    r.koy('M32 78 C28 60 44 46 66 46 C86 46 98 58 94 74 C92 84 36 86 32 78 Z', '#8a4f1c', '#eab266', 2.6)
    for x in (48, 62, 76):
        r.koy('M%s 54 C%s 56 %s 62 %s 70 C%s 66 %s 58 %s 54 Z' % (x, x + 7, x + 9, x + 8, x + 2, x - 2, x), '#d49a50', '#fbe0a6', 1)
    r.koy([cember(20, 76, 11)], '#7d1c14', '#e06046', 2.4)
    r.cizgi(egri('M20 66 C20 61 23 59 26 58'), 2.4, '#4b3317')


def altin(r):
    r.dus(50, 86, 38, 7)
    from arayuz_arma import kule
    for x, y in ((62, 66), (40, 60)):
        r.koy([cember(x, y + 5, 30, 27)], '#6b4412', '#b97f2a', 2.4)
        r.koy([cember(x, y, 30, 27)], '#a56f1f', '#ffe08a', 1.4)
        c = cember(x, y, 24, 21.4)
        r.cizgi(c + [c[0]], 1.8, '#7a4e14', .85)
    m = Maske(r.n)
    p = Maske(r.n)
    kule(p)
    b = int(p.im.width * .36)
    m.im.paste(255, (int(22 * m.k), int(42 * m.k)), p.im.resize((b, int(b * .98)), Image.LANCZOS))
    k = m.al()
    r.t.kat('#fff0b8', np.roll(np.roll(k, 2, 0), 2, 1) * .7)
    r.t.kat('#7a4e14', k)


MALLAR = {'bugday': bugday, 'tuz': tuz, 'balik': balik, 'odun': odun, 'demir': demir, 'kurk': kurk, 'deri': deri, 'yun': yun, 'kumas': kumas, 'at': yukati, 'erzak': ekmek}


# ---------------------------------------------------------------- yilbasi
def _igne(m, l, boy, sik, toh, kal=.55):
    """Dal boyunca cam igneleri."""
    rs = np.random.RandomState(toh)
    n = len(l) - 1
    for i in range(sik):
        t = i / sik * n
        k = min(int(t), n - 1)
        x, y = l[k][0] + (l[k + 1][0] - l[k][0]) * (t - k), l[k][1] + (l[k + 1][1] - l[k][1]) * (t - k)
        a = math.atan2(l[k + 1][1] - l[k][1], l[k + 1][0] - l[k][0])
        b = boy * (1 - .45 * (i / sik) ** 2) * (.75 + rs.rand() * .4)
        yan = 1 if i % 2 else -1
        a2 = a + yan * (.62 + rs.rand() * .42)
        m.cizgi([(x, y), (x + math.cos(a2) * b, y + math.sin(a2) * b)], kal)


def cam_dali(r, dallar, boy, toh=1, n_sik=90):
    """Uc kat igne: koyu, orta, acik + uclarda kar."""
    for j, (c, kay, kal, a) in enumerate((('#0d2015', .5, .95, 1), ('#1f4a2c', 0, .62, 1), ('#4f8450', -.35, .42, .9))):
        m = Maske(r.n, r.hh)
        for i, l in enumerate(dallar):
            _igne(m, [(x + kay * .4, y + kay) for x, y in l], boy, n_sik, toh + i * 13 + j * 101, kal)
        r.t.kat(c, m.al() * a)
    for l in dallar:
        r.cizgi(l, 1.1, '#3a2415')
    m = Maske(r.n, r.hh)
    for i, l in enumerate(dallar):
        _igne(m, [(x - .2, y - .8) for x, y in l], boy * .92, n_sik // 3, toh + i * 13 + 777, .5)
    r.t.kat('#eef4f8', m.al() * .75)


def kozalak(r, x, y, k, aci=0):
    p = []
    for sat in range(6):
        for i in range(4 - abs(sat - 2) // 2):
            g = 4 - abs(sat - 2) // 2
            u = (i - (g - 1) / 2) * 3.1
            p.append((u, sat * 2.7 - 7))
    r.koy([dondur([(x + a * k, y + b * k) for a, b in cember(0, 0, 6.4, 9.4)], aci, x, y)], '#24130a', '#5b3a20', 1.2)
    for u, v in p:
        q = [(x + (u + a) * k, y + (v + b) * k) for a, b in [(-2, -1), (0, -2.2), (2, -1), (1.4, 1.4), (0, 2), (-1.4, 1.4)]]
        r.koy([dondur(q, aci, x, y)], '#4a2c17', '#a8784a', .7, .1)


def bogurtlen(r, x, y, k):
    r.koy([cember(x, y, 2.5 * k)], '#5a0c0a', '#dd3a2c', .9, 0)
    r.koy([cember(x - .8 * k, y - .9 * k, .6 * k)], '#ffd9cf', '#ffffff', 0, 0)


def kurdele(r, x, y, k):
    """Kirmizi fiyonk; altin kenar."""
    def o(d):
        return [[(x + (a - 50) * k, y + (b - 50) * k) for a, b in p] for p in yol(d)]
    c0, c1 = '#560d0b', '#c23327'
    r.koy(o('M48 52 C40 62 34 78 30 96 L40 90 L46 98 C48 82 50 68 53 56 Z'), c0, c1, 1.6)
    r.koy(o('M52 52 C60 62 66 78 70 96 L60 90 L54 98 C52 82 50 68 47 56 Z'), '#450a08', '#ad2c22', 1.6)
    for ay in (0, 1):
        q = o('M50 50 C40 34 24 26 10 30 C4 38 4 58 10 66 C24 72 40 64 50 50 Z')
        i = o('M44 50 C36 42 26 38 16 41 C14 46 14 52 16 57 C26 60 36 57 44 50 Z')
        if ay:
            q, i = [[(2 * x - a, b) for a, b in p] for p in q], [[(2 * x - a, b) for a, b in p] for p in i]
        r.koy(q, c0, '#d5402f', 1.8)
        r.koy(i, '#3a0705', '#7d1a13', .6)
    r.koy(o('M43 42 C46 40 54 40 57 42 C59 46 59 54 57 58 C54 60 46 60 43 58 C41 54 41 46 43 42 Z'), '#7a130e', '#e8543f', 1.6)


def can(r, x, y, k):
    def o(d):
        return [[(x + (a - 50) * k, y + (b - 50) * k) for a, b in p] for p in yol(d)]
    r.koy(o('M44 14 C44 6 56 6 56 14 L54 20 H46 Z'), '#6b4412', '#f2cd72', 1.4)
    r.koy([[(x + (a - 50) * k, y + (b - 50) * k) for a, b in cember(50, 84, 8)]], '#4a2f0d', '#c4912f', 1.4)
    r.koy(o('M50 16 C66 18 72 34 73 52 C74 64 79 70 85 75 V80 H15 V75 C21 70 26 64 27 52 C28 34 34 18 50 16 Z'), '#7a4e14', '#ffe08a', 1.8, .08)
    r.koy(o('M24 66 C40 71 60 71 76 66 L78 70 C60 76 40 76 22 70 Z'), '#8a5a18', '#ffeaa6', .6)
    r.cizgi([(x - 16 * k, y - 18 * k), (x - 19 * k, y + 6 * k)], 3 * k, '#fff6d6', .5)


def mum(r, x, y, k):
    r.koy([[(x + a * k, y + b * k) for a, b in yol('M-4 0 H4 V22 H-4 Z')[0]]], '#a58f62', '#f4e8c4', 1.3, .05)
    r.koy([[(x + a * k, y + b * k) for a, b in yol('M-7 21 H7 L5 26 H-5 Z')[0]]], '#6b4412', '#e0b250', 1.3)
    m = Maske(r.n, r.hh).daire(x, y - 8 * k, 11 * k)
    r.t.kat('#ffb44a', bulanik(m.al(), r.n / 256 * 5 * k) * .55)
    r.koy([[(x + a * k, y + b * k) for a, b in yol('M0 -17 C4 -10 5 -6 4 -3 C3 0 -3 0 -4 -3 C-5 -6 -3 -10 0 -17 Z')[0]]], '#ff8a1e', '#fff3b0', 0, 0)


def yb_dal():
    """Sol ust kose dali: koseden saga ve asagi iner. 512 px."""
    r = Resim(640)
    saga = [egri('M6 10 C30 5 62 8 96 20'), egri('M16 9 C34 16 54 26 72 38'), egri('M44 8 C58 6 72 6 86 5')]
    asag = [egri('M10 6 C5 30 8 60 18 94'), egri('M9 18 C16 34 26 50 38 64'), egri('M8 44 C6 58 5 70 5 84')]
    cam_dali(r, saga + asag, 8.5, 3, 110)
    kozalak(r, 40, 14, .85, 64)
    kozalak(r, 14, 42, .85, 18)
    for x, y in ((28, 22), (32, 19), (31, 25), (54, 19), (58, 17), (17, 60), (20, 64)):
        bogurtlen(r, x, y, .9)
    kurdele(r, 19, 19, .32)
    return r


def yb_celenk():
    r = Resim(512)
    R = 34
    for i in range(3):
        l = [(50 + (R - 2 + i * 2.5) * math.cos(t), 50 + (R - 2 + i * 2.5) * math.sin(t)) for t in np.linspace(i * 2.1, i * 2.1 + 6.28, 60)]
        cam_dali(r, [l], 10.5, 5 + i * 31, 300)
    for a in range(0, 360, 40):
        x, y = 50 + R * math.cos(math.radians(a + 10)), 50 + R * math.sin(math.radians(a + 10))
        if abs(a - 80) > 45:
            for q in ((0, 0), (4, 2), (1, 4.6)):
                bogurtlen(r, x + q[0] - 2, y + q[1] - 2, 1)
    for a in (205, 335, 270):
        kozalak(r, 50 + R * math.cos(math.radians(a)), 50 + R * math.sin(math.radians(a)), .8, a)
    kurdele(r, 50, 80, .42)
    return r


def yb_kurdele():
    r = Resim(384)
    kurdele(r, 50, 50, .92)
    return r


def yb_can():
    r = Resim(320)
    cam_dali(r, [egri('M50 16 C34 14 20 20 8 30'), egri('M50 16 C66 14 80 20 92 30')], 9, 4, 60)
    can(r, 36, 54, .56)
    can(r, 65, 57, .56)
    kurdele(r, 50, 22, .36)
    return r


def yb_mum():
    r = Resim(256)
    cam_dali(r, [egri('M50 82 C34 78 20 80 6 88'), egri('M50 82 C66 78 80 80 94 88')], 12, 7, 60)
    mum(r, 50, 44, 1.6)
    bogurtlen(r, 38, 84, 1.7)
    bogurtlen(r, 62, 85, 1.7)
    bogurtlen(r, 50, 88, 1.7)
    return r


def yb_kar(n=64):
    X, Y = np.meshgrid(np.arange(n) + .5 - n / 2, np.arange(n) + .5 - n / 2)
    return np.clip(1 - np.hypot(X, Y) / (n / 2 - 1), 0, 1) ** 1.5


def uret(D):
    for ad, f in MALLAR.items():
        r = Resim()
        f(r)
        r.kaydet(D + 'mal_%s.png' % ad)
    r = Resim()
    altin(r)
    r.kaydet(D + 'altin.png')
    for f in (yb_dal, yb_celenk, yb_kurdele, yb_can, yb_mum):
        f().kaydet(D + f.__name__ + '.png')
    beyaz(yb_kar(), D + 'yb_kar.png')


if __name__ == '__main__':
    import sys
    D = sys.argv[1]
    uret(D)
    ads = ['mal_' + a for a in MALLAR] + ['altin']
    im = Image.new('RGBA', (6 * 270, 2 * 270 + 660), (58, 46, 36, 255))
    for i, a in enumerate(ads):
        im.alpha_composite(Image.open(D + a + '.png'), (i % 6 * 270 + 7, i // 6 * 270 + 7))
    for i, (a, b) in enumerate((('yb_dal', 640), ('yb_celenk', 420), ('yb_can', 300), ('yb_kurdele', 220))):
        im.alpha_composite(Image.open(D + a + '.png').resize((b, b), Image.LANCZOS), ([0, 640, 1060, 1360][i], 545))
    im.alpha_composite(Image.open(D + 'yb_mum.png'), (1200, 860))
    im.convert('RGB').save(sys.argv[2])
