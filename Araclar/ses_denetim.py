# Sesleri OLCUMLE denetler (kulakla degil): tepe, gurluk, DC, kirpma, sessizlik, dongu dikisi, tini, cesitler arasi fark, koddaki anahtarlar.
# Kullanim: python ses_denetim.py <proje_koku> [--v1 <V1 Assets/Ses>] [--sayfa <klasor>] [--csv <dosya>] [anahtar ...]
# --sayfa spektrogram PNG'leri uretir (PIL gerekir). Kusur varsa cikis kodu 1.
# Oyun kaydi olcumu: python ses_denetim.py --karisim <kayit.wav> [--gunluk <oyun.log>] [--sayfa <png>]   (kayit: DemirSancak.exe -seskayit <wav>)
import argparse
import csv
import glob
import os
import re
import sys
from concurrent.futures import ProcessPoolExecutor
import numpy as np
from ses_temel import SR, gurluk_an, gurluk_genel, oku
from ses_uret import HEDEF, KISA, UZUN
from ses_muzik import TEK

BANTLAR = ((20, 200), (200, 1000), (1000, 4000), (4000, 10000), (10000, 20000))


def db20(x):
    return 20 * np.log10(np.abs(x) + 1e-9)


def ozellik(x):
    """Tini ozeti: 40 ms'lik ilk vurusta ve tamaminda 24 bantli dB izgesi (cesit karsilastirmasi icin)."""
    o = []
    for y in (x[:ornek_(.045)], x):
        S = np.abs(np.fft.rfft(y * np.hanning(len(y)), max(4096, len(y)))) ** 2
        f = np.fft.rfftfreq(max(4096, len(y)), 1 / SR)
        k = np.geomspace(80, 14000, 25)
        o += [10 * np.log10(S[(f >= a) & (f < b)].mean() + 1e-12) for a, b in zip(k[:-1], k[1:])]
    o = np.array(o)
    return np.maximum(o, o.max() - 60)


def ornek_(s):
    return int(s * SR)


def dikis(x):
    """Dongu dikisi: uc orneklerin sicramasi / olagan ornek farki ve sinirdaki 60 ms'lik guc farki (dB)."""
    m = x if x.ndim == 1 else x.mean(1)
    f = np.abs(np.diff(m))
    oran = abs(m[0] - m[-1]) / (np.percentile(f, 99.9) + 1e-9)
    k = ornek_(.06)
    blok = m[:len(m) // k * k].reshape(-1, k).std(1)
    ic = np.percentile(np.abs(np.diff(db20(blok))), 99.5)
    return oran, abs(db20(m[:k].std()) - db20(m[-k:].std())), ic


def olc(yol):
    ad = os.path.basename(yol)[:-4]
    anahtar = ad.rsplit('_', 1)[0]
    x, sr = oku(yol)
    m = x if x.ndim == 1 else x.mean(1)
    uzun = 'Uzun' in yol.replace('\\', '/').split('/')
    S = np.abs(np.fft.rfft(m)) ** 2
    f = np.fft.rfftfreq(len(m), 1 / SR)
    top = S.sum() + 1e-12
    e = np.abs(m)
    dolu = np.nonzero(e > e.max() * .01)[0]
    r = dict(ad=ad, anahtar=anahtar, uzun=uzun, sure=len(m) / sr, kanal=1 if x.ndim == 1 else 2, sr=sr, tepe=db20(np.abs(x).max()),
             gurluk=gurluk_genel(x) if uzun else gurluk_an(x), dc=float(np.abs(np.atleast_1d(x.mean(0))).max()),
             kirpik=int((np.abs(x) > .999).sum()), bas_ms=dolu[0] / sr * 1000, merkez=float((S * f).sum() / top),
             son=float(np.abs(np.atleast_1d(x[-1])).max()), sessiz=float((e < 1e-4).mean()))
    for k, (a, b) in enumerate(BANTLAR):
        r[f'b{k}'] = float(10 * np.log10(S[(f >= a) & (f < b)].sum() / top + 1e-9))
    if uzun:
        r['dikis'], r['dikis_db'], r['ic_db'] = dikis(x)
    else:
        r['oz'] = ozellik(m)
    return r


def kusurlar(r):
    k = []
    tablo = UZUN.get(r['anahtar']) or KISA.get(r['anahtar'])
    if tablo is None:
        return ['tabloda yok']
    h = HEDEF[tablo[0]]
    if r['sr'] != SR:
        k.append(f"ornekleme {r['sr']}")
    if r['tepe'] > -.8:
        k.append(f"tepe {r['tepe']:.1f}")
    if r['kirpik']:
        k.append(f"kirpik {r['kirpik']}")
    if r['dc'] > .002:
        k.append(f"DC {r['dc']:.4f}")
    alt = 1.0 if r['uzun'] else 3.6                             # cok kisa seslerde tepe siniri gurlugu dusurebilir
    if not h - alt <= r['gurluk'] <= h + 1.0:
        k.append(f"gurluk {r['gurluk']:.1f} hedef {h}")
    if not r['uzun'] and r['bas_ms'] > 25 and tablo[0] in ('carpma', 'adim', 'nal'):
        k.append(f"gec basliyor {r['bas_ms']:.0f} ms")
    if r['sessiz'] > .25:
        k.append(f"sessizlik %{100 * r['sessiz']:.0f}")
    if r['uzun'] and r['anahtar'] not in TEK:
        if r['dikis'] > 1.5:
            k.append(f"dikis sicramasi {r['dikis']:.1f}")
        if r['dikis_db'] > max(6, r['ic_db']):
            k.append(f"dikiste guc farki {r['dikis_db']:.1f} dB")
    elif r['son'] > .003:
        k.append(f"kesik son {r['son']:.3f}")
    return k


def kod_anahtarlari(kok):
    """Koddaki Ses.*("...") cagrilarinda gecen dizgeler (kosullu ifadeler dahil) + sahne ortam sesleri + Ses yardimcilarinin adlari."""
    o = {}
    for f in glob.glob(kok + '/UnityProje/Assets/**/*.cs', recursive=True):
        s = open(f, encoding='utf-8-sig').read()
        kendi = os.path.basename(f) in ('Ses.cs', 'Ses.Savas.cs', 'SesKatman.cs')
        for m in re.finditer(r'\bSes\.(?:Cal2?|Muzik|Ortam|OrtamEk)\(', s):
            i, d = m.end(), 1
            while d and i < len(s):                             # parantez dengeli ilk degisken
                d += (s[i] == '(') - (s[i] == ')')
                if d == 1 and s[i] == ',' and 'OrtamEk' not in m[0]:
                    break
                i += 1
            for a in re.findall(r'(?<!\.Contains\()"([a-z][a-z0-9_]*)"', s[m.end():i]):
                o.setdefault(a, set()).add(os.path.basename(f))
        for a in re.findall(r'ortamSes = "(\w+)"', s):
            o.setdefault(a, set()).add(os.path.basename(f))
        if kendi:
            for a in re.findall(r'"((?:adim|nal|vur|kalkan|dusus|savas|ordu|zirh)_[a-z_]+)"', s):
                o.setdefault(a, set()).add(os.path.basename(f))
    return o


def cesit_farki(l):
    """Ayni anahtarin cesitleri arasindaki en kucuk ve ortalama tini farki (dB)."""
    d = [np.abs((a['oz'] - a['oz'].max()) - (b['oz'] - b['oz'].max())).mean() for i, a in enumerate(l) for b in l[i + 1:]]
    return (min(d), float(np.mean(d))) if d else (99, 99)


def karisim(yol, gunluk, png):
    """Oyunun gercek son karisimi (32 bit WAV): tepe, tasma, gurluk egrisi, bant dengesi; sestest kademelerinin seviyeleri."""
    b = np.fromfile(yol, np.uint8)
    kanal, sr = int.from_bytes(b[22:24].tobytes(), 'little'), int.from_bytes(b[24:28].tobytes(), 'little')
    x = np.frombuffer(b[44:44 + (len(b) - 44) // (4 * kanal) * 4 * kanal].tobytes(), '<f4').reshape(-1, kanal).astype(float)
    if sr != SR:                                                # olcum suzgecleri 44,1 kHz bekler
        n = int(len(x) * SR / sr)
        x = np.stack([np.interp(np.arange(n) * sr / SR, np.arange(len(x)), x[:, c]) for c in range(kanal)], 1)
    print(f'KARISIM {os.path.basename(yol)}: {len(x) / SR:.1f} sn, {sr} Hz, tepe {db20(np.abs(x).max()):.1f} dBFS, |x|>=1 ornek {(np.abs(x) >= 1).sum()}, butunlesik {gurluk_genel(x):.1f} LUFS')
    L = [gurluk_an(x[k:k + SR * 3], 2.9) for k in range(0, len(x) - SR * 3, SR * 3)]
    print('3 sn gurluk:', ' '.join(f'{v:.0f}' for v in L))
    S = np.abs(np.fft.rfft(x.mean(1))) ** 2
    f = np.fft.rfftfreq(len(x), 1 / SR)
    print('bantlar (dB):', ' '.join(f'{a}-{b_}: {10 * np.log10(S[(f >= a) & (f < b_)].sum() / S.sum() + 1e-12):.0f}' for a, b_ in BANTLAR))
    if gunluk:
        for m in re.finditer(r'KADEME (\S+) ([\d.]+) ([\d.]+)', open(gunluk, encoding='utf-8', errors='ignore').read()):
            k = ornek_(float(m[3]))
            y = x[k:k + ornek_(1.5)]
            s = np.abs(np.fft.rfft(y.mean(1))) ** 2
            fy = np.fft.rfftfreq(len(y), 1 / SR)
            e = np.concatenate([[0], np.cumsum((y ** 2).sum(1)[::-1])])[::-1]
            rt = np.argmax(e < e[0] * 1e-3) / SR
            print(f"KADEME {m[1]:14s} {float(m[2]):4.0f} m  {gurluk_an(y):6.1f} LUFS  tini merkezi {(s * fy).sum() / (s.sum() + 1e-12):5.0f} Hz  -30 dB'ye sonme {rt:.2f} sn")
    if png:
        from ses_tayf import sayfa
        adim = SR * 20
        sayfa([(f'{k // SR} sn', x[k:k + adim]) for k in range(0, len(x), adim)], png, 3, 620, 190)


def main():
    if '--karisim' in sys.argv:
        q = argparse.ArgumentParser()
        q.add_argument('--karisim')
        q.add_argument('--gunluk')
        q.add_argument('--sayfa')
        a = q.parse_args()
        return karisim(a.karisim, a.gunluk, a.sayfa)
    p = argparse.ArgumentParser()
    p.add_argument('kok')
    p.add_argument('--v1')
    p.add_argument('--sayfa')
    p.add_argument('--csv')
    p.add_argument('adlar', nargs='*')
    a = p.parse_args()
    dosya = sorted(glob.glob(a.kok + '/UnityProje/Assets/Ses/**/*.wav', recursive=True))
    if a.adlar:
        dosya = [f for f in dosya if os.path.basename(f)[:-4].rsplit('_', 1)[0] in a.adlar]
    with ProcessPoolExecutor(8) as ex:
        R = list(ex.map(olc, dosya, chunksize=4))
        V1 = list(ex.map(olc, sorted(glob.glob(a.v1 + '/**/*.wav', recursive=True)), chunksize=4)) if a.v1 else []
    grup, eski, kotu = {}, {}, 0
    for r in R:
        grup.setdefault(r['anahtar'], []).append(r)
        for k in kusurlar(r):
            kotu += 1
            print('KUSUR', r['ad'], k)
    for r in V1:
        eski.setdefault(r['anahtar'], []).append(r)
    ort = lambda l, k: float(np.mean([q[k] for q in l]))
    print(f"\n{'anahtar':22s} {'kume':11s} n  sure  LUFS (yayilim)  tepe merkez  <200 200-1k 1-4k 4-10k >10k  cesit(min/ort)" + ('   V1: n LUFS yayilim merkez cesit' if V1 else ''))
    for ad, l in grup.items():
        kume = (UZUN.get(ad) or KISA.get(ad) or ('?',))[0]
        g = [q['gurluk'] for q in l]
        cf = cesit_farki(l) if not l[0]['uzun'] else (99, 99)
        if len(l) > 1 and cf[0] < 1.0:
            kotu += 1
            print(f'KUSUR {ad}: iki cesit birbirine cok benziyor ({cf[0]:.2f} dB)')
        s = f"{ad:22s} {kume:11s} {len(l)} {ort(l, 'sure'):5.2f} {np.mean(g):6.1f} ({max(g) - min(g):3.1f})     {max(q['tepe'] for q in l):5.1f} {ort(l, 'merkez'):6.0f} " + ' '.join(f"{ort(l, 'b%d' % k):5.0f}" for k in range(5))
        s += f'  {cf[0]:4.1f}/{cf[1]:4.1f}' if cf[0] < 99 else '           '
        if ad in eski:
            e = eski[ad]
            ge = [q['gurluk'] for q in e]
            ce = cesit_farki(e) if not e[0]['uzun'] else (99, 99)
            s += f"   | {len(e)} {np.mean(ge):6.1f} {max(ge) - min(ge):4.1f} {ort(e, 'merkez'):6.0f}" + (f' {ce[1]:4.1f}' if ce[1] < 99 else '')
        print(s)
    for ad, l in grup.items():
        if l[0]['uzun'] and ad not in TEK:
            print(f"DIKIS {ad}: sicrama orani {max(q['dikis'] for q in l):.2f}, guc farki {max(q['dikis_db'] for q in l):.1f} dB (ic dalgalanma {l[0]['ic_db']:.1f})")
    if not a.adlar:
        kod = kod_anahtarlari(a.kok)
        eksik = {k: v for k, v in kod.items() if k not in grup}
        print(f"\nKOD: {len(kod)} anahtar kullaniliyor, eksik {len(eksik)}: {eksik if eksik else 'yok'}")
        print('TABLO: uretilmemis', [k for k in list(KISA) + list(UZUN) if k not in grup] or 'yok')
        kotu += len(eksik)
    if a.csv:
        alan = [k for k in R[0] if k != 'oz'] + ['dikis', 'dikis_db', 'ic_db']
        with open(a.csv, 'w', newline='', encoding='utf-8') as f:
            w = csv.DictWriter(f, list(dict.fromkeys(alan)), extrasaction='ignore', restval='')
            w.writeheader()
            w.writerows(R)
    if a.sayfa:
        from ses_tayf import sayfa
        os.makedirs(a.sayfa, exist_ok=True)
        kumeler = {}
        for f in dosya:
            ad = os.path.basename(f)[:-4].rsplit('_', 1)[0]
            kumeler.setdefault((UZUN.get(ad) or KISA.get(ad) or ('diger',))[0], []).append(f)
        for kume, l in kumeler.items():
            kisa = kume not in ('ortam', 'yatak', 'muzik', 'muzik_yogun', 'isaret')
            sec = l if not kisa or a.adlar else [f for f in l if f[:-4].rsplit('_', 1)[1] in '012']   # kume basina ilk uc cesit
            for s in range(0, len(sec), 48):
                sayfa([(os.path.basename(f)[:-4], oku(f)[0]) for f in sec[s:s + 48]], f'{a.sayfa}/{kume}_{s // 48}.png', 8 if kisa else 6, 230 if kisa else 310)
    print(f'\nDENETIM {len(R)} dosya, {sum(r["sure"] for r in R):.0f} sn ses, {sum(os.path.getsize(f) for f in dosya) / 1e6:.0f} MB, kusur {kotu}')
    sys.exit(1 if kotu else 0)


if __name__ == '__main__':
    main()
