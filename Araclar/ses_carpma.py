# Carpma sesleri: celik, zirh, tahta, beden, silah savurma, ok, adim, nal, kusatma. Hepsi kipsel sentez + gurultu.
import numpy as np
from ses_temel import *

C_CELIK = 5100.0                                                # celikte boyuna dalga hizi (m/sn)


# ================================================================ celik
def namlu(r, boy=.9, kalin=.0045, en=.045, kavrama=5.0, eta=.0008):
    """Kilic namlusunun kipleri: serbest kiris egilme + burulma. (frekans, sonum suresi, genlik) dondurur."""
    n = np.arange(1, 70)
    f1 = 1.028 * kalin / boy ** 2 * C_CELIK
    egilme = f1 * ((2 * n + 1) / 3.011) ** 2
    burulma = np.arange(1, 40) * (kalin / en) * 3160 / boy
    x = r.uniform(.12, .42)                                     # vurus noktasi: kiplerin payini belirler
    f = np.concatenate([egilme, burulma])
    g = np.concatenate([np.abs(np.sin((n + .5) * np.pi * x)), .55 * np.abs(np.sin(np.arange(1, 40) * np.pi * x))])
    f = f * r.uniform(.985, 1.015, len(f))
    g = g * np.minimum(1, f / 1500) * (1 + f / 5000) ** -.6 * r.uniform(.35, 1, len(f))
    sec = f < 15500
    f, g = f[sec], g[sec]
    return f, 1 / (np.pi * f * eta + kavrama), g


def celik(r, s=.9, temas=.00018, **k):
    """Namluya tek vurus."""
    f, tau, g = namlu(r, **k)
    return kipler(r, s, f, tau, g, temas)


def cit(r, sert=1.0):
    """Celigin celige degdigi ilk an: 1-3 ms genis bantli cit."""
    return patlama(r, .02, 1800, 13000, .00015, r.uniform(.0009, .0022)) * sert


def surtme(r, ir, s, siddet=1.0):
    """Namlunun namlu ustunde kaymasi: tane tane gurultu, namlunun kiplerinden gecer."""
    n = ornek(s)
    t = beyaz(r, n) * (np.abs(alcak(beyaz(r, n), 240)) ** 1.4)
    t = bant(t, 1500, 9000) * noktali(n, [(0, 0), (.08, 1), (.5, .6), (1, 0)])
    y = evris(t, ir[:ornek(.25)])
    return y / (np.abs(y).max() + 1e-9) * siddet


def norm(x):
    return x / (np.abs(x).max() + 1e-12)


def kilic(r):
    """Namlu namluya: iki ayri namlu, kisa sekmeler, kayma ve kollarin agirligi."""
    a = norm(celik(r, 1.0, r.uniform(.00012, .00022), boy=r.uniform(.80, .95), kalin=r.uniform(.0040, .0050), kavrama=r.uniform(7, 12)))
    b = norm(celik(r, .8, r.uniform(.00012, .00026), boy=r.uniform(.70, .90), kalin=r.uniform(.0042, .0056), kavrama=r.uniform(9, 16)))
    o = topla(a, b * .8, cit(r, .9))
    t = r.uniform(.011, .026)
    for k in range(r.randint(1, 4)):                            # sekme: araligi ve gucu azalan yeniden temas
        o = topla(o, geciktir(norm(celik(r, .5, .00025, kavrama=14)) * .42 * .6 ** k, t))
        t += r.uniform(.012, .030) * .8 ** k
    o = topla(o, geciktir(surtme(r, a, r.uniform(.07, .16), .30), .008))
    o = topla(o, patlama(r, .14, 140, 620, .002, .022) * .20)
    return yanki(doyur(o, 1.5), 'acik', 1.2, r.randint(1, 4))


def parry(r):
    """Kusursuz savusturma: temiz, uzun cinlayan, tiz kivilcimli tek vurus."""
    a = norm(celik(r, 1.5, .00010, boy=r.uniform(.74, .80), kalin=.0052, kavrama=3.0, eta=.0005))
    b = norm(celik(r, 1.2, .00012, boy=r.uniform(.60, .66), kalin=.0052, kavrama=4.0, eta=.0006))
    f0 = r.uniform(2050, 2350)
    can = kipler(r, 1.4, [f0, f0 * 1.003, f0 * 1.52, f0 * 2.31], [.34, .33, .22, .14], [.5, .4, .3, .22], .0001)
    o = topla(a, b * .7, can * .55, cit(r, 1.3), patlama(r, .16, 110, 420, .0015, .030) * .30)
    o = topla(o, geciktir(surtme(r, a, .20, .34), .012))
    return yanki(doyur(o, 1.35), 'avlu', .8, 2)


def metal(r):
    """Silahin tasa / duvara carpmasi: kuru, tok, cabuk sonen."""
    a = norm(celik(r, .5, .0002, boy=r.uniform(.7, .9), kavrama=r.uniform(20, 32)))
    tas = kipler(r, .1, r.uniform(700, 4200, 9), r.uniform(.003, .010, 9), r.uniform(.3, 1, 9), .0003)
    kum = tane_yagmuru(r, .25, 22, lambda q: q.exponential(.05), lambda q: patlama(q, .012, 1800, 7000, .0003, .003), (.02, .25))
    return topla(a * .8, norm(tas) * .7, cit(r, .8), kum * .4, patlama(r, .12, 160, 900, .001, .016) * .3)


# ================================================================ zirh katmanlari
def levha(r, boyut=1.0, temas=.0005, s=.45):
    """Kavisli zirh levhasi: sik ve duzensiz kipler, kayis ve pamuklu ile hizla soner."""
    f = np.sort(r.uniform(170, 8500, 95)) / boyut
    f = f * (1 + (170 / f) ** 2 * .3)
    g = r.uniform(.2, 1, 95) * np.minimum(1, f / 500) * (1 + f / 2600) ** -.9
    return norm(kipler(r, s, f, 1 / (np.pi * f * .0062 + 13), g, temas))


def levha_tikirti(r, adet=4, yay=.05):
    """Carpmadan sonra levhalarin birbirine degmesi."""
    o = np.zeros(ornek(.35))
    for _ in range(adet):
        x = levha(r, r.uniform(.45, .8), .0003, .12)
        koy(o, x, ornek(.012 + r.exponential(yay)), r.uniform(.15, .6))
    return o


def halka_yagmuru(r, s=.22, adet=130, yay=.030):
    """Orme zirh: yuzlerce kucuk halkanin sikirtisi."""
    def tane(q):
        f = q.uniform(3300, 11500)
        return kipler(q, .014, [f, f * 1.47], [.0026, .0016], [1, .6], .00006)
    return norm(tane_yagmuru(r, s, adet, lambda q: q.exponential(yay), tane, (.1, 1)))


def govde(r, agir=1.0):
    """Kumas ve bedenin tok darbesi (kan / islak ses yok)."""
    n = ornek(.24)
    t = np.arange(n) / SR
    f0 = r.uniform(118, 150) / agir ** .5
    f = f0 * (.52 + .48 * np.exp(-t / .022))
    guum = np.sin(2 * np.pi * np.cumsum(f) / SR) * vurus_zarfi(n, .0015, .036 * agir ** .5)
    et_ = patlama(r, .24, 110, 620, .0012, .022 * agir ** .4) * .30
    saklama = patlama(r, .1, 700, 3200, .0006, r.uniform(.006, .010)) * .16
    return topla(guum * .95 * agir ** .4, et_, saklama)


def kumas(r, s=.10, kazanc=.2):
    """Kumas hisirtisi."""
    x = patlama(r, s, 1100, 5200, .012, s * .28)
    return x * (.6 + .4 * np.abs(alcak(beyaz(r, len(x)), 60)) * 6) * kazanc * .5


def deri_ses(r, k=1.0):
    """Deri zirh / kayis: kuru saklama ve kisa gicirti."""
    o = topla(patlama(r, .12, 380, 2100, .0008, .013) * .34, kipler(r, .12, [210, 395, 730, 1240], [.016, .013, .009, .006], [1, .8, .5, .35], .0008) * .6)
    for i in range(3):
        o = topla(o, geciktir(kipler(r, .03, [r.uniform(600, 1100)], [.005], [.10], .0006), .03 + .018 * i + r.uniform(0, .008)))
    return o * k


# ---------------------------------------------------------------- silah x zirh
def silah_ucu(r, silah):
    """Vuran silahin kendi sesi (govdeye saplandigi icin boguk)."""
    if silah == 'kilic':
        kes = patlama(r, .09, 2300, 7800, .004, r.uniform(.014, .022)) * .20
        return topla(kes, norm(celik(r, .22, .0004, kavrama=46)) * .20)
    if silah == 'balta':
        sap = kipler(r, .14, np.array([265, 610, 1130, 1790]) * r.uniform(.92, 1.08), [.020, .014, .009, .006], [1, .7, .5, .3], .0007)
        return topla(patlama(r, .10, 700, 3600, .001, .013) * .32, sap * .40, norm(celik(r, .15, .0004, boy=.3, kalin=.008, kavrama=60)) * .16)
    if silah == 'topuz':
        kafa = kipler(r, .16, np.array([830, 1390, 2210, 3480, 5100]) * r.uniform(.93, 1.07), [.030, .024, .018, .012, .008], [1, .8, .6, .4, .3], .0007)
        return topla(patlama(r, .16, 160, 1300, .001, .020) * .40, kafa * .20)
    sap = kipler(r, .16, np.array([215, 560, 1060, 1720, 2500]) * r.uniform(.93, 1.07), [.022, .018, .012, .008, .005], [1, .8, .6, .4, .3], .0005)
    return topla(patlama(r, .05, 1500, 5200, .0008, .006) * .24, sap * .36)


AGIRLIK = dict(kilic=1.0, balta=1.35, topuz=1.7, mizrak=.9)


def vurus(r, silah, zirh):
    """Silah ucu + beden + zirh katmani. Zirh: kumas, deri, zincir, plaka."""
    a = AGIRLIK[silah]
    o = silah_ucu(r, silah)
    if zirh == 'kumas':
        o = topla(o, govde(r, a), kumas(r, .12, .26))
    elif zirh == 'deri':
        o = topla(o, govde(r, a) * .85, deri_ses(r, .9))
    elif zirh == 'zincir':
        o = topla(o * .8, govde(r, a) * .72, halka_yagmuru(r, .24, 150) * .55, geciktir(halka_yagmuru(r, .2, 50, .05) * .2, .03))
    else:
        temas = dict(kilic=.00025, balta=.00040, topuz=.00065, mizrak=.00020)[silah]
        dag = levha(r, r.uniform(.85, 1.15) * (1.2 if silah == 'topuz' else 1), temas, .5)
        o = topla(o * .7, govde(r, a) * .50, dag * .85, levha_tikirti(r, 4) * .30, cit(r, .35))
    return yanki(doyur(o, 1.5), 'acik', 1.0, r.randint(1, 4))


def zirh(r):
    """V1 anahtari: karisik zirh darbesi (levha + orme)."""
    o = topla(levha(r, r.uniform(.8, 1.2), .0003) * .8, halka_yagmuru(r) * .32, govde(r) * .5, levha_tikirti(r) * .3, cit(r, .4))
    return yanki(doyur(o, 1.5), 'acik', 1.0)


def et(r):
    return doyur(topla(govde(r, r.uniform(.9, 1.2)), kumas(r, .12, .26), patlama(r, .08, 1700, 5600, .003, .014) * .13), 1.4)


def tekme(r):
    return doyur(topla(govde(r, 1.6), deri_ses(r, .7), kumas(r, .14, .3)), 1.5)


def ezme(r):
    """Atin cignemesi: ust uste iki agir darbe."""
    return doyur(topla(govde(r, 1.9), geciktir(govde(r, 1.5) * .7, r.uniform(.05, .08)), geciktir(levha_tikirti(r) * .3, .02), nal_vurus(r, 'toprak') * .5), 1.6)


def dusus(r, tur='karisik'):
    """Bedenin yere serilmesi: diz, govde, kol; zirha gore katman."""
    agir = dict(kumas=1.5, zincir=1.9, plaka=2.3, karisik=1.8)[tur]
    t1, t2 = r.uniform(.07, .13), r.uniform(.20, .30)
    o = topla(govde(r, agir * .8) * .6, geciktir(govde(r, agir * 1.3), t1), geciktir(govde(r, .9) * .4, t2))
    o = topla(o, geciktir(patlama(r, .3, 90, 900, .004, .05) * .25, t1), geciktir(kumas(r, .25, .3), t1 * .6))
    toprak = tane_yagmuru(r, .5, 40, lambda q: t1 + q.exponential(.08), lambda q: patlama(q, .015, 900, 4200, .0005, .004), (.02, .22))
    o = topla(o, toprak * .5)
    if tur in ('zincir', 'karisik'):
        o = topla(o, geciktir(halka_yagmuru(r, .4, 190, .06) * .42, t1), geciktir(halka_yagmuru(r, .25, 60, .05) * .2, t2))
    if tur in ('plaka', 'karisik'):
        k = 1 if tur == 'plaka' else .5
        o = topla(o, geciktir(levha(r, 1.4, .0006, .6) * .70 * k, t1), geciktir(levha_tikirti(r, 9, .10) * .7 * k, t1), geciktir(levha(r, .8, .0005, .4) * .4 * k, t2))
    return yanki(doyur(o, 1.5), 'acik', 1.0)


# ================================================================ tahta
def tahta(r, f=170, s=.4, eta=.055, temas=.0006, kip=16, sac=.06):
    """Tahta govde: eta malzemenin ic kaybi; tizler hizla soner, sesi 'tok' yapan budur."""
    f = f * np.cumprod(np.concatenate([[1], r.uniform(1.18, 1.62, kip - 1)]))
    g = r.uniform(.4, 1, kip) * (1 + np.arange(kip)) ** -.45
    return norm(kipler(r, s, f * r.uniform(1 - sac, 1 + sac, kip), 1 / (np.pi * f * eta + 9), g, temas))


def catirti(r, s, adet, yay, f=(500, 3200)):
    """Lif kopmasi: kisa, sert, rastgele tahta citirtilari."""
    def tane(q):
        return tahta(q, q.uniform(*f), .05, .07, .00012, 6) * .7
    return tane_yagmuru(r, s, adet, lambda q: q.exponential(yay), tane, (.15, 1))


def kalkan(r, silah='kilic'):
    """Tahta kalkana darbe: silaha gore uc, govde her zaman tok."""
    taban = dict(kilic=(150, 205), balta=(120, 160), topuz=(88, 120), mizrak=(165, 220))[silah]
    t = tahta(r, r.uniform(*taban), .45, .05, dict(kilic=.0004, balta=.0006, topuz=.0011, mizrak=.0003)[silah])
    o = topla(t, patlama(r, .10, 260, 2600, .0008, .014) * .22, govde(r, AGIRLIK[silah]) * .35)
    if silah == 'kilic':
        o = topla(o, norm(celik(r, .3, .0003, kavrama=24)) * .26, cit(r, .3))
    elif silah == 'balta':
        o = topla(o, catirti(r, .16, 7, .02) * .34, patlama(r, .06, 1200, 5200, .0005, .006) * .25)
    elif silah == 'topuz':
        o = topla(o, govde(r, 1.8) * .5, geciktir(tahta(r, 260, .2) * .22, .018))
    else:
        o = topla(o, patlama(r, .04, 2000, 7000, .0004, .004) * .3, catirti(r, .08, 3, .012) * .25)
    return yanki(doyur(o, 1.5), 'acik', 1.0, r.randint(1, 4))


def kalkan_kenar(r):
    """Kalkanin demir cemberine gelen vurus: kisa celik halka sesi + tahta."""
    n = np.arange(2, 16)
    f = 118 * r.uniform(.92, 1.08) * n * (n * n - 1) / np.sqrt(n * n + 1) / 2.6
    cember = norm(kipler(r, .6, f, 1 / (np.pi * f * .0016 + 11), r.uniform(.4, 1, len(f)) * np.minimum(1, f / 900), .0002))
    return yanki(doyur(topla(cember * .8, tahta(r, r.uniform(150, 190)) * .55, cit(r, .7), govde(r) * .2), 1.5), 'acik', 1.0)


def kalkan_agir(r):
    return kalkan(r, 'topuz')


def kalkan_catla(r):
    """Kalkan catladi ama elde: darbe + uzayan catirti."""
    o = topla(tahta(r, r.uniform(120, 165), .4) * .8, catirti(r, .5, 22, .07) * .75, patlama(r, .09, 700, 5200, .0004, .010) * .35, govde(r, 1.3) * .3)
    return yanki(doyur(o, 1.6), 'acik', 1.0)


def kirilma(r):
    """Kalkan / tahta parcalanmasi: sert kirilma, kiymik yagmuru, yere dusen parcalar."""
    o = topla(tahta(r, r.uniform(85, 115), .6, .045) * 1.0, patlama(r, .14, 500, 7000, .0003, .016) * .5, catirti(r, .5, 46, .08) * .9, govde(r, 1.7) * .5)
    for _ in range(9):
        o = topla(o, geciktir(tahta(r, r.uniform(260, 760), .18, .06) * r.uniform(.10, .34), r.uniform(.22, .75)))
    return yanki(doyur(o, 1.7), 'acik', 1.1)


def savun_kir(r):
    """Savunma kirildi: agir darbe, silah yana savrulur, zirh sarsilir."""
    a = norm(celik(r, .9, .0005, boy=.88, kavrama=8))
    o = topla(govde(r, 2.0) * .9, a * .55, levha(r, 1.5, .0007, .5) * .45, cit(r, .5), geciktir(surtme(r, a, .24, .34), .03))
    o = topla(o, geciktir(levha_tikirti(r, 7, .07) * .4, .05), geciktir(savur(r, .24, 260, 900) * .25, .07))
    return yanki(doyur(o, 1.7), 'avlu', .7)


def esya_dus(r):
    """Yere dusen silah: birkac sekme, giderek sonen cinlama."""
    o = np.zeros(ornek(1.1))
    t, g = 0.0, 1.0
    for k in range(r.randint(3, 6)):
        koy(o, norm(celik(r, .4, .0005, boy=r.uniform(.7, .95), kavrama=18 + 10 * k)), ornek(t), g * .7)
        koy(o, govde(r, .8), ornek(t), g * .5)
        t += r.uniform(.09, .19) * .82 ** k
        g *= r.uniform(.45, .65)
    return o


# ================================================================ savurma, yay, ok
def savur(r, s=.30, f0=420, f1=1500, uc=1.0):
    """Havayi yaran silah: frekans ve guc uc hizini izler; ince agiz tiz fisilti ekler."""
    n = ornek(s)
    t = np.linspace(0, 1, n)
    tep = r.uniform(.46, .60)
    hiz = np.exp(-np.abs((t - tep) / np.where(t < tep, .30, .22)) ** 2)
    f = f0 + (f1 - f0) * hiz ** 1.3
    x = gezen_bant(renkli(r, n, .5), f, 2.2)
    y = gezen_bant(beyaz(r, n), np.minimum(9000, f * 3.6), 1.6)
    return norm(x / x.std() * hiz ** 2.2 + y / y.std() * hiz ** 3.4 * .32 * uc) * np.sin(np.pi * t) ** .3


def savur_hafif(r):
    return savur(r, r.uniform(.28, .36), r.uniform(330, 460), r.uniform(1300, 1900))


def savur_agir(r):
    x = savur(r, r.uniform(.42, .54), r.uniform(150, 210), r.uniform(620, 900), .5)
    return topla(x, alcak(x, 260, 2) * .8)


def firlat(r):
    return topla(savur(r, .34, 260, 1150), geciktir(kumas(r, .14, .24), .02))


def kiris(r, f, s=.4):
    """Yay kirisi: gerilimi dusen tel + tahta kollar + avuca vuran kiris."""
    n = ornek(s)
    t = np.arange(n) / SR
    fr = f * (.80 + .20 * np.exp(-t / .030))
    ph = 2 * np.pi * np.cumsum(fr) / SR
    tel = sum(np.sin(k * ph + r.uniform(0, 6)) * np.exp(-t * (13 + 7 * k)) / k ** 1.1 for k in range(1, 9))
    kol = kipler(r, .25, np.array([92, 231, 478, 860, 1390]) * r.uniform(.93, 1.07), [.045, .032, .02, .012, .008], [1, .9, .7, .5, .3], .0008)
    return tel * vurus_zarfi(n, .001, 1) * .34, kol


def yay(r):
    tel, kol = kiris(r, r.uniform(128, 172))
    x = topla(tel, kol * .30, patlama(r, .06, 900, 5200, .0004, .006) * .30, patlama(r, .1, 180, 700, .001, .014) * .16)
    return yanki(doyur(topla(x, geciktir(savur(r, .20, 1500, 3600) * .28, .012)), 1.3), 'acik', .8)


def arbalet(r):
    tel, kol = kiris(r, r.uniform(92, 116), .3)
    prod = norm(celik(r, .35, .0005, boy=.65, kalin=.012, en=.03, kavrama=22)) * .32
    dip = tahta(r, r.uniform(150, 190), .25, .06, .0005) * .6
    x = topla(tel * .9, kol * .25, prod, dip, cit(r, .3), govde(r, .9) * .35)
    return yanki(doyur(topla(x, geciktir(savur(r, .18, 1600, 3900) * .25, .010)), 1.6), 'acik', .8)


def gicirti(r, s, f=(420, 900), sik=(30, 80), govde_f=None):
    """Tutunma-kayma gicirtisi: sikligi degisen darbecikler tahta / deri kiplerinden gecer."""
    n = ornek(s)
    hiz = noktali(n, [(0, sik[0]), (r.uniform(.3, .7), sik[1]), (1, r.uniform(*sik))]) * (1 + .25 * alcak(beyaz(r, n), 14) * 20)
    ph = np.cumsum(np.maximum(5, hiz)) / SR
    vur = np.diff(np.floor(ph), prepend=0) * r.uniform(.3, 1, n)
    f0 = r.uniform(*f)
    kip = np.array(govde_f or [f0, f0 * 1.74, f0 * 2.61, f0 * 3.9])
    ir = kipler(r, .08, kip, [.010, .007, .005, .003], [1, .7, .5, .3], .0002)
    return norm(evris(vur, ir)[:n]) * noktali(n, [(0, 0), (.12, .8), (.8, 1), (1, 0)])


def yay_ger(r):
    """Yay gerilmesi: tahta kollarin artan gicirtisi ve kirisin ince iniltisi."""
    s = r.uniform(.58, .72)
    n = ornek(s)
    g = gicirti(r, s, (380, 700), (26, 95)) * noktali(n, [(0, .3), (1, 1)])
    t = np.arange(n) / SR
    tel = np.sin(2 * np.pi * np.cumsum(noktali(n, [(0, 190), (1, 330)])) / SR) * noktali(n, [(0, 0), (.5, .3), (.9, 1), (1, 0)]) * (.6 + .4 * np.sin(2 * np.pi * 31 * t))
    return topla(g, tel * .05, kumas(r, .3, .25), geciktir(tahta(r, 520, .06) * .2, .01))


def arb_kur(r):
    """Arbalet kurma: mandal disleri, gerilen kollar, yerine oturan kiris."""
    o = gicirti(r, 1.15, (260, 420), (18, 46)) * .22
    for i in range(6):
        t = .12 + i * .145 + r.uniform(-.012, .012)
        o = topla(o, geciktir(norm(celik(r, .09, .0003, boy=.12, kalin=.006, kavrama=70)) * .5, t), geciktir(tahta(r, 430, .08) * .32, t + .003))
    return topla(o, geciktir(tahta(r, 210, .22) * .95, 1.05), geciktir(norm(celik(r, .16, .0004, boy=.2, kalin=.008, kavrama=40)) * .45, 1.055))


def ok_gecis(r):
    """Kulagin yanindan gecen ok: Doppler kaymasi ve tuylerin titremesi."""
    s = .42
    n = ornek(s)
    t = np.arange(n) / SR - s * .5
    v, d = r.uniform(42, 60), r.uniform(.8, 2.2)
    uzak = np.sqrt((v * t) ** 2 + d * d)
    dop = 1 / (1 + v * v * t / uzak / 343)
    titre = 1 + .45 * np.sin(2 * np.pi * r.uniform(48, 85) * t)
    f = r.uniform(1500, 2300) * dop
    x = gezen_bant(beyaz(r, n), f, 5)
    y = gezen_bant(beyaz(r, n), np.minimum(11000, f * 2.7), 1.5)
    g = (d / uzak) ** 1.2
    return (x / x.std() + y / y.std() * .5) * g * titre * np.clip((s * .5 - np.abs(t)) / .05, 0, 1)


def ok_titre(r, k=1.0):
    """Saplanan okun titreyen govdesi."""
    f = r.uniform(58, 78)
    x = kipler(r, .3, [f, f * 2.76, f * 5.4, f * 8.9], [.075, .05, .032, .02], [1, .8, .55, .3], .0004)
    n = len(x)
    return x * (1 + .5 * np.sin(2 * np.pi * f * .5 * np.arange(n) / SR)) * k


def ok_isabet(r, yuzey):
    uc = topla(patlama(r, .03, 1500, 7500, .0002, .003) * .4, kipler(r, .06, [820, 1750, 2900], [.010, .006, .004], [.5, .4, .3], .0002))
    if yuzey == 'kalkan':
        o = topla(uc, tahta(r, r.uniform(240, 330), .25, .06, .0003), ok_titre(r, .30), catirti(r, .05, 2, .01) * .2)
    elif yuzey == 'ahsap':
        o = topla(uc, tahta(r, r.uniform(330, 480), .2, .07, .0003) * .9, ok_titre(r, .42))
    elif yuzey == 'zirh':
        o = topla(uc, levha(r, .7, .00015, .3) * .7, halka_yagmuru(r, .12, 40) * .22, govde(r, .7) * .3)
    elif yuzey == 'et':
        o = topla(uc * .5, govde(r, .75), kumas(r, .08, .24), ok_titre(r, .10))
    elif yuzey == 'tas':
        o = topla(uc * 1.2, norm(celik(r, .25, .0001, boy=.09, kalin=.006, kavrama=28)) * .4, geciktir(tahta(r, 700, .08) * .3, r.uniform(.02, .05)))
    else:
        o = topla(uc * .3, patlama(r, .1, 90, 750, .001, .016) * .4, patlama(r, .09, 900, 4200, .003, .016) * .14, ok_titre(r, .22))
    return yanki(doyur(o, 1.4), 'acik', .9)


# ================================================================ kargi
def kargi_kir(r):
    """Mizrak boyunda kargi catlamasi: silah gibi patlayan kirilma, kiymikler, dusen parcalar."""
    ilk = topla(patlama(r, .10, 400, 9000, .0002, .009), tahta(r, r.uniform(190, 260), .4, .04, .0002) * .9, catirti(r, .4, 40, .05, (700, 4200)) * .9)
    o = topla(ilk, govde(r, 2.0) * .8, levha(r, 1.2, .0005, .4) * .35)
    for _ in range(6):
        o = topla(o, geciktir(tahta(r, r.uniform(320, 620), .2) * r.uniform(.1, .28), r.uniform(.35, .95)))
    return yanki(doyur(o, 1.8), 'acik', 1.2)


def kargi_vur(r):
    o = topla(govde(r, 2.2), tahta(r, 150, .35, .05, .0008) * .6, levha(r, 1.3, .0006, .5) * .45, patlama(r, .06, 900, 5200, .0005, .008) * .3)
    return yanki(doyur(o, 1.7), 'acik', 1.0)


# ================================================================ ayak sesleri
def temas_zamani(r):
    """Topuk ve taban temaslari."""
    return 0.0, r.uniform(.055, .090)


def citir(r, s, adet, lo, hi, egri, tane_s=.004):
    """Tane tane ezilme (kar, cakil, kuru ot). egri: zamana gore yogunluk noktalari."""
    n = ornek(s)
    p = noktali(n, egri)
    p = p / p.sum()
    o = np.zeros(n + ornek(.03))
    for k in r.choice(n, adet, p=p):
        m = ornek(tane_s * r.uniform(.6, 2.2))
        w = beyaz(r, m) * np.exp(-np.arange(m) / (m * .25))
        o[k:k + m] += w * r.uniform(.1, 1) ** 2
    return bant(o, lo, hi)


def adim(r, yuzey='toprak'):
    t0, t1 = temas_zamani(r)
    if yuzey == 'ot':
        ez = citir(r, .20, 150, 1700, 7600, [(0, .3), (.15, 1), (.5, .5), (.65, .9), (1, 0)])
        o = topla(patlama(r, .1, 75, 260, .004, .020) * .30, geciktir(patlama(r, .1, 90, 340, .004, .018) * .2, t1), norm(ez) * .55, kumas(r, .16, .16))
    elif yuzey == 'toprak':
        ez = citir(r, .17, 70, 700, 4300, [(0, 1), (.25, .4), (.55, 1), (1, 0)])
        o = topla(patlama(r, .1, 80, 420, .002, .018) * .50, geciktir(patlama(r, .1, 110, 560, .003, .016) * .34, t1), norm(ez) * .34)
    elif yuzey == 'tas':
        def topuk(q, g):
            return topla(patlama(q, .04, 700, 4600, .0004, .0045) * .34, kipler(q, .08, [205, 415, 880, 1650], [.013, .010, .006, .004], [1, .8, .7, .4], .0006) * .7) * g
        surt = citir(r, .14, 60, 2200, 7200, [(0, .1), (.4, 1), (1, 0)])
        o = yanki(topla(topuk(r, 1), geciktir(topuk(r, .62), t1), norm(surt) * .12), 'oda', .5)
    elif yuzey == 'kar':
        ez = citir(r, .25, 420, 320, 3300, [(0, .2), (.10, 1), (.38, .55), (.55, 1), (.8, .4), (1, 0)], .0035)
        gic = gicirti(r, .16, (900, 1500), (90, 210)) * .10
        o = topla(norm(ez), geciktir(gic, .03), patlama(r, .12, 70, 230, .006, .026) * .28)
    elif yuzey == 'ahsap':
        def tabla(q, g):
            f = np.array([88, 163, 292, 455, 760, 1210]) * q.uniform(.92, 1.08)
            return topla(kipler(q, .3, f, [.055, .048, .034, .022, .012, .007], [1, .95, .8, .6, .4, .25], .0011), patlama(q, .03, 600, 4200, .0005, .005) * .28) * g
        o = topla(tabla(r, 1), geciktir(tabla(r, .55), t1))
        if r.uniform() < .4:
            o = topla(o, geciktir(gicirti(r, .16, (300, 520), (30, 70)) * .10, .06))
    else:                                                       # su
        def kabarcik(q):
            f, s = q.uniform(480, 2300), q.uniform(.012, .035)
            t = zaman(s)
            return np.sin(2 * np.pi * (f * t + f * q.uniform(4, 11) * t * t)) * np.exp(-t / (s * .35)) * np.clip(t / .001, 0, 1)
        sac = patlama(r, .32, 480, 6200, .010, .060) * .30
        o = topla(sac, tane_yagmuru(r, .4, 34, lambda q: .01 + q.exponential(.09), kabarcik, (.1, .8)) * .55, patlama(r, .12, 80, 330, .004, .022) * .30)
    return o


def zirh_adim(r):
    """Adimin ustune binen zirh katmani (zemin sesi yok)."""
    o = topla(halka_yagmuru(r, .16, 45, .03) * .55, geciktir(halka_yagmuru(r, .14, 30, .03) * .4, r.uniform(.06, .09)))
    return topla(o, geciktir(levha_tikirti(r, 3, .035) * .55, .004), geciktir(deri_ses(r, .22), .02))


def adim_zirhli(r):
    return topla(adim(r, 'toprak'), zirh_adim(r) * .55)


# ================================================================ nal
def nal_vurus(r, yuzey='toprak'):
    """Tek nal vurusu. ~120 kg'lik bacak: adimdan daha tok ve sert."""
    guum = topla(patlama(r, .16, 52, 190, .002, .030) * .55, kipler(r, .14, np.array([96, 172, 330]) * r.uniform(.9, 1.1), [.030, .022, .012], [1, .8, .4], .002) * .7)
    tik_ = kipler(r, .06, np.array([520, 940, 1500]) * r.uniform(.9, 1.1), [.010, .007, .004], [1, .7, .4], .0008)
    if yuzey == 'ot':
        ez = citir(r, .14, 90, 1200, 6400, [(0, .6), (.2, 1), (1, 0)])
        return topla(guum * .9, tik_ * .10, norm(ez) * .28)
    if yuzey == 'toprak':
        ez = citir(r, .22, 60, 600, 4200, [(0, .5), (.12, 1), (.5, .3), (1, 0)])
        return topla(guum, tik_ * .26, norm(ez) * .26, patlama(r, .1, 190, 1100, .001, .012) * .18)
    if yuzey == 'tas':
        f = np.array([690, 1180, 1870, 2760, 4050, 5600]) * r.uniform(.92, 1.08)
        demir = kipler(r, .16, f, [.020, .024, .019, .014, .009, .006], [1, .95, .8, .55, .4, .25], .00025)
        return yanki(topla(guum * .5, demir * .62, cit(r, .30), tik_ * .4), 'oda', .5)
    if yuzey == 'kar':
        ez = citir(r, .22, 330, 280, 2700, [(0, .5), (.15, 1), (.6, .5), (1, 0)], .004)
        return topla(guum * .8, norm(ez) * .60)
    if yuzey == 'ahsap':
        f = np.array([68, 121, 205, 340, 560, 930, 1480]) * r.uniform(.85, 1.15) * r.uniform(.94, 1.06, 7)
        g = np.array([.8, 1, .95, .8, .6, .45, .3]) * r.uniform(.6, 1.1, 7)
        return topla(kipler(r, .4, f, [.085, .070, .050, .032, .020, .013, .008], g, .0008), tik_ * .7, patlama(r, .05, 500, 3600, .0005, .006) * r.uniform(.16, .30))
    return topla(adim(r, 'su') * .9, guum * .7)                 # su


def nal_uzak(r):
    """Uzaktan gelen suvari ugultusu: onlarca nal, yalniz pesler kalir."""
    s = r.uniform(3.0, 4.4)
    hav = [nal_vurus(r, 'toprak') for _ in range(8)]
    o = np.zeros(ornek(s + .4))
    for _ in range(r.randint(5, 16)):
        t, per = r.uniform(0, .5), r.uniform(.38, .52)
        while t < s:
            for d in (0, .105, .20):
                koy(o, hizla(hav[r.randint(8)], r.uniform(.8, 1.1)), ornek(t + d + r.uniform(-.012, .012)), r.uniform(.3, 1))
            t += per * r.uniform(.96, 1.04)
    n = len(o)
    return alcak(o, r.uniform(420, 950), 2) * noktali(n, [(0, .25), (r.uniform(.15, .5), 1), (.75, .8), (1, 0)])


def kosum(r):
    """Kosum takimi: kucuk tokalar, zincir ve deri."""
    o = gicirti(r, .28, (320, 560), (24, 60)) * .28
    for _ in range(r.randint(5, 10)):
        f = r.uniform(2300, 5200)
        o = topla(o, geciktir(kipler(r, .14, [f, f * 1.53, f * 2.37], [.028, .018, .010], [1, .7, .4], .0001) * r.uniform(.1, .5), r.uniform(0, .26)))
    return o


def cingirak(r):
    """At kosumundaki cingirak: icinde bilye olan kucuk pirinc kureler."""
    o = np.zeros(ornek(.65))
    cesit = [r.uniform(2100, 4300) for _ in range(6)]
    for salla in (0, r.uniform(.13, .17), r.uniform(.27, .33)):
        for f in cesit:
            t = salla + abs(r.normal(0, .012))
            for _ in range(r.randint(2, 5)):                    # bilye kurenin icinde seker
                koy(o, kipler(r, .22, [f, f * 1.006, f * 1.98, f * 2.83], [.045, .043, .024, .014], [1, .7, .45, .3], .00008), ornek(t), r.uniform(.15, .6))
                t += r.uniform(.006, .022)
    return o


def can_kucuk(r):
    """Kucuk el cani: vurma tonu, kucuk ucluyle zengin, 1,5 sn cinlar."""
    f = r.choice([1174.7, 1318.5, 1568.0, 1760.0, 1975.5]) * r.uniform(.998, 1.002)
    kat = np.array([.5, 1, 1.19, 1.5, 2.0, 2.52, 3.01, 4.1])
    x = kipler(r, 2.0, np.concatenate([f * kat, f * kat * 1.0021]), np.tile([.42, .46, .34, .26, .28, .16, .10, .06], 2), np.tile([.35, 1, .5, .3, .55, .25, .2, .12], 2), .0002)
    return yanki(topla(x, cit(r, .10)), 'avlu', .7)


def esya_kusan(r):
    """Silah kusanma: kin, kayis, kabza."""
    kin = surtme(r, norm(celik(r, .5, .0002, kavrama=14)), r.uniform(.16, .24), .55)
    return topla(kumas(r, .16, .3), kin, geciktir(norm(celik(r, .45, .0003, kavrama=9)) * .34, .15), geciktir(deri_ses(r, .45), .02))


def eyer(r):
    return topla(gicirti(r, .4, (260, 460), (22, 64)) * .6, geciktir(govde(r, 1.1) * .45, .17), geciktir(kosum(r) * .5, .12), kumas(r, .22, .25))


# ================================================================ kar topu
def kar_topu(r):
    """Kar topu firlatma: kolun kumasi + tok, yumusak ucus."""
    return topla(savur(r, r.uniform(.26, .34), 210, 820, .35), kumas(r, .16, .30), geciktir(norm(citir(r, .08, 60, 500, 3200, [(0, 1), (1, 0)])) * .10, .03))


def kar_topu_isabet(r):
    """Yumusak kar dagilmasi: tok 'puf' ve serpilen taneler."""
    ez = citir(r, .16, 330, 380, 3600, [(0, 1), (.2, .8), (1, 0)], .004)
    serp = citir(r, .34, 170, 1500, 6500, [(0, .4), (.2, 1), (1, 0)], .004)
    return topla(patlama(r, .14, 90, 420, .002, .022) * .42, norm(ez) * .75, norm(serp) * .16, patlama(r, .30, 900, 5000, .004, .060) * .035)


# ================================================================ kusatma
def tas_parca(r, irilik):
    """Tek tasin baska tasa carpmasi. irilik 0-1: buyuk tas = pes."""
    f0 = 2100 * (1 - irilik) ** 1.6 + 130
    f = f0 * np.cumprod(np.concatenate([[1], r.uniform(1.2, 1.7, 7)]))
    x = kipler(r, .14, f, (.004 + .018 * irilik) * np.linspace(1, .3, 8), r.uniform(.4, 1, 8), .0002 + .0012 * irilik)
    return topla(x, patlama(r, .08, 200 + 500 * (1 - irilik), 3800, .0005, .004 + .016 * irilik) * .22)


def guum(r, f0, s, sonum):
    """Yer sarsintisi: pese kayan alt ton."""
    n = ornek(s)
    t = np.arange(n) / SR
    f = f0 * (.62 + .38 * np.exp(-t / .07))
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * vurus_zarfi(n, .004, sonum)


def gulle(r):
    """Mancinik tasinin inisi."""
    o = topla(guum(r, r.uniform(52, 64), 1.3, .24) * 1.1, patlama(r, 1.0, 45, 900, .003, .12) * .55, patlama(r, .1, 900, 6000, .0005, .010) * .3)
    dok = tane_yagmuru(r, 1.7, 64, lambda q: .05 + q.exponential(.32), lambda q: tas_parca(q, q.uniform(.1, .7)), (.05, .7))
    return yanki(doyur(topla(o, dok * .7), 1.7), 'vadi', .9)


def kapi_darbe(r, k=1.0):
    """Buyuk mese kapi: cok pes tahta + demir kusaklar."""
    f = np.array([47, 71, 104, 149, 212, 301, 433, 640]) * r.uniform(.95, 1.05)
    t = kipler(r, 1.1, f, [.24, .20, .16, .12, .085, .055, .034, .020], [1, .95, .9, .75, .6, .45, .3, .2], .0025)
    demir = norm(kipler(r, .5, r.uniform(420, 3600, 16), r.uniform(.02, .06, 16), r.uniform(.2, 1, 16), .0006))
    return topla(norm(t), patlama(r, .3, 90, 1300, .002, .035) * .34, geciktir(demir * .26, .006), geciktir(demir * .12, .055)) * k


def kapi(r):
    return yanki(doyur(kapi_darbe(r), 1.5), 'avlu', 1.0)


def kocbasi(r):
    """Kocbasi darbesi: demir basli kutuk + kapi + zincir."""
    o = topla(kapi_darbe(r), guum(r, 58, .8, .16) * .8, levha(r, 2.2, .0012, .5) * .22, geciktir(gicirti(r, .5, (180, 300), (12, 30)) * .16, .12))
    return yanki(doyur(topla(o, geciktir(halka_yagmuru(r, .4, 60, .09) * .10, .05)), 1.8), 'avlu', 1.1)


def kapi_kir(r):
    """Kapinin yikilmasi: kirilma, dusen kanatlar, zincirler."""
    o = topla(kapi_darbe(r), kirilma(r) * .9, catirti(r, 1.2, 70, .25, (200, 1800)) * .9)
    for t in (.55, .95):
        o = topla(o, geciktir(kapi_darbe(r) * .8, t + r.uniform(-.05, .05)), geciktir(guum(r, 50, .9, .2) * .7, t))
    o = topla(o, geciktir(tane_yagmuru(r, 1.6, 40, lambda q: q.exponential(.4), lambda q: tahta(q, q.uniform(180, 700), .2), (.05, .5)), .4))
    return yanki(doyur(o, 1.9), 'avlu', 1.2)


def kapi_ac(r):
    """Agir kapinin mentese gicirtisi ve kol surgusu."""
    n1 = gicirti(r, 1.9, (150, 240), (14, 38)) * .8
    n2 = gicirti(r, 1.7, (420, 640), (30, 70)) * .3
    surgu = topla(tahta(r, 130, .3) * .8, norm(celik(r, .3, .0006, boy=.5, kalin=.02, kavrama=30)) * .4)
    return yanki(topla(surgu, geciktir(topla(n1, n2), .25), geciktir(kapi_darbe(r) * .55, 2.1)), 'avlu', 1.2)


def mancinik(r):
    """Mancinik atisi: halat gerginligi, serbest kalan kol, hava, takoza vurus, sallanan govde."""
    o = topla(gicirti(r, .5, (170, 280), (16, 60)) * .45, geciktir(norm(celik(r, .2, .0005, boy=.3, kalin=.012, kavrama=40)) * .4, .30))
    o = topla(o, geciktir(savur(r, .75, 90, 520, .3) * .75, .32), geciktir(savur(r, .4, 260, 900) * .25, .74))
    vur = topla(tahta(r, 62, .7, .035, .0016) * 1.1, guum(r, 55, .6, .14) * .7, patlama(r, .2, 120, 1500, .001, .022) * .25)
    o = topla(o, geciktir(vur, .84), geciktir(gicirti(r, .9, (150, 230), (9, 26)) * .22, 1.0))
    return yanki(doyur(o, 1.5), 'vadi', .7)


def tekerlek(r):
    """Kocbasi / araba tekerlegi: donen agac dingil ve yer."""
    s = 1.7
    n = ornek(s)
    t = np.arange(n) / SR
    yer = bant(renkli(r, n, 1), 45, 420) * (1 + .5 * np.sin(2 * np.pi * 2.6 * t + r.uniform(0, 6)))
    o = yer / yer.std() * .24
    for k in range(3):
        o = topla(o, geciktir(gicirti(r, .34, (240, 520), (26, 66)) * .30, .08 + k * .52 + r.uniform(-.04, .04)))
    for k in range(5):
        o = topla(o, geciktir(tahta(r, r.uniform(140, 260), .2) * r.uniform(.10, .30), r.uniform(0, 1.4)))
    return o[:n] * np.sin(np.pi * t / s) ** .5


def merdiven(r):
    """Kusatma merdiveninin sura dayanmasi."""
    o = topla(tahta(r, 118, .5, .045, .001), tas_parca(r, .7) * .5, govde(r, 1.4) * .4)
    for t, g in ((.13, .55), (.26, .35), (.36, .2)):
        o = topla(o, geciktir(tahta(r, r.uniform(150, 240), .35) * g, t + r.uniform(-.02, .02)), geciktir(tas_parca(r, .5) * g * .6, t))
    return yanki(doyur(topla(o, geciktir(gicirti(r, .4, (220, 360), (14, 34)) * .18, .3)), 1.5), 'avlu', .9)


def merdiven_dus(r):
    o = topla(savur(r, .8, 70, 330, .2) * .4, geciktir(gicirti(r, .5, (180, 300), (12, 40)) * .3, 0))
    o = topla(o, geciktir(topla(kirilma(r) * .7, guum(r, 60, .7, .16) * .7, tahta(r, 90, .6, .04)), .78))
    return yanki(doyur(o, 1.6), 'avlu', 1.0)


def duvar_yikil(r):
    """Sur cokusu: ilk catlak, uzun tas seli, toz ve oturan parcalar."""
    o = topla(tas_parca(r, .95) * 1.2, guum(r, 46, 2.0, .5), guum(r, 38, 2.6, .8) * .6)
    sel = tane_yagmuru(r, 3.4, 230, lambda q: q.gamma(2.2, .34), lambda q: tas_parca(q, q.beta(2, 1.6)), (.08, 1))
    n = ornek(3.2)
    toz = bant(renkli(r, n, 1), 60, 1500)
    toz = toz / toz.std() * noktali(n, [(0, 0), (.1, 1), (.35, .7), (1, 0)]) ** 1.5 * .30
    return yanki(doyur(topla(o, norm(sel) * 1.2, toz), 1.9), 'vadi', 1.0)


# ================================================================ arayuz (2B, kisa, sicak)
def tik(r):
    return topla(tahta(r, r.uniform(600, 680), .07, .06, .0005) * .8, kipler(r, .08, [2350, 3700], [.012, .007], [.16, .08], .0002))


def uzer(r):
    return tahta(r, r.uniform(840, 960), .04, .09, .0007)


def sayfa(r):
    """Parsomen cevirme."""
    s = r.uniform(.30, .40)
    n = ornek(s)
    x = gezen_bant(beyaz(r, n), noktali(n, [(0, 1700), (.45, 4200), (1, 2100)]), 1.1)
    x *= noktali(n, [(0, 0), (.12, .5), (.45, 1), (.7, .45), (.8, .8), (1, 0)])
    return x / x.std() * .3 + citir(r, s, 60, 1800, 8000, [(0, .3), (.5, 1), (1, .1)])[:n] * .35


def sikke(r):
    f = r.uniform(3900, 5600)
    return kipler(r, .3, [f, f * 1.38, f * 1.9, f * 2.47], [.060, .048, .032, .02], [1, .8, .55, .35], .00006)


def para(r):
    """Kesedeki sikkeler."""
    o = kumas(r, .12, .12)
    t = 0
    for _ in range(r.randint(5, 9)):
        o = topla(o, geciktir(sikke(r) * r.uniform(.25, 1), t))
        t += r.uniform(.018, .070)
    return topla(o, deri_ses(r, .18))


def muhur(r):
    """Balmumuna basilan muhur: tok basma ve kisa parsomen."""
    return topla(govde(r, .8) * .7, tahta(r, 230, .2, .07, .0012) * .55, geciktir(sayfa(r) * .16, .06), kipler(r, .1, [1450], [.018], [.10], .0004))


def insaat(r):
    """Uc cekic vurusu ve keresteler."""
    o = np.zeros(ornek(1.1))
    for k, g in enumerate((.8, 1, .9)):
        t = .02 + k * .27 + r.uniform(-.01, .01)
        koy(o, topla(tahta(r, r.uniform(330, 400), .2, .06, .0004), norm(celik(r, .2, .0002, boy=.11, kalin=.02, kavrama=34)) * .32), ornek(t), g)
    return yanki(o, 'avlu', .8)


def orse(r):
    """Demirci orsu: ucuz ama inandirici cift ton."""
    f = r.uniform(1080, 1260)
    x = kipler(r, .9, [f, f * 1.005, f * 1.74, f * 2.91, f * 4.3, f * 6.2], [.24, .23, .16, .10, .06, .03], [1, .7, .8, .5, .3, .2], .00012)
    return topla(x, cit(r, .5))


def ates_tane(r):
    """Odun citirtisi: tek patlama."""
    if r.uniform() < .25:
        return tahta(r, r.uniform(500, 1500), .06, .08, .0001, 6) * 1.3
    return patlama(r, .012, r.uniform(900, 2500), r.uniform(5000, 11000), .00008, r.uniform(.0006, .003))
