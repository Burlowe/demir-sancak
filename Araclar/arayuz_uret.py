"""Butun arayuz resimlerini uretir (numpy + Pillow). Kullanim: python Araclar/arayuz_uret.py <proje koku>
Parsomen dunya haritasi ayridir: bash Araclar/arayuz_harita.sh. Yukleme gravurleri: arayuz_gravur.py <goruntu> <cikti>.
Moduller: arayuz_cizim (maske, renk), arayuz_govde (pencere, dugme, yuva), arayuz_simge (tek renk simgeler), arayuz_arma (hanedan armalari), arayuz_renkli (mallar, yilbasi)."""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import arayuz_arma as arma
import arayuz_govde as govde
import arayuz_renkli as renkli
import arayuz_simge as simge
from arayuz_cizim import *

if __name__ == '__main__':
    D = sys.argv[1] + '/UnityProje/Assets/Arayuz/'
    ne = sys.argv[2] if len(sys.argv) > 2 else 'hepsi'
    if ne in ('hepsi', 'govde'):
        govde.uret(D)
    if ne in ('hepsi', 'simge'):
        simge.uret(D)
    if ne in ('hepsi', 'arma'):
        for i in range(16):
            beyaz(arma.ciz(i, 512), D + 'sancak_arma_%d.png' % i)
        # eski adlar: kulturlerin hazir kalkan armalari (SancakUret'in urettigine benzer)
        for ad, no, a, b in (('a', 0, '#2B4580', '#D6D8DC'), ('b', 1, '#8C241F', '#DEA645'), ('c', 2, '#21543D', '#DBDED1'), ('h', 3, '#2A2522', '#85382A')):
            n = 256
            k = Maske(n).sekil('M8 4 C22 1 78 1 92 4 V48 C92 72 74 88 50 97 C26 88 8 72 8 48 Z').al()
            ic = Maske(n).sekil('M13 8.6 C26 6 74 6 87 8.6 V48 C87 69 71 83 50 91.6 C29 83 13 69 13 48 Z').al()
            Y = np.arange(n)[:, None] / n * np.ones((1, n))
            t = Tuval(n).kat(govde.karis(renk('#5c4320'), renk('#f0d596'), np.clip(.95 - Y, 0, 1).astype(np.float32)), k)
            t.kat(renk(a)[None, None] * (1.12 - .34 * Y)[..., None], ic)
            e = np.zeros((n, n), np.float32)
            q = np.asarray(Image.fromarray((arma.ciz(no, 512) * 255).astype(np.uint8)).resize((164, 164), Image.LANCZOS), np.float32) / 255
            e[34:198, 46:210] = q
            t.kat(renk('#000000'), np.roll(e, 3, 0) * .45 * ic).kat(b, e * ic)
            t.kaydet(D + 'arma_%s.png' % ad)
    if ne in ('hepsi', 'renkli'):
        renkli.uret(D)
    print('arayuz tamam')
