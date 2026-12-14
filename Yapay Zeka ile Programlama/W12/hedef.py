"""
Sipariş tutarı hesaplama modülü (test edilecek hedef kod).

Kurallar
--------
- fiyat  : birim fiyat (TL), 0'dan büyük olmalıdır (int veya float).
- adet   : tam sayı olmalı ve 1 veya daha büyük olmalıdır.
- indirim: yüzde olarak indirim oranı, 0 ile 100 arasında olmalıdır (0 ve 100 dahil).
- Hatalı girdilerde ValueError fırlatılır.
- Ara toplam = fiyat * adet
- İndirimli tutar = ara toplam - (ara toplam * indirim / 100)
- Kargo: indirimli tutar 1000 TL veya üzerindeyse kargo ücretsizdir,
  1000 TL'nin altındaysa 49.90 TL kargo ücreti eklenir.
- Sonuç 2 ondalık basamağa yuvarlanarak döndürülür.
"""

KARGO_UCRETI = 49.90
UCRETSIZ_KARGO_ESIGI = 1000


def siparis_tutari_hesapla(fiyat, adet, indirim=0):
    """Siparişin kargo dahil ödenecek toplam tutarını döndürür.

    Örnekler:
        siparis_tutari_hesapla(100, 2)        -> 249.9   (200 + 49.90 kargo)
        siparis_tutari_hesapla(500, 2, 10)    -> 949.9   (900 + 49.90 kargo)
        siparis_tutari_hesapla(1000, 1)       -> 1000.0  (eşikte kargo ücretsiz)
        siparis_tutari_hesapla(100, 1, 100)   -> 49.9    (tamamen indirimli, kargo eklenir)
        siparis_tutari_hesapla(-5, 1)         -> ValueError
    """
    if isinstance(fiyat, bool) or not isinstance(fiyat, (int, float)):
        raise ValueError("Fiyat sayısal bir değer olmalıdır.")
    if fiyat <= 0:
        raise ValueError("Fiyat 0'dan büyük olmalıdır.")
    if isinstance(adet, bool) or not isinstance(adet, int):
        raise ValueError("Adet tam sayı olmalıdır.")
    if adet < 1:
        raise ValueError("Adet en az 1 olmalıdır.")
    if isinstance(indirim, bool) or not isinstance(indirim, (int, float)):
        raise ValueError("İndirim oranı sayısal bir değer olmalıdır.")
    if indirim < 0 or indirim > 100:
        raise ValueError("İndirim oranı 0 ile 100 arasında olmalıdır.")

    ara_toplam = fiyat * adet
    indirimli_tutar = ara_toplam - ara_toplam * indirim / 100

    if indirimli_tutar >= UCRETSIZ_KARGO_ESIGI:
        kargo = 0
    else:
        kargo = KARGO_UCRETI

    return round(indirimli_tutar + kargo, 2)
