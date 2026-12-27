# Yordamsal doku kitapligi (numpy). Butun gorseller satir 0 = v 0 (alt) duzeninde uretilir, yazarken cevrilir.
import numpy as np, zlib, struct, os

def png_yaz(yol, a):
    a = np.clip(a, 0, 1); a = (a * 255 + 0.5).astype(np.uint8)[::-1]
    if a.ndim == 2: a = a[..., None]
    h, w, c = a.shape
    tip = {1: 0, 2: 4, 3: 2, 4: 6}[c]
    ham = np.empty((h, w * c + 1), np.uint8)
    # Sub filtresi: hizli ve iyi sikisir
    s = a.reshape(h, w * c).astype(np.int16)
    f = s.copy(); f[:, c:] -= s[:, :-c]
    ham[:, 0] = 1; ham[:, 1:] = (f & 255).astype(np.uint8)
    def p(t, d): return struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d) & 0xffffffff)
    os.makedirs(os.path.dirname(yol) or '.', exist_ok=True)
    with open(yol, 'wb') as o:
        o.write(b'\x89PNG\r\n\x1a\n' + p(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, tip, 0, 0, 0)) + p(b'IDAT', zlib.compress(ham.tobytes(), 4)) + p(b'IEND', b''))

def izgara(n):
    t = (np.arange(n) + .5) / n
    return np.meshgrid(t, t)  # u, v

def yumusak(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def karis(a, b, t): return a + (b - a) * t

def perlin(u, v, fx, fy, seed):
    r = np.random.RandomState(seed); g = r.rand(fy, fx) * 2 * np.pi
    gx, gy = np.cos(g), np.sin(g)
    x, y = u * fx, v * fy
    x0, y0 = np.floor(x).astype(int), np.floor(y).astype(int); dx, dy = x - x0, y - y0
    def d(ix, iy, ox, oy): return gx[iy % fy, ix % fx] * ox + gy[iy % fy, ix % fx] * oy
    s = dx * dx * dx * (dx * (dx * 6 - 15) + 10); t = dy * dy * dy * (dy * (dy * 6 - 15) + 10)
    a = d(x0, y0, dx, dy); b = d(x0 + 1, y0, dx - 1, dy); c = d(x0, y0 + 1, dx, dy - 1); e = d(x0 + 1, y0 + 1, dx - 1, dy - 1)
    return karis(karis(a, b, s), karis(c, e, s), t) * 1.5
def fbm(u, v, f=4, okt=5, seed=0, fy=None, kaz=.5):
    fy = fy or f; s = 0; g = 1; top = 0
    for i in range(okt):
        s = s + g * perlin(u, v, f << i, fy << i, seed + i * 17); top += g; g *= kaz
    return s / top
def worley(u, v, f, seed=0, fy=None, titreme=1.0):
    fy = fy or f; r = np.random.RandomState(seed); px, py, kim = r.rand(fy, f), r.rand(fy, f), r.rand(fy, f)
    px = .5 + (px - .5) * titreme; py = .5 + (py - .5) * titreme
    x, y = u * f, v * fy; ix, iy = np.floor(x).astype(int), np.floor(y).astype(int)
    d1 = np.full(u.shape, 9.); d2 = d1.copy(); k = np.zeros(u.shape)
    for j in (-1, 0, 1):
        for i in (-1, 0, 1):
            cx, cy = ix + i, iy + j
            qx = cx + px[cy % fy, cx % f] - x; qy = cy + py[cy % fy, cx % f] - y
            d = np.sqrt(qx * qx + qy * qy); kk = kim[cy % fy, cx % f]
            y1 = d < d1; d2 = np.where(y1, d1, np.minimum(d2, d)); k = np.where(y1, kk, k); d1 = np.where(y1, d, d1)
    return d1, d2, k
def bulanik(a, s):
    n, m = a.shape; fy = np.fft.fftfreq(n)[:, None]; fx = np.fft.rfftfreq(m)[None]
    return np.fft.irfft2(np.fft.rfft2(a) * np.exp(-2 * (np.pi * s) ** 2 * (fx * fx + fy * fy)), s=(n, m))
def normal(h, guc):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * .5; dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * .5
    nx, ny = -dx * guc, -dy * guc; l = 1 / np.sqrt(nx * nx + ny * ny + 1)
    return nx * l * .5 + .5, ny * l * .5 + .5
def oyuk(h, s, k): return np.clip(1 - np.clip(bulanik(h, s) - h, 0, 1) * k, .15, 1)
def renk(*c): return np.array(c, float) / (255 if max(c) > 1.01 else 1)
def boya(m, c0, c1): return c0 + (c1 - c0) * m[..., None]
def cokgen(u, v, pts):
    """tek/cift kurali ile cokgen maskesi (0/1)"""
    ic = np.zeros(u.shape, bool); n = len(pts)
    for i in range(n):
        x1, y1 = pts[i]; x2, y2 = pts[(i + 1) % n]
        if y1 == y2: continue
        c = ((v >= min(y1, y2)) & (v < max(y1, y2))); xs = x1 + (v - y1) * (x2 - x1) / (y2 - y1)
        ic ^= c & (u < xs)
    return ic.astype(float)
def yumusat(m, s=1.0):
    """kenar yumusatma"""
    return bulanik(m, s)
