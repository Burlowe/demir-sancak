# Spektrogram sayfalari (PIL gerekir): sesleri gozle denetlemek icin. ses_denetim.py kullanir.
import numpy as np
from PIL import Image, ImageDraw
from ses_temel import SR


def _renk(v):
    """0-1 -> koyu mor, kizil, sari, beyaz."""
    d = np.array([[4, 4, 20], [70, 12, 90], [190, 40, 70], [250, 140, 30], [255, 240, 140], [255, 255, 255]], float)
    x = np.clip(v, 0, 1) * 5
    i = np.minimum(x.astype(int), 4)
    return (d[i] + (d[i + 1] - d[i]) * (x - i)[..., None]).astype(np.uint8)


def karo(x, en, boy, sure=None, taban=-78):
    """Tek sesin logaritmik frekansli (60 Hz - 16 kHz) spektrogrami, altinda dalga bicimi."""
    x = x if x.ndim == 1 else x.mean(1)
    n = len(x) if sure is None else int(sure * SR)
    y = np.zeros(n + 2048)
    y[1024:1024 + min(n, len(x))] = x[:n]
    k = np.linspace(0, n - 1, en).astype(int)
    N = 1024 if n < SR * 4 else 2048
    y = np.concatenate([np.zeros(N), y, np.zeros(N)])
    S = np.abs(np.fft.rfft(y[(k + 1024 + N - N // 2)[:, None] + np.arange(N)] * np.hanning(N), axis=1)) / (N / 4)
    f = np.geomspace(60, 16000, boy)
    b = f / (SR / N)
    i = b.astype(int)
    Y = S[:, i] * (1 - (b - i)) + S[:, np.minimum(i + 1, S.shape[1] - 1)] * (b - i)
    # yuksek frekanslarda bant genisligi artar: komsu kutularin en buyugu
    for q in range(1, 9):
        gen = np.maximum(0, (b * .012 - q)).astype(bool)
        Y[:, gen] = np.maximum(Y[:, gen], S[:, np.minimum(i[gen] + q, S.shape[1] - 1)])
    d = 20 * np.log10(Y + 1e-9)
    im = _renk((d.T[::-1] - taban) / -taban)
    h = 26
    w = np.full((h, en, 3), 16, np.uint8)
    for a in range(en):
        p = x[int(a * n / en):int((a + 1) * n / en) + 1]
        m = np.abs(p).max() if len(p) else 0
        q = int(m * h / 2)
        w[h // 2 - q:h // 2 + q + 1, a] = (90, 200, 220)
    return np.concatenate([im, w])


def sayfa(sesler, yol, sutun=8, en=230, boy=150, sure=None):
    """sesler: [(ad, dizi)]. Etiketli karolari tek PNG'ye dizer."""
    sat = (len(sesler) + sutun - 1) // sutun
    H = boy + 26 + 16
    im = Image.new('RGB', (sutun * (en + 6), sat * H), (30, 30, 34))
    dr = ImageDraw.Draw(im)
    for j, (ad, x) in enumerate(sesler):
        a, b = (j % sutun) * (en + 6), (j // sutun) * H
        im.paste(Image.fromarray(karo(x, en, boy, sure)), (a, b + 14))
        dr.text((a + 3, b + 1), f'{ad}  {len(x) / SR:.2f}s', fill=(235, 235, 235))
        for f in (100, 1000, 10000):
            y = b + 14 + int(boy * (1 - np.log(f / 60) / np.log(16000 / 60)))
            dr.line([(a, y), (a + 5, y)], fill=(120, 255, 160))
    im.save(yol)
