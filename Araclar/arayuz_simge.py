"""Tek renk simgeler (beyaz maske, arayuzde boyanir). Ad -> cizim islevi."""
import math

from arayuz_arma import cift
from arayuz_cizim import *

S = {}


def s(f):
    S[f.__name__] = f
    return f


def ok(m, x0, y0, x1, y1, kal=7, bas=17):
    """Uclu ok."""
    a = math.atan2(y1 - y0, x1 - x0)
    c, z = math.cos(a), math.sin(a)
    bx, by = x1 - c * bas * .9, y1 - z * bas * .9
    m.cizgi([(x0, y0), (bx, by)], kal)
    m.sekil([(x1, y1), (bx - z * bas * .62, by + c * bas * .62), (bx + z * bas * .62, by - c * bas * .62)])


def yay(m, x, y, r, a0, a1, kal, dolu=255):
    m.cizgi([(x + r * math.cos(math.radians(a)), y + r * math.sin(math.radians(a))) for a in np.linspace(a0, a1, 40)], kal, dolu)


def _atbasi(m, k, dx, dy):
    from arayuz_arma import at
    p = Maske(m.w)
    at(p)
    b = int(p.im.width * k)
    m.im.paste(255, (int((50 - 50 * k + dx) * m.k), int((50 - 50 * k + dy) * m.k)), p.im.resize((b, b), Image.LANCZOS))


ATLI = '''M10 86 L17 86 L21 64 C28 68 40 68 50 65 L54 86 H61 L62 62 C67 57 69 51 70 45 L76 48 C80 50 85 50 88 47 L91 42 C90 36 85 31 79 27 L78 19 L72 25
  C64 28 58 35 55 43 C46 45 34 44 24 45 C16 46 11 52 10 60 C9 68 6 72 3 75 C8 76 12 73 14 69 Z'''


# ---------------------------------------------------------------- siniflar (eski adlar korunur: s_*)
@s
def s_hafif(m):
    m.daire(35, 58, 25).daire(35, 58, 20, dolu=0).daire(35, 58, 17).daire(35, 58, 5, dolu=0)
    m.cizgi([(52, 90), (80, 22)], 12, 0).cizgi([(52, 90), (80, 22)], 6.5)
    m.sekil('M70 12 C80 8 92 12 96 24 C97 33 94 40 88 44 C87 36 82 32 76 31 Z')


@s
def s_agir(m):
    m.sekil('M50 6 C62 14 75 17 88 17 V48 C88 70 72 86 50 95 C28 86 12 70 12 48 V17 C25 17 38 14 50 6 Z')
    m.sil('M50 15 C60 21 70 24 80 24.6 V48 C80 65 68 78 50 86 C32 78 20 65 20 48 V24.6 C30 24 40 21 50 15 Z')
    m.sekil('M45.5 21 H54.5 V44 H76 V53 H54.5 V80 L50 82 L45.5 80 V53 H24 V44 H45.5 Z')


@s
def s_mizrak(m):
    for a in (-24, 0, 24):
        k = dondur([(50, 97), (50, 30)], a, 50, 88)
        u = dondur(yol('M50 4 L58 22 L50 34 L42 22 Z')[0], a, 50, 88)
        m.cizgi(k, 10, 0).cizgi(k, 5).sekil(u)


@s
def s_okcu(m):
    l = egri('M28 8 C62 14 78 34 78 50 C78 66 62 86 28 92')
    m.cizgi(l, 8).cizgi([(28, 8), (28, 92)], 2.4)
    ok(m, 6, 50, 97, 50, 5, 18)
    m.sekil('M4 42 L16 50 L4 58 L10 50 Z')


@s
def s_suvari(m):
    _atbasi(m, .80, -8, 14)
    m.cizgi([(6, 52), (90, 12)], 10, 0).cizgi([(6, 52), (90, 12)], 5).sekil('M82 6 L99 6 L90 21 Z')


@s
def s_atliokcu(m):
    _atbasi(m, .74, -14, 16)
    l = egri('M56 6 C84 10 98 34 84 62')
    m.cizgi(l, 12, 0).cizgi([(56, 6), (84, 62)], 8, 0).cizgi(l, 6.5).cizgi([(56, 6), (84, 62)], 2.4)
    m.cizgi([(58, 44), (90, 24)], 4).sekil('M86 16 L99 18 L92 30 Z')


@s
def s_sancak(m):
    m.cizgi([(22, 96), (22, 6)], 6).daire(22, 6, 6)
    m.sekil('M26 12 C40 8 52 20 66 14 C76 10 84 12 92 15 L80 34 L92 54 C80 50 72 50 62 54 C50 58 40 48 26 54 Z')


@s
def s_komutan(m):
    m.sekil('M10 26 L31 44 L50 14 L69 44 L90 26 L82 72 H18 Z').sekil('M18 78 H82 V88 H18 Z')
    m.daire(10, 23, 6).daire(50, 11, 6.5).daire(90, 23, 6)


@s
def s_olu(m):
    m.sekil('M50 8 C74 8 88 24 88 45 C88 57 82 65 75 70 V82 C75 86 72 88 68 88 H32 C28 88 25 86 25 82 V70 C18 65 12 57 12 45 C12 24 26 8 50 8 Z')
    m.daire(33, 47, 11, 12, 0).daire(67, 47, 11, 12, 0).sil('M50 56 L57 69 H43 Z')
    for x in (37, 46, 54.5, 63):
        m.sil('M%s 77 H%s V90 H%s Z' % (x - 1.3, x + 1.6, x - 1.3))


# ---------------------------------------------------------------- kaynak ve durum
@s
def ik_xp(m):
    m.sekil(yildiz(50, 53, 46, 19))
    m.sil(yildiz(50, 53, 27, 11.2)).sekil(yildiz(50, 53, 17, 7))


@s
def ik_yildiz(m):
    m.sekil(yildiz(50, 53, 48, 20))


@s
def ik_itibar(m):
    # defne celengi icinde yildiz
    g = egri('M50 93 C24 91 9 70 12 44 C13 32 18 22 26 13')
    for k in (0, 1):
        m.cizgi(ayna(g) if k else g, 3.4)
        for t in range(3, 36, 4):
            (x, y), (x2, y2) = g[t], g[min(t + 1, 35)]
            a = math.degrees(math.atan2(y2 - y, x2 - x))
            for yan in (-1, 1):
                p = dondur(yol('M0 0 C3 -6 9 -8 15 -5 C11 2 5 3 0 0 Z')[0], a + yan * 38, 0, 0)
                p = [(x + u, y + v) for u, v in p]
                m.sekil(ayna(p) if k else p)
    m.sekil(yildiz(50, 47, 21, 8.6))


@s
def ik_moral(m):
    # yanan yurek yerine: mesale
    m.sekil('M50 4 C56 16 72 22 72 40 C72 52 63 58 50 58 C37 58 28 52 28 40 C28 30 35 26 37 17 C42 20 44 24 45 28 C49 21 51 13 50 4 Z')
    m.sil('M51 27 C54 34 61 37 61 45 C61 51 56 54 50 54 C44 54 39 51 39 45 C39 39 45 36 51 27 Z')
    m.sekil('M32 62 H68 L62 72 H38 Z').sekil('M43 75 H57 L54 97 H46 Z')


@s
def ik_yarali(m):
    # kan damlasi ve sargi
    m.sekil('M40 4 C52 24 70 42 70 62 C70 80 56 92 40 92 C24 92 10 80 10 62 C10 42 28 24 40 4 Z')
    m.cizgi(egri('M24 60 C24 70 30 78 38 80'), 4.6, 0)
    m.sekil('M66 50 H84 V62 H96 V80 H84 V92 H66 V80 H54 V62 H66 Z', 0)
    m.sekil('M70 54 H80 V66 H92 V76 H80 V88 H70 V76 H58 V66 H70 Z')


@s
def ik_hiz(m):
    # nal
    m.sekil('M50 6 C78 6 90 28 88 50 C87 68 80 82 74 92 L58 88 C66 76 71 62 71 48 C71 34 64 24 50 24 C36 24 29 34 29 48 C29 62 34 76 42 88 L26 92 C20 82 13 68 12 50 C10 28 22 6 50 6 Z')
    for x, y in ((21, 46), (25, 66), (30, 24), (50, 15), (70, 24), (79, 46), (75, 66)):
        m.daire(x, y, 3, dolu=0)


@s
def ik_maas(m):
    # kese
    m.sekil('M36 24 L28 8 C36 12 42 6 50 8 C58 6 64 12 72 8 L64 24 Z').sekil('M34 28 H66 V34 H34 Z')
    m.sekil('M36 38 H64 C80 50 88 64 86 78 C84 92 70 95 50 95 C30 95 16 92 14 78 C12 64 20 50 36 38 Z')
    m.daire(50, 67, 16, dolu=0).daire(50, 67, 12.5).daire(50, 67, 6.5, dolu=0)


@s
def ik_asker(m):
    # miğferli bas ve omuz
    m.sekil('M50 4 L56 12 C70 16 76 28 76 42 V58 L64 66 V46 H36 V66 L24 58 V42 C24 28 30 16 44 12 Z').sekil('M47 40 H53 V64 H47 Z')
    m.sekil('M36 70 L50 78 L64 70 C82 74 92 82 94 96 H6 C8 82 18 74 36 70 Z')


@s
def ik_can(m):
    m.sekil('M50 90 C22 70 8 54 8 34 C8 20 18 11 30 11 C39 11 46 16 50 24 C54 16 61 11 70 11 C82 11 92 20 92 34 C92 54 78 70 50 90 Z')


@s
def ik_nefes(m):
    m.sekil('M58 4 L18 56 H46 L38 96 L82 40 H54 Z')


@s
def ik_denge(m):
    # terazi benzeri durus
    m.cizgi([(50, 12), (50, 86)], 6).cizgi([(12, 26), (88, 26)], 6).sekil('M30 86 H70 V94 H30 Z').daire(50, 12, 7)
    for x in (18, 82):
        m.cizgi([(x, 26), (x - 13, 56)], 2.6).cizgi([(x, 26), (x + 13, 56)], 2.6).sekil('M%s 56 H%s C%s 72 %s 72 %s 56 Z' % (x - 17, x + 17, x + 15, x - 15, x - 17))


@s
def ik_kalkan(m):
    m.sekil('M50 6 C62 14 75 17 88 17 V48 C88 70 72 86 50 95 C28 86 12 70 12 48 V17 C25 17 38 14 50 6 Z')
    m.sil('M50 17 V84 C68 76 78 64 78 48 V26 C68 25 58 22 50 17 Z')


@s
def ik_ok(m):
    for dy in (-20, 0, 20):
        y = 50 + dy
        m.cizgi([(14, y), (80, y)], 4.4).sekil([(97, y), (78, y - 8.5), (83, y), (78, y + 8.5)])
        m.sekil([(4, y - 8), (18, y - 8), (24, y), (18, y + 8), (4, y + 8), (10, y)])


@s
def ik_at(m):
    from arayuz_arma import at
    at(m)


@s
def ik_nara(m):
    # savas borusu: kivrik boynuz
    m.sekil('M96 10 C98 48 78 86 34 90 C22 91 12 87 6 80 L12 73 C18 77 26 78 34 76 C56 71 66 48 66 20 C74 22 88 18 96 10 Z')
    m.sil('M69 25 C76 26 86 24 93 19 L92.6 24 C86 28.6 77 30.4 69 29.6 Z').cizgi([(22, 74), (24, 91)], 3, 0).cizgi([(56, 57), (68, 72)], 3, 0)
    for a in (-8, 14, 36):
        m.cizgi(dondur([(52, 8), (44, 0.5)], -a, 80, 40), 5)


@s
def ik_guc(m):
    from arayuz_arma import kamalar
    kamalar(m)


# ---------------------------------------------------------------- zaman ve hava
@s
def ik_gun(m):
    m.daire(50, 50, 21)
    for i in range(12):
        m.sekil(dondur([(50, 5), (54.5, 22), (45.5, 22)], i * 30))


@s
def ik_gece(m):
    m.daire(46, 52, 38).daire(62, 40, 32, dolu=0).sekil(yildiz(74, 26, 10, 4, 4)).sekil(yildiz(88, 52, 7, 2.8, 4)).sekil(yildiz(68, 60, 6, 2.4, 4))


@s
def ik_safak(m):
    m.daire(50, 62, 22).sil('M0 63 H100 V100 H0 Z').sekil('M4 66 H96 V72 H4 Z').sekil('M18 78 H82 V84 H18 Z')
    for a in (-70, -35, 0, 35, 70):
        m.sekil(dondur([(50, 18), (54.5, 34), (45.5, 34)], a, 50, 62))


BULUT = 'M24 74 C10 74 4 64 6 54 C8 44 17 39 26 41 C28 26 41 17 55 20 C67 22 74 31 75 41 C87 39 97 47 96 59 C95 69 87 74 77 74 Z'


@s
def hava_0(m):
    ik_gun(m)


@s
def hava_1(m):
    m.daire(68, 32, 17)
    for i in range(12):
        m.sekil(dondur([(68, 3), (71.4, 13), (64.6, 13)], i * 30, 68, 32))
    p = olcekle(yol(BULUT)[0], .86, 50, 50, -4, 12)
    m.cizgi(p + [p[0]], 7, 0).sekil(p)


@s
def hava_2(m):
    m.sekil(olcekle(yol(BULUT)[0], .94, 50, 50, 0, -14))
    for x, y in ((24, 70), (42, 76), (60, 70), (78, 76)):
        m.cizgi([(x, y), (x - 6, y + 17)], 5)


@s
def hava_3(m):
    m.sekil(olcekle(yol(BULUT)[0], .84, 50, 50, 0, -20))
    for y, a, b in ((66, 8, 80), (78, 20, 94), (90, 6, 72)):
        m.cizgi([(a, y), (b, y)], 5.6)


@s
def hava_4(m):
    m.sekil(olcekle(yol(BULUT)[0], .94, 50, 50, 0, -14))
    for x, y in ((24, 76), (50, 84), (76, 76)):
        kar_tanesi(m, x, y, 11, 3)


def kar_tanesi(m, x, y, r, kal):
    for i in range(6):
        a = i * 60
        m.cizgi(dondur([(x, y), (x, y - r)], a, x, y), kal)
        for k in (.62,):
            m.cizgi(dondur([(x - r * .26, y - r * (k + .24)), (x, y - r * k), (x + r * .26, y - r * (k + .24))], a, x, y), kal * .8)


@s
def ik_kar(m):
    kar_tanesi(m, 50, 50, 44, 6)
    for i in range(6):
        m.cizgi(dondur([(41, 27), (50, 35), (59, 27)], i * 60), 4.4)


@s
def ik_kar_topu(m):
    m.daire(56, 54, 34)
    for x, y, r in ((44, 42, 5), (64, 40, 4), (70, 58, 6), (50, 64, 4.4), (58, 76, 4)):
        yay(m, x, y, r, 20, 190, 2.8, 0)
    for x0, y0, x1, y1 in ((4, 34, 19, 40), (2, 54, 16, 55), (7, 74, 21, 69)):
        m.cizgi([(x0, y0), (x1, y1)], 4.6)


@s
def ik_saat(m):
    # kum saati
    m.sekil('M20 6 H80 V15 H20 Z').sekil('M20 85 H80 V94 H20 Z')
    m.sekil('M27 18 H73 C73 34 64 42 56 50 C64 58 73 66 73 82 H27 C27 66 36 58 44 50 C36 42 27 34 27 18 Z')
    m.sil('M34 24 H66 C64 34 57 40 50 47 C43 40 36 34 34 24 Z').sil('M34 77 C36 67 43 60 50 53 C57 60 64 67 66 77 Z')
    m.sekil('M40 32 H60 C58 38 54 41 50 45 C46 41 42 38 40 32 Z').sekil('M37 77 C40 69 46 67 50 62 C54 67 60 69 63 77 Z')


@s
def ik_takvim(m):
    m.sekil('M12 18 H88 V92 H12 Z').sil('M20 38 H80 V84 H20 Z').cizgi([(30, 8), (30, 26)], 7).cizgi([(70, 8), (70, 26)], 7)
    for x in (28, 44, 60):
        for y in (45, 58, 71):
            m.sekil('M%s %s h11 v8 h-11 Z' % (x, y))


# ---------------------------------------------------------------- harita zaman dugmeleri
@s
def ik_dur(m):
    m.sekil('M22 14 H42 V86 H22 Z').sekil('M58 14 H78 V86 H58 Z')


@s
def ik_hiz1(m):
    m.sekil('M28 12 L82 50 L28 88 Z')


@s
def ik_hiz2(m):
    m.sekil('M10 16 L52 50 L10 84 Z').sekil('M50 16 L92 50 L50 84 Z')


@s
def ik_hiz3(m):
    for x in (3, 33, 63):
        m.sekil([(x, 20), (x + 34, 50), (x, 80)])


@s
def ik_odak(m):
    m.daire(50, 50, 32).daire(50, 50, 24, dolu=0).daire(50, 50, 8)
    for i in range(4):
        m.cizgi(dondur([(50, 4), (50, 26)], i * 90), 7)


# ---------------------------------------------------------------- yapilar
@s
def yapi_0(m):   # sur
    m.sekil('M4 26 H16 V36 H28 V26 H40 V36 H60 V26 H72 V36 H84 V26 H96 V90 H4 Z')
    for y, l in ((49, (4, 34, 66)), (62, (18, 50, 82)), (75, (4, 34, 66))):
        m.sil('M4 %s H96 V%s H4 Z' % (y, y + 2.8))
    for x, y in ((34, 40), (66, 40), (20, 52), (50, 52), (80, 52), (34, 65), (66, 65), (20, 78), (50, 78), (80, 78)):
        m.sil('M%s %s h2.8 V%s h-2.8 Z' % (x, y, y + 10))


@s
def yapi_1(m):   # kapi
    m.sekil('M8 94 V46 C8 20 28 6 50 6 C72 6 92 20 92 46 V94 H78 V46 C78 30 66 20 50 20 C34 20 22 30 22 46 V94 Z')
    for x in (31, 43.7, 56.3, 69):
        m.cizgi([(x, 30 if 40 < x < 60 else 38), (x, 90)], 4.6).sekil([(x - 4, 88), (x + 4, 88), (x, 97)])
    for y in (48, 64, 80):
        m.cizgi([(26, y), (74, y)], 4)


@s
def yapi_2(m):   # okcu kulesi
    m.sekil('M50 2 L82 26 H18 Z').sekil('M22 29 H78 V52 H22 Z').sekil('M30 56 H70 L76 96 H24 Z')
    m.sil('M30 35 H42 V47 H30 Z').sil('M58 35 H70 V47 H58 Z').sil('M47 64 H53 V82 H47 Z')


@s
def yapi_3(m):   # kisla
    m.sekil('M50 10 L96 46 H86 V92 H14 V46 H4 Z').sil('M40 92 V66 H60 V92 Z')
    m.cizgi([(34, 58), (66, 36)], 5, 0).cizgi([(66, 58), (34, 36)], 5, 0)


@s
def yapi_4(m):   # ambar
    m.sekil('M50 6 L78 20 L94 48 H86 V94 H14 V48 H6 L22 20 Z').sil('M24 56 H76 V90 H24 Z').cizgi([(26, 58), (74, 88)], 5).cizgi([(74, 58), (26, 88)], 5)
    m.sekil('M46 56 H54 V90 H46 Z').sil('M42 28 H58 V40 H42 Z')


# ---------------------------------------------------------------- gorevler
@s
def gorev_0(m):  # haydut avi: kukuletali yuz ve hedef
    m.sekil('M50 6 C76 6 88 30 90 60 C91 74 86 86 78 94 H22 C14 86 9 74 10 60 C12 30 24 6 50 6 Z')
    m.sil('M50 24 C66 24 74 38 74 54 C74 60 73 64 72 67 L50 60 L28 67 C27 64 26 60 26 54 C26 38 34 24 50 24 Z')
    m.sekil('M34 46 L47 51 L45 56 L34 53 Z').sekil('M66 46 L53 51 L55 56 L66 53 Z')


@s
def gorev_1(m):  # koy koruma
    m.sekil('M50 4 C62 12 75 15 90 15 V46 C90 70 73 87 50 96 C27 87 10 70 10 46 V15 C25 15 38 12 50 4 Z')
    m.sil('M50 24 L78 47 H70 V72 H30 V47 H22 Z').sekil('M44 72 V56 H56 V72 Z')


@s
def gorev_2(m):  # kervan
    m.sekil('M8 24 C22 10 62 10 76 24 V54 H8 Z').sekil('M4 58 H84 V68 H4 Z').cizgi([(82, 62), (97, 56)], 5)
    for x in (22, 64):
        m.daire(x, 76, 17).daire(x, 76, 12, dolu=0).daire(x, 76, 5)
        for i in range(4):
            m.cizgi(dondur([(x - 14, 76), (x + 14, 76)], i * 45, x, 76), 2.4)
    for x in (24, 42, 60):
        m.sil('M%s 14 h2.6 V54 h-2.6 Z' % x)


@s
def gorev_3(m):  # kamp
    m.sekil('M50 16 L94 90 H6 Z').sil('M50 48 L66 90 H34 Z').cizgi([(50, 20), (42, 5)], 5).cizgi([(50, 20), (58, 5)], 5)


@s
def gorev_4(m):  # komutan yen
    m.sekil('M14 20 L32 34 L50 8 L68 34 L86 20 L80 56 H20 Z').cizgi([(16, 66), (84, 94)], 8).cizgi([(84, 66), (16, 94)], 8)


@s
def gorev_5(m):  # erzak ulastir: cuval
    m.sekil('M32 6 C42 12 58 12 68 6 L62 22 H38 Z').sekil('M35 26 H65 V32 H35 Z')
    m.sekil('M36 36 H64 C82 50 90 66 86 82 C84 92 74 95 50 95 C26 95 16 92 14 82 C10 66 18 50 36 36 Z')
    m.cizgi([(50, 88), (50, 52)], 3.6, 0)
    for y in (56, 65, 74):
        m.sil('M50 %s C42 %s 38 %s 38 %s C44 %s 49 %s 50 %s Z' % (y + 6, y + 5, y, y - 4, y - 4, y, y + 6)).sil('M50 %s C58 %s 62 %s 62 %s C56 %s 51 %s 50 %s Z' % (y + 6, y + 5, y, y - 4, y - 4, y, y + 6))


@s
def gorev_6(m):  # kale savunma
    m.sekil('M10 20 H24 V30 H38 V20 H62 V30 H76 V20 H90 V46 L82 54 V94 H62 V74 C62 60 38 60 38 74 V94 H18 V54 L10 46 Z')


# ---------------------------------------------------------------- yetenekler
@s
def yet_0(m):
    from arayuz_arma import kilic
    kilic(m)


@s
def yet_1(m):
    s_okcu(m)


@s
def yet_2(m):
    from arayuz_arma import at
    at(m)


@s
def yet_3(m):
    s_sancak(m)


@s
def yet_4(m):    # ticaret: terazi
    ik_denge(m)


@s
def yet_5(m):    # dayaniklilik: yumruk / gogus zirhi
    m.sekil('M26 8 L40 14 C44 20 56 20 60 14 L74 8 C84 14 92 24 94 36 L80 42 C82 62 78 80 68 94 H32 C22 80 18 62 20 42 L6 36 C8 24 16 14 26 8 Z')
    m.sil('M48.6 26 H51.4 V88 H48.6 Z').cizgi(egri('M27 48 C34 56 44 57 48 53'), 3, 0).cizgi(egri('M73 48 C66 56 56 57 52 53'), 3, 0).cizgi([(28, 70), (72, 70)], 2.6, 0).cizgi([(30, 80), (70, 80)], 2.6, 0)


# ---------------------------------------------------------------- olay turleri
@s
def olay_0(m):
    m.daire(50, 50, 44).daire(50, 50, 36, dolu=0).daire(50, 27, 6).sekil('M42 40 H56 V70 H62 V76 H40 V70 H46 V46 H42 Z')


@s
def olay_1(m):
    m.sekil('M12 52 L28 38 L44 56 L74 16 L92 30 L46 88 Z')


@s
def olay_2(m):
    m.sekil('M50 6 L96 90 H4 Z').sil('M46 34 H54 L52.6 64 H47.4 Z').daire(50, 75, 5, dolu=0)


@s
def olay_3(m):
    from arayuz_arma import kamalar
    kamalar(m)


@s
def olay_4(m):
    m.sekil('M8 46 H18 V54 H28 V46 H40 V54 H50 V46 H60 V94 H8 Z').sil('M28 94 V78 C28 70 40 70 40 78 V94 Z').cizgi([(72, 94), (72, 6)], 5)
    m.sekil('M74 8 C82 5 90 12 98 9 L92 20 L98 32 C90 34 82 28 74 32 Z')


@s
def olay_5(m):   # gorev: parsomen
    m.sekil('M20 8 H76 C86 8 90 16 88 26 H78 V74 H90 C90 88 84 92 74 92 H28 C18 92 14 86 14 76 H22 V24 C22 18 16 20 14 24 C10 16 12 8 20 8 Z')
    for y in (28, 42, 56):
        m.cizgi([(33, y), (67, y)], 4.4, 0)


@s
def olay_6(m):
    ik_maas(m)


@s
def olay_7(m):
    s_komutan(m)


# ---------------------------------------------------------------- yuva silüetleri
@s
def sl_0(m):
    from arayuz_arma import kilic
    p = Maske(m.w)
    kilic(p)
    m.im.paste(p.im.rotate(-45, resample=Image.BICUBIC))


@s
def sl_4(m):
    m.sekil('M50 6 C72 8 84 26 84 50 V78 L66 90 V56 H54 V84 H46 V56 H34 V90 L16 78 V50 C16 26 28 8 50 6 Z').sil('M24 47 H76 V51 H24 Z')


@s
def sl_5(m):
    m.sekil('M34 8 C40 18 60 18 66 8 L88 18 L96 46 L80 52 L78 44 L80 94 H20 L22 44 L20 52 L4 46 L12 18 Z').sil('M22 62 H78 V67 H22 Z')


@s
def sl_6(m):
    m.sekil('M20 6 H80 L78 46 L74 94 H56 L53 34 H47 L44 94 H26 L22 46 Z').sil('M25 58 H46 V62 H25 Z').sil('M54 58 H75 V62 H54 Z')


@s
def sl_7(m):
    m.sekil('M30 94 V64 L16 48 C12 42 18 36 24 40 L32 48 V16 C32 9 42 9 42 16 V40 H45 V10 C45 3 55 3 55 10 V40 H58 V13 C58 6 68 6 68 13 V42 H71 V22 C71 15 81 15 81 22 V60 L74 72 V94 Z').sil('M30 78 H74 V82 H30 Z')


@s
def sl_8(m):
    m.sekil('M36 6 H64 L70 18 C84 40 90 66 92 92 C80 96 66 90 50 94 C34 90 20 96 8 92 C10 66 16 40 30 18 Z').sil('M46 20 H54 L60 92 H56 L50 40 L44 92 H40 Z')


@s
def sl_9(m):
    _atbasi(m, .96, 0, 0)


# ---------------------------------------------------------------- emirler ve duzenler
def _erler(m, l, r=6.2):
    for x, y in l:
        m.daire(x, y, r)


@s
def emir_takip(m):
    m.sekil('M34 40 L42 48 L50 30 L58 48 L66 40 L63 58 H37 Z')
    ok(m, 50, 96, 50, 66, 7, 14)
    _erler(m, [(16, 84), (30, 90), (70, 90), (84, 84)], 6)
    m.cizgi(egri('M14 62 C14 30 30 12 50 10 C70 12 86 30 86 62'), 5)


@s
def emir_hucum(m):
    for x, y in ((8, 26), (24, 50), (8, 74)):
        ok(m, x, y, x + 68, y, 7, 22)


@s
def emir_koru(m):
    m.sekil('M50 8 C60 15 72 18 84 18 V48 C84 70 70 85 50 94 C30 85 16 70 16 48 V18 C28 18 40 15 50 8 Z').sil('M36 40 H44 V66 H36 Z').sil('M56 40 H64 V66 H56 Z')


@s
def emir_ilerle(m):
    ok(m, 50, 62, 50, 6, 9, 26)
    m.daire(50, 80, 34, 14).daire(50, 80, 26, 9, 0).daire(50, 80, 9, 4)


@s
def emir_cekil(m):
    m.cizgi(egri('M84 90 V56 C84 34 66 28 48 28 H34'), 10)
    m.sekil('M4 28 L38 6 V50 Z')
    _erler(m, [(24, 74), (42, 84), (24, 94)], 6)


@s
def emir_ates(m):
    for x in (24, 50, 76):
        m.cizgi([(x - 12, 94), (x + 5, 30)], 4.6)
        m.sekil(dondur([(x + 8, 6), (x + 17, 32), (x + 8, 27), (x - 1, 32)], 8, x + 8, 20))


@s
def emir_ateskes(m):
    emir_ates(m)
    m.cizgi([(8, 88), (92, 12)], 17, 0).cizgi([(8, 88), (92, 12)], 8)


@s
def duzen_saf(m):
    _erler(m, [(x, y) for y in (38, 62) for x in (10, 26, 42, 58, 74, 90)], 6.4)


@s
def duzen_kalkan(m):
    for x in (8, 25, 42, 59, 76):
        m.sekil('M%s 24 H%s V44 L%s 54 L%s 44 Z' % (x, x + 15, x + 7.5, x))
    _erler(m, [(x, y) for y in (64, 79) for x in (15.5, 32.5, 49.5, 66.5, 83.5)], 6)


@s
def duzen_kama(m):
    _erler(m, [(50, 16), (38, 36), (62, 36), (26, 56), (50, 56), (74, 56), (14, 76), (38, 76), (62, 76), (86, 76)], 7)


@s
def duzen_genis(m):
    _erler(m, [(12, 26), (50, 26), (88, 26), (31, 50), (69, 50), (12, 74), (50, 74), (88, 74)], 6.4)


# ---------------------------------------------------------------- yer turleri ve arayuz
@s
def yer_0(m):    # sehir
    m.sekil('M4 94 V52 L16 40 L28 52 V60 H36 V26 L50 8 L64 26 V60 H72 V44 L84 32 L96 44 V94 Z').sil('M42 94 V78 C42 68 58 68 58 78 V94 Z')
    m.sil('M46 34 H54 V46 H46 Z').sil('M12 62 H20 V72 H12 Z').sil('M80 54 H88 V64 H80 Z')


@s
def yer_1(m):    # kale
    gorev_6(m)


@s
def yer_2(m):    # koy
    m.sekil('M34 22 L64 48 H58 V88 H10 V48 H4 Z').sil('M28 88 V66 H42 V88 Z').sekil('M70 40 L97 62 H91 V88 H64 V52 L58 48 Z').sil('M74 70 H84 V80 H74 Z')


@s
def ik_kamp(m):
    gorev_3(m)


@s
def ik_harita(m):
    m.sekil('M4 20 L34 8 L66 20 L96 8 V80 L66 92 L34 80 L4 92 Z').sil('M33 14 H36 V76 H33 Z').sil('M64 24 H67 V86 H64 Z')
    for x, y in ((13, 66), (22, 58), (44, 52), (54, 56), (74, 50)):
        m.daire(x, y, 3.2, dolu=0)
    m.cizgi([(80, 32), (90, 42)], 4, 0).cizgi([(90, 32), (80, 42)], 4, 0)


@s
def ik_kitap(m):
    m.sekil('M50 20 C38 10 22 8 6 12 V82 C22 78 38 80 50 90 C62 80 78 78 94 82 V12 C78 8 62 10 50 20 Z').sil('M48.6 24 H51.4 V84 H48.6 Z')
    for y in (28, 40, 52, 64):
        m.cizgi([(16, y), (40, y + 4)], 3.2, 0).cizgi([(84, y), (60, y + 4)], 3.2, 0)


@s
def ik_soru(m):
    m.cizgi(egri('M30 34 C30 16 42 8 52 8 C66 8 74 18 74 30 C74 46 52 46 52 68'), 11).daire(52, 88, 7.5)


@s
def ik_unlem(m):
    m.sekil('M41 6 H59 L55 64 H45 Z').daire(50, 84, 9)


@s
def ik_ayar(m):
    for i in range(8):
        m.sekil(dondur([(42, 4), (58, 4), (61, 24), (39, 24)], i * 45))
    m.daire(50, 50, 34).daire(50, 50, 15, dolu=0)


@s
def ik_kaydet(m):
    # muhurlu tomar
    m.sekil('M16 12 H72 C82 12 86 20 84 30 H74 V66 H16 C22 58 22 40 22 26 C22 20 18 18 16 12 Z').sekil('M10 72 H66 C70 82 66 90 58 90 H20 C12 90 8 82 10 72 Z')
    for y in (26, 38, 50):
        m.cizgi([(33, y), (63, y)], 4, 0)
    m.daire(78, 74, 19, dolu=0).daire(78, 74, 15).sil(yildiz(78, 74, 9, 4))


@s
def ik_yukle(m):
    m.sekil('M20 6 H76 C86 6 90 14 88 24 H78 V74 H90 C90 88 84 94 74 94 H28 C18 94 14 88 14 76 H22 V22 C22 16 16 18 14 22 C10 14 12 6 20 6 Z')
    ok(m, 50, 76, 50, 26, 9, 24)
    m.sil('M46 50 H54 V76 H46 Z').sil('M50 24 L66 48 H34 Z')


@s
def ik_sil(m):
    m.sekil('M20 6 H76 C86 6 90 14 88 24 H78 V74 H90 C90 88 84 94 74 94 H28 C18 94 14 88 14 76 H22 V22 C22 16 16 18 14 22 C10 14 12 6 20 6 Z')
    m.cizgi([(38, 34), (62, 62)], 8, 0).cizgi([(62, 34), (38, 62)], 8, 0)


@s
def ik_geri(m):
    ok(m, 94, 50, 6, 50, 12, 38)


@s
def ik_ileri(m):
    ok(m, 6, 50, 94, 50, 12, 38)


@s
def ik_yukari(m):
    m.sekil('M50 20 L90 70 H10 Z')


@s
def ik_asagi(m):
    m.sekil('M50 80 L90 30 H10 Z')


@s
def ik_kapat(m):
    m.cizgi([(18, 18), (82, 82)], 13).cizgi([(82, 18), (18, 82)], 13)


@s
def ik_arti(m):
    m.sekil('M42 12 H58 V42 H88 V58 H58 V88 H42 V58 H12 V42 H42 Z')


@s
def ik_eksi(m):
    m.sekil('M12 42 H88 V58 H12 Z')


@s
def ik_onay(m):
    olay_1(m)


@s
def ik_kilit(m):
    m.sekil('M16 44 H84 V94 H16 Z').cizgi(egri('M30 46 V32 C30 4 70 4 70 32 V46'), 9).daire(50, 64, 7, dolu=0).sil('M47 66 H53 V82 H47 Z')


@s
def ik_ara(m):
    m.daire(42, 42, 32).daire(42, 42, 22, dolu=0).cizgi([(66, 66), (90, 90)], 13)


@s
def ik_cekic(m):
    m.cizgi([(24, 90), (60, 36)], 10).sekil(dondur(yol('M28 14 H72 V36 H28 Z')[0], 34, 58, 28))


@s
def ik_pazar(m):
    ik_denge(m)


@s
def ik_garnizon(m):
    yapi_3(m)


@s
def ik_kusatma(m):
    # kocbasi
    m.sekil('M50 8 L92 34 H8 Z').cizgi([(18, 34), (18, 78)], 5).cizgi([(82, 34), (82, 78)], 5).cizgi([(4, 56), (86, 56)], 11).sekil('M84 46 L98 56 L84 66 Z')
    m.daire(24, 86, 9).daire(76, 86, 9)


@s
def ik_turnuva(m):
    # kupa
    m.sekil('M26 8 H74 V34 C74 52 64 62 50 62 C36 62 26 52 26 34 Z').sekil('M46 60 H54 V78 H46 Z').sekil('M30 80 H70 V92 H30 Z')
    m.cizgi(egri('M28 16 H12 C10 34 18 42 30 42'), 6).cizgi(egri('M72 16 H88 C90 34 82 42 70 42'), 6)


@s
def ik_dinlen(m):
    # kamp atesi
    m.sekil('M50 4 C58 20 78 28 78 50 C78 66 66 74 50 74 C34 74 22 66 22 50 C22 36 34 32 37 18 C44 22 46 28 47 34 C52 26 54 16 50 4 Z')
    m.sil('M51 34 C55 44 64 47 64 57 C64 65 58 68 50 68 C42 68 36 65 36 57 C36 49 46 46 51 34 Z')
    m.cizgi([(12, 80), (88, 95)], 9).cizgi([(88, 80), (12, 95)], 13, 0).cizgi([(88, 80), (12, 95)], 9)


@s
def ik_yagma(m):
    m.sekil('M50 10 L92 44 H82 V92 H18 V44 H8 Z')
    m.sil('M52 36 C56 48 70 54 70 70 C70 82 62 88 50 88 C38 88 30 82 30 70 C30 60 36 58 38 48 C42 50 44 54 45 58 C50 52 53 44 52 36 Z')
    m.sekil('M51 60 C54 66 60 69 60 76 C60 82 56 84 50 84 C44 84 40 82 40 76 C40 71 47 68 51 60 Z')


@s
def ik_baris(m):
    # zeytin dali
    g = egri('M14 92 C30 74 50 48 84 16')
    m.cizgi(g, 4.4)
    for t in range(2, 18, 3):
        x, y = g[t]
        for yan in (-1, 1):
            p = dondur(yol('M0 0 C6 -11 18 -14 28 -8 C20 3 9 6 0 0 Z')[0], -45 + yan * 48, 0, 0)
            m.sekil([(x + u, y + v) for u, v in p])
    m.daire(60, 56, 5).daire(34, 60, 5)


@s
def ik_kunye(m):
    m.daire(50, 30, 20).sekil('M12 94 C12 68 28 56 50 56 C72 56 88 68 88 94 Z')


@s
def ik_erzak(m):
    # ekmek
    m.sekil('M8 58 C8 34 28 22 50 22 C72 22 92 34 92 58 C92 72 84 78 72 78 H28 C16 78 8 72 8 58 Z')
    for x in (28, 46, 64):
        m.cizgi([(x, 34), (x + 8, 54)], 5, 0)


@s
def ik_altin(m):
    m.daire(50, 50, 44).daire(50, 50, 37, dolu=0).daire(50, 50, 34)
    from arayuz_arma import kule
    p = Maske(m.w)
    kule(p)
    b = int(p.im.width * .56)
    m.im.paste(0, (int(22 * m.k), int(22 * m.k)), p.im.resize((b, b), Image.LANCZOS))


def uret(D, n=192):
    for ad, f in S.items():
        m = Maske(n)
        f(m)
        beyaz(m.al(), D + ad + '.png')
    for i in (1, 2):
        m = Maske(n)
        sl_0(m)
        beyaz(m.al(), D + 'sl_%d.png' % i)
    m = Maske(n)
    ik_kalkan(m)
    beyaz(m.al(), D + 'sl_3.png')


if __name__ == '__main__':
    import sys
    # denetim levhasi: iki boyda
    ads = list(S)
    k, c = 14, 128
    r = (len(ads) + k - 1) // k
    L = np.zeros((r * (c + 34), k * (c + 6), 3), np.float32) + renk('#241a14')
    im = Image.fromarray((L * 255).astype(np.uint8))
    d = ImageDraw.Draw(im)
    for i, ad in enumerate(ads):
        m = Maske(110)
        S[ad](m)
        a = Image.fromarray((np.clip(m.al(), 0, 1) * 255).astype(np.uint8))
        x, y = i % k * (c + 6) + 12, i // k * (c + 34) + 6
        im.paste((236, 214, 160), (x, y), a)
        k2 = a.resize((28, 28), Image.LANCZOS)
        im.paste((236, 214, 160), (x + 90, y + 100), k2)
        d.text((x, y + 114), ad, fill=(200, 190, 170))
    im.save(sys.argv[1])
