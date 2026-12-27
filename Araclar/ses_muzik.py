# Ozgun besteler (modal, orta cag tinisi), boru / davul isaretleri ve kisa arayuz ezgileri.
# Ana motif "Sancak": re-mi-fa-la-sol. Menu, zafer ve krallik ayni motifi baska makam ve calgilarla isler.
import numpy as np
from ses_temel import *
from ses_calgi import *
from ses_carpma import patlama, sayfa, muhur, insaat, kapi_darbe
from ses_canli import nara_ordu, zafer_tezahurat

AKOR = {
    'Dm': 'D3 A3 D4 F4', 'D': 'D3 A3 D4 F#4', 'D5': 'D3 A3 D4 A4', 'F': 'F3 C4 F4 A4', 'C': 'C3 G3 C4 E4', 'G': 'G3 D4 G4 B4', 'Gm': 'G3 D4 G4 Bb4',
    'Am': 'A3 E4 A4 C5', 'A': 'A3 E4 A4 C#5', 'Em': 'E3 B3 E4 G4', 'Bb': 'Bb2 F3 Bb3 D4', 'Bm': 'B2 F#3 B3 D4', 'Eb': 'Eb3 Bb3 Eb4 G4', 'Cm': 'C3 G3 C4 Eb4',
    'A5': 'A2 E3 A3 E4', 'G5': 'G2 D3 G3 D4'}


def akor(ad):
    return [hz(x) for x in AKOR[ad].split()]


def arpej(M, akorlar, bas, desen, adim, g=.3, yon=.4, guc=.55, yk=.35):
    """Akor dizisini kopuzla kirar. desen: akor sesi sirasi (None = sus)."""
    for o, ad in enumerate(akorlar):
        a = akor(ad)
        for i, d in enumerate(desen):
            if d is None:
                continue
            f = a[d % 4] * (2 if d > 3 else 1)
            x = kopuz(M.r, f, 2.4, min(1, (guc + (.18 if i == 0 else 0)) * M.r.uniform(.85, 1.1)))
            M.koy(x, bas + o * M.olcu + i * adim, g, yon + .12 * (i % 3 - 1), yk, .010)


def zemin(M, akorlar, bas, calgi, sesler, g, yon=.5, yk=.6, olcu=1, **ek):
    """Tutulan akorlar. sesler: akorun hangi sesleri (negatif = bir oktav asagi)."""
    for o, ad in enumerate(akorlar):
        a = akor(ad)
        for j, d in enumerate(sesler):
            f = a[abs(d) if d >= 0 else -d - 1] * (.5 if d < 0 else 1)
            x = calgi(M.r, f, M.olcu * M.v * olcu * 1.12, **ek)
            M.koy(x, bas + o * M.olcu * olcu, g, yon + (j - (len(sesler) - 1) / 2) * .22, yk, .015)


def ritim(M, desen, bas, olcu, sozluk, g=1.0, yon=.5, yk=.25):
    """desen: olcu boyunca karakterler ('D..t'); sozluk: karakter -> (calgi(r, g), guc)."""
    adim = M.olcu / len(desen)
    for o in range(olcu):
        for i, c in enumerate(desen):
            if c in sozluk:
                yap, k = sozluk[c]
                M.koy(yap(M.r, k * M.r.uniform(.82, 1.08)), bas + o * M.olcu + i * adim, g, yon, yk, .005)


BENDIR = {'D': (lambda r, g: bendir(r, 'dum', g), 1), 'd': (lambda r, g: bendir(r, 'dum', g), .6), 't': (lambda r, g: bendir(r, 'tek', g), .8), 'k': (lambda r, g: bendir(r, 'ka', g), .8)}
KOS = {'B': (kos, 1), 'b': (kos, .6), 'c': (davul_cubuk, .7), 'C': (davul_cubuk, 1)}
CANLI = {'x': (tef, .7), 'X': (tef, 1), 's': (trampet, .5), 'S': (trampet, 1), 'z': (zil_bag, .7), 'Z': (zil_bag, 1), 'o': (takoz, 1), 'a': (orse_muzik, 1)}

# ---------------------------------------------------------------- ana tema
TEMA_A = 'D4:1.5 E4:.5 F4:1 | A4:2 G4*:1 | F4:1.5 G4:.5 E4:1 | D4:3 | F4:1.5 G4:.5 A4:1 | C5:2 B4:1 | A4:1 G4:.5 F4:.5 E4*:1 | D4:3'
TEMA_B = 'D5:2 C5:1 | A4:1.5 B4:.5 C5:1 | B4*:1.5 A4:.5 G4:1 | A4:3 | F4:1 G4:1 A4:1 | G4:1.5 F4:.5 E4:1 | D4:1 E4:.5 F4:.5 E4*:1 | D4:3'
TEMA_AK = ['Dm', 'F', 'C', 'Dm', 'F', 'G', 'Am', 'Dm']
TEMA_BK = ['Dm', 'F', 'G', 'Am', 'F', 'C', 'Am', 'Dm']


def muzik_menu():
    M = Muzik(80, 3, 40, 201)
    o = 3
    giris = ['Dm', 'Dm', 'C', 'Dm']
    arpej(M, giris, 0, [0, 1, 2, 3, 2, 1], .5, .30)
    for k, (ak, bas) in enumerate(((TEMA_AK, 4), (TEMA_AK, 12), (TEMA_BK, 20), (TEMA_AK, 28))):
        arpej(M, ak, bas * o, [0, 1, 2, 3, 2, 1] if k != 2 else [0, 2, 1, 3, 2, 3], .5, .28 if k else .32)
        zemin(M, ak, bas * o, yaylilar, (0, 1) if k < 2 else (0, 1, 3), .20 + .06 * k, guc=.30 + .10 * k)
    arpej(M, giris, 36 * o, [0, 1, 2, 3, 2, 1], .5, .30)
    M.cal(kaval, TEMA_A, 4 * o, .62, .58, .55, .55)
    M.cal(kemence, TEMA_A, 12 * o, .66, .40, .45, .65)
    M.cal(kaval, 'A4:3 | C5:3 | A4:3 | F4:3 | A4:3 | G4:2 D5:1 | C5:2 B4:1 | A4:3', 12 * o, .30, .66, .6, .40)
    M.cal(kemence, TEMA_B, 20 * o, .62, .42, .45, .75)
    M.cal(kaval, TEMA_B, 20 * o, .34, .62, .55, .55, okt=2)
    M.cal(boru, 'D3:3 | F3:3 | G3:3 | A3:3 | F3:3 | C3:3 | A3:3 | D3:3', 20 * o, .42, .5, .8, .35, ad=3)
    M.cal(boru, TEMA_A, 28 * o, .52, .48, .75, .50, ad=3)
    M.cal(kemence, TEMA_A, 28 * o, .46, .38, .45, .7, okt=2)
    ritim(M, 'D..k.kt..k..', 12 * o, 8, BENDIR, .50)
    ritim(M, 'D..k.kt.ktk.', 20 * o, 16, BENDIR, .62)
    ritim(M, 'b...........', 28 * o, 8, KOS, .42)
    M.koy(dem(M.r, hz('D2'), M.n / SR, M.n / SR), 0, .55, .5, .3, 0)
    return M.bitir()


def muzik_menu_yilbasi():
    """Ayni motifin kis senligi: re iyonyen, kucuk canlar, cingirak, koro."""
    M = Muzik(88, 3, 40, 202)
    o = 3
    A = 'D4:1.5 E4:.5 F#4:1 | A4:2 G4:1 | F#4:1.5 G4:.5 E4:1 | D4:2 A3:1 | F#4:1 E4:.5 F#4:.5 G4:1 | B4:1.5 A4:.5 G4*:1 | F#4:1 G4:.5 E4:.5 C#4:1 | D4:3'
    B = 'A4:1.5 B4:.5 D5:1 | C#5:1 B4:1 A4:1 | B4:1.5 A4:.5 G4:1 | A4:3 | G4:1 A4:1 B4:1 | A4:1.5 G4:.5 F#4:1 | E4:1 F#4:.5 G4:.5 E4:1 | D4:3'
    ak, bk = ['D', 'D', 'Em', 'D', 'D', 'G', 'A', 'D'], ['D', 'A', 'G', 'D', 'G', 'D', 'A', 'D']
    gir = ['D', 'G', 'A', 'D']
    arpej(M, gir, 0, [0, 2, 3, 6, 3, 2], .5, .30)
    for k, (a, b) in enumerate(((ak, 4), (ak, 12), (bk, 20), (ak, 28))):
        arpej(M, a, b * o, [0, 1, 2, 3, 2, 1], .5, .30)
        zemin(M, a, b * o, yaylilar, (0, 1, 3) if k else (0, 1), .20 + .05 * k, guc=.30 + .08 * k)
    arpej(M, gir, 36 * o, [0, 2, 3, 6, 3, 2], .5, .30)
    M.cal(kaval, A, 4 * o, .58, .58, .5, .55)
    M.cal(kemence, A, 12 * o, .60, .40, .45, .65)
    M.cal(kaval, B, 20 * o, .52, .60, .5, .65, okt=1)
    M.cal(kemence, 'F#4:3 | E4:3 | D4:3 | F#4:3 | D4:3 | D4:3 | C#4:3 | D4:3', 20 * o, .40, .38, .5, .55)
    M.cal(koro, 'F#3:3 | E3:3 | G3:3 | F#3:3 | G3:3 | F#3:3 | E3:3 | F#3:3', 20 * o, .55, .5, .8, .5, unlu='u')
    M.cal(boru, A, 28 * o, .44, .48, .75, .45, ad=3)
    M.cal(kaval, A, 28 * o, .40, .62, .5, .65, okt=2)
    M.cal(koro, 'D3:3 | D3:3 | E3:3 | D3:3 | D3:3 | G3:3 | E3:3 | D3:3', 28 * o, .60, .5, .8, .55, unlu='o')

    def canlar(metin, b, g):
        for v, f, s, _ in ezgi(metin):
            if f:
                M.koy(cancik(M.r, f * 2, 2.6), b * o + v, g * M.r.uniform(.8, 1.05), .30 + .4 * (v % 2), .8, .008)
    canlar('A5:1 F#5:1 D5:1 | B5:1 G5:1 D5:1 | C#6:1 A5:1 E5:1 | D6:3', 0, .42)
    canlar('D5:3 | A5:3 | G5:3 | F#5:3 | A5:3 | B5:3 | G5:1.5 E5:1.5 | D5:3', 12, .42)
    canlar('A5:1 -:1 D6:1 | C#6:1 -:1 A5:1 | B5:1 -:1 G5:1 | A5:1 F#5:1 D5:1 | G5:1 -:1 B5:1 | A5:1 -:1 F#5:1 | E5:1 -:1 G5:1 | F#5:1 D5:2', 20, .36)
    canlar('D5:1.5 E5:.5 F#5:1 | A5:2 G5:1 | F#5:1.5 G5:.5 E5:1 | D5:3 | F#5:1 E5:.5 F#5:.5 G5:1 | B5:1.5 A5:.5 G5:1 | F#5:1 G5:.5 E5:.5 C#5:1 | D5:3', 28, .34)
    canlar('D6:1 B5:1 G5:1 | A5:1 F#5:1 D5:1 | E5:1 G5:1 C#6:1 | D6:3', 36, .42)
    ritim(M, 'Z.z.z.', 12 * o, 8, CANLI, .55)
    ritim(M, 'Z.z.z.', 20 * o, 16, CANLI, .70)
    ritim(M, 'D..k.kt..k..', 12 * o, 24, BENDIR, .42)
    return M.bitir()


# ---------------------------------------------------------------- sefer haritasi
def muzik_dunya_0():
    """Yolculuk I: sakin, la eolyen; kopuz, kaval, sonra kemence."""
    M = Muzik(72, 4, 26, 211)
    o = 4
    A = 'A4:2 B4:1 C5:1 | E5:3 D5:1 | C5:1.5 B4:.5 A4:1 G4:1 | A4:4 | C5:2 D5:1 E5:1 | G5:2 E5*:1 D5:1 | E5:1.5 D5:.5 B4:2 | A4:4'
    B = 'E5:1 D5:1 C5:2 | D5:1 C5:1 B4:2 | C5:1 B4:1 A4:1 G4:1 | B4:4 | A4:2 C5:2 | B4:2 G4:2 | A4:1 B4:.5 C5:.5 B4*:1 G4:1 | A4:4'
    ak, bk = ['Am', 'Em', 'F', 'Am', 'C', 'G', 'Em', 'Am'], ['Am', 'G', 'F', 'Em', 'F', 'G', 'Em', 'Am']
    des = [0, None, 1, 2, None, 3, 2, None]
    arpej(M, ['Am', 'Am'], 0, des, .5, .32)
    for k, (a, b) in enumerate(((ak, 2), (bk, 10), (ak, 18))):
        arpej(M, a, b * o, des if k != 1 else [0, 1, 2, 3, 2, 1, 2, None], .5, .30)
        zemin(M, a, b * o, yaylilar, (0, 1), .22 + .04 * k, guc=.28)
    M.cal(kaval, A, 2 * o, .56, .60, .6, .45)
    M.cal(kemence, B, 10 * o, .52, .40, .55, .55)
    M.cal(kaval, A, 18 * o, .46, .62, .6, .50)
    M.cal(kemence, 'E4:4 | G4:4 | F4:4 | E4:4 | G4:4 | B4:4 | G4:4 | E4:4', 18 * o, .34, .38, .6, .45)
    ritim(M, 'd.......k.......', 10 * o, 16, BENDIR, .34)
    return M.bitir()


def muzik_dunya_1():
    """Yolculuk II: re pentatonik, at yuruyusu kopuz deseni, bozkir havasi."""
    M = Muzik(88, 4, 28, 212)
    o = 4
    A = 'A4:1.5 C5:.5 D5:2 | C5:1 A4*:1 G4:2 | F4:1 G4:1 A4:1 C5:1 | A4:4 | D5:1.5 C5:.5 A4:1 G4:1 | F4:1.5 G4:.5 A4:2 | G4:1 F4:.5 D4:.5 C4:1 D4:1 | D4:4'
    B = 'D5:1 F5:1 G5:2 | F5:1 D5*:1 C5:2 | D5:1.5 C5:.5 A4:1 C5:1 | D5:4 | F5:1 G5:1 A5:2 | G5:1 F5:1 D5:2 | C5:1 A4:1 C5:1 G4*:1 | A4:4'
    ak, bk = ['Dm', 'C', 'F', 'Dm', 'Dm', 'F', 'C', 'Dm'], ['Dm', 'F', 'Am', 'Dm', 'F', 'Gm', 'C', 'Am']
    des = [0, None, 1, 2, 0, None, 2, 1]
    arpej(M, ['D5'] * 2, 0, des, .5, .32, .45, .6)
    for a, b in ((ak, 2), (bk, 10), (ak, 18)):
        arpej(M, a, b * o, des, .5, .30, .45, .58)
    arpej(M, ['D5'] * 2, 26 * o, des, .5, .32, .45, .6)
    M.cal(kemence, A, 2 * o, .56, .42, .5, .6)
    M.cal(kaval, B, 10 * o, .46, .62, .6, .5)
    M.cal(kemence, A, 18 * o, .50, .42, .5, .65)
    M.cal(kaval, 'D5:4 | E5:2 G5:2 | F5:4 | D5:4 | A5:4 | F5:4 | E5:2 G5:2 | D5:4', 18 * o, .30, .64, .7, .40)
    zemin(M, bk + ak, 10 * o, yaylilar, (0, 1), .20, guc=.3)
    ritim(M, 'd..k..t.d..k..k.', 2 * o, 24, BENDIR, .36)
    M.koy(dem(M.r, hz('D2'), M.n / SR, M.n / SR), 0, .42, .5, .3, 0)
    return M.bitir()


def muzik_dunya_yilbasi():
    """Kis yolculugu: sol miksolidyen, agir uc vuruslu, canli ve sicak."""
    M = Muzik(92, 3, 36, 213)
    o = 3
    A = 'B4:1 A4:.5 B4:.5 D5:1 | E5:1.5 D5:.5 B4:1 | C5:1 B4:.5 A4:.5 G4:1 | A4:3 | B4:1 A4:.5 B4:.5 D5:1 | G5:1.5 E5:.5 D5*:1 | C5:1 A4:1 F4:1 | G4:3'
    B = 'E5:1.5 D5:.5 C5:1 | D5:1.5 C5:.5 B4:1 | C5:1 B4:1 A4:1 | B4:2 G4:1 | C5:1 D5:.5 E5:.5 G5:1 | F5:1 E5:1 D5:1 | B4:1 C5:.5 A4:.5 F4:1 | G4:3'
    ak, bk = ['G', 'G', 'C', 'F', 'G', 'C', 'F', 'G'], ['C', 'G', 'F', 'G', 'C', 'F', 'F', 'G']
    des = [0, 2, 3, 1, 3, 2]
    arpej(M, ['G', 'F'], 0, des, .5, .30)
    for k, (a, b) in enumerate(((ak, 2), (bk, 10), (ak, 18), (bk, 26))):
        arpej(M, a, b * o, des, .5, .30)
        zemin(M, a, b * o, yaylilar, (0, 1), .20 + .02 * k, guc=.3)
    arpej(M, ['G', 'G'], 34 * o, des, .5, .30)
    M.cal(kaval, A, 2 * o, .50, .60, .55, .5)
    M.cal(kemence, B, 10 * o, .50, .40, .5, .55)
    M.cal(kaval, A, 18 * o, .46, .60, .55, .55)
    M.cal(kemence, 'G4:3 | B4:3 | E4:3 | F4:3 | D4:3 | G4:3 | F4:3 | D4:3', 18 * o, .34, .38, .6, .45)
    M.cal(kemence, B, 26 * o, .40, .40, .5, .55)
    M.cal(kaval, B, 26 * o, .30, .62, .6, .45, okt=1)
    for b, metin, g in ((0, 'D6:1 B5:1 G5:1 | C6:1 A5:1 F5:1', .34), (10, 'G5:3 | D5:3 | A5:3 | B5:3 | E5:3 | F5:3 | D5:3 | G5:3', .34),
                        (18, 'B5:1 -:1 E6:1 | D6:1 -:1 B5:1 | C6:1 -:1 G5:1 | A5:3 | B5:1 -:1 G6:1 | E6:1 -:1 D6:1 | C6:1 A5:1 F5:1 | G5:3', .28), (34, 'D6:1 B5:1 G5:1 | D5:1 G5:1 B5:1', .34)):
        for v, f, s, _ in ezgi(metin):
            if f:
                M.koy(cancik(M.r, f, 2.6), b * o + v, g, .30 + .4 * (v % 2), .8, .008)
    ritim(M, 'z...z.', 10 * o, 24, CANLI, .45)
    ritim(M, 'd..k..', 10 * o, 24, BENDIR, .32)
    return M.bitir()


# ---------------------------------------------------------------- savas (iki katman ayni tempo ve boyda: capraz gecis)
SAVAS_KOK = ['D3', 'D3', 'Bb2', 'C3', 'D3', 'D3', 'F3', 'C3']
SAVAS_AK = ['Dm', 'Dm', 'Bb', 'C', 'Dm', 'Dm', 'F', 'C']
SAVAS_1 = 'D4:1.5 E4:.5 F4:2 | A4:3 G4:1 | F4:1 G4:.5 F4:.5 D4:2 | E4:4 | D4:1.5 E4:.5 F4:1 A4:1 | D5:3 C5:1 | A4:2 C5:2 | G4:2 E4:2'
SAVAS_2 = 'A4:1 Bb4:1 A4:1 G4:1 | A4:2 D4:2 | D5:1 C5:.5 Bb4:.5 A4:2 | G4:4 | F4:1 G4:1 A4:1 C5:1 | D5:2 A4:2 | C5:1 A4:1 F4:1 A4:1 | G4:2 A4:2'


def _ostinato(M, g, guc, olcu):
    des = [1, 1, 1.5, 1, 1.6, 1.5, 1.3333, 1.5]
    for b in range(olcu):
        f = hz(SAVAS_KOK[b % 8])
        for i, d in enumerate(des):
            M.koy(yay_kisa(M.r, f * d, .24, guc * (1.15 if i in (0, 3, 6) else .8)), b * 4 + i * .5, g, .42 + .16 * (i % 2), .30, .004)


def muzik_savas():
    """Savas, alt katman: ostinato, dem, seyrek kos, kemence."""
    M = Muzik(112, 4, 32, 221)
    _ostinato(M, .95, .60, 32)
    ritim(M, 'B.....b...b.....', 0, 32, KOS, .50)
    ritim(M, 'D..kt.k.D.k.t.kk', 8 * 4, 24, BENDIR, .36)
    for b in range(0, 32, 8):
        zemin(M, SAVAS_AK, b * 4, yaylilar, (0, 1), .26, guc=.35)
    M.cal(kemence, SAVAS_2, 16 * 4, .50, .40, .45, .7)
    M.cal(boru, 'D3:8 | Bb2:4 | C3:4 | D3:8 | F3:4 | C3:4', 24 * 4, .42, .5, .7, .4, ad=3)
    for b in range(0, 16):
        f = hz(SAVAS_KOK[b % 8])
        for i in (0, 1.5, 3):
            M.koy(kopuz(M.r, f, .9, .8), b * 4 + i, .26, .6, .2)
    M.koy(dem(M.r, hz('D2'), M.n / SR, M.n / SR), 0, .60, .5, .2, 0)
    return M.bitir(1.2)


def muzik_savas_yogun():
    """Savas, ust katman: tam davul takimi, borular, koro, tiz kemence."""
    M = Muzik(112, 4, 32, 222)
    _ostinato(M, 1.0, .85, 32)
    ritim(M, 'B..b..B...b.B.b.', 0, 32, KOS, .62)
    ritim(M, 'C.ccC.c.C.ccC.cc', 0, 32, KOS, .50, .62)
    ritim(M, 'S.s.s.S.s.s.S.ss', 16 * 4, 16, CANLI, .42, .38)
    ritim(M, 'x.x.X.x.x.x.X.x.', 0, 32, CANLI, .45, .60)
    M.cal(boru, SAVAS_1, 0, .74, .46, .55, .85, ad=4)
    M.cal(boru, SAVAS_1, 16 * 4, .70, .46, .55, .92, ad=4)
    M.cal(boru, 'F3:4 | F3:4 | D3:4 | G3:4 | A3:4 | A3:4 | C4:4 | G3:4', 16 * 4, .50, .60, .6, .8, ad=3)
    M.cal(kemence, SAVAS_2, 8 * 4, .56, .36, .4, .9, okt=2)
    M.cal(boru, SAVAS_2, 24 * 4, .66, .48, .55, .9, ad=4)
    M.cal(kemence, SAVAS_2, 24 * 4, .42, .36, .4, .9, okt=2)
    for b in (8, 24):
        zemin(M, SAVAS_AK, b * 4, koro, (0, 1, 3), .52, unlu='a', guc=.75)
    for b in (0, 16):
        zemin(M, SAVAS_AK, b * 4, koro, (0, 1), .36, unlu='o', guc=.6)
    for b in range(0, 32, 8):
        zemin(M, SAVAS_AK, b * 4, yaylilar, (0, 1, 3), .26, guc=.7, atak=.15)
        for i in range(12):                                     # olcu sonu davul yuvarlamasi
            M.koy(davul_cubuk(M.r, .4 + .06 * i), b * 4 + 29 + i * .25, .60, .62, .3)
    M.koy(dem(M.r, hz('D2'), M.n / SR, M.n / SR), 0, .55, .5, .2, 0)
    return M.bitir(1.5)


def muzik_kusatma():
    """Kusatma: agir, frigyen; kos adimlari, pes borular, ors vurusu."""
    M = Muzik(76, 4, 24, 231)
    ak = ['Dm', 'Eb', 'Dm', 'Cm', 'Dm', 'Eb', 'Gm', 'D5']
    E1 = 'D3:2 F3:2 | Eb3:3 D3:1 | A3:2 G3:1 F3:1 | G3:4 | D3:2 F3:1 A3:1 | Bb3:3 A3:1 | G3:2 Bb3:2 | A3:4'
    E2 = 'A4:2 Bb4:2 | G4:3 F4:1 | A4:1 F4:1 D4:2 | Eb4:4 | F4:1.5 G4:.5 A4:2 | Bb4:2 G4:1 Eb4:1 | D4:1 G4:1 F4:1 Eb4:1 | D4:4'
    ritim(M, 'B.....b.B...b.b.', 0, 24, KOS, .74)
    ritim(M, '....C.......C.cc', 8 * 4, 16, KOS, .50, .62)
    ritim(M, '........a.......', 0, 24, CANLI, .60, .66, .7)
    for b in (0, 8, 16):
        zemin(M, ak, b * 4, yaylilar, (-1, 0, 1), .30, guc=.45)
        zemin(M, ak, b * 4, koro, (0, 1), .34 + .010 * b, unlu='o', guc=.5)
    M.cal(boru, E1, 0, .66, .45, .7, .6, ad=4)
    M.cal(kemence, E2, 8 * 4, .56, .42, .55, .7)
    M.cal(boru, E1, 16 * 4, .74, .45, .7, .8, ad=4)
    M.cal(kemence, E2, 16 * 4, .46, .40, .5, .8, okt=1)
    M.koy(dem(M.r, hz('D2'), M.n / SR, M.n / SR), 0, .70, .5, .3, 0)
    return M.bitir(1.3)


def muzik_sehir():
    """Sehir / pazar: 6/8 oyun havasi, sol miksolidyen."""
    M = Muzik(276, 6, 48, 241)
    o = 6
    A = 'G4:2 A4:1 B4:2 D5:1 | C5:2 B4*:1 A4:3 | B4:2 C5:1 D5:2 E5:1 | D5:3 B4:3 | C5:2 B4:1 A4:2 G4:1 | F4:2 G4:1 A4:3 | B4:1 A4:1 G4:1 A4:2 F4:1 | G4:6'
    B = 'D5:2 D5*:1 E5:2 D5:1 | C5:2 A4:1 C5:3 | B4:2 B4*:1 C5:2 B4:1 | A4:3 F4:3 | D5:2 E5:1 F5:2 E5:1 | D5:2 C5:1 B4:3 | C5:1 B4:1 A4:1 B4:1 A4:1 F4:1 | G4:6'
    ak, bk = ['G', 'F', 'G', 'G', 'C', 'F', 'F', 'G'], ['G', 'F', 'G', 'F', 'Dm', 'G', 'F', 'G']
    sira = ((A, ak, 0), (A, ak, 8), (B, bk, 16), (B, bk, 24), (A, ak, 32), (B, bk, 40))
    for k, (e, a, b) in enumerate(sira):
        arpej(M, a, b * o, [0, None, 2, 1, None, 3], 1, .32, .42, .6, .25)
        cal_ = kaval if k in (0, 2, 5) else kemence
        M.cal(cal_, e, b * o, .52, .60 if cal_ is kaval else .40, .35, .65, bag=.92)
        if k in (1, 3, 4):
            M.cal(kopuz, e, b * o, .30, .52, .3, .8)
        if k in (4, 5):
            M.cal(kaval, e, b * o, .32, .64, .4, .6, bag=.9, okt=1 if cal_ is kemence else 2)
    ritim(M, 'D.kt.k', 0, 48, BENDIR, .50)
    ritim(M, 'x.xX.x', 8 * o, 40, CANLI, .50, .62)
    M.koy(dem(M.r, hz('G2'), M.n / SR, M.n / SR), 0, .40, .5, .2, 0)
    return M.bitir()


def muzik_kartopu():
    """Kar topu savasi: muzip, hafif; kopuz, kaval, takoz ve kucuk canlar."""
    M = Muzik(132, 4, 24, 251)
    o = 4
    A = 'G4:.5 E4:.5 G4:.5 C5:.5 B4:.5 G4:.5 A4:1 | F4:.5 D4:.5 F4:.5 B4:.5 A4:.5 F4:.5 G4:1 | E4:.5 G4:.5 C5:.5 E5:.5 D5:.5 C5:.5 A4:.5 B4:.5 | C5:1 G4:1 C5:1 -:1'
    B = 'A4:1 A4:.5 B4:.5 C5:1 A4:1 | G4:1 G4:.5 A4:.5 B4:1 G4:1 | F4:.5 A4:.5 D5:.5 C5:.5 B4:.5 A4:.5 G4:.5 F4:.5 | E4:1 D4:1 G4:1 -:1'
    ak, bk = ['C', 'G', 'C', 'C'], ['F', 'Em', 'Dm', 'G']
    for k, (e, a, b) in enumerate(((A, ak, 0), (A, ak, 4), (B, bk, 8), (A, ak, 12), (B, bk, 16), (A, ak, 20))):
        arpej(M, a, b * o, [0, 3, 1, 3, 0, 3, 2, 3], .5, .30, .42, .6, .2)
        M.cal(kaval if k % 2 == 0 else kopuz, e, b * o, .90 if k % 2 == 0 else .50, .60, .30, .7, bag=.62 if k % 2 == 0 else 1)
        if k in (3, 5):
            M.cal(kaval, e, b * o, .36, .62, .35, .7, bag=.6, okt=2)
        if k in (1, 4, 5):
            M.cal(kemence, e, b * o, .30, .38, .3, .6, bag=.7)
        if k >= 2:
            for v, f, s, _ in ezgi(e):
                if f and v % 1 == 0:
                    M.koy(cancik(M.r, f * 2, 1.6), b * o + v, .26, .35 + .3 * (v % 2), .6, .006)
    ritim(M, 'o..o..o.o..o.oo.', 4 * o, 20, CANLI, .62, .66)
    ritim(M, 'D..kt...D.k.t.k.', 0, 24, BENDIR, .42)
    ritim(M, 'z...z...z...z...', 8 * o, 16, CANLI, .50)
    return M.bitir()


# ---------------------------------------------------------------- dongusuz parcalar
def muzik_zafer():
    M = Muzik(100, 3, 14, 261, False)
    o = 3
    M.cal(boru, 'D4:.5 D4:.25 D4:.25 A4:.5 D4:.5 F#4:.5 A4:.5 | D5:3', 0, .86, .46, .6, .9, ad=4)
    M.cal(boru, '-:1 F#3:2 | A3:3', 0, .5, .58, .6, .8, ad=3)
    A = 'D4:1.5 E4:.5 F#4:1 | A4:2 G4:1 | F#4:1.5 G4:.5 E4:1 | D4:2 A4:1 | B4:1.5 C#5:.5 D5:1 | E5:2 D5:1 | C#5:1 B4:.5 A4:.5 C#5:1 | D5:3'
    ak = ['D', 'D', 'Em', 'D', 'G', 'A', 'A', 'D']
    M.cal(boru, A, 2 * o, .76, .46, .6, .85, ad=4)
    M.cal(kemence, A, 2 * o, .46, .38, .5, .85, okt=1)
    zemin(M, ak, 2 * o, koro, (0, 1, 3), .56, unlu='a', guc=.75)
    zemin(M, ak, 2 * o, yaylilar, (0, 1, 3), .30, guc=.7)
    M.cal(boru, 'D5:3 | D5:3', 10 * o, .80, .46, .7, .95, ad=4)
    zemin(M, ['G', 'D'], 10 * o, koro, (0, 1, 3), .60, unlu='a', guc=.8)
    zemin(M, ['D'], 12 * o, koro, (-1, 0, 1, 3), .60, unlu='a', guc=.8, olcu=1.6)
    M.cal(boru, 'F#4:4.5', 12 * o, .70, .5, .7, .9, ad=4)
    ritim(M, 'B.b.C.B.ccC.', 2 * o, 10, KOS, .56)
    for i in range(8):
        M.koy(davul_cubuk(M.r, .4 + .08 * i), 1 * o + 1 + i * .25, .6, .6)
    M.koy(kos(M.r), 12 * o, .9, .5, .6)
    M.koy(buyuk_can(M.r, hz('D4')), 12 * o, .8, .5, .8)
    return M.bitir(1.4)


def muzik_yenilgi():
    M = Muzik(58, 4, 6, 262, False, 5.0)
    M.cal(kemence, 'A4:1.5 Bb4*:.5 A4:1 F4:1 | G4:2 F4:1 E4:1 | F4:1.5 E4:.5 D4:2 | -:1 D4:1 Eb4:1 D4:1 | C4:1.5 D4:.5 A3:2 | D4:4', 0, .74, .46, .75, .7)
    zemin(M, ['Dm', 'C', 'Bb', 'Gm', 'A5', 'Dm'], 0, yaylilar, (-1, 0, 1), .32, guc=.35)
    M.cal(boru, '-:16 | A2:4 | D3:4', 0, .55, .5, .9, .35, ad=3)
    M.cal(koro, '-:8 | D3:4 | G3:4 | E3:4 | D3:5', 0, .50, .5, .9, .4, unlu='o')
    for b in (0, 4, 8, 12, 16, 18, 20):
        M.koy(kos(M.r, .8, 47), b, .60, .5, .7)
    M.koy(buyuk_can(M.r, hz('A3')), 8, .5, .5, .9)
    M.koy(buyuk_can(M.r, hz('A3')), 20, .5, .5, .9)
    return M.bitir(1.2)


def muzik_krallik():
    """Kurulus: re majorde gorkemli koral, bVII ile eski zaman rengi; ~47 sn."""
    M = Muzik(69, 3, 18, 263, False, 6.5)
    o = 3
    A = 'D4:1.5 E4:.5 F#4:1 | A4:2 G4:1 | F#4:1.5 G4:.5 E4:1 | D4:3 | F#4:1.5 G4:.5 A4:1 | D5:2 C5:1 | B4:1 A4:1 G4:1 | A4:3'
    B = 'D5:2 E5:1 | F#5:2 D5:1 | C5:1 D5:1 E5:1 | D5:2 A4:1 | B4:1.5 C#5:.5 D5:1 | E5:1 D5:1 B4:1 | A4:1 B4:.5 A4:.5 C#5:1 | D5:6'
    ak, bk = ['D', 'D', 'Em', 'D', 'D', 'C', 'G', 'A'], ['D', 'Bm', 'C', 'D', 'G', 'Em', 'A', 'D']
    M.cal(boru, 'D4:1 A3:.5 D4:.5 A4:1 | A4:1 D4:.5 A4:.5 D5:1', 0, .66, .46, .8, .7, ad=3)
    for i in range(24):
        M.koy(kos(M.r, .10 + .035 * i, 52), i * .25, .5, .5, .4)
    zemin(M, ak, 2 * o, yaylilar, (0, 1, 3), .36, guc=.5)
    zemin(M, ak, 2 * o, koro, (0, 1), .46, unlu='o', guc=.5)
    M.cal(boru, A, 2 * o, .72, .46, .7, .7, ad=4)
    M.cal(boru, 'F#3:3 | F#3:3 | G3:3 | F#3:3 | A3:3 | G3:3 | D3:3 | E3:3', 2 * o, .46, .58, .7, .55, ad=3)
    arpej(M, ak, 2 * o, [0, 1, 2, 3, 2, 1], .5, .26)
    ritim(M, 'B.......b...', 2 * o, 8, KOS, .50)
    zemin(M, bk, 10 * o, yaylilar, (-1, 0, 1, 3), .40, guc=.8)
    zemin(M, bk, 10 * o, koro, (0, 1, 3), .66, unlu='a', guc=.85)
    M.cal(boru, B, 10 * o, .82, .46, .7, .95, ad=5)
    M.cal(kemence, B, 10 * o, .46, .36, .55, .9, okt=1)
    M.cal(boru, 'F#3:3 | D3:3 | E3:3 | F#3:3 | G3:3 | G3:3 | E3:3 | F#3:3', 10 * o, .54, .60, .7, .8, ad=4)
    ritim(M, 'B...b.B.C.cc', 10 * o, 8, KOS, .60)
    ritim(M, '....S.....ss', 10 * o, 7, CANLI, .36, .4)
    zemin(M, ['D'], 17 * o, koro, (-1, 0, 1, 3), .60, unlu='a', guc=.85, olcu=2)             # son akor uzar
    zemin(M, ['D'], 17 * o, yaylilar, (0, 1, 3), .36, guc=.8, olcu=2)
    for b, n in ((2, 'D4'), (10, 'D4'), (12, 'C4'), (14, 'G4'), (16, 'A4'), (17, 'D4')):
        M.koy(buyuk_can(M.r, hz(n)), b * o, .62, .5, .9)
    M.koy(kos(M.r, 1.1, 48), 17 * o, .9, .5, .6)
    return M.bitir(1.35)


def zafer():
    """Kisa zafer isareti: boru + davul + tezahurat."""
    M = Muzik(112, 4, 2, 264, False, 3.2)
    M.cal(boru, 'D4:.5 D4:.25 D4:.25 F#4:.5 A4:.5 D5:1 A4:.5 C#5:.5 | D5:3', 0, .90, .44, .6, .95, ad=4)
    M.cal(boru, '-:2 F#3:1 E3:1 | F#3:3', 0, .60, .58, .6, .85, ad=4)
    for v, g in ((0, .8), (1, .6), (1.5, .6), (2, .9), (3, .7), (3.5, .7), (4, 1.1)):
        M.koy(kos(M.r, g), v, .8, .5, .5)
    x = zafer_tezahurat(M.r, 0)
    M.koy(norm(x), 3.6, .20, .5, .3)
    return M.bitir(1.4)


def yenilgi():
    M = Muzik(66, 4, 2, 265, False, 3.2)
    M.cal(boru, 'A3:1 G3:1 F3:1 E3:1 | D3:3.5', 0, .84, .46, .9, .6, ad=4)
    M.cal(boru, 'D3:1 C3:1 Bb2:1 A2:1 | D2:3.5', 0, .60, .56, .9, .5, ad=3)
    zemin(M, ['Dm', 'Dm'], 0, yaylilar, (-1, 0, 1), .34, guc=.35)
    for v in (0, 2, 4, 5.5):
        M.koy(kos(M.r, 1, 46), v, .8, .5, .7)
    return M.bitir(1.3)


# ---------------------------------------------------------------- boru ve davul isaretleri (mono, vadide yankili)
def isaret(calinan, kok, r, guc=.9, ad=3, davul=(), ikinci=None):
    """calinan: [(yarim ses, sure)]; davul: [(an, guc)]; ikinci: alttan esligin yarim ses farki."""
    o = np.zeros(ornek(sum(s for _, s in calinan) + 1.0))
    t = 0.0
    for y, s in calinan:
        if y is not None:
            f = kok * 2 ** (y / 12)
            koy(o, boru(r, f, s * 1.02, guc, ad), ornek(t))
            if ikinci is not None:
                koy(o, boru(r, f * 2 ** (ikinci / 12), s * 1.02, guc * .8, 2), ornek(t), .6)
        t += s
    for a, g in davul:
        koy(o, kos(r, g), ornek(a), .55)
    return yanki(doyur(o, 1.5), 'vadi', 1.15, 3)


BORU = dict(
    boru_hucum=([(0, .16), (0, .16), (7, .20), (0, .16), (7, .20), (12, 1.05)], [(0, .7), (.32, .7), (.68, .8), (.88, 1)], -5),
    boru_takip=([(0, .22), (4, .22), (7, .60)], [(0, .5), (.44, .7)], None),
    boru_cekil=([(7, .30), (4, .30), (0, .28), (-5, .80)], [(0, .6), (.6, .6), (.88, .8)], None),
    boru_dur=([(5, .16), (None, .06), (5, .60)], [(0, .8), (.22, .9)], None),
    boru_ilerle=([(0, .20), (0, .16), (7, .70)], [(0, .6), (.36, .7), (.71, .7)], None),
    boru_duzen=([(0, .16), (5, .16), (0, .16), (5, .42)], [], None),
    boru_ates=([(7, .12), (7, .12), (12, .45)], [], None),
    boru_ateskes=([(12, .16), (7, .45)], [(.16, .5)], None),
    boru_kusatma=([(0, .60), (3, .30), (1, .30), (0, 1.3)], [(0, 1), (.6, .7), (.9, .7), (1.2, 1), (1.9, .8)], -12))


def boru_isareti(ad, i):
    r = np.random.RandomState(300 + i * 17)
    calinan, davul, ikinci = BORU[ad]
    kok = [233.08, 220.0][i % 2]
    return isaret(calinan, kok, r, .80 if ad in ('boru_duzen', 'boru_takip') else .95, 3, davul if i % 2 == 0 else (), ikinci)


def boru_dusman(i):
    """Dusman: uzun, pes, yarim ses surtunmeli karnay."""
    r = np.random.RandomState(340 + i * 13)
    m = [[(0, .55), (1, .32), (0, 1.5)], [(0, .25), (0, .25), (1, .40), (-2, 1.4)], [(0, .9), (3, .35), (1, 1.2)]][i % 3]
    return isaret(m, 110.0 * [1, .944, 1.06][i % 3], r, 1.0, 4, [(0, 1), (.55, .8), (.9, 1), (1.45, .8)], 0.0 if i == 1 else -12)


DAVUL = dict(davul_hucum=[(0, .7), (.28, .7), (.52, .8), (.74, .85), (.93, .9), (1.10, .95), (1.25, 1), (1.40, 1.15)],
             davul_ilerle=[(0, 1), (.5, .7), (.75, .6), (1.0, 1), (1.5, .7), (1.75, .6), (2.0, 1.1)],
             davul_dur=[(0, 1), (.30, 1.1)],
             davul_cekil=[(0, 1), (.16, .7), (.5, .9), (.66, .6), (1.05, .8), (1.7, 1)],
             davul_takip=[(0, .8), (.25, .6), (.5, 1)])


def davul_isareti(ad, i):
    r = np.random.RandomState(360 + i * 11)
    o = np.zeros(ornek(3.6))
    for t, g in DAVUL[ad]:
        koy(o, kos(r, g), ornek(t + r.uniform(-.006, .006)))
        koy(o, davul_cubuk(r, g), ornek(t + r.uniform(0, .008)), .5)
    o = suz(doyur(o, 1.5), [('raf', 240, .7, 9)])                 # deri ve cubuk sesi kucuk hoparlorde de duyulsun
    return yanki(doyur(o, 1.2), 'vadi', 1.1, 2)


# ---------------------------------------------------------------- arayuz ezgicikleri (mono)
def _kisa(vurus, bpm, *cizgiler):
    M = Muzik(bpm, 4, 1, 270, False, 1.8)
    M.n = ornek(vurus * M.v + 1.8)
    M.kuru, M.islak = np.zeros((M.n, 2)), np.zeros((M.n, 2))
    for calgi, m, g, k in cizgiler:
        if calgi is cancik:
            for v, f, s, _ in ezgi(m):
                if f:
                    M.koy(cancik(M.r, f, 1.6), v, g, .5, .5, 0)
        else:
            M.cal(calgi, m, 0, g, .5, .5, k)
    return M


def gorev():
    """Gorev alindi / tamam: parsomen + uc notali kopuz."""
    M = _kisa(3, 132, (kopuz, 'D4:.5 A4:.5 D5:2', .7, .8), (kaval, '-:1 D5:1.6', .35, .5))
    M.koy(norm(sayfa(M.r)) * .10, 0, 1, .5, .2)
    return M.bitir().mean(1)


def seviye():
    """Seviye atlama: yukselen motif, can."""
    M = _kisa(4, 138, (kopuz, 'D4:.5 E4:.5 F#4:.5 A4:.5 D5:2', .7, .85), (boru, '-:2 A3:2', .40, .6), (boru, '-:2 D4:2', .5, .65), (cancik, '-:2 D6:1 A6:1', .45, .5))
    return M.bitir().mean(1)


def fetih():
    """Yerlesim ele gecirildi: boru cagrisi, kapi, davul."""
    M = _kisa(6, 104, (boru, 'D4:.5 D4:.25 D4:.25 A4:1 F#4:.5 A4:.5 D5:2.5', .85, .95), (boru, 'D3:2 A3:1 D3:2.5', .5, .8))
    for v in (0, 1, 2, 3):
        M.koy(kos(M.r, .9), v, .7, .5, .4)
    return M.bitir(1.3).mean(1)


def bildirim(i):
    return _kisa(1.5, 150, (kopuz, ['A4:.5 D5:1', 'D5:.5 A4:1'][i % 2], .7, .6), (cancik, [('-:.5 D6:1'), ('-:.5 A5:1')][i % 2], .18, .5)).bitir().mean(1)


def hata(i):
    r = np.random.RandomState(380 + i)
    return topla(kopuz(r, hz('D3'), .5, .8), geciktir(kopuz(r, hz(['Eb3', 'C3'][i % 2]), .5, .7), .09), tahta(r, 190, .15) * .12)


DONGU = dict(muzik_menu=[muzik_menu], muzik_menu_yilbasi=[muzik_menu_yilbasi], muzik_dunya=[muzik_dunya_0, muzik_dunya_1], muzik_dunya_yilbasi=[muzik_dunya_yilbasi],
             muzik_savas=[muzik_savas], muzik_savas_yogun=[muzik_savas_yogun], muzik_kusatma=[muzik_kusatma], muzik_sehir=[muzik_sehir], muzik_kartopu=[muzik_kartopu])
TEK = dict(muzik_zafer=muzik_zafer, muzik_yenilgi=muzik_yenilgi, muzik_krallik=muzik_krallik, zafer=zafer, yenilgi=yenilgi)
