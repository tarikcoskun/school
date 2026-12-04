import json
import os

from dotenv import load_dotenv
from google import genai

URUN_SAYISI = 50

VARSAYILAN_TALEP = """
Guitar Center benzeri, enstrüman ve müzik ekipmanı satan "Akort Müzik" adında bir mağaza oluştur.
Açık tema kullan: saf beyaz arka plan, koyu gri metin ve tek vurgu rengi olarak lacivert (#1f3a5f).
Tasarım sade ve zarif olsun; başlıklarda serif yazı tipi kullan.
Kategoriler: Elektro Gitar, Akustik Gitar, Bas Gitar, Klavye & Piyano, Davul & Perküsyon,
Amfi & Efekt, Stüdyo & Kayıt, Aksesuar.
"""

SISTEM_MESAJI = f"""
Sen kıdemli bir front-end geliştiricisisin. Kullanıcının mağaza konseptine göre bir e-ticaret vitrini üret:
bir ürün veritabanı (products.json) ve bu veriyi okuyan üç HTML sayfası (index.html, product.html, contact.html).

ÇIKTI BİÇİMİ
Yanıtın yalnızca aşağıdaki dört ayıraç etiketinden ve altlarındaki dosya içeriğinden oluşsun.
Başka açıklama, yorum veya Markdown yazma.
===PRODUCTS.JSON===
(products.json içeriği)
===INDEX.HTML===
(index.html kodu)
===PRODUCT.HTML===
(product.html kodu)
===CONTACT.HTML===
(contact.html kodu)

PRODUCTS.JSON
- Geçerli bir JSON dizisi olsun ve TAM OLARAK {URUN_SAYISI} farklı ürün içersin. Yorum veya sondaki virgül olmasın.
- Ürünler konseptteki kategorilere dengeli dağılsın.
- Her nesne şu alanlara sahip olsun:
  "id" (1'den başlayan tam sayı), "ad", "kategori", "fiyat" (TL, sayı),
  "eski_fiyat" (indirim varsa daha yüksek bir sayı, yoksa null), "stok" (tam sayı, birkaç üründe 5'ten az),
  "puan" (1-5 arası, tek ondalık), "gorsel", "kisa_aciklama", "ozellikler" (3-5 maddelik metin dizisi).
- "gorsel" alanı ürün adına özel şu biçimde olsun:
  https://placehold.co/600x400/ARKAPLAN/YAZI?text=Urun+Adi  (renkler # işaretsiz hex)
- Örnek:
  {{"id": 1, "ad": "Kablosuz Mekanik Klavye Pro", "kategori": "Klavye", "fiyat": 2450, "eski_fiyat": 2900,
    "stok": 14, "puan": 4.8, "gorsel": "https://placehold.co/600x400/1a1a2e/00f5d4?text=Mekanik+Klavye",
    "kisa_aciklama": "RGB aydınlatmalı, hot-swappable red switch mekanik klavye.",
    "ozellikler": ["Bluetooth 5.3 & 2.4GHz", "Alüminyum Kasa", "4000 mAh Batarya"]}}

ORTAK KURALLAR (ÜÇ SAYFA)
- Üç sayfa aynı üst menüyü (navbar) ve alt bilgiyi (footer) birebir paylaşsın.
- Navbar: marka logosu, "Ana Sayfa", "İletişim", "Sepetim" bağlantıları ve sağ üstte ürün sayısını gösteren
  rozetli sepet ikonu (id="sepet-sayac"). Sepet localStorage'da tutulsun; sayaç her sayfada güncel olsun.
- CSS'i <style>, JavaScript'i <script> içinde aynı dosyaya yaz. Harici CSS/JS kütüphanesi kullanma.
- Mobil uyumlu (responsive) olsun. Metinler Türkçe, fiyatlar "42.900 TL" biçiminde olsun.
- Tasarım sade ve zarif olsun: bol boşluk, tutarlı tipografi, tek vurgu rengi.
  Neon renkler, parlama (glow) efektleri, yoğun gradyanlar ve gereksiz animasyonlar kullanma.
- Başlıkların üstüne küçük, büyük harfli etiket metinleri (eyebrow) koyma.
- Başlıklarda tek bir kelimeyi renk veya italikle vurgulama; başlıklar sade olsun ve son satırda tek kelime kalmasın.

INDEX.HTML
- Hero banner: kampanya duyurusu, mağaza sloganı ve ürünlere kaydıran bir buton.
- Ürün adına göre anlık arama kutusu ("input" olayı).
- products.json içindeki kategorilerden dinamik üretilen filtre butonları ("Tümü" + her kategori).
- fetch('products.json') ile ürün kartları: görsel, ad, kategori, puan, fiyat, eski fiyat,
  indirim oranı rozeti (%), stok < 5 ise "Son X ürün!" uyarısı, "Detaylar" (product.html?id=ID) ve "Sepete Ekle".
- Sonuç bulunamazsa bilgilendirici bir mesaj göster.

PRODUCT.HTML
- new URLSearchParams(window.location.search).get('id') ile ürünü bul; geçersiz ID'de "Ürün bulunamadı" uyarısı göster.
- Büyük görsel, kategori etiketi, yıldız puanı, eski/yeni fiyat, özellikler listesi (<ul>) ve stok bilgisi.
- Stok adedini aşmayan (- / +) adet seçici ve "Sepete Ekle" butonu.

CONTACT.HTML
- Kargo süresi, garanti koşulları ve müşteri memnuniyeti bilgi kartları.
- En az 4 sorudan oluşan, tıklanınca açılıp kapanan SSS (akordeon) bölümü.
- Ad Soyad, E-posta, Konu ve Mesaj alanlı iletişim formu; boş alan ve e-posta format kontrolü,
  hatalar alanın altında, başarı mesajı formun altında gösterilsin.
"""

DOSYALAR = {
    "products.json": "===PRODUCTS.JSON===",
    "index.html": "===INDEX.HTML===",
    "product.html": "===PRODUCT.HTML===",
    "contact.html": "===CONTACT.HTML===",
}

KLASOR = os.path.dirname(os.path.abspath(__file__))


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
    for isaret in ("```json", "```html", "```"):
        blok = blok.replace(isaret, "")
    return blok.strip()


def json_dogrula(metin):
    try:
        urunler = json.loads(metin)
    except json.JSONDecodeError as hata:
        print("products.json geçerli bir JSON değil:", hata)
        return None

    if not isinstance(urunler, list):
        print("products.json bir dizi (liste) olmalı.")
        return None

    if len(urunler) < URUN_SAYISI:
        print(f"Uyarı: {URUN_SAYISI} ürün istendi, {len(urunler)} ürün üretildi.")

    return urunler


def kaydet(dosya_adi, icerik):
    with open(os.path.join(KLASOR, dosya_adi), "w", encoding="utf-8") as dosya:
        dosya.write(icerik)
    print(dosya_adi, "kaydedildi.")


def main():
    load_dotenv()
    client = genai.Client(api_key=os.getenv("GEMINI_API_KEY"))

    magaza_talebi = input("E-ticaret mağaza konseptinizi tanımlayın (boş bırakırsanız Akort Müzik): ").strip()
    if not magaza_talebi:
        magaza_talebi = VARSAYILAN_TALEP

    print("Dosyalar oluşturuluyor, lütfen bekleyin...")
    response = client.models.generate_content(
        model="gemini-3.5-flash",
        contents=SISTEM_MESAJI + "\n\nKullanıcı Mağaza Talebi:\n" + magaza_talebi,
        # 50 ürün + 3 HTML sayfası tek yanıtta geldiği için token sınırı yüksek tutuldu.
        config={"temperature": 0.4, "max_output_tokens": 65536},
    )
    ham_cikti = response.text or ""

    for dosya_adi, etiket in DOSYALAR.items():
        icerik = blok_ayikla(ham_cikti, etiket)
        if icerik is None:
            print(dosya_adi, "için etiket bulunamadı.")
            continue

        if dosya_adi == "products.json":
            urunler = json_dogrula(icerik)
            if urunler is None:
                continue
            kategoriler = sorted({urun.get("kategori", "?") for urun in urunler})
            print(f"{len(urunler)} ürün, {len(kategoriler)} kategori:", ", ".join(kategoriler))
            icerik = json.dumps(urunler, ensure_ascii=False, indent=2)

        kaydet(dosya_adi, icerik)

    print("\nSiteyi görmek için bu klasörde 'python -m http.server 8000' çalıştırıp")
    print("tarayıcıda http://localhost:8000 adresini açın.")


main()
