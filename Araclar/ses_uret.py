# Oyunun butun seslerini ve muzigini kodla sentezler (yalniz numpy). Ornek, indirme ya da uretici servis yok.
# Kullanim: python ses_uret.py <proje_koku> [anahtar ya da kume ...]   ornek: python ses_uret.py . kilic kalkan  |  python ses_uret.py . @ortam
# Cikti: UnityProje/Assets/Ses/<anahtar>_<no>.wav (kisa, mono) ve Assets/Ses/Uzun/<anahtar>_<no>.wav (dongu ve muzik, stereo)
import glob
import os
import sys
import time
from concurrent.futures import ProcessPoolExecutor
import numpy as np
import ses_canli as canli
import ses_carpma as c
import ses_muzik as muzik
import ses_ortam as ortam
from ses_temel import bitir, bitir_uzun, yaz

SILAH = ('kilic', 'balta', 'topuz', 'mizrak')
ZIRH = ('kumas', 'deri', 'zincir', 'plaka')
YUZEY = ('ot', 'toprak', 'tas', 'kar', 'ahsap', 'su')

# Kume: hedef gurluk (LUFS; kisa seslerde en gur 200 ms, uzunlarda butunlesik). ses_denetim.py ayni tabloyu kullanir.
HEDEF = dict(carpma=-15, savurma=-16, ok=-16, adim=-18, nal=-16, insan=-15, hayvan=-16, kalabalik=-14, buyuk=-13.5, boru=-14,
             arayuz=-20, ortam=-22, yatak=-21, muzik=-16, muzik_yogun=-14.5, isaret=-14)

# Kume rengi: carpmalarda alt ugultuyu geri ceker, 1-4 kHz'i one alir; kucuk hoparlorde (video, dizustu) da vurus duyulur.
RENK = dict(carpma=[('raf', 330, .7, 9), ('tepe', 2600, .8, 3)], nal=[('raf', 300, .7, 8), ('tepe', 900, .9, 2)], adim=[('raf', 300, .7, 7)],
            ok=[('raf', 330, .7, 6)], buyuk=[('raf', 280, .7, 5)], ortam=[('raf', 260, .7, 5)], yatak=[('raf', 300, .7, 3)],
            muzik=[('raf', 2600, .7, 4)], muzik_yogun=[('raf', 2600, .7, 3)])

# anahtar -> (kume, cesit sayisi, uretici(r, i))
KISA = {}


def ekle(kume, adet, **uretici):
    for ad, f in uretici.items():
        KISA[ad] = (kume, adet, f)


def tek(f):
    """Yalniz rastgele durum alan ureticiyi (r, i) bicimine getirir."""
    return lambda r, i: f(r)


def _tabloyu_kur():
    # carpma
    ekle('carpma', 8, kilic=tek(c.kilic), zirh=tek(c.zirh), et=tek(c.et))
    ekle('carpma', 5, parry=tek(c.parry), metal=tek(c.metal), tekme=tek(c.tekme), ezme=tek(c.ezme), kalkan_kenar=tek(c.kalkan_kenar), kalkan_catla=tek(c.kalkan_catla))
    ekle('carpma', 4, savun_kir=tek(c.savun_kir), kirilma=tek(c.kirilma), kargi_kir=tek(c.kargi_kir), kargi_vur=tek(c.kargi_vur), esya_dus=tek(c.esya_dus))
    for s in SILAH:
        ekle('carpma', 6, **{'kalkan_' + s: lambda r, i, s=s: c.kalkan(r, s)})
        for z in ZIRH:
            ekle('carpma', 6, **{f'vur_{s}_{z}': lambda r, i, s=s, z=z: c.vurus(r, s, z)})
    ekle('carpma', 8, kalkan=lambda r, i: c.kalkan(r, SILAH[(0, 3, 0, 1)[i % 4]]))
    ekle('carpma', 6, kalkan_agir=tek(c.kalkan_agir), dusus=tek(c.dusus), carpisma_uzak=carpisma_uzak, kar_topu_isabet=tek(c.kar_topu_isabet))
    for z in ('kumas', 'zincir', 'plaka'):
        ekle('carpma', 5, **{'dusus_' + z: lambda r, i, z=z: c.dusus(r, z)})
    # savurma ve ok
    ekle('savurma', 8, savur=tek(c.savur_hafif))
    ekle('savurma', 6, savur_agir=tek(c.savur_agir))
    ekle('savurma', 4, firlat=tek(c.firlat), kusan=tek(c.esya_kusan), eyer=tek(c.eyer), kar_topu=tek(c.kar_topu))
    ekle('ok', 8, yay=tek(c.yay), ok_gecis=tek(c.ok_gecis))
    ekle('ok', 5, arbalet=tek(c.arbalet), yay_ger=tek(c.yay_ger))
    ekle('ok', 3, arb_kur=tek(c.arb_kur))
    for y, n in (('kalkan', 7), ('et', 7), ('zirh', 6), ('toprak', 6), ('ahsap', 5), ('tas', 5)):
        ekle('ok', n, **{'ok_' + y: lambda r, i, y=y: c.ok_isabet(r, y)})
    # adim ve nal
    for y in YUZEY:
        ekle('adim', 8, **{'adim_' + y: lambda r, i, y=y: c.adim(r, y)})
        ekle('nal', 8 if y in ('ot', 'toprak', 'tas', 'kar') else 6, **{'nal_' + y: lambda r, i, y=y: c.nal_vurus(r, y)})
    ekle('adim', 8, adim=tek(c.adim), adim_zirh=tek(c.adim_zirhli), zirh_adim=tek(c.zirh_adim))
    ekle('nal', 8, nal=tek(c.nal_vurus))
    ekle('nal', 5, kosum=tek(c.kosum), cingirak=tek(c.cingirak))
    ekle('nal', 3, nal_uzak=tek(c.nal_uzak))
    # canlilar
    ekle('insan', 10, efor=canli.efor, aci=canli.aci, olum=canli.olum, yanit=canli.yanit)
    ekle('insan', 6, kacis=canli.kacis, kahkaha=canli.kahkaha)
    ekle('insan', 4, nara=canli.nara)
    ekle('insan', 2, islik=canli.islik)
    ekle('hayvan', 5, kisneme=canli.kisneme)
    ekle('hayvan', 6, at_soluk=canli.at_soluk)
    ekle('hayvan', 4, at_aci=canli.at_aci)
    ekle('kalabalik', 3, nara_ordu=canli.nara_ordu, hucum_kukre=canli.hucum_kukre, bozgun=canli.bozgun)
    ekle('kalabalik', 2, zafer_tezahurat=canli.zafer_tezahurat)
    # kusatma ve cevre
    ekle('buyuk', 4, gulle=tek(c.gulle), kocbasi=tek(c.kocbasi), can_kucuk=tek(c.can_kucuk))
    ekle('buyuk', 5, kapi=tek(c.kapi))
    ekle('buyuk', 3, mancinik=tek(c.mancinik), tekerlek=tek(c.tekerlek), merdiven=tek(c.merdiven), duvar_yikil=tek(c.duvar_yikil))
    ekle('buyuk', 2, merdiven_dus=tek(c.merdiven_dus), kapi_kir=tek(c.kapi_kir), kapi_ac=tek(c.kapi_ac))
    # isaretler
    for ad in muzik.BORU:
        ekle('boru', 2, **{ad: lambda r, i, ad=ad: muzik.boru_isareti(ad, i)})
    ekle('boru', 3, boru_dusman=lambda r, i: muzik.boru_dusman(i))
    for ad in muzik.DAVUL:
        ekle('boru', 2, **{ad: lambda r, i, ad=ad: muzik.davul_isareti(ad, i)})
    # arayuz
    ekle('arayuz', 3, tik=tek(c.tik), uzer=tek(c.uzer), muhur=tek(c.muhur), insaat=tek(c.insaat))
    ekle('arayuz', 4, sayfa=tek(c.sayfa), para=tek(c.para))
    ekle('arayuz', 2, bildirim=lambda r, i: muzik.bildirim(i), hata=lambda r, i: muzik.hata(i))
    ekle('arayuz', 1, gorev=lambda r, i: muzik.gorev(), seviye=lambda r, i: muzik.seviye(), fetih=lambda r, i: muzik.fetih())


def carpisma_uzak(r, i):
    """Uzaktaki birkac silah carpmasi tek dosyada: 45 m otesinde tek tek vuruslarin yerine calar."""
    from ses_temel import alcak, geciktir, topla, yanki
    o = c.norm(c.kilic(r)) * .8
    for k in range(r.randint(2, 5)):
        f = [c.kilic, c.kalkan, c.zirh][r.randint(3)]
        o = topla(o, geciktir(c.norm(f(r)) * r.uniform(.35, .9), r.uniform(.05, .55)))
    return yanki(alcak(o, 2600), 'avlu', 1.3, 1 + i % 3)


UZUN = {ad: ('yatak' if ad in ('savas_ugultu', 'savas_yakin', 'ordu_mirilti') else 'ortam', 1, lambda i, f=f: f()) for ad, f in ortam.HEPSI.items()}
UZUN.update({ad: ('muzik_yogun' if ad.endswith('yogun') else 'muzik', len(l), lambda i, l=l: l[i]()) for ad, l in muzik.DONGU.items()})
UZUN.update({ad: ('isaret' if ad in ('zafer', 'yenilgi') else 'muzik', 1, lambda i, f=f: f()) for ad, f in muzik.TEK.items()})
_tabloyu_kur()


def tohum(ad):
    """Anahtardan degismeyen tohum: tek ses yeniden uretilince digerleri degismez."""
    return sum(ord(h) * (k * 31 + 7) for k, h in enumerate(ad)) % 99991


def uret(is_):
    """(anahtar, no) -> dosya. Rastgelelik yalniz anahtar ve numaraya baglidir."""
    kok, ad, i = is_
    if ad in UZUN:
        kume, _, f = UZUN[ad]
        x = bitir_uzun(f(i), HEDEF[kume], ad not in muzik.TEK, RENK.get(kume, ()))
        yaz(f'{kok}/Uzun/{ad}_{i}.wav', x)
    else:
        kume, _, f = KISA[ad]
        x = bitir(f(np.random.RandomState(tohum(ad) + i * 101), i), HEDEF[kume], RENK.get(kume, ()))
        yaz(f'{kok}/{ad}_{i}.wav', x)
    return f'{ad}_{i}'


def secim(istek):
    if not istek:
        return list(UZUN) + list(KISA)
    o = []
    for a in istek:
        if a.startswith('@'):
            o += [k for k, v in {**UZUN, **KISA}.items() if v[0].startswith(a[1:])]
        elif a in UZUN or a in KISA:
            o.append(a)
        else:
            sys.exit('bilinmeyen anahtar: ' + a)
    return o


if __name__ == '__main__':
    kok = os.path.join(sys.argv[1] if len(sys.argv) > 1 else '.', 'UnityProje/Assets/Ses').replace('\\', '/')
    adlar = secim(sys.argv[2:])
    isler = [(kok, ad, i) for ad in adlar for i in range((UZUN.get(ad) or KISA[ad])[1])]
    isler.sort(key=lambda q: q[1] not in UZUN)                   # uzunlar once: islemciler bos kalmasin
    t0 = time.time()
    with ProcessPoolExecutor(int(os.environ.get('SES_IS', '10'))) as ex:
        for k, ad in enumerate(ex.map(uret, isler)):
            if k < 60 or k % 50 == 0:
                print(f'{time.time() - t0:5.0f}s {ad}', flush=True)
    if len(sys.argv) < 3:                                        # tam uretimde tabloda olmayan eski dosyalari bildir (silmez)
        var = {f'{kok}/{"Uzun/" if a in UZUN else ""}{a}_{i}.wav' for _, a, i in isler}
        for f in glob.glob(kok + '/**/*.wav', recursive=True):
            if f.replace('\\', '/') not in var:
                print('TABLODA YOK:', os.path.basename(f))
    print(f'SES {len(isler)} dosya, {time.time() - t0:.0f} sn')
