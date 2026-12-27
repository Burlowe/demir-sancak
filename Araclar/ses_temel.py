# Ses sentezinin temel taslari (yalniz numpy): gurultu, nedensel suzgecler, kipsel titresim, yanki, gurluk, WAV.
import os
import wave
import numpy as np

SR = 44100


# ---------------------------------------------------------------- zaman ve dizi yardimcilari
def zaman(s):
    return np.arange(int(round(s * SR))) / SR


def ornek(s):
    return int(round(s * SR))


def us2(n):
    """n'den kucuk olmayan ilk 2 kuvveti (FFT boyu)."""
    return 1 << int(np.ceil(np.log2(max(2, n))))


def topla(*parcalar):
    """Farkli boydaki dizileri bastan hizalayip toplar."""
    o = np.zeros(max(len(p) for p in parcalar))
    for p in parcalar:
        o[:len(p)] += p
    return o


def geciktir(x, s):
    return np.concatenate([np.zeros(ornek(s)), x])


def koy(hedef, x, konum, kazanc=1.0):
    """x'i hedefe konumdan (ornek) baslayarak ekler; tasan kismi atar."""
    konum = max(0, konum)
    if konum >= len(hedef):
        return
    m = min(len(x), len(hedef) - konum)
    hedef[konum:konum + m] += x[:m] * kazanc


def koy_donel(hedef, x, konum, kazanc=1.0):
    """x'i hedefe donel ekler: sondan tasan kisim basa sarar, boylece dongu dikissiz olur."""
    n = len(hedef)
    i = 0
    konum %= n
    while i < len(x):
        m = min(len(x) - i, n - konum)
        hedef[konum:konum + m] += x[i:i + m] * kazanc
        i += m
        konum = 0


def hizla(x, oran):
    """Dogrusal ara degerle yeniden ornekleme: oran > 1 tizlestirir ve kisaltir."""
    n = int(len(x) / oran)
    return np.interp(np.arange(n) * oran, np.arange(len(x)), x)


def db(g):
    return 10 ** (g / 20)


# ---------------------------------------------------------------- gurultu
def beyaz(r, n):
    return r.normal(size=n)


def renkli(r, n, us):
    """Donel (basi sonuna baglanan) renkli gurultu: us=1 pembe, us=2 kahverengi. RMS = 1."""
    f = np.fft.rfftfreq(n, 1 / SR)
    f[0] = f[1]
    X = (r.normal(size=len(f)) + 1j * r.normal(size=len(f))) / np.maximum(f, 20) ** (us / 2)
    X[0] = 0
    x = np.fft.irfft(X, n)
    return x / x.std()


def dalga_yavas(r, n, periyot_sayisi, us=1.0):
    """0-1 arasi, donel, yavas rastgele egri (ruzgar esintisi, kalabalik solugu)."""
    t = np.arange(n) / n * 2 * np.pi
    o = np.zeros(n)
    for k in range(1, periyot_sayisi + 1):
        o += np.sin(k * t + r.uniform(0, 2 * np.pi)) / k ** us * r.uniform(.5, 1)
    o -= o.min()
    return o / o.max()


# ---------------------------------------------------------------- suzgecler (RBJ ikinci derece; FFT ile, nedensel yanit)
def _ikili(tur, f0, q, z, kazanc=0.0):
    f0 = min(f0, SR * .49)
    w = 2 * np.pi * f0 / SR
    c, s = np.cos(w), np.sin(w)
    al = s / (2 * q)
    a = [1 + al, -2 * c, 1 - al]
    if tur == 'alcak':
        b = [(1 - c) / 2, 1 - c, (1 - c) / 2]
    elif tur == 'yuksek':
        b = [(1 + c) / 2, -(1 + c), (1 + c) / 2]
    elif tur == 'bant':
        b = [al, 0, -al]
    elif tur == 'tepe':
        A = 10 ** (kazanc / 40)
        b = [1 + al * A, -2 * c, 1 - al * A]
        a = [1 + al / A, -2 * c, 1 - al / A]
    else:                                                       # 'raf': tiz rafi
        A = 10 ** (kazanc / 40)
        k = 2 * np.sqrt(A) * al
        b = [A * ((A + 1) + (A - 1) * c + k), -2 * A * ((A - 1) + (A + 1) * c), A * ((A + 1) + (A - 1) * c - k)]
        a = [(A + 1) - (A - 1) * c + k, 2 * ((A - 1) - (A + 1) * c), (A + 1) - (A - 1) * c - k]
    return (b[0] + b[1] * z + b[2] * z * z) / (a[0] + a[1] * z + a[2] * z * z)


def suz(x, zincir, donel=False, pay=.12):
    """zincir: [(tur, f, q[, kazanc])]. donel=True ise uclar birbirine baglidir (dongu sesleri)."""
    n = len(x)
    m = n if donel else us2(n + ornek(pay))
    z = np.exp(-2j * np.pi * np.arange(m // 2 + 1) / m)
    H = np.ones(len(z), complex)
    for h in zincir:
        H *= _ikili(h[0], h[1], h[2], z, h[3] if len(h) > 3 else 0)
    return np.fft.irfft(np.fft.rfft(x, m) * H, m)[:n]


def alcak(x, f, kat=1, donel=False):
    return suz(x, [('alcak', f, .7071)] * kat, donel)


def yuksek(x, f, kat=1, donel=False):
    return suz(x, [('yuksek', f, .7071)] * kat, donel)


def bant(x, lo, hi, kat=1, donel=False):
    return suz(x, [('yuksek', lo, .7071), ('alcak', hi, .7071)] * kat, donel)


def zamanli_suz(x, yanit, blok=1024):
    """Zamanla degisen suzgec (ortusmeli toplama). yanit(t_dizisi, f_dizisi) -> |parca| x |f| karmasik yanit."""
    atla = blok // 4
    n = len(x)
    x = np.concatenate([np.zeros(blok), x, np.zeros(blok)])
    adet = (len(x) - blok) // atla + 1
    pen = np.hanning(blok + 1)[:blok]
    ind = np.arange(blok)[None, :] + atla * np.arange(adet)[:, None]
    m = blok * 2
    X = np.fft.rfft(x[ind] * pen, m, axis=1)
    t = (np.arange(adet) * atla - blok / 2) / SR
    Y = np.fft.irfft(X * yanit(t, np.fft.rfftfreq(m, 1 / SR)), m, axis=1)
    o = np.zeros(len(x) + m)
    for i in range(adet):
        o[i * atla:i * atla + m] += Y[i]
    return o[blok:blok + n] / 2


def gezen_bant(x, f_egri, q):
    """Merkezi f_egri (ornek basina Hz) ile gezen bant geciren suzgec."""
    te = np.arange(len(f_egri)) / SR

    def yanit(t, f):
        fc = np.interp(t, te, f_egri)[:, None]
        s = 1j * f[None, :] / fc
        return (s / q) / (1 + s / q + s * s)
    return zamanli_suz(x, yanit)


def evris(x, ir):
    """Dogrusal evrisim; cikti boyu len(x) + len(ir)."""
    m = us2(len(x) + len(ir))
    return np.fft.irfft(np.fft.rfft(x, m) * np.fft.rfft(ir, m), m)[:len(x) + len(ir)]


def evris_donel(x, ir):
    n = len(x)
    k = np.zeros(n)
    koy_donel(k, ir, 0)
    return np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(k), n)


# ---------------------------------------------------------------- zarf ve titresim
def vurus_zarfi(n, atak, sonum):
    """Yumusak atakli ustel sonum; ilk ornek sifir."""
    t = np.arange(n) / SR
    a = np.sin(np.clip(t / max(atak, 1e-5), 0, 1) * np.pi / 2) ** 2
    return a * np.exp(-np.maximum(0, t - atak) / sonum)


def noktali(n, noktalar):
    """[(t 0-1, deger)] noktalarindan dogrusal egri."""
    return np.interp(np.arange(n) / max(1, n - 1), [a for a, _ in noktalar], [b for _, b in noktalar])


def patlama(r, s, lo, hi, atak, sonum, kat=1):
    """Suzulmus gurultu patlamasi: carpma govdesi, surtunme, toz."""
    n = ornek(s)
    x = bant(beyaz(r, n), lo, hi, kat)
    son = np.minimum(1, np.arange(n)[::-1] / (n * .25))           # sonda basamak kalmasin
    return x / (x.std() + 1e-9) * vurus_zarfi(n, atak, sonum) * son


def temas_izgesi(f, temas):
    """Yarim sinus temas darbesinin genlik izgesi: temas suresi uzadikca tizler uyarilmaz."""
    x = f * temas
    payda = 1 - (2 * x) ** 2
    payda = np.where(np.abs(payda) < 1e-3, 1e-3, payda)
    return np.minimum(1.0, np.abs(np.cos(np.pi * x) / payda))


def kipler(r, s, frek, tau, genlik, temas=.0003):
    """Kipsel sentez: her kip kendi suresiyle sonen bir sinus. temas (sn) vuran cismin sertligidir."""
    f = np.asarray(frek, float)
    sec = (f > 15) & (f < 17000)
    f = f[sec]
    tau = np.broadcast_to(np.asarray(tau, float), sec.shape)[sec]
    g = np.broadcast_to(np.asarray(genlik, float), sec.shape)[sec] * temas_izgesi(f, temas)
    t = zaman(s)
    o = np.zeros(len(t))
    for k in range(len(f)):
        if g[k] == 0:
            continue
        m = min(len(t), ornek(tau[k] * 9) + 8)                   # -78 dB altini hesaplama
        o[:m] += g[k] * np.exp(-t[:m] / tau[k]) * np.sin(2 * np.pi * f[k] * t[:m] + r.uniform(0, 2 * np.pi))
    k = max(4, ornek(temas))
    o[:k] *= np.sin(np.arange(k) / k * np.pi / 2) ** 2
    k = max(8, len(o) // 6)                                     # uzun kipler dizinin sonunda kesilip tik yapmasin
    o[-k:] *= np.cos(np.arange(k) / k * np.pi / 2) ** 2
    return o


def tane_yagmuru(r, s, adet, yogunluk, tane, genlik=(.2, 1)):
    """Kucuk seslerin rastgele yagmuru. yogunluk(r) -> an (sn), tane(r) -> dizi."""
    o = np.zeros(ornek(s))
    for _ in range(adet):
        koy(o, tane(r), ornek(max(0, yogunluk(r))), r.uniform(*genlik) ** 1.6)
    return o


def doyur(x, k):
    """Yumusak doyum: tepeyi 1'e indirir, orta seviyeyi one cikarir."""
    x = x / (np.abs(x).max() + 1e-12)
    return np.tanh(x * k) / np.tanh(k)


# ---------------------------------------------------------------- yanki (kod ile uretilen durtu yanitlari)
YANKI = {
    # ad: (erken yansimalar [ms, dB], kuyruk suresi RT60, kuyruk enerjisi / dogrudan ses dB, tiz kesim, on gecikme ms)
    'acik': ([(7, -15), (19, -22), (41, -27), (73, -32)], .35, -21, 3200, 12),
    'avlu': ([(9, -11), (17, -14), (31, -16), (47, -19), (68, -22)], .9, -11, 4200, 18),
    'vadi': ([(23, -20), (110, -23), (290, -18), (520, -24)], 2.6, -12, 2400, 60),
    'oda': ([(4, -10), (9, -13), (15, -15), (22, -17)], .45, -9, 5000, 6),
    'salon': ([(13, -16), (24, -18), (37, -20), (55, -22)], 2.3, -7, 5200, 24),
}


def durtu(ad, tohum=1):
    """Oda durtu yaniti: seyrek erken yansimalar + tizleri daha cabuk sonen gurultu kuyrugu (dogrudan ses haric)."""
    erken, rt, kd, tiz, gec = YANKI[ad]
    r = np.random.RandomState(tohum)
    n = ornek(rt * 1.15 + .1)
    o = np.zeros(n)
    for ms, d in erken:
        o[ornek(ms * r.uniform(.94, 1.06) / 1000)] += db(d) * r.choice([-1, 1])
    o = alcak(o, tiz * 1.3)
    t = np.arange(n) / SR
    kuyruk = np.zeros(n)
    for lo, hi, k in ((90, 350, 1.0), (350, 1200, .95), (1200, 3200, .72), (3200, 9000, .42)):
        kuyruk += bant(beyaz(r, n), lo, hi) * np.exp(-6.91 * t / (rt * k)) * (1 if hi < tiz * 1.5 else .35)
    kuyruk *= np.clip((t - gec / 1000) / .012, 0, 1)
    kuyruk *= db(kd) / np.sqrt((kuyruk ** 2).sum())
    return o + kuyruk


_ir = {}


def ir_al(ad, tohum=1):
    if (ad, tohum) not in _ir:
        _ir[ad, tohum] = durtu(ad, tohum)
    return _ir[ad, tohum]


def yanki(x, ad, islak=1.0, tohum=1):
    ir = ir_al(ad, tohum)
    return topla(x, evris(x, ir) * islak)


# ---------------------------------------------------------------- gurluk olcumu ve normallestirme (ITU-R BS.1770 K agirligi)
def k_agirlik(x):
    return suz(x, [('raf', 1682, .7072, 4.0), ('yuksek', 38.1, .5)])


def gurluk_an(x, pencere=.2):
    """En gur pencerenin gurlugu (LUFS). Kisa sesler icin."""
    x = np.atleast_2d(x.T if x.ndim == 2 else x)
    w = ornek(pencere)
    top = 0
    for kan in x:
        y = k_agirlik(np.concatenate([kan, np.zeros(max(0, w - len(kan)))])) ** 2
        c = np.concatenate([[0], np.cumsum(y)])
        top = top + (c[w:] - c[:-w]) / w
    return -.691 + 10 * np.log10(top.max() + 1e-12)


def gurluk_genel(x):
    """Kapili butunlesik gurluk (LUFS). Uzun sesler icin."""
    x = np.atleast_2d(x.T if x.ndim == 2 else x)
    w, h = ornek(.4), ornek(.1)
    top = 0
    for kan in x:
        y = k_agirlik(kan) ** 2
        c = np.concatenate([[0], np.cumsum(y)])
        bas = np.arange(0, max(1, len(kan) - w), h)
        top = top + (c[np.minimum(bas + w, len(kan))] - c[bas]) / w
    L = -.691 + 10 * np.log10(top + 1e-12)
    top = top[L > -70]
    if len(top) == 0:
        return -99.0
    esik = -.691 + 10 * np.log10(top.mean()) - 10
    top = top[-.691 + 10 * np.log10(top) > esik]
    return -.691 + 10 * np.log10(top.mean())


def sinirla(x, tavan=.891):
    """Onden bakan tepe sinirlayici (yaklasik 1,5 ms); kirpma yapmaz."""
    t = np.abs(x) if x.ndim == 1 else np.abs(x).max(1)
    if t.max() <= tavan:
        return x
    k = ornek(.0015)
    dol = np.concatenate([np.zeros(k), t, np.zeros(k)])
    enb = np.lib.stride_tricks.sliding_window_view(dol, 2 * k + 1).max(1)
    g = np.minimum(1, tavan / np.maximum(enb, 1e-9))
    pen = np.hanning(2 * k + 1)
    pen /= pen.sum()
    g = np.convolve(np.concatenate([np.ones(k) * g[0], g, np.ones(k) * g[-1]]), pen, 'valid')
    g = np.minimum(g, tavan / np.maximum(t, 1e-9))
    return x * (g if x.ndim == 1 else g[:, None])


def dengele(x, hedef, uzun=False, azami_sinir=5.0):
    """Gurlugu hedefe getirir. Tepe -1 dBFS'yi asacaksa en cok azami_sinir dB sinirlayici, kalani kazanc dususu."""
    x = x / (np.abs(x).max() + 1e-12)
    for _ in range(3):
        g = db(hedef - (gurluk_genel(x) if uzun else gurluk_an(x)))
        g = min(g, .891 * db(azami_sinir) / (np.abs(x).max() + 1e-12))
        x = sinirla(x * g)
    return x


# ---------------------------------------------------------------- bitirme ve dosya
def bitir(x, hedef, renk=(), kuyruk_db=-62, bas_ms=.4):
    """Kisa ses: DC ve alt gurultu temizligi, kume rengi (EQ), bastaki sessizligi kirpma, kuyrugu yumusak bitirme, gurluk."""
    x = suz(np.asarray(x, float), [('yuksek', 28, .7071), ('alcak', 16500, .7071)] + list(renk))
    e = np.abs(x)
    t = e.max()
    dolu = np.nonzero(e > t * db(-46))[0]
    bas = max(0, dolu[0] - ornek(.001))
    son = min(len(x), np.nonzero(e > t * db(kuyruk_db))[0][-1] + ornek(.01))
    x = x[bas:son]
    x = x - x.mean()
    k = min(ornek(bas_ms / 1000), len(x) // 4)
    x[:k] *= np.sin(np.arange(k) / k * np.pi / 2) ** 2
    k = min(ornek(.05), len(x) // 5)
    x[-k:] *= np.cos(np.arange(k) / k * np.pi / 2) ** 2
    x = dengele(x, hedef)
    w = np.sin(np.pi * np.arange(len(x)) / (len(x) - 1)) ** 2     # sinirlayicidan kalan DC'yi uclara dokunmadan cikar
    x = x - w * x.sum() / w.sum()
    x[-1] = 0
    return x


def bitir_uzun(x, hedef, dongu=True, renk=()):
    """Uzun ses: donel DC temizligi (dongu), kume rengi (EQ) ve butunlesik gurluk."""
    kan = [x] if x.ndim == 1 else [x[:, 0], x[:, 1]]
    kan = [suz(c, [('yuksek', 26, .7071), ('alcak', 16500, .7071)] + list(renk), donel=dongu) for c in kan]
    x = np.stack(kan, 1) if len(kan) == 2 else kan[0]
    x = x - x.mean(0)
    if not dongu:
        k = ornek(.004)
        kk = ornek(.25)
        w = np.ones(len(x))
        w[:k] = np.arange(k) / k
        w[-kk:] = np.cos(np.arange(kk) / kk * np.pi / 2) ** 2
        x = x * (w if x.ndim == 1 else w[:, None])
    return dengele(x, hedef, True, 4.0)


def yaz(yol, x):
    os.makedirs(os.path.dirname(yol), exist_ok=True)
    x = np.asarray(x)
    kanal = 1 if x.ndim == 1 else x.shape[1]
    with wave.open(yol, 'wb') as w:
        w.setnchannels(kanal)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(np.round(np.clip(x, -1, 1) * 32767).astype('<i2').tobytes())


def oku(yol):
    with wave.open(yol, 'rb') as w:
        x = np.frombuffer(w.readframes(w.getnframes()), '<i2').astype(float) / 32768
        return (x if w.getnchannels() == 1 else x.reshape(-1, w.getnchannels())), w.getframerate()
