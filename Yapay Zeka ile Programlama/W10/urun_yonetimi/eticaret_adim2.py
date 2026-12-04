import os
import re

from dotenv import load_dotenv
from google import genai

KLASOR = os.path.dirname(os.path.abspath(__file__))

DOSYALAR = {
    "app.js": "===APP.JS===",
    "cart.html": "===CART.HTML===",
    "checkout.html": "===CHECKOUT.HTML===",
}

ONCEKI_SAYFALAR = ["index.html", "product.html", "contact.html"]

VARSAYILAN_TALEP = """
Mevcut Akort Müzik vitrinine sepet, kupon ve ödeme sayfalarını ekle.
Tasarım 1. adımdaki sayfalarla birebir aynı olsun: beyaz arka plan, koyu gri metin,
tek vurgu rengi lacivert, başlıklarda serif yazı tipi, sade ve zarif bir görünüm.
"""


def oku(dosya_adi):
    with open(os.path.join(KLASOR, dosya_adi), encoding="utf-8") as dosya:
        return dosya.read()


def yaz(dosya_adi, icerik):
    with open(os.path.join(KLASOR, dosya_adi), "w", encoding="utf-8") as dosya:
        dosya.write(icerik)


def tasarim_baglami():
    """1. adımdaki index.html'den renk paleti, yazı tipleri, navbar ve footer HTML'ini çıkarır."""
    index = oku("index.html")

    def bul(desen):
        eslesme = re.search(desen, index, re.S)
        return eslesme.group(0).strip() if eslesme else "(bulunamadı)"

    renkler = bul(r":root\s*\{.*?\}")
    navbar = bul(r'<div class="duyuru">.*?</header>')
    footer = bul(r"<footer>.*?</footer>")

    return f"""
--- Renk paleti ve yazı tipleri (CSS değişkenleri) ---
{renkler}

--- Üst menü (navbar) HTML'i: birebir kullan, sadece aktif sayfa sınıfını değiştir ---
{navbar}

--- Alt bilgi (footer) HTML'i: birebir kullan ---
{footer}
"""


def sistem_mesaji_olustur():
    return f"""
Sen kıdemli bir front-end geliştiricisisin. Daha önce üretilmiş bir e-ticaret vitrinine
(index.html, product.html, contact.html, products.json) sepet yönetimi, kupon motoru ve ödeme akışı ekleyeceksin.

ÇIKTI BİÇİMİ
Yanıtın yalnızca aşağıdaki üç ayıraç etiketinden ve altlarındaki dosya içeriğinden oluşsun.
Başka açıklama veya Markdown yazma.
===APP.JS===
(app.js içeriği)
===CART.HTML===
(cart.html kodu)
===CHECKOUT.HTML===
(checkout.html kodu)

MEVCUT SİTENİN TASARIMI
Yeni sayfalar mevcut siteyle birebir görsel uyum sağlamalı. Aşağıdaki değişkenleri, navbar ve footer'ı kullan.
Başlıkların üstüne küçük büyük harfli etiketler koyma, neon renk, parlama efekti ve yoğun gradyan kullanma.
{tasarim_baglami()}

APP.JS (ORTAK SEPET VE DURUM MOTORU)
Bu dosya tüm sayfalarda <script src="app.js"></script> ile, sayfanın kendi <script> etiketinden ÖNCE yüklenir.
1. adımdaki sayfalar şu global fonksiyonları zaten çağırıyor; adları ve imzaları birebir aynı olmalı:
- sepeteEkle(urun, adet = 1): urun nesnesi products.json'daki gibidir. Ürün sepette varsa adedini artırır,
  stok sınırını aşmaz, eklenen adedi döndürür (eklenemediyse 0).
- sepettekiAdet(id), tl(sayi) -> "42.900 TL", kacis(metin) -> HTML kaçışı,
  bildirimGoster(baslik, tur = "basari" | "uyari", detay = "").
Ayrıca şunlar olsun: sepetiOku(), adetDegistir(id, delta), urunuSil(id), sepetiTemizle(), toplamAdet(),
kuponUygula(kod), kuponuKaldir(), siparisOzeti().
- Sepet localStorage'da "eticaret_sepet" anahtarı altında [{{id, ad, fiyat, gorsel, adet, stok}}] dizisi olarak tutulsun.
- Sepet her değiştiğinde #sepet-sayac rozeti güncellensin ve document üzerinde "sepet-degisti" olayı tetiklensin.
- Ürün eklenince sağ üstte 3 saniye görünüp kaybolan "Ürün sepete eklendi!" bildirimi çıksın.
  Bildirim stilini app.js kendisi eklesin (sayfa CSS'ine bağımlı olmasın).
- Kuponlar: OGRENCI20 = ara toplamdan %20 indirim, HOSGELDIN100 = 100 TL sabit indirim. Kupon localStorage'da saklansın.
- siparisOzeti(): {{ sepet, araToplam, kupon, indirim, kargo, kdv, genelToplam }} döndürsün.
  Kargo: indirimli tutar 1500 TL ve üzeriyse ücretsiz, altındaysa 75 TL. KDV: indirimli tutarın %20'si.
  Genel toplam = ara toplam - indirim + kargo + KDV.

CART.HTML (SEPETİM)
- Navbar ve footer mevcut siteyle aynı; "Sepetim" bağlantısı cart.html'e gitsin.
- Ürün görseli, adı, birim fiyat, (- / +) adet kontrolü, satır toplamı ve silme butonu olan dinamik tablo.
- Sepet boşsa "Sepetiniz şu an boş" mesajı ve index.html'e giden "Alışverişe Dön" butonu.
- İndirim kodu alanı; geçersiz kodda alanın altında kırmızı uyarı.
- Sipariş özeti kartı: Ara Toplam, İndirim, Kargo, KDV (%20), Genel Toplam ve checkout.html'e giden "Ödemeye Geç" butonu.

CHECKOUT.HTML (ÖDEME)
- Teslimat formu: Ad Soyad, Telefon (05XX XXX XX XX biçim kontrolü), İl, İlçe, Açık Adres.
- Kart formu: Kart Numarası (yazarken 4'lü gruplara ayrılsın), Kart Sahibi, Son Kullanma Tarihi (AA/YY), CVV.
- Ekranda görsel bir kredi kartı: numara, isim ve tarih yazıldıkça anlık güncellensin;
  CVV alanına odaklanınca kart CSS 3D flip ile arka yüzüne dönsün, odaktan çıkınca geri dönsün.
- Hatalar alanın altında kırmızı yazıyla gösterilsin.
- "Siparişi Onayla": doğrulamalar geçerse sepet temizlensin ve #SP-YIL-XXXX biçiminde rastgele
  sipariş numarası ile teslimat bilgileri, ürünler ve tutarları içeren bir sipariş fişi gösterilsin.

GENEL
- CSS'i <style>, sayfaya özel JavaScript'i <script> içinde yaz; harici kütüphane kullanma.
- Mobil uyumlu olsun, metinler Türkçe olsun.
"""


def blok_ayikla(sonuc, etiket):
    baslangic = sonuc.find(etiket)
    if baslangic == -1:
        return None
    baslangic += len(etiket)

    bitis = len(sonuc)
    for diger_etiket in DOSYALAR.values():
        konum = sonuc.find(diger_etiket, baslangic)
        if konum != -1 and konum < bitis:
            bitis = konum

    blok = sonuc[baslangic:bitis]
    for isaret in ("```javascript", "```js", "```html", "```"):
        blok = blok.replace(isaret, "")
    return blok.strip()


def app_js_kontrol(kod):
    gerekli = ["eticaret_sepet", "function sepeteEkle", "function adetDegistir", "function urunuSil",
               "function sepetiTemizle", "function sepettekiAdet", "sepet-sayac"]
    eksik = [parca for parca in gerekli if parca not in kod]
    if eksik:
        print("Uyarı: app.js içinde eksik parçalar var:", ", ".join(eksik))


def onceki_sayfalara_bagla():
    """1. adımdaki sayfalara app.js'i ekler ve sepet bağlantısını kontrol eder."""
    for sayfa in ONCEKI_SAYFALAR:
        yol = os.path.join(KLASOR, sayfa)
        if not os.path.exists(yol):
            print(sayfa, "bulunamadı, atlandı.")
            continue

        icerik = oku(sayfa)
        if "app.js" not in icerik:
            icerik = icerik.replace("</body>", '<script src="app.js"></script>\n</body>')
            yaz(sayfa, icerik)
            print(sayfa, "→ app.js bağlandı.")
        else:
            print(sayfa, "→ app.js zaten bağlı.")

        if "cart.html" not in icerik:
            print(f"  Uyarı: {sayfa} içindeki sepet ikonu cart.html'e yönlenmiyor.")


def main():
    load_dotenv()
    client = genai.Client(api_key=os.getenv("GEMINI_API_KEY"))

    talep = input("Sepet ve ödeme sayfaları için ek isteğiniz (boş bırakılabilir): ").strip()
    if not talep:
        talep = VARSAYILAN_TALEP

    print("Dosyalar oluşturuluyor, lütfen bekleyin...")
    response = client.models.generate_content(
        model="gemini-3.5-flash",
        contents=sistem_mesaji_olustur() + "\n\nKullanıcı Talebi:\n" + talep,
        config={"temperature": 0.4, "max_output_tokens": 65536},
    )
    ham_cikti = response.text or ""

    for dosya_adi, etiket in DOSYALAR.items():
        icerik = blok_ayikla(ham_cikti, etiket)
        if icerik is None:
            print(dosya_adi, "için etiket bulunamadı.")
            continue
        if dosya_adi == "app.js":
            app_js_kontrol(icerik)
        yaz(dosya_adi, icerik)
        print(dosya_adi, "kaydedildi.")

    print()
    onceki_sayfalara_bagla()

    print("\nSiteyi görmek için bu klasörde 'python -m http.server 8000' çalıştırıp")
    print("tarayıcıda http://localhost:8000 adresini açın.")


main()
