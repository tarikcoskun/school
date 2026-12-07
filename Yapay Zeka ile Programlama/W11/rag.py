"""
Yapay Zekâ Destekli Kurumsal RAG Bilgi Sistemi

Akış:
  1. Kurum belgesi okunur ve maddelere (chunk) ayrılır.
  2. Kullanıcının sorusu ile her parça arasında TF-IDF + kosinüs benzerliği hesaplanır.
  3. Eşiği geçen en ilgili en fazla 3 parça seçilir (Retrieval).
  4. Yalnızca soru + seçilen parçalar + sistem kuralları Gemini'ye gönderilir (Generation).
  5. Cevap, kaynak parçalar ve puanlar ekranda gösterilir; sorgu rag_log.txt'ye yazılır.

Kullanım:
  uv run python W11/rag.py          # etkileşimli mod (çıkmak için q)
  uv run python W11/rag.py --test   # test sorularını çalıştırır, test_raporu.md üretir
"""

import math
import os
import re
import sys
from collections import Counter
from datetime import datetime
from pathlib import Path

from dotenv import load_dotenv
from google import genai
from google.genai import errors, types

# ---------------------------------------------------------------------------
# Ayarlar
# ---------------------------------------------------------------------------
KLASOR = Path(__file__).resolve().parent
BELGE_DOSYASI = KLASOR / "kurum_belgesi.txt"
LOG_DOSYASI = KLASOR / "rag_log.txt"
TEST_RAPORU = KLASOR / "test_raporu.md"

MODEL = "gemini-3.5-flash-lite"
EN_FAZLA_PARCA = 3  # bağlama eklenecek en fazla parça sayısı
MIN_PUAN = 0.10  # bu puanın altındaki parçalar "yeterince ilgili" sayılmaz
GORECELI_ESIK = 0.40  # en iyi puanın %40'ından düşük parçalar da elenir
KOK_UZUNLUGU = 4  # Türkçe ekleri kabaca atmak için kelimenin ilk 4 harfi kullanılır

BILGI_YOK = "Bu bilgi kurum belgesinde bulunmamaktadır."

SISTEM_MESAJI = f"""
Sen bir şirketin kurum içi bilgi asistanısın. Sana kullanıcının sorusu ve kurum belgesinden
seçilmiş numaralı parçalar (BAĞLAM) verilecek.

KURALLAR
- Yalnızca BAĞLAM içindeki bilgilere dayanarak cevap ver.
- Kendi genel bilgini, tahminini veya varsayımını kesinlikle ekleme.
- BAĞLAM soruyu cevaplamak için yeterli değilse yalnızca şu cümleyi yaz, başka hiçbir şey ekleme:
  {BILGI_YOK}
- Cevap kısa, net ve Türkçe olsun (en fazla 2-3 cümle).
- Cevabın sonuna kullandığın parça numaralarını şu biçimde ekle: (Kaynak: Parça 4, Parça 7)
""".strip()

# Soruda sık geçen ama anlam taşımayan kelimeler (soru ekleri, bağlaçlar vb.)
DURAK_KELIMELERI = {
    "ve", "veya", "ile", "için", "bir", "bu", "şu", "o", "da", "de", "ki", "mi", "mı",
    "mu", "mü", "midir", "mıdır", "mudur", "müdür", "ne", "neler", "nedir", "nelerdir",
    "nasıl", "neden", "niçin", "kaç", "kadar", "kadardır", "hangi", "kim", "kimden",
    "kime", "zaman", "olarak", "en", "var", "yok", "mıdır", "gerekir", "gerekli",
    "olmalıdır", "edilmelidir", "yapılmalıdır", "ise", "her", "çok", "daha", "ya",
    "veriliyor", "verilir", "olur", "olan",
}

TEST_SORULARI = [
    ("Belge içi", "Yarı zamanlı personelin mesai saatleri nedir?"),
    ("Belge içi", "Yıllık izin talebi ne zaman yapılmalıdır?"),
    ("Belge içi", "Sağlık raporu kaç gün içinde teslim edilmelidir?"),
    ("Belge içi", "Uzaktan çalışma için kimden onay alınmalıdır?"),
    ("Belge içi", "Yarı zamanlı personellerin puantaj kayıtları ne zaman sisteme girilmelidir?"),
    ("Belge içi", "Şifreler kaç karakter olmalı ve ne sıklıkla değiştirilmeli?"),
    ("Belge dışı", "Çalışanlara yemek kartı veriliyor mu?"),
    ("Belge dışı", "Şirketin kaç çalışanı vardır?"),
    ("Belge dışı", "Maaşlar hangi gün ödenmektedir?"),
    ("Belge dışı", "Şirket yemek ücreti ne kadardır?"),
]


# ---------------------------------------------------------------------------
# 1. Veri hazırlama
# ---------------------------------------------------------------------------
def belgeyi_parcala(dosya_yolu: Path = BELGE_DOSYASI) -> list[dict]:
    """Belgeyi her madde bir parça olacak şekilde böler.

    '# Başlık' satırları bölüm adını belirler; bölüm adı parçaya eklenir ki
    'İzinler' gibi başlık kelimeleri de aramaya katkı sağlasın.
    """
    metin = dosya_yolu.read_text(encoding="utf-8")
    parcalar = []
    bolum = "Genel"
    for satir in metin.splitlines():
        satir = satir.strip()
        if not satir:
            continue
        if satir.startswith("#"):
            bolum = satir.lstrip("#").strip()
            continue
        parcalar.append({"no": len(parcalar) + 1, "bolum": bolum, "metin": satir})
    return parcalar


# ---------------------------------------------------------------------------
# 2. Retrieval
# ---------------------------------------------------------------------------
def turkce_kucuk_harf(metin: str) -> str:
    """Python'un lower() fonksiyonu 'I' -> 'i' ve 'İ' -> 'i̇' yaptığı için önce düzeltilir."""
    return metin.replace("I", "ı").replace("İ", "i").lower()


def kelimelere_ayir(metin: str) -> list[str]:
    """Metni küçük harfe çevirir, noktalamayı temizler, kelimelere böler ve köklerini alır.

    Türkçe sondan eklemeli olduğu için 'personelin', 'personellerin' gibi biçimler
    ilk KOK_UZUNLUGU harfe indirgenerek ('pers') aynı kelime sayılır.
    """
    metin = turkce_kucuk_harf(metin)
    metin = re.sub(r"[^\w\s]", " ", metin)  # noktalama -> boşluk
    kelimeler = []
    for kelime in metin.split():
        if kelime in DURAK_KELIMELERI or kelime.isdigit():
            continue
        kelimeler.append(kelime[:KOK_UZUNLUGU])
    return kelimeler


def idf_hesapla(parca_kelimeleri: list[list[str]]) -> dict[str, float]:
    """Her kelimenin ters belge frekansı: az parçada geçen kelime daha ayırt edicidir."""
    n = len(parca_kelimeleri)
    df = Counter(k for kelimeler in parca_kelimeleri for k in set(kelimeler))
    return {k: math.log((n + 1) / (sayi + 1)) + 1 for k, sayi in df.items()}


def tfidf_vektoru(kelimeler: list[str], idf: dict[str, float]) -> dict[str, float]:
    tf = Counter(kelimeler)
    return {k: sayi * idf[k] for k, sayi in tf.items() if k in idf}


def benzerlik_hesapla(soru_kelimeleri: list[str], parca_kelimeleri: list[str],
                      idf: dict[str, float]) -> float:
    """Soru ile bir parça arasındaki TF-IDF kosinüs benzerliği (0 = alakasız, 1 = aynı)."""
    a = tfidf_vektoru(soru_kelimeleri, idf)
    b = tfidf_vektoru(parca_kelimeleri, idf)
    ortak = set(a) & set(b)
    if not ortak:
        return 0.0
    carpim = sum(a[k] * b[k] for k in ortak)
    norm_a = math.sqrt(sum(v * v for v in a.values()))
    norm_b = math.sqrt(sum(v * v for v in b.values()))
    return carpim / (norm_a * norm_b)


def ilgili_parcalari_getir(soru: str, parcalar: list[dict]) -> list[tuple[dict, float]]:
    """Tüm parçaları puanlar, büyükten küçüğe sıralar ve eşiği geçen en iyi 3 parçayı döndürür."""
    parca_kelimeleri = [kelimelere_ayir(f"{p['bolum']} {p['metin']}") for p in parcalar]
    idf = idf_hesapla(parca_kelimeleri)
    soru_kelimeleri = kelimelere_ayir(soru)

    puanli = [(p, benzerlik_hesapla(soru_kelimeleri, k, idf))
              for p, k in zip(parcalar, parca_kelimeleri)]
    puanli.sort(key=lambda x: x[1], reverse=True)

    if not puanli or puanli[0][1] < MIN_PUAN:
        return []
    esik = max(MIN_PUAN, puanli[0][1] * GORECELI_ESIK)
    return [(p, puan) for p, puan in puanli[:EN_FAZLA_PARCA] if puan >= esik]


# ---------------------------------------------------------------------------
# 3. Generation
# ---------------------------------------------------------------------------
def baglam_olustur(secilenler: list[tuple[dict, float]]) -> str:
    return "\n".join(f"[Parça {p['no']}] ({p['bolum']}) {p['metin']}" for p, _ in secilenler)


def geminiye_sor(soru: str, secilenler: list[tuple[dict, float]], client: genai.Client) -> str:
    """Yalnızca sistem kuralları + seçilen bağlam + soruyu Gemini'ye gönderir."""
    icerik = f"BAĞLAM:\n{baglam_olustur(secilenler)}\n\nSORU: {soru}"
    yanit = client.models.generate_content(
        model=MODEL,
        contents=icerik,
        config=types.GenerateContentConfig(
            system_instruction=SISTEM_MESAJI,
            temperature=0,
            automatic_function_calling=types.AutomaticFunctionCallingConfig(disable=True),
        ),
    )
    return (yanit.text or "").strip() or BILGI_YOK


# ---------------------------------------------------------------------------
# 4. Kayıt
# ---------------------------------------------------------------------------
def sorguyu_kaydet(soru: str, cevap: str, secilenler: list[tuple[dict, float]]) -> None:
    """Soru, cevap, kullanılan parçalar ve tarih/saati rag_log.txt dosyasına ekler."""
    zaman = datetime.now().strftime("%Y-%m-%d %H:%M:%S")
    kaynaklar = ", ".join(f"Parça {p['no']} ({puan:.3f})" for p, puan in secilenler) or "-"
    try:
        with LOG_DOSYASI.open("a", encoding="utf-8") as f:
            f.write(f"[{zaman}]\nSoru     : {soru}\nKaynaklar: {kaynaklar}\nCevap    : {cevap}\n"
                    + "-" * 70 + "\n")
    except OSError as e:
        print(f"! Log dosyasına yazılamadı: {e}")


# ---------------------------------------------------------------------------
# 5. Tüm süreç
# ---------------------------------------------------------------------------
def soruyu_isle(soru: str, parcalar: list[dict], client: genai.Client) -> tuple[str, list]:
    """Tek bir soru için Retrieval + Generation; ekrana sonuç ve kaynakları yazar."""
    print(f"\nSoru: {soru}")
    secilenler = ilgili_parcalari_getir(soru, parcalar)

    if secilenler:
        print("İlgili belge parçaları:")
        for p, puan in secilenler:
            print(f"  [Parça {p['no']:>2}] puan={puan:.3f}  ({p['bolum']}) {p['metin']}")
    else:
        print("İlgili belge parçası bulunamadı (tüm puanlar eşiğin altında).")

    try:
        # Bağlam boşsa modele gitmeye gerek yok: uydurma riskini tamamen ortadan kaldırır.
        cevap = geminiye_sor(soru, secilenler, client) if secilenler else BILGI_YOK
    except errors.APIError as e:
        cevap = f"HATA: Gemini API isteği başarısız oldu ({e.code}): {e.message}"
    except Exception as e:  # ağ / bağlantı hataları vb.
        cevap = f"HATA: Beklenmeyen bir sorun oluştu: {type(e).__name__}: {e}"

    print(f"\nCevap: {cevap}")
    sorguyu_kaydet(soru, cevap, secilenler)
    return cevap, secilenler


def istemci_olustur() -> genai.Client:
    load_dotenv()  # proje kökündeki .env içinden GEMINI_API_KEY okunur
    api_key = os.getenv("GEMINI_API_KEY")
    if not api_key:
        raise RuntimeError("GEMINI_API_KEY ortam değişkeni tanımlı değil (.env dosyasına ekleyin).")
    return genai.Client(api_key=api_key)


def test_calistir(parcalar: list[dict], client: genai.Client) -> None:
    """Belge içi ve belge dışı test sorularını çalıştırıp Markdown rapor üretir."""
    satirlar = [
        "# RAG Sistemi Test Raporu", "",
        f"- Tarih: {datetime.now():%Y-%m-%d %H:%M}",
        f"- Model: `{MODEL}` (temperature=0)",
        f"- Toplam parça sayısı: {len(parcalar)}", "",
    ]
    for i, (tur, soru) in enumerate(TEST_SORULARI, 1):
        cevap, secilenler = soruyu_isle(soru, parcalar, client)
        satirlar += [f"## {i}. {soru}", "", f"**Tür:** {tur}", "", "**Seçilen parçalar:**", ""]
        satirlar += [f"- Parça {p['no']} — puan {puan:.3f} — {p['metin']}" for p, puan in secilenler] \
            or ["- (eşiği geçen parça yok, Gemini'ye istek gönderilmedi)"]
        satirlar += ["", f"**Cevap:** {cevap}", ""]
    TEST_RAPORU.write_text("\n".join(satirlar), encoding="utf-8")
    print(f"\nTest raporu yazıldı: {TEST_RAPORU.name}")


def rag_sistemi_calistir() -> None:
    print("=" * 70)
    print("  YAPAY ZEKÂ DESTEKLİ KURUMSAL RAG BİLGİ SİSTEMİ")
    print("=" * 70)
    try:
        parcalar = belgeyi_parcala()
        client = istemci_olustur()
    except (OSError, RuntimeError) as e:
        print(f"Başlatma hatası: {e}")
        return

    print(f"Belge: {BELGE_DOSYASI.name} | Toplam parça sayısı: {len(parcalar)} | Model: {MODEL}")

    if "--test" in sys.argv:
        test_calistir(parcalar, client)
        return

    while True:
        try:
            soru = input("\nSorunuz (çıkmak için q): ").strip()
        except (KeyboardInterrupt, EOFError):
            print()
            break
        if soru.lower() == "q":
            break
        if not soru:
            continue
        soruyu_isle(soru, parcalar, client)
        print("-" * 70)
    print("Görüşmek üzere.")


if __name__ == "__main__":
    rag_sistemi_calistir()
