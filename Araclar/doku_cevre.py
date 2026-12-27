"""V2 cevre dokulari (arazi katmanlari, yapi yuzeyleri, gurultuler). Yapraklar: doku_yaprak.py
Kullanim: python Araclar/doku_cevre.py [ad ad ...]      cikti: Blender/dokular/cevre/<ad>_A.png, <ad>_M.png
Unity tarafinda Editor/CevreDoku.cs bunlari Texture2DArray yapar (dilim sirasi orada)."""
import os
import sys
from concurrent.futures import ProcessPoolExecutor
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from doku_cevre_lib import *

KOK = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
CIKTI = f'{KOK}/Blender/dokular/cevre'
UV = lambda: izgara(N)
kar3 = lambda m, a, b: a + (b - a) * m[..., None]


def toprak_taban(tohum, c0, c1, kesek=1.):
    """Topak topak toprak: yukseklik px, renk."""
    g, i = gurultu(4, 6, tohum), gurultu(40, 5, tohum + 5)
    u, v = UV()
    a, b, k = worley(u + .008 * i, v + .008 * g, 46, tohum)
    a2, b2, k2 = worley(u + .004 * i, v + .004 * g, 120, tohum + 1)
    h = g * 26 + i * 7 + kesek * (yumusak(0, .35, b - a) * (k - .35) * 9 + yumusak(0, .4, b2 - a2) * (k2 - .4) * 4)
    ton = np.clip(.5 + g * .55 + i * .28 + (k - .5) * .16 * kesek, 0, 1)
    return h.astype(np.float32), kar3(ton, renk(*c0), renk(*c1)).astype(np.float32)


def kirinti(c, h, tohum):
    """Ince kum tanesi, catlak ve ezik izleri: toprak uzaktan duz boya gibi durmasin."""
    k, o = gurultu(170, 3, tohum), gurultu(14, 6, tohum + 1)
    u, v = UV()
    a, b, _ = worley(u + .02 * o, v + .02 * gurultu(14, 6, tohum + 2), 17, tohum + 3)
    cat = (1 - yumusak(0, .10, b - a)) * yumusak(-.05, .35, o)
    ezik = yumusak(.12, .5, gurultu(9, 4, tohum + 4))
    c = c * (1 + .20 * k + .10 * o - .30 * cat + .10 * ezik)[..., None]
    return c.astype(np.float32), (h + k * 2.4 + o * 7 - cat * 7 - ezik * 5).astype(np.float32)


# ------------------------------------------------------------------ arazi
def a_cimen():
    r = np.random.RandomState(1)
    h, c = toprak_taban(11, (.13, .12, .06), (.24, .21, .11))
    t = Tuval(c, h * .5)
    yesil = [(.24, .33, .10), (.30, .40, .13), (.36, .45, .17), (.20, .29, .09), (.42, .46, .20)]
    cizgi_serp(t, r, 9000, (70, 150), (2.2, 4.2), [np.array(x) * .72 for x in yesil], .3, 8)
    cizgi_serp(t, r, 9000, (60, 140), (2.0, 3.8), yesil, .3, 22, z=6)
    cizgi_serp(t, r, 500, (70, 150), (1.8, 3.0), [(.56, .52, .30), (.50, .44, .24)], .3, 26, z=10)
    return arazi_paketle(t, .10 + .05 * gurultu(6, 4, 3), .22, .035)


def a_kuru():
    r = np.random.RandomState(2)
    h, c = toprak_taban(21, (.27, .22, .13), (.42, .35, .21))
    t = Tuval(c, h * .6)
    cakil_serp(t, r, 500, 4, 16, [(.45, .40, .31), (.38, .34, .28)], .5)
    kuru = [(.60, .52, .30), (.68, .60, .37), (.52, .44, .24), (.47, .45, .22), (.74, .67, .45)]
    cizgi_serp(t, r, 5000, (70, 170), (2.0, 3.8), [np.array(x) * .75 for x in kuru], .35, 6)
    cizgi_serp(t, r, 6000, (60, 150), (1.8, 3.4), kuru, .35, 18, z=7)
    return arazi_paketle(t, .08, .22, .035)


def a_orman():
    r = np.random.RandomState(3)
    h, c = toprak_taban(31, (.13, .10, .06), (.24, .18, .11))
    t = Tuval(c, h * .5)
    igne = [(.42, .27, .13), (.50, .33, .17), (.34, .22, .11), (.28, .19, .10)]
    cizgi_serp(t, r, 9000, (36, 80), (1.3, 2.2), igne, .15, 8)
    renkler = [(.46, .28, .11), (.38, .22, .09), (.54, .37, .15), (.30, .19, .09), (.44, .35, .17), (.33, .33, .13)]
    for i in range(1500):
        hh, m, ton = yaprak_sekil(r, r.uniform(46, 104), r.uniform(.38, .6), 3 if r.rand() < .35 else 0)
        x, y = r.rand(2) * N
        cc = hsv_oynat(renkler[r.randint(6)], r, .02, .28)
        t.bas(x, y, hh, m, cc * ton[..., None], t.h[int(y), int(x)] * .4 + 6 + 14 * i / 1500, .1, .25)
    cizgi_serp(t, r, 90, (160, 420), (4, 9), [(.30, .22, .15), (.24, .18, .13)], .12, 4, uc=.5, z=16)
    yos = yumusak(.12, .42, gurultu(5, 6, 44)) * yumusak(-10, 6, bulanik(t.h, 3) - bulanik(t.h, 60) + 6)
    t.c = kar3(yos * .75, t.c, renk(.25, .32, .11) * (1 + .5 * gurultu(90, 3, 9))[..., None])
    return arazi_paketle(t, .10, .24, .035)


def a_toprak():
    r = np.random.RandomState(4)
    h, c = toprak_taban(41, (.27, .20, .13), (.46, .36, .25))
    c, h = kirinti(c, h, 43)
    t = Tuval(c, h)
    cakil_serp(t, r, 1500, 2, 7, [(.42, .34, .24), (.35, .28, .20), (.47, .39, .29)], .5, 1.4, .8)
    cakil_serp(t, r, 230, 7, 26, [(.41, .345, .265), (.36, .30, .235), (.45, .39, .30)], .62, 2.4, .85)
    cizgi_serp(t, r, 520, (30, 90), (1.5, 2.6), [(.50, .42, .24), (.36, .28, .15)], .3, 3)
    return arazi_paketle(t, .10 + .06 * gurultu(5, 4, 7), .20, .03)


def kaya_yuzey(tohum, f0=4, kat=7, renkler=((.35, .335, .32), (.58, .555, .51)), yosun=.45):
    """Katmanli, kirik yuzlu kaya: egik duzlemler, yatay tabakalar, az sayida derin catlak."""
    h0, k0, n0 = yuz_kir(f0, tohum, 1.5, titreme=1., bozma=.05)
    h1, k1, n1 = yuz_kir(f0 * 2 + 1, tohum + 5, 1.5, titreme=1., bozma=.035)
    h2, k2, n2 = yuz_kir(f0 * 5, tohum + 8, 1.6, titreme=1., bozma=.02)
    g, i, o = gurultu(3, 7, tohum + 11), gurultu(50, 5, tohum + 13), gurultu(12, 6, tohum + 14)
    u, v = UV()
    y = v * kat + .8 * gurultu(2, 5, tohum + 17) + .25 * h0
    r = np.random.RandomState(tohum + 2)
    kot = r.uniform(-1, 1, kat)
    j = np.floor(y).astype(int)
    f = y % 1
    basamak = kot[j % kat] + (kot[(j + 1) % kat] - kot[j % kat]) * yumusak(.80, .97, f)
    h = h0 * 62 + h1 * 30 + h2 * 13 + g * 60 + o * 16 + i * 4 + basamak * 20
    maske = yumusak(-.05, .3, gurultu(3, 4, tohum + 19))
    catlak = np.exp(-(k0 / .018) ** 2) * maske
    h = (h - catlak * 26).astype(np.float32)
    ton = np.clip(.46 + g * .30 + (n0 - .5) * .16 + (n1 - .5) * .14 + (n2 - .5) * .08 + basamak * .12 + o * .22 + i * .16, 0, 1)
    c = kar3(ton, renk(*renkler[0]), renk(*renkler[1]))
    pas = yumusak(.10, .6, gurultu(5, 6, tohum + 23)) * .30
    c = kar3(pas, c, renk(.50, .41, .30))
    t = Tuval(c * (1 - .5 * catlak)[..., None], h)
    kenar = np.clip((t.h - bulanik(t.h, 4)) * .045 + (t.h - bulanik(t.h, 24)) * .010, -.32, .34)
    t.c *= (1 + kenar)[..., None]
    if yosun > 0:
        yos = yumusak(.10, .5, gurultu(4, 7, tohum + 29) + .010 * (bulanik(t.h, 5) - t.h)) * yosun
        t.c = kar3(yos, t.c, renk(.30, .33, .18) * (1 + .5 * i)[..., None])
    return t


def a_kaya():
    return arazi_paketle(kaya_yuzey(51), .16 + .08 * gurultu(6, 4, 9), .085, .020, .5)


def a_yol():
    r = np.random.RandomState(6)
    h, c = toprak_taban(61, (.36, .29, .205), (.53, .44, .33), .45)
    c, h = kirinti(c, h * .55, 63)
    t = Tuval(c, h)
    cakil_serp(t, r, 3200, 2, 8, [(.51, .44, .34), (.44, .375, .285), (.55, .485, .385), (.40, .34, .26)], .55, 1.5, .8)
    cakil_serp(t, r, 120, 9, 28, [(.49, .43, .345), (.43, .375, .30)], .68, 2.2, .85)
    cizgi_serp(t, r, 300, (30, 80), (1.4, 2.4), [(.60, .52, .33)], .3, 2)
    return arazi_paketle(t, .12 + .06 * gurultu(5, 4, 7), .20, .03)


def a_camur():
    r = np.random.RandomState(7)
    g, i = gurultu(5, 6, 71), gurultu(26, 5, 73)
    h = g * 40 + i * 8
    # nal ve ayak izleri
    for _ in range(150):
        x, y = r.rand(2) * N
        k = 46
        yy, xx = np.mgrid[-k:k + 1, -k:k + 1].astype(np.float32)
        a = r.uniform(0, 6.28)
        X, Y = xx * np.cos(a) + yy * np.sin(a), -xx * np.sin(a) + yy * np.cos(a)
        d = np.hypot(X / 17, Y / 34) if r.rand() < .55 else np.hypot(X / 26, Y / 27)
        iz = -11 * yumusak(1.05, .72, d) + 5 * np.exp(-((d - 1.18) / .16) ** 2)
        I = np.ix_((np.arange(2 * k + 1) + int(y)) % N, (np.arange(2 * k + 1) + int(x)) % N)
        h[I] += iz
    ton = np.clip(.45 + g * .5 + i * .3, 0, 1)
    t = Tuval(kar3(ton, renk(.17, .125, .085), renk(.33, .255, .18)), h)
    su = yumusak(-6, -26, h)
    A, M = arazi_paketle(t, .30 + .55 * su, .14, .02)
    return A, M


def lloyd(n, tohum, tur=4):
    """Esit dagilmis dikissiz noktalar."""
    from scipy.spatial import cKDTree
    r = np.random.RandomState(tohum)
    p = r.rand(n, 2)
    q = r.rand(n * 60, 2)
    for _ in range(tur):
        k = cKDTree(p, boxsize=1).query(q)[1]
        d = (q - p[k] + .5) % 1 - .5
        for e in (0, 1):
            p[:, e] = (p[:, e] + np.bincount(k, d[:, e], n) / np.maximum(np.bincount(k, minlength=n), 1)) % 1
    return p


def parke(adet, tohum, renkler, derz_c, bozma=.006):
    from scipy.spatial import cKDTree
    p = lloyd(adet, tohum)
    u, v = UV()
    g = gurultu(6, 6, tohum + 1)
    uu, vv = (u + bozma * gurultu(12, 4, tohum + 2)) % 1, (v + bozma * gurultu(12, 4, tohum + 3)) % 1
    d, k = cKDTree(p, boxsize=1).query(np.stack([uu.ravel(), vv.ravel()], 1).astype(np.float64) % 1, k=2, workers=4)
    d, k = d.reshape(N, N, 2) * np.sqrt(adet), k.reshape(N, N, 2)
    kn = d[..., 1] - d[..., 0]
    r = np.random.RandomState(tohum + 4)
    ton, eg, sec = r.uniform(-.2, .2, adet), r.uniform(-1, 1, (adet, 2)), r.randint(0, len(renkler), adet)
    i = k[..., 0]
    dx = ((uu - p[i, 0] + .5) % 1 - .5) * np.sqrt(adet)
    dy = ((vv - p[i, 1] + .5) % 1 - .5) * np.sqrt(adet)
    kubbe = yumusak(.03, .30, kn)
    h = 46 * kubbe + 14 * (dx * eg[i, 0] + dy * eg[i, 1]) * kubbe + r.uniform(0, 12, adet)[i] * kubbe + g * 9 + gurultu(70, 4, tohum + 6) * 4
    ince = gurultu(60, 4, tohum + 7)
    c = np.array(renkler)[sec][i] * (1 + ton[i] + .22 * ince + .10 * g)[..., None]
    c = kar3(kubbe, renk(*derz_c) * (1 + .4 * ince)[..., None], c)
    return Tuval(np.clip(c, 0, 1), h), kubbe


def a_arnavut():
    t, kb = parke(190, 81, [(.46, .44, .41), (.52, .49, .44), (.40, .385, .37), (.49, .44, .37)], (.21, .18, .13))
    r = np.random.RandomState(8)
    yos = yumusak(.0, .4, gurultu(4, 6, 88)) * (1 - kb)
    t.c = kar3(yos * .8, t.c, renk(.24, .29, .11))
    cizgi_serp(t, r, 500, (24, 60), (1.4, 2.4), [(.32, .38, .15), (.50, .43, .25)], .3, 2, z=8)
    return arazi_paketle(t, .20 + .10 * kb, .12, .025)


def a_kar():
    g, i, y = gurultu(3, 6, 91), gurultu(24, 5, 93), gurultu(5, 4, 95, fy=14)
    h = g * 46 + i * 7 + y * 16 + gurultu(160, 2, 97) * 1.6
    ton = np.clip(.80 + g * .12 + i * .08, 0, 1)
    t = Tuval(kar3(ton, renk(.74, .80, .90), renk(.95, .965, .985)), h)
    return arazi_paketle(t, .30 + .12 * gurultu(150, 2, 99), .10, .010, .2)


def a_bozkir():
    r = np.random.RandomState(10)
    h, c = toprak_taban(101, (.44, .35, .235), (.62, .52, .37), .5)
    hh, k, n = yuz_kir(15, 103, .15, bozma=.03)
    cat = np.exp(-(k / .05) ** 2) * yumusak(-.15, .3, gurultu(4, 5, 105))
    t = Tuval(c * (1 - .5 * cat)[..., None], h * .6 + hh * 7 - cat * 15)
    cakil_serp(t, r, 1100, 3, 15, [(.58, .50, .39), (.50, .43, .35), (.66, .59, .48)], .5)
    cizgi_serp(t, r, 1600, (40, 120), (1.6, 3.0), [(.70, .61, .38), (.61, .52, .30), (.52, .47, .25)], .35, 6)
    return arazi_paketle(t, .08, .20, .03)


def a_cakil():
    r = np.random.RandomState(11)
    h, c = toprak_taban(111, (.27, .25, .22), (.40, .37, .32), .6)
    t = Tuval(c, h * .4 - 6)
    taslar = [(.46, .45, .43), (.38, .375, .37), (.54, .51, .46), (.43, .39, .34), (.50, .50, .49)]
    cakil_serp(t, r, 3000, 8, 26, taslar, .35, 1.6, .8)
    cakil_serp(t, r, 260, 28, 74, taslar, .35, 1.6, .9)
    return arazi_paketle(t, .15 + .06 * gurultu(6, 4, 9), .13, .02)


def a_tarla():
    r = np.random.RandomState(12)
    h, c = toprak_taban(121, (.24, .17, .11), (.42, .32, .22), 1.4)
    u, v = UV()
    s = np.sin((u + .010 * gurultu(3, 4, 123, fy=8)) * 2 * np.pi * 8)
    t = Tuval(c * (.86 + .16 * s)[..., None], h * .8 + 42 * s)
    cizgi_serp(t, r, 900, (40, 110), (1.8, 3.2), [(.66, .56, .33), (.56, .46, .26)], .3, 4)
    return arazi_paketle(t, .08, .13, .02)


# ------------------------------------------------------------------ yapi yuzeyleri
def duvar(tohum, sira, kol, renkler, derz_c, derz=7., yuvarlak=18., kabart=30., pah=16., yosun=.35, oyna_h=.35, oyna_w=.45, ton=.13, leke=.3):
    r = np.random.RandomState(tohum)
    p = gurultu(8, 7, tohum + 1)
    g = gurultu(3, 6, tohum + 2)
    ince = gurultu(80, 4, tohum + 4)
    t = Tuval(renk(*derz_c) * (1 + .25 * ince + .2 * g)[..., None], ince * 5 + g * 4)
    for (x, y, w, h) in tas_dizi(r, N, sira, kol, oyna_h, oyna_w):
        c = hsv_oynat(renkler[r.randint(len(renkler))], r, .009, ton)
        tas_bas(t, r, x, y, w, h, derz, yuvarlak, kabart, c, p, .20, pah, r.uniform(-3, 7))
    t.c *= (1 + .10 * ince + .12 * gurultu(24, 5, tohum + 6))[..., None]
    kir = yumusak(.05, .55, gurultu(4, 7, tohum + 7)) * leke
    t.c = kar3(kir, t.c, t.c * renk(.62, .58, .52))
    if yosun > 0:
        cukur = np.clip((bulanik(t.h, 14) - t.h) * .05 + .35, 0, 1)
        yos = yumusak(.05, .5, gurultu(5, 7, tohum + 9)) * cukur * yosun * 1.6
        t.c = kar3(np.clip(yos, 0, .8), t.c, renk(.27, .31, .15) * (1 + .4 * ince)[..., None])
    return paketle(t, np.clip(.14 + .10 * p, .04, .4), .16, .022)


def y_stonewall():
    return duvar(11, 13, 6, [(.60, .575, .53), (.54, .52, .48), (.64, .605, .54), (.49, .475, .45), (.58, .54, .47)], (.33, .305, .265))


def y_stoneblock():
    return duvar(23, 5, 3, [(.61, .59, .55), (.56, .54, .50), (.65, .625, .57)], (.33, .31, .27), 6, 14, 26, 20, .25, .06, .25, .09)


def y_stonefloor():
    return duvar(31, 8, 6, [(.50, .48, .445), (.45, .435, .41), (.54, .51, .46), (.42, .41, .395)], (.24, .215, .175), 8, 20, 18, 14, .5, .2, .3, .12)


def y_darkwall():
    return duvar(41, 11, 5, [(.345, .355, .37), (.30, .31, .325), (.39, .395, .40), (.335, .325, .32)], (.20, .195, .185), 8, 26, 36, 20, .5, .4, .5, .14)


def y_darkblock():
    return duvar(43, 5, 3, [(.36, .37, .385), (.32, .33, .345), (.40, .405, .41)], (.20, .20, .19), 6, 16, 28, 20, .35, .08, .25, .10)


def y_sandwall():
    return duvar(51, 14, 6, [(.76, .64, .46), (.71, .59, .42), (.80, .69, .51), (.68, .55, .385), (.77, .62, .43)], (.55, .44, .31), 5, 12, 20, 12, 0, .18, .35, .09, .22)


def y_sandblock():
    return duvar(53, 5, 3, [(.79, .68, .50), (.74, .63, .46), (.82, .71, .54)], (.56, .46, .33), 5, 10, 20, 16, 0, .06, .2, .07, .2)


def y_sandplaster():
    """Kerpic siva: saman catkili, yamali, catlak."""
    r = np.random.RandomState(55)
    g, i = gurultu(4, 7, 551), gurultu(40, 5, 553)
    h, k, n = yuz_kir(6, 557, .1, bozma=.04)
    cat = np.exp(-(k / .012) ** 2) * yumusak(.0, .35, gurultu(3, 5, 559))
    t = Tuval(kar3(np.clip(.5 + g * .6 + i * .2, 0, 1), renk(.66, .53, .37), renk(.81, .69, .51)) * (1 - .45 * cat)[..., None], g * 22 + i * 4 - cat * 14)
    cizgi_serp(t, r, 2200, (20, 70), (1.2, 2.0), [(.80, .70, .48), (.60, .48, .31)], .3, 1)
    return paketle(t, .07, .16, .02)


def y_plaster():
    r = np.random.RandomState(57)
    g, i = gurultu(4, 7, 571), gurultu(36, 5, 573)
    dok = yumusak(.34, .42, gurultu(4, 7, 575))
    h, k, n = yuz_kir(5, 577, .1, bozma=.05)
    cat = np.exp(-(k / .010) ** 2) * yumusak(.0, .3, gurultu(3, 5, 579))
    siva = kar3(np.clip(.55 + g * .5 + i * .2, 0, 1), renk(.73, .67, .56), renk(.87, .82, .71))
    alt = kar3(np.clip(.5 + i * .8, 0, 1), renk(.46, .37, .26), renk(.60, .50, .37))
    t = Tuval(kar3(dok, siva, alt) * (1 - .4 * cat)[..., None], (1 - dok) * 14 + g * 16 + i * 3 - cat * 10)
    kir = yumusak(.0, .6, gurultu(3, 6, 581, fy=2)) * .25
    t.c *= (1 - kir)[..., None] * renk(1, .985, .95) ** 1
    return paketle(t, .08, .15, .02)


def cati(tohum, kol, sira, renkler, oval, yosun, boy_oyna=.0, kabart=20.):
    """Ust uste binen kiremit / ahsap pul. v yukari = catida yukari."""
    r = np.random.RandomState(tohum)
    p, ince = gurultu(9, 6, tohum + 1), gurultu(70, 4, tohum + 2)
    t = Tuval((.12, .09, .07), -40)
    sh, sw = N / sira, N / kol
    for j in range(sira - 1, -1, -1):
        for i in range(kol):
            w = sw * r.uniform(.955, 1.0)
            x = (i + .5 * (j % 2)) * sw + r.uniform(-.015, .015) * sw
            L = sh * 1.45 * (1 - boy_oyna * r.rand())
            W, H = int(w), int(L)
            yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
            X = np.abs(xx - W / 2 + .5) / (W / 2)
            if oval:
                uc = yy > (1 - np.sqrt(np.clip(1 - X ** 2.6, 0, 1))) * sw * .42
            else:
                uc = yy > 3 * np.abs(np.sin(xx * .11 + r.uniform(0, 6)))
            y0 = (j - .42) * sh
            iy, ix = (np.arange(H) + int(y0)) % N, (np.arange(W) + int(x - W / 2)) % N
            q = p[np.ix_(iy, ix)]
            hh = kabart * (1 - yy / H) * 1.7 + (np.sqrt(np.clip(1 - X ** 2, 0, 1)) * kabart * .9 if oval else 3 * np.sin(xx / W * 25 + r.uniform(0, 6)) + r.uniform(-1, 1) * (xx / W - .5) * 9) + q * 5
            c = hsv_oynat(renkler[r.randint(len(renkler))], r, .03, .17)
            ton = 1 + q * .22 + (0 if oval else .12 * np.sin(xx * .35 + 5 * q)) - .28 * np.exp(-(yy / 7) ** 2)
            t.bas(x, y0 + H / 2, hh + r.uniform(-3, 5), uc & (X < .985), c * ton[..., None], 0)
    t.c *= (1 + .16 * ince)[..., None]
    if yosun:
        yos = yumusak(.05, .5, gurultu(4, 7, tohum + 5)) * yosun
        t.c = kar3(yos, t.c, renk(.30, .33, .15) * (1 + .4 * ince)[..., None])
    return paketle(t, .16, .13, .02)


def y_rooftile():
    return cati(61, 10, 11, [(.52, .30, .215), (.45, .26, .19), (.58, .355, .255), (.41, .235, .18), (.54, .335, .26)], True, .35)


def y_shingle():
    return cati(63, 9, 9, [(.36, .305, .25), (.30, .255, .215), (.42, .365, .31), (.33, .30, .27)], False, .55, .18, 16)


def tahta(tohum, adet, renkler, civi=True, aralik=5.):
    """Dikey tahtalar (v boyunca)."""
    r = np.random.RandomState(tohum)
    u, v = UV()
    ws = 1 + r.uniform(-.18, .18, adet)
    kn = np.concatenate([[0], np.cumsum(ws / ws.sum())])
    i = np.clip(np.searchsorted(kn, u[0], side='right') - 1, 0, adet - 1)
    lx = (u[0] - kn[i]) / (kn[i + 1] - kn[i])
    W = (kn[i + 1] - kn[i]) * N
    bx = np.minimum(lx, 1 - lx) * W
    ofs, ton, egim, yuk = r.rand(adet), r.uniform(-.16, .16, adet), r.uniform(-1, 1, adet), r.uniform(-4, 5, adet)
    kay = np.array([int(o * N) for o in ofs])[i]
    kaynak = gurultu(10, 5, tohum + 1, fy=1)
    lif, ince = gurultu(60, 4, tohum + 2, fy=2), gurultu(200, 2, tohum + 3, fy=6)
    satir = (np.arange(N)[:, None] + kay[None]) % N
    sutun = np.broadcast_to(np.arange(N)[None], (N, N))
    d, lif, ince = kaynak[satir, sutun], lif[satir, sutun], ince[satir, sutun]
    halka = np.sin((lx[None] * 5 + d * 2.6 + 2 * ofs[i][None]) * 2 * np.pi)
    kenar = yumusak(aralik * .5, aralik * 2.2, bx)[None]
    h = 22 * kenar + halka * 1.6 + lif * 5 + ince * 2.5 + (lx - .5)[None] * egim[i][None] * 7 + yuk[i][None]
    c = np.array(renkler)[r.randint(0, len(renkler), adet)][i][None] * (1 + ton[i][None] + halka * .07 + lif * .30 + ince * .16 + d * .10)[..., None]
    c = c * (.22 + .78 * kenar)[..., None]
    t = Tuval(np.clip(c, 0, 1), h)
    for k in range(adet * 2):   # budak
        q = r.randint(adet)
        x, y, R = (kn[q] + (kn[q + 1] - kn[q]) * r.uniform(.25, .75)) * N, r.rand() * N, r.uniform(9, 24)
        yy, xx = np.mgrid[-60:61, -40:41].astype(np.float32)
        dd = np.hypot(xx / R, yy / (R * 1.5))
        I = np.ix_((np.arange(121) + int(y) - 60) % N, (np.arange(81) + int(x) - 40) % N)
        m = yumusak(1.1, .5, dd)
        t.c[I] *= (1 - .55 * m * (.7 + .3 * np.sin(dd * 14)))[..., None]
        t.h[I] -= 4 * m
    if civi:
        for q in range(adet):
            for y in (.06, .56):
                for s in (.28, .72):
                    x = (kn[q] + (kn[q + 1] - kn[q]) * s) * N
                    yy, xx = np.mgrid[-9:10, -9:10].astype(np.float32)
                    dd = np.hypot(xx, yy) / 7.5
                    t.bas(x, y * N, np.sqrt(np.clip(1 - dd ** 2, 0, 1)) * 6 + 26, dd < 1, (.20, .175, .16))
    return t


def y_planks():
    return paketle(tahta(71, 9, [(.50, .385, .275), (.45, .35, .255), (.56, .44, .325), (.42, .335, .26)]), .14, .13, .025)


def y_oldplanks():
    t = tahta(73, 8, [(.43, .395, .355), (.38, .35, .32), (.48, .44, .395), (.36, .325, .285)], True, 8)
    yos = yumusak(.1, .55, gurultu(5, 6, 735)) * .4
    t.c = kar3(yos, t.c, renk(.29, .32, .17))
    return paketle(t, .10, .14, .025)


def y_beam():
    return paketle(tahta(75, 2, [(.355, .26, .185), (.32, .235, .17)], False, 3), .14, .11, .02)


def y_logs():
    """Yatay tomruk duvar: govdeler v boyunca ust uste."""
    r = np.random.RandomState(77)
    u, v = UV()
    adet = 6
    y = v * adet
    j = np.floor(y).astype(int) % adet
    ly = (y % 1) * 2 - 1
    kubbe = np.sqrt(np.clip(1 - np.abs(ly) ** 2.2, 0, 1))
    lif = gurultu(3, 5, 771, fy=70)
    d = gurultu(2, 5, 773, fy=12)
    cat = np.exp(-(np.abs(ly - .3 * d - .2 * (r.rand(adet)[j] - .5) * 2) / .035) ** 2) * yumusak(-.1, .25, gurultu(5, 3, 775, fy=6))
    h = kubbe * 95 + lif * 8 + d * 8 - cat * 14
    ton = 1 + r.uniform(-.14, .14, adet)[j] + lif * .35 + d * .15 - cat * .45
    c = np.array([(.42, .32, .225), (.37, .285, .205), (.46, .36, .26)])[r.randint(0, 3, adet)][j] * ton[..., None] * (.35 + .65 * kubbe)[..., None]
    yos = yumusak(.5, .2, kubbe) * yumusak(-.1, .2, gurultu(30, 4, 777))
    t = Tuval(np.clip(kar3(yos * .8, c, renk(.30, .29, .15)), 0, 1), h)
    return paketle(t, .12, .06, .012)


def y_bark():
    r = np.random.RandomState(79)
    h0, k0, n0 = yuz_kir(9, 791, .5, bozma=.05)
    u, v = UV()
    w = u + .03 * gurultu(4, 5, 793)
    a, b, k = worley(w, v + .01 * gurultu(9, 4, 795), 20, 5, fy=6)
    lif, g = gurultu(60, 4, 797, fy=10), gurultu(4, 6, 799)
    m = yumusak(.02, .42, b - a)
    t = Tuval(kar3(np.clip(m * .7 + lif * .4 + g * .3, 0, 1), renk(.155, .115, .085), renk(.44, .355, .275)), m * 46 + lif * 12 + (k - .5) * 12)
    yos = yumusak(.1, .5, gurultu(4, 6, 801)) * .4
    t.c = kar3(yos, t.c, renk(.31, .34, .18))
    return paketle(t, .10, .13, .02)


def y_rock():
    A, M = paketle(kaya_yuzey(83, 4, 7), .15, .085, .020, 0, None, .5)
    return A, M


def dokuma_yuzey(f, kaba, tohum):
    u, v = UV()
    x, y = u * f, v * f
    a, b = np.abs(np.sin(np.pi * x)), np.abs(np.sin(np.pi * y))
    c = (np.floor(x) + np.floor(y)) % 2
    return np.where(c > .5, a * (.6 + .4 * b), b * (.6 + .4 * a)).astype(np.float32) * kaba


def y_canvas():
    d, g, k = dokuma_yuzey(150, 1, 85), gurultu(3, 7, 851), gurultu(12, 5, 853)
    kirisik = gurultu(4, 4, 855, fy=2)
    ton = np.clip(.80 + d * .09 + g * .16 + k * .07 + kirisik * .06, 0, 1)
    leke = yumusak(.15, .6, gurultu(4, 6, 857)) * .22
    t = Tuval(ton[..., None] * renk(1, .975, .92) * (1 - leke[..., None] * renk(.7, .85, 1)), d * 3.5 + g * 16 + kirisik * 30)
    return paketle(t, .10, .10, .02)


def y_thatch():
    r = np.random.RandomState(87)
    sira = 5
    u, v = UV()
    y = (v * sira) % 1
    t = Tuval(np.array([.30, .24, .15]), (1 - y) * 40 - 30)
    kalip = [cizgi_sekil(r, r.uniform(150, 300), r.uniform(2.4, 4.2), .06, .45) for _ in range(6)]
    renkler = [(.66, .55, .34), (.58, .47, .28), (.72, .62, .41), (.50, .41, .25), (.60, .53, .36)]
    W, H = 44, 300
    for i in range(11000):
        L = r.uniform(170, 300)
        a = r.normal(0, .07)
        s = i * sira // 11000
        j = sira - 1 - s
        x, y0 = r.rand() * N, (j + r.uniform(-.12, .95)) * N / sira
        yy, xx = np.mgrid[0:int(L), -24:25].astype(np.float32)
        d = np.abs(xx - a * (yy - L / 2)) / r.uniform(2.0, 3.4)
        c = hsv_oynat(renkler[r.randint(5)], r, .02, .2)
        t.bas(x, y0 + L / 2, np.sqrt(np.clip(1 - d * d, 0, 1)) * 5 + (1 - yy / L) * 42 + r.uniform(0, 8), d < 1, c * (.7 + .35 * (1 - yy / L))[..., None] * (1 - .35 * np.exp(-(yy / 12) ** 2))[..., None], 0)
    return paketle(t, .08, .14, .022)


def y_iron():
    g, i = gurultu(6, 7, 89), gurultu(40, 4, 891)
    a, b, k = worley(*UV(), 26, 8)
    pas = yumusak(.02, .45, gurultu(6, 7, 893))
    c = kar3(pas * .75, kar3(np.clip(.5 + g * .5 + i * .2, 0, 1), renk(.24, .235, .23), renk(.42, .41, .40)), renk(.36, .20, .115) * (1 + .5 * i)[..., None])
    t = Tuval(np.clip(c, 0, 1), g * 9 + i * 3 - np.clip(1 - a, 0, 1) ** 2 * 12)
    A, M = paketle(t, np.clip(.46 - pas * .30 + g * .08, 0, 1), .16, .02)
    M[..., 2] = .85 - pas * .6
    return A, M


def y_rope():
    u, v = UV()
    x = (u + v * 16) % 1
    p, k = np.sin(np.pi * x), gurultu(80, 3, 91)
    t = Tuval(np.clip(.46 + .34 * p + k * .16, 0, 1)[..., None] * renk(.80, .68, .48), p * 44 + k * 7)
    return paketle(t, .10, .12, .02)


def y_mosaic():
    """Bozkir kubbesi: turkuaz-lacivert sirli cini, yildiz-hac duzeni."""
    r = np.random.RandomState(93)
    u, v = UV()
    f = 8
    x, y = u * f, v * f
    lx, ly = x % 1 - .5, y % 1 - .5
    yildiz = np.maximum(np.minimum(np.maximum(np.abs(lx), np.abs(ly)), (np.abs(lx) + np.abs(ly)) / 1.4142), 0)
    ic, dis = yildiz < .30, yildiz > .34
    g = gurultu(8, 5, 931)
    tn = r.rand(f, f)[np.floor(y).astype(int) % f, np.floor(x).astype(int) % f]
    c = np.where(ic[..., None], renk(.10, .235, .44), renk(.13, .50, .52))
    ort = np.hypot(lx, ly) < .12
    c = np.where(ort[..., None], renk(.86, .74, .42), c)
    derz = ((yildiz > .30) & (yildiz < .34)) | (np.abs(np.hypot(lx, ly) - .13) < .012) | (np.minimum(.5 - np.abs(lx), .5 - np.abs(ly)) < .015)
    c = np.where(derz[..., None], renk(.80, .76, .66), c) * (1 + .22 * (tn - .5) + .22 * g)[..., None]
    dok = yumusak(.36, .44, gurultu(6, 6, 933))
    c = kar3(dok, c, renk(.70, .57, .41))
    t = Tuval(np.clip(c, 0, 1), (~derz) * 7 + g * 5 - dok * 9)
    A, M = paketle(t, .62 - .5 * dok - .3 * derz, .14, .02)
    return A, M


def y_kilim():
    """Boran kilimi / tezgah ortusu."""
    u, v = UV()
    f = 4
    x, y = (u * f) % 1 - .5, (v * f) % 1 - .5
    e = np.round((np.abs(x) + np.abs(y)) * 12) / 12
    c = np.zeros((N, N, 3)) + renk(.50, .115, .09)
    for a, b, q in ((.0, .1, (.86, .70, .38)), (.18, .27, (.14, .17, .30)), (.34, .43, (.88, .80, .62)), (.55, .68, (.80, .55, .20)), (.8, .92, (.14, .17, .30))):
        c = np.where(((e >= a) & (e < b))[..., None], renk(*q), c)
    d, g = dokuma_yuzey(170, 1, 1), gurultu(5, 6, 95)
    t = Tuval(np.clip(c * (.78 + .22 * d + .25 * g)[..., None], 0, 1), d * 4 + g * 8)
    return paketle(t, .08, .12, .02)


def y_wool():
    """Kece / deri cadir ve post."""
    g, i = gurultu(4, 6, 97), gurultu(70, 4, 971)
    t = Tuval(np.clip(.66 + g * .22 + i * .26, 0, 1)[..., None] * renk(1, .95, .86), g * 16 + i * 9)
    return paketle(t, .06, .16, .025)


def y_gravelbase():
    """Temel ve moloz: iri kirik taslar."""
    t, kb = parke(120, 99, [(.50, .475, .435), (.44, .42, .39), (.55, .51, .45)], (.23, .20, .15), .012)
    return paketle(t, .12, .12, .022)


def duz_tas(tohum, c0, c1, yosun=.25):
    """Derzsiz yontma tas: tek bloklar, basliklar, kose taslari."""
    g, i, o = gurultu(3, 7, tohum), gurultu(70, 5, tohum + 3), gurultu(14, 6, tohum + 5)
    a, b, k = worley(*UV(), 40, tohum)
    keski = gurultu(20, 4, tohum + 7, fy=90)
    cukur = yumusak(.28, .10, a) * (k > .55)
    h = g * 26 + o * 12 + i * 4 + keski * 5 - cukur * 9
    ton = np.clip(.5 + g * .45 + o * .30 + i * .20 + keski * .10, 0, 1)
    t = Tuval(kar3(ton, renk(*c0), renk(*c1)) * (1 - .30 * cukur)[..., None], h)
    if yosun:
        yos = yumusak(.12, .55, gurultu(4, 7, tohum + 9)) * yosun
        t.c = kar3(yos, t.c, renk(.29, .32, .17) * (1 + .4 * i)[..., None])
    return paketle(t, .13, .13, .02)


def y_stone():
    return duz_tas(201, (.46, .44, .41), (.66, .635, .59))


def y_darkstone():
    return duz_tas(203, (.27, .275, .29), (.43, .435, .445), .35)


def y_sandstone():
    return duz_tas(205, (.64, .53, .38), (.83, .725, .555), .06)


def y_snow():
    A, M = a_kar()
    A[..., 3] = .35
    ao = M[..., 3].copy()
    M[..., 2] = 0
    M[..., 3] = ao
    return A, M


ARAZI = ['cimen', 'kuru', 'orman', 'toprak', 'kaya', 'yol', 'camur', 'arnavut', 'kar', 'bozkir', 'cakil', 'tarla']
YAPI = ['stonewall', 'stoneblock', 'stonefloor', 'darkwall', 'darkblock', 'sandwall', 'sandblock', 'sandplaster', 'plaster', 'rooftile', 'shingle',
        'planks', 'oldplanks', 'beam', 'logs', 'bark', 'rock', 'canvas', 'thatch', 'iron', 'rope', 'mosaic', 'kilim', 'wool', 'gravelbase', 'snow', 'stone', 'darkstone', 'sandstone']


# ------------------------------------------------------------------ gurultuler
def gurultu_2b():
    """R: bulut fbm, G: ince ayrinti, B: buyuk leke, A: Worley (1024)"""
    n = 1024
    u, v = izgara(n)
    a = np.clip(.5 + .62 * gurultu(4, 8, 5, n), 0, 1)
    b = np.clip(.5 + .62 * gurultu(24, 5, 9, n), 0, 1)
    c = np.clip(.5 + .7 * gurultu(3, 4, 13, n), 0, 1)
    d1 = worley(u, v, 10, 3)[0]
    d2 = worley(u, v, 24, 4)[0]
    w = np.clip(1 - (d1 * .7 + d2 * .3), 0, 1)
    png_yaz(f'{CIKTI}/gurultu2.png', np.dstack([a, b, c, w]))


def gurultu_3b():
    """128^3 RGBA: R Perlin-Worley (sekil), G/B/A artan frekansta Worley (asindirma). Ham bayt."""
    n = 128
    g = np.stack(np.meshgrid(*[(np.arange(n) + .5) / n] * 3, indexing='ij'), -1).astype(np.float32)

    def worley3(f, tohum):
        r = np.random.RandomState(tohum)
        p = r.rand(f, f, f, 3).astype(np.float32)
        q = g * f
        i0 = np.floor(q).astype(int)
        en = np.full(q.shape[:3], 9., np.float32)
        for a in (-1, 0, 1):
            for b in (-1, 0, 1):
                for c in (-1, 0, 1):
                    k = i0 + np.array([a, b, c])
                    s = p[k[..., 0] % f, k[..., 1] % f, k[..., 2] % f] + k - q
                    en = np.minimum(en, (s * s).sum(-1))
        return 1 - np.clip(np.sqrt(en), 0, 1)

    def perlin3(f, tohum):
        r = np.random.RandomState(tohum)
        G = r.normal(size=(f, f, f, 3)).astype(np.float32)
        G /= np.linalg.norm(G, axis=-1, keepdims=True)
        q = g * f
        i0 = np.floor(q).astype(int)
        d = q - i0
        w = d * d * d * (d * (d * 6 - 15) + 10)
        top = 0
        for a in (0, 1):
            for b in (0, 1):
                for c in (0, 1):
                    k = i0 + np.array([a, b, c])
                    e = d - np.array([a, b, c], np.float32)
                    top = top + (G[k[..., 0] % f, k[..., 1] % f, k[..., 2] % f] * e).sum(-1) * np.abs(1 - a - w[..., 0]) * np.abs(1 - b - w[..., 1]) * np.abs(1 - c - w[..., 2])
        return top

    pf = sum(perlin3(4 << i, 3 + i) * .5 ** i for i in range(4))
    pf = np.clip(.5 + pf * .75, 0, 1)
    w4, w8, w16, w32 = worley3(4, 1), worley3(8, 2), worley3(16, 3), worley3(32, 4)
    wf = w4 * .625 + w8 * .25 + w16 * .125
    sekil = np.clip((pf - (wf - 1) * -1 * .0 - (1 - wf) * .55) / .55, 0, 1)
    A = np.stack([sekil, wf, w8 * .625 + w16 * .25 + w32 * .125, w16 * .65 + w32 * .35], -1)
    A = (np.clip(A, 0, 1) * 255 + .5).astype(np.uint8)
    A.tofile(f'{CIKTI}/gurultu3.bytes')


def calistir(ad):
    if ad == 'gurultu2':
        gurultu_2b()
        return ad
    if ad == 'gurultu3':
        gurultu_3b()
        return ad
    f = globals().get('a_' + ad) if ad in ARAZI else globals()['y_' + ad]
    A, M = f()
    on = 'a_' if ad in ARAZI else ''
    png_yaz(f'{CIKTI}/{on}{ad}_A.png', A)
    png_yaz(f'{CIKTI}/{on}{ad}_M.png', M)
    kucuk = lambda x: x[:N // 512 * 512].reshape(512, N // 512, 512, N // 512, -1).mean((1, 3))
    a, m = kucuk(A), kucuk(M)
    L = np.array([-.5, .5, .7]) / np.linalg.norm([.5, .5, .7])
    nn = np.dstack([m[..., 0] * 2 - 1, m[..., 1] * 2 - 1])
    nz = np.sqrt(np.clip(1 - (nn ** 2).sum(-1), 0, 1))
    isik = np.clip(nn[..., 0] * L[0] + nn[..., 1] * L[1] + nz * L[2], 0, 1)
    png_yaz(f'{CIKTI}/onizleme/{on}{ad}.png', np.hstack([a[..., :3], np.clip((a[..., :3] ** 2.2 * (isik * 1.25 + .25 * m[..., 3])[..., None]) ** (1 / 2.2), 0, 1)]))
    return ad


if __name__ == '__main__':
    istek = sys.argv[1:] or ARAZI + YAPI + ['gurultu2', 'gurultu3']
    with ProcessPoolExecutor(5) as ex:
        for ad in ex.map(calistir, istek):
            print('DOKU', ad, flush=True)
