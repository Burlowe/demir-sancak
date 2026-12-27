"""Eski usul murekkep-parsomen dunya haritasi (oyunun kendi cografyasindan)."""
import sys

from arayuz_cizim import *
from arayuz_govde import parsomen

W, H, K = 1000, 760, 3.072   # dunya birimi -> piksel (3072 x 2335)


def oku(T):
    v = np.fromfile(T + '/harita.bin', np.float32).reshape(H, W, 5)[::-1]
    s = {'nehir': [], 'yol': [], 'yer': [], 'kamp': []}
    for l in open(T + '/harita.txt', encoding='utf-8'):
        p = l.strip().split(' ')
        if p[0] in ('nehir', 'yol'):
            s[p[0]].append([(float(a), H - float(b)) for a, b in (q.split(',') for q in p[1:])])
        elif p[0] == 'yer':
            s['yer'].append((int(p[1]), int(p[2]), float(p[3]), H - float(p[4]), ' '.join(p[5:])))
        else:
            s['kamp'].append((float(p[1]), H - float(p[2]), ' '.join(p[3:])))
    return v, s


def buyut(a, w, h):
    return np.asarray(Image.fromarray(a.astype(np.float32), 'F').resize((w, h), Image.BICUBIC), np.float32)


class Murekkep:
    """2 kat ust ornekli cizim katmani."""

    def __init__(self, w, h):
        self.im = Image.new('L', (w * 2, h * 2), 0)
        self.d = ImageDraw.Draw(self.im)
        self.wh = (w, h)

    def cizgi(self, l, kal, v=255):
        self.d.line([(x * K * 2, y * K * 2) for x, y in l], fill=v, width=max(1, int(round(kal * 2))), joint='curve')

    def dolu(self, l, v=255):
        self.d.polygon([(x * K * 2, y * K * 2) for x, y in l], fill=v)

    def daire(self, x, y, r, v=255):
        self.d.ellipse([(x - r) * K * 2, (y - r) * K * 2, (x + r) * K * 2, (y + r) * K * 2], fill=v)

    def al(self):
        return np.asarray(self.im.resize(self.wh, Image.LANCZOS), np.float32) / 255


def daglar(m, sil, v, rs):
    """Sirtlara dizilen elle cizilmis tepe isaretleri (arkadan one)."""
    h = v[..., 0]
    say = np.zeros((H, W), bool)
    noktalar = []
    for _ in range(26000):
        x, y = rs.randint(14, W - 14), rs.randint(16, H - 6)
        if h[y, x] < 11 or v[y, x, 1] < 6:
            continue
        r = 15 if h[y, x] > 30 else 12 if h[y, x] > 20 else 10
        if say[max(0, y - r // 2 - 1):y + r // 2 + 2, max(0, x - r):x + r].any():
            continue
        say[y, x] = True
        noktalar.append((y, x, h[y, x]))
    for y, x, yk in sorted(noktalar):
        b = 7 + min(yk, 50) * .30
        g = b * (.80 + rs.rand() * .22)
        tepe = (x + rs.randn() * .8, y - b)
        sol = [(x - g, y + 1), (x - g * .62, y - b * .34), (x - g * .40, y - b * .52), (x - g * .16, y - b * .86), tepe]
        sag = [tepe, (x + g * .20, y - b * .70), (x + g * .34, y - b * .60), (x + g * .66, y - b * .24), (x + g, y + 1)]
        sil.dolu(sol + sag[1:])
        m.dolu(sol + sag[1:], 0)
        m.cizgi(sol, 2.3)
        m.cizgi(sag, 2.9)
        for i in range(4):
            t = .18 + i * .2
            ax = tepe[0] + (x + g - tepe[0]) * t
            ay = tepe[1] + (y + 1 - tepe[1]) * t
            m.cizgi([(ax - .4, ay + .6), (ax - g * .18, ay + b * .26 + .6)], 1.5)


def agac(m, sil, x, y, cam, rs):
    if cam:
        for i in range(3):
            yy, g = y - 1.4 - i * 1.5, 2.2 - i * .55
            p = [(x - g, yy), (x, yy - 2.4), (x + g, yy)]
            sil.dolu(p)
            m.dolu(p, 0)
            m.cizgi(p + [p[0]], 1.3)
        m.cizgi([(x, y - 1.4), (x, y)], 1.6)
    else:
        sil.daire(x, y - 3, 2.3)
        m.daire(x, y - 3, 2.3)
        m.daire(x, y - 3, 1.86, 0)
        m.cizgi([(x + .5, y - 1.8), (x + 1.4, y - 3)], 1.2)
        m.cizgi([(x, y - .8), (x, y + .5)], 1.6)


def simge(ad, boy):
    im = Image.open(D + ad + '.png').convert('RGBA').split()[3]
    return im.resize((boy, boy), Image.LANCZOS)


def ciz(T):
    v, s = oku(T)
    w, h = int(W * K), int(H * K)
    kara = buyut(v[..., 1], w, h)
    kuzey, bozkir, yuk = buyut(v[..., 2], w, h), buyut(v[..., 3], w, h), buyut(v[..., 0], w, h)
    p = np.tile(parsomen(1024), (3, 3, 1))[:h, :w]
    leke = gurultu(w, h, 3, 4, 9)
    # renk yikamalari
    deniz = A(kara * K)
    c = p * 1.0
    c = c * (1 - (1 - deniz) * (1 - kuzey) * (1 - bozkir) * .16)[..., None] + renk('#7f8f4e') * ((1 - deniz) * (1 - kuzey) * (1 - bozkir) * .16)[..., None]
    b = (1 - deniz) * bozkir * .22
    c = c * (1 - b)[..., None] + renk('#c08a3c') * b[..., None]
    b = (1 - deniz) * kuzey * .42
    c = c * (1 - b)[..., None] + renk('#eef0ea') * b[..., None]
    b = deniz * (.40 + .16 * np.clip(-kara / 60, 0, 1))
    c = c * (1 - b)[..., None] + renk('#5f8288') * b[..., None]
    gy, gx = np.gradient(yuk)
    egim = np.clip((gx * .7 + gy) * .55, -1, 1) * (1 - deniz)
    c = c * (1 - np.clip(egim, 0, 1) * .16)[..., None]
    # kiyi: kalin cizgi + ice dogru aciklasan dalga cizgileri
    kn = kara * K
    m0 = np.clip(hat(kn, 4.4), 0, 1)
    for i, u in enumerate((-5, -11, -18.5, -28)):
        m0 = np.maximum(m0, hat(kn + -u * 1.9, 1.7) * (.72 - i * .16))
    sil, mm = Murekkep(w, h), Murekkep(w, h)
    # nehirler
    ns, nd = Murekkep(w, h), Murekkep(w, h)
    for r in s['nehir']:
        n = len(r)
        for i in range(n - 1):
            g = 4 + 9 * (i / n)
            nd.cizgi(r[i:i + 2], g + 3.4)
            ns.cizgi(r[i:i + 2], g)
            for M_, gg in ((nd, g + 3.4), (ns, g)):
                x, y = r[i]
                q = gg / 2 / K
                M_.daire(x, y, q)
    nk, ni = nd.al() * (1 - deniz), ns.al() * (1 - deniz)
    # yollar: kesik cizgi
    yl = Murekkep(w, h)
    for r in s['yol']:
        a = np.array(r)
        ad = np.r_[0, np.cumsum(np.hypot(*np.diff(a, axis=0).T))]
        t = np.arange(0, ad[-1], 1.0)
        q = np.c_[np.interp(t, ad, a[:, 0]), np.interp(t, ad, a[:, 1])]
        for i in range(0, len(q) - 4, 8):
            yl.cizgi([tuple(x) for x in q[i:i + 5]], 3.0)
    yolm = yl.al() * (1 - deniz)
    # agac ve daglar
    rs = np.random.RandomState(5)
    or_ = v[..., 4]
    say = np.zeros((H, W), bool)
    ag = []
    yasak = np.zeros((H, W), bool)
    for t, _, x, y, _ in s['yer']:
        r = 30 if t == 0 else 22
        yasak[int(max(0, y - r)):int(y + r), int(max(0, x - r * 1.3)):int(x + r * 1.3)] = True
    for _ in range(60000):
        x, y = rs.randint(6, W - 6), rs.randint(8, H - 6)
        if or_[y, x] < .5 or v[y, x, 1] < 6 or v[y, x, 0] > 14 or yasak[y, x] or nk[int(y * K), int(x * K)] > .1:
            continue
        if say[max(0, y - 3):y + 4, max(0, x - 4):x + 5].any():
            continue
        say[y, x] = True
        ag.append((y, x))
    for y, x in sorted(ag):
        agac(mm, sil, x, y, v[y, x, 2] > .4 or rs.rand() < .3, rs)
    daglar(mm, sil, v, rs)
    # deniz susu: dalgacik ve gemi
    for _ in range(90):
        x, y = rs.randint(10, W - 10), rs.randint(10, H - 10)
        if v[y, x, 1] < -22:
            for k in range(2):
                mm.cizgi([(x - 4 + k * 3 + t * .5, y + k * 1.6 - .8 * math.sin(t * .8)) for t in range(9)], 1.3, 150)
    murek = renk('#38220f')
    sl = sil.al()
    c = c * (1 - nk * .85)[..., None] + murek * (nk * .85)[..., None]
    c = c * (1 - ni)[..., None] + (renk('#7d9ea0') * .5 + c * .5) * ni[..., None]
    c = c * (1 - yolm * .72 * (1 - sl))[..., None] + renk('#7a3a1c') * (yolm * .72 * (1 - sl))[..., None]
    tepe = p * (.98 + kuzey[..., None] * .10)
    c = c * (1 - sl * .86)[..., None] + np.clip(tepe, 0, 1) * (sl * .86)[..., None]
    k = np.clip(mm.al() * .82, 0, 1)
    c = c * (1 - k)[..., None] + murek * k[..., None]
    c = c * (1 - m0 * .88)[..., None] + murek * (m0 * .88)[..., None]
    c = c * (1 + leke * .10)[..., None]
    # yanik kenar
    d = kutu(w, h, 8, 0)
    g = gurultu(w, h, 14, 5, 2)
    y_ = np.clip(1 + (d + g * 60) / 150, 0, 1) ** 2.4 * .8
    c = c * (1 - y_)[..., None] + renk('#3a220e') * y_[..., None]
    im = Image.fromarray((np.clip(c, 0, 1) * 255 + .5).astype(np.uint8))
    return im, s


def yerler(im, s, boy=(74, 62, 46)):
    """Yerlesim simgeleri (sahiplik rengi oyunda ustune cizilir)."""
    for t, dv, x, y, ad in sorted(s['yer'], key=lambda q: q[3]):
        b = boy[t]
        a = simge('yer_%d' % t, b)
        kx, ky = int(x * K - b / 2), int(y * K - b * .62)
        for dx in (-3, 0, 3):
            for dy in (-3, 0, 3):
                im.paste((233, 217, 178), (kx + dx, ky + dy), a)
        im.paste((58, 30, 14), (kx, ky), a)
    for x, y, ad in s['kamp']:
        a = simge('ik_kamp', 40)
        im.paste((92, 28, 20), (int(x * K - 20), int(y * K - 24)), a)


if __name__ == '__main__':
    T, D = sys.argv[1], sys.argv[2]
    im, s = ciz(T)
    im.resize((2048, int(2048 * H / W)), Image.LANCZOS).save(D + 'harita_parsomen.png')
    yerler(im, s)
    # yukleme ekrani: 16:9 kirpma, oyun dunyasinin tamamina yakin
    w, h = im.size
    k = int(w * 9 / 16)
    im.crop((0, h - k - 210, w, h - 210)).save(D + 'yukleme_harita.png')
    print('harita tamam', im.size)
