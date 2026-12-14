"""
Yapay Zekâ Destekli Otomatik Birim Test ve Hata Analiz Sistemi

Akış:
  1. Test edilecek .py dosyası (varsayılan hedef.py) okunur ve ast.parse() ile kontrol edilir.
  2. Kaynak kod Gemini'ye gönderilir, unittest kodu üretilir; üretilen kod ast.parse() ile
     doğrulanır (bozuksa bir kez otomatik düzeltme istenir) ve test_uretilen.py'ye kaydedilir.
  3. Testler subprocess ile çalıştırılır; stdout/stderr ve returncode yakalanır.
  4. Başarılı / başarısız / hata veren test sayıları çıkarılır.
  5. Başarısız testler kaynak kodla birlikte yeniden yapay zekâya gönderilir:
     "Hata kaynak kodda mı, testte mi?"
  6. Sonuçlar ve AI analizi rapor.txt dosyasına (her çalıştırma ayrı bölüm) eklenir.

Kullanım:
  uv run python W12/main.py
"""

import ast
import os
import re
import subprocess
import sys
import time
from datetime import datetime
from pathlib import Path

from dotenv import load_dotenv
from google import genai
from google.genai import errors, types

# ---------------------------------------------------------------------------
# Ayarlar
# ---------------------------------------------------------------------------
KLASOR = Path(__file__).resolve().parent
VARSAYILAN_HEDEF = "hedef.py"
TEST_DOSYASI = KLASOR / "test_uretilen.py"
RAPOR_DOSYASI = KLASOR / "rapor.txt"

MODEL = "gemini-3.5-flash-lite"
MIN_TEST_SAYISI = 8
YENIDEN_DENEME = 2  # 429/5xx gibi geçici API hatalarında ek deneme sayısı
TEST_ZAMAN_ASIMI = 60  # saniye

# Listede gösterilmeyecek dosyalar (aracın kendisi ve üretilen test dosyası)
HARIC_DOSYALAR = {"main.py", TEST_DOSYASI.name}

TEST_SISTEM_MESAJI = f"""
Sen deneyimli bir yazılım test (QA) mühendisisin. Görevin, sana verilen Python modülü için
Python'un standart `unittest` kütüphanesiyle birim testleri yazmaktır.

ÇIKTI KURALLARI (çok önemli)
- Yalnızca doğrudan çalıştırılabilir Python kodu döndür.
- Markdown kullanma, ``` kod bloğu işareti koyma, kodun dışında hiçbir açıklama yazma.
- Yorum satırları ve test metodu docstring'leri Türkçe olabilir.

TEST KURALLARI
- Yalnızca `unittest` kullan (pytest vb. kullanma). Dış kütüphane kullanma.
- Test edilecek fonksiyonları kullanıcı mesajında belirtilen modül adından içe aktar.
- En az {MIN_TEST_SAYISI} (tercihen 10-12) anlamlı ve birbirinden farklı test metodu yaz.
- Beklenen değerleri koddaki gerçekleştirmeden DEĞİL, docstring ve yorumlarda belgelenen
  kurallardan (spesifikasyondan) türet; kod hatalıysa testler bu hatayı yakalayabilmeli.
- Şu test türlerinin hepsini kapsa:
    * Normal durum (pozitif fiyat, adet ve geçerli indirim)
    * Sınır değerler (%0 ve %100 indirim, eşik değerin hemen altı / tam eşik / hemen üstü)
    * Hatalı girdi (negatif fiyat, adet=0, negatif adet)
    * Geçersiz oran (indirim < 0 ve indirim > 100)
    * Ondalıklı değer (ör. 99.90 gibi float fiyat)
    * İstisna testleri (assertRaises(ValueError))
    * İş kuralları (ör. ücretsiz kargo eşiğinin altı ve üstü)
    * Büyük değerler (yüksek fiyat / adet)
- Ondalıklı sonuçları assertAlmostEqual(..., places=2) ile karşılaştır.
- Her test metodunun adı test_ ile başlasın ve ne test ettiğini anlatsın. Metot ve sınıf
  adlarında yalnızca İngilizce harf (a-z), rakam ve alt çizgi kullan; boşluk ve Türkçe
  karakter (ç, ğ, ı, ö, ş, ü) kullanma. Örnek: test_kargo_esigin_hemen_ustu
- Dosyanın sonunda şu blok bulunsun:
if __name__ == "__main__":
    unittest.main()
""".strip()

DUZELTME_SISTEM_MESAJI = """
Sen bir Python uzmanısın. Sana sözdizimi hatası içeren bir unittest dosyası ve hata mesajı
verilecek. Hatayı düzelt ve dosyanın TAMAMINI yalnızca çalıştırılabilir Python kodu olarak döndür.
Markdown, ``` işareti veya açıklama yazma.
""".strip()

ANALIZ_SISTEM_MESAJI = """
Sen kıdemli bir yazılım test mühendisisin. Sana test edilen kaynak kod, bu koda yazılmış
unittest dosyası ve başarısız test çalıştırma çıktısı verilecek.

Her başarısız (FAIL) veya hata veren (ERROR) test için şunları yap:
1. Testin adı ve neyi kontrol ettiği.
2. KARAR: "HATA KAYNAK KODDA" veya "HATA TESTTE" (birini seç). Kararını kaynak koddaki
   docstring / belgelenmiş kurallara göre ver: kod belgelenen kurala uymuyorsa hata koddadır,
   test belgelenen kuralı yanlış yorumlamışsa hata testtedir.
3. Kısa gerekçe (1-3 cümle).
4. Önerilen düzeltme (değişmesi gereken satır / ifade).

Son olarak "GENEL DEĞERLENDİRME" başlığı altında 2-3 cümlelik bir özet yaz.

Biçim: Düz metin kullan (Markdown başlıkları, ** veya ``` kullanma); çıktı bir .txt raporuna
yazılacak. Türkçe yaz.
""".strip()


# ---------------------------------------------------------------------------
# Terminal görünümü
# ---------------------------------------------------------------------------
RENKLI = (sys.stdout.isatty() or bool(os.getenv("FORCE_COLOR"))) and not os.getenv("NO_COLOR")
RENKLER = {
    "OK": "\033[92m",      # yeşil
    "UYARI": "\033[93m",   # sarı
    "HATA": "\033[91m",    # kırmızı
    "AI": "\033[95m",      # mor
    "BILGI": "\033[96m",   # camgöbeği
    "KALIN": "\033[1m",
    "SIFIRLA": "\033[0m",
}


def renk(metin: str, ad: str) -> str:
    if not RENKLI:
        return metin
    return f"{RENKLER[ad]}{metin}{RENKLER['SIFIRLA']}"


def etiket(ad: str) -> str:
    """[OK], [UYARI], [HATA], [AI], [BILGI] gibi renkli durum etiketi döndürür."""
    return renk(f"[{ad}]", ad)


def yaz(ad: str, mesaj: str) -> None:
    print(f"{etiket(ad)} {mesaj}")


def asama(no: int, mesaj: str, sonuc: str | None = None) -> None:
    """'[AŞAMA 1] hedef.py okunuyor...   [OK]' biçiminde aşama satırı yazar."""
    satir = f"{renk(f'[AŞAMA {no}]', 'KALIN')} {mesaj}"
    if sonuc:
        print(f"{satir:<60} {etiket(sonuc)}")
    else:
        print(satir)


def cizgi(karakter: str = "-", uzunluk: int = 64) -> str:
    return karakter * uzunluk


def baslik_yaz(durum: dict) -> None:
    """Program başlığını, seçili dosyayı, işlem durumunu ve menüyü gösterir."""
    print()
    print(renk(cizgi("="), "BILGI"))
    print(renk("   YAPAY ZEKÂ DESTEKLİ OTOMATİK BİRİM TEST VE HATA ANALİZ SİSTEMİ", "KALIN"))
    print(renk(cizgi("="), "BILGI"))

    def isaret(tamam: bool) -> str:
        return renk("✔", "OK") if tamam else renk("·", "UYARI")

    print(f" Hedef dosya : {renk(durum['dosya'], 'KALIN')}")
    print(
        f" Durum       : {isaret(durum['kaynak'] is not None)} okundu  "
        f"{isaret(durum['sozdizimi_ok'])} sözdizimi  "
        f"{isaret(durum['test_kodu'] is not None)} test üretildi  "
        f"{isaret(durum['test_sonucu'] is not None)} çalıştırıldı  "
        f"{isaret(durum['ai_analizi'] is not None)} AI analizi"
    )
    print(cizgi())
    print(" 1 - Kaynak kodu göster")
    print(" 2 - Kaynak kodu sözdizimi kontrolü yap")
    print(" 3 - Yapay zekâ ile test üret")
    print(" 4 - Üretilen testleri göster")
    print(" 5 - Testleri çalıştır")
    print(" 6 - Test sonuçlarını analiz et")
    print(" 7 - Yapay zekâ ile hata analizi yap")
    print(" 8 - Rapor oluştur / göster")
    print(" 9 - Tüm işlemleri sırayla otomatik çalıştır")
    print(" D - Test edilecek dosyayı değiştir")
    print(" 0 - Çıkış")
    print(cizgi())


# ---------------------------------------------------------------------------
# Durum
# ---------------------------------------------------------------------------
def yeni_durum(dosya: str) -> dict:
    """Seçilen dosya için boş işlem durumu oluşturur."""
    return {
        "dosya": dosya,
        "kaynak": None,          # okunan kaynak kod
        "sozdizimi_ok": False,   # ast.parse() başarılı mı
        "test_kodu": None,       # bu oturumda üretilen test kodu
        "test_sonucu": None,     # {"returncode", "stdout", "stderr", "cikti"}
        "analiz": None,          # test_sonucu_analiz_et() çıktısı
        "ai_analizi": None,      # hata_analizi() çıktısı
    }


def modul_adi(dosya: str) -> str:
    return Path(dosya).stem


# ---------------------------------------------------------------------------
# Dosya seçimi ve okuma
# ---------------------------------------------------------------------------
def python_dosyalarini_listele() -> list[str]:
    """Klasördeki test edilebilecek .py dosyalarını (araç ve test dosyaları hariç) listeler."""
    return sorted(
        p.name for p in KLASOR.glob("*.py")
        if p.name not in HARIC_DOSYALAR and not p.name.startswith("test_")
    )


def dosya_sec(mevcut: str) -> str:
    """Klasördeki .py dosyalarını listeler; kullanıcı numara veya dosya adı ile seçer."""
    dosyalar = python_dosyalarini_listele()
    print()
    yaz("BILGI", f"{KLASOR.name}/ klasöründeki Python dosyaları:")
    for i, ad in enumerate(dosyalar, 1):
        isaret = "  (seçili)" if ad == mevcut else ""
        print(f"   {i} - {ad}{isaret}")

    while True:
        secim = input(f"Dosya numarası veya adı (Enter = {mevcut}): ").strip()
        if not secim:
            return mevcut
        if secim.isdigit() and 1 <= int(secim) <= len(dosyalar):
            return dosyalar[int(secim) - 1]
        if not secim.endswith(".py"):
            secim += ".py"
        if Path(secim).name != secim:
            yaz("UYARI", "Yalnızca bu klasördeki bir dosyanın adını girin (yol kullanmayın).")
        elif secim in HARIC_DOSYALAR or secim.startswith("test_"):
            yaz("UYARI", f"{secim} test edilecek dosya olarak seçilemez.")
        elif not (KLASOR / secim).is_file():
            yaz("UYARI", f"{secim} bulunamadı. Listeden bir numara seçin veya adı doğru yazın.")
        else:
            return secim


def kaynak_kodu_oku(dosya: str) -> str | None:
    """Hedef dosyayı varlık kontrolü yaparak UTF-8 ile güvenli biçimde okur."""
    yol = KLASOR / dosya
    if not yol.exists():
        yaz("HATA", f"{dosya} bulunamadı ({yol}).")
        return None
    if not yol.is_file():
        yaz("HATA", f"{dosya} bir dosya değil.")
        return None
    try:
        kaynak = yol.read_text(encoding="utf-8")
    except UnicodeDecodeError:
        yaz("HATA", f"{dosya} UTF-8 olarak okunamadı (dosya kodlamasını kontrol edin).")
        return None
    except OSError as e:
        yaz("HATA", f"{dosya} okunamadı: {e}")
        return None
    if not kaynak.strip():
        yaz("HATA", f"{dosya} boş.")
        return None
    return kaynak


def kod_goster(kod: str, baslik: str) -> None:
    """Kodu satır numaralarıyla ekrana yazar."""
    print(renk(f"\n----- {baslik} -----", "BILGI"))
    for no, satir in enumerate(kod.splitlines(), 1):
        print(f"{renk(f'{no:>3}', 'BILGI')} | {satir}")
    print(renk(cizgi(), "BILGI"))


def kod_kontrol(kaynak: str, dosya: str) -> bool:
    """ast.parse() ile Python sözdizimini kontrol eder; hata varsa satır ve mesajı gösterir."""
    try:
        ast.parse(kaynak, filename=dosya)
    except SyntaxError as e:
        yaz("HATA", f"{dosya} içinde sözdizimi hatası!")
        print(f"       Satır  : {e.lineno}" + (f", sütun {e.offset}" if e.offset else ""))
        print(f"       Mesaj  : {e.msg}")
        if e.text:
            print(f"       Kod    : {e.text.rstrip()}")
            if e.offset:
                print("                " + " " * (e.offset - 1) + "^")
        return False
    return True


# ---------------------------------------------------------------------------
# Yapay zekâ
# ---------------------------------------------------------------------------
_istemci: genai.Client | None = None


def istemci_al() -> genai.Client | None:
    """API anahtarını ortam değişkeninden (.env) okuyup Gemini istemcisini bir kez oluşturur."""
    global _istemci
    if _istemci is not None:
        return _istemci
    load_dotenv()  # ders klasörünün kökündeki .env içinden GEMINI_API_KEY okunur
    api_key = os.getenv("GEMINI_API_KEY")
    if not api_key:
        yaz("HATA", "GEMINI_API_KEY ortam değişkeni tanımlı değil (.env dosyasına ekleyin).")
        return None
    try:
        _istemci = genai.Client(api_key=api_key)
    except Exception as e:
        yaz("HATA", f"Gemini istemcisi oluşturulamadı: {type(e).__name__}: {e}")
        return None
    return _istemci


def ai_istegi(sistem_mesaji: str, icerik: str, sicaklik: float = 0.2) -> str | None:
    """Gemini'ye istek gönderir. Her türlü API/bağlantı hatasında programı kapatmadan None döner."""
    client = istemci_al()
    if client is None:
        return None
    for deneme in range(YENIDEN_DENEME + 1):
        try:
            yanit = client.models.generate_content(
                model=MODEL,
                contents=icerik,
                config=types.GenerateContentConfig(
                    system_instruction=sistem_mesaji,
                    temperature=sicaklik,
                    automatic_function_calling=types.AutomaticFunctionCallingConfig(disable=True),
                ),
            )
            break
        except errors.APIError as e:
            gecici = e.code == 429 or (e.code or 0) >= 500  # kota / sunucu yoğunluğu
            if gecici and deneme < YENIDEN_DENEME:
                bekleme = 5 * (deneme + 1)
                yaz("UYARI", f"Gemini geçici olarak yanıt veremedi ({e.code}); "
                             f"{bekleme} sn sonra tekrar deneniyor...")
                time.sleep(bekleme)
                continue
            yaz("HATA", f"Gemini API isteği başarısız oldu ({e.code}): {e.message}")
            return None
        except Exception as e:  # ağ / bağlantı / zaman aşımı hataları
            yaz("HATA", f"Yapay zekâya bağlanılamadı: {type(e).__name__}: {e}")
            return None

    metin = (yanit.text or "").strip()
    if not metin:
        yaz("HATA", "Yapay zekâ boş cevap döndürdü.")
        return None
    return metin


def kodu_temizle(yanit: str) -> str:
    """Model talimata rağmen ```python ... ``` bloğu döndürürse yalnızca içindeki kodu alır."""
    blok = re.search(r"```(?:python|py)?\s*\n(.*?)```", yanit, re.DOTALL)
    kod = blok.group(1) if blok else yanit
    return kod.strip() + "\n"


def test_metodu_say(kod: str) -> int:
    """Kod içindeki test_ ile başlayan metotları ast ile sayar."""
    try:
        agac = ast.parse(kod)
    except SyntaxError:
        return 0
    return sum(
        1 for dugum in ast.walk(agac)
        if isinstance(dugum, ast.FunctionDef) and dugum.name.startswith("test")
    )


def test_kodu_uret(kaynak: str, dosya: str) -> str | None:
    """Kaynak kodu yapay zekâya gönderip unittest kodu üretir.

    Üretilen kod kaydedilmeden önce ast.parse() ile kontrol edilir; bozuksa bir kez
    otomatik düzeltme istenir. Düzeltilemezse None döner.
    """
    modul = modul_adi(dosya)
    icerik = (
        f"Test edilecek modülün dosya adı: {dosya}\n"
        f"İçe aktarma şekli: from {modul} import ...\n"
        f"Test dosyası aynı klasörde test_uretilen.py adıyla çalıştırılacak.\n\n"
        f"KAYNAK KOD:\n{kaynak}"
    )
    yanit = ai_istegi(TEST_SISTEM_MESAJI, icerik)
    if yanit is None:
        return None
    kod = kodu_temizle(yanit)

    try:
        ast.parse(kod)
    except SyntaxError as e:
        yaz("UYARI", f"AI'ın ürettiği test kodu bozuk (satır {e.lineno}: {e.msg}).")
        yaz("AI", "Bir kez otomatik düzeltme isteniyor...")
        duzeltme_icerigi = (
            f"SÖZDİZİMİ HATASI: satır {e.lineno}: {e.msg}\n\nHATALI KOD:\n{kod}"
        )
        yanit = ai_istegi(DUZELTME_SISTEM_MESAJI, duzeltme_icerigi, sicaklik=0)
        if yanit is None:
            return None
        kod = kodu_temizle(yanit)
        try:
            ast.parse(kod)
        except SyntaxError as e2:
            yaz("HATA", f"Düzeltilen kod da bozuk (satır {e2.lineno}: {e2.msg}). Kaydedilmedi.")
            return None
        yaz("OK", "Düzeltilen test kodu sözdizimi kontrolünden geçti.")

    if "import" not in kod or modul not in kod:
        yaz("UYARI", f"Üretilen test kodunda '{modul}' modülünün içe aktarımı görünmüyor.")
    sayi = test_metodu_say(kod)
    if sayi < MIN_TEST_SAYISI:
        yaz("UYARI", f"Yalnızca {sayi} test metodu üretildi (istenen en az {MIN_TEST_SAYISI}).")
    else:
        yaz("AI", f"{sayi} test metodu üretildi.")
    return kod


def test_dosyasini_kaydet(kod: str | None) -> bool:
    """Üretilen kodu test_uretilen.py dosyasına kaydeder ve dosyanın boş olmadığını doğrular."""
    if not kod or not kod.strip():
        yaz("HATA", "Kaydedilecek test kodu boş.")
        return False
    try:
        TEST_DOSYASI.write_text(kod, encoding="utf-8")
        kaydedilen = TEST_DOSYASI.read_text(encoding="utf-8")
    except OSError as e:
        yaz("HATA", f"{TEST_DOSYASI.name} yazılamadı: {e}")
        return False
    if not kaydedilen.strip():
        yaz("HATA", f"{TEST_DOSYASI.name} kaydedildi ancak boş görünüyor.")
        return False
    return True


# ---------------------------------------------------------------------------
# Test çalıştırma ve analiz
# ---------------------------------------------------------------------------
def testleri_calistir() -> dict | None:
    """test_uretilen.py'yi subprocess ile 'python -m unittest -v' olarak çalıştırır."""
    if not TEST_DOSYASI.exists() or not TEST_DOSYASI.read_text(encoding="utf-8").strip():
        yaz("HATA", f"{TEST_DOSYASI.name} yok veya boş; önce test üretin (3).")
        return None

    komut = [sys.executable, "-m", "unittest", "-v", TEST_DOSYASI.stem]
    ortam = {**os.environ, "PYTHONIOENCODING": "utf-8", "PYTHONDONTWRITEBYTECODE": "1"}
    try:
        sonuc = subprocess.run(
            komut, cwd=KLASOR, capture_output=True, text=True, encoding="utf-8",
            errors="replace", timeout=TEST_ZAMAN_ASIMI, env=ortam,
        )
    except subprocess.TimeoutExpired:
        yaz("HATA", f"Testler {TEST_ZAMAN_ASIMI} saniyede tamamlanmadı (sonsuz döngü olabilir).")
        return None
    except OSError as e:
        yaz("HATA", f"Test süreci başlatılamadı: {e}")
        return None

    # unittest sonuçlarını stderr'e yazar; programın kendi print'leri stdout'a gider.
    cikti = (sonuc.stdout + ("\n" if sonuc.stdout else "") + sonuc.stderr).strip()
    return {
        "returncode": sonuc.returncode,
        "stdout": sonuc.stdout,
        "stderr": sonuc.stderr,
        "cikti": cikti,
        "zaman": datetime.now(),
    }


def iyelik(sayi: int) -> str:
    """Sayıya Türkçe iyelik ekini ekler: 8 -> 8'i, 2 -> 2'si, 10 -> 10'u, 6 -> 6'sı."""
    if sayi == 0:
        return "0'ı"
    birler = {1: "i", 2: "si", 3: "ü", 4: "ü", 5: "i", 6: "sı", 7: "si", 8: "i", 9: "u"}
    onlar = {1: "u", 2: "si", 3: "u", 4: "ı", 5: "si", 6: "ı", 7: "i", 8: "i", 9: "ı"}
    if sayi % 1000 == 0:
        ek = "i"    # bin
    elif sayi % 100 == 0:
        ek = "ü"    # yüz
    elif sayi % 10 == 0:
        ek = onlar[(sayi // 10) % 10]
    else:
        ek = birler[sayi % 10]
    return f"{sayi}'{ek}"


def test_sonucu_analiz_et(test_sonucu: dict) -> dict:
    """Çalıştırma çıktısından toplam / başarılı / başarısız / hata / atlanan sayılarını çıkarır.

    Genel başarı kararı returncode'a göre verilir (0 = tüm testler geçti).
    """
    cikti = test_sonucu["cikti"]

    toplam_es = re.search(r"^Ran (\d+) tests?", cikti, re.MULTILINE)
    toplam = int(toplam_es.group(1)) if toplam_es else 0

    def say(anahtar: str) -> int:
        es = re.search(rf"^(?:FAILED|OK) \(.*?\b{anahtar}=(\d+)", cikti, re.MULTILINE)
        return int(es.group(1)) if es else 0

    basarisiz = say("failures")
    hata = say("errors")
    atlanan = say("skipped")
    beklenen_hata = say("expected failures")
    basarili = max(toplam - basarisiz - hata - atlanan - beklenen_hata, 0)

    basarisiz_testler = re.findall(r"^FAIL: (\S+)", cikti, re.MULTILINE)
    hatali_testler = re.findall(r"^ERROR: (\S+)", cikti, re.MULTILINE)

    gecti = test_sonucu["returncode"] == 0 and toplam > 0
    if toplam == 0:
        ozet = "Hiç test çalıştırılmadı."
    elif gecti:
        ozet = f"{toplam} testin tamamı geçti."
    else:
        parcalar = [f"{toplam} testin {iyelik(basarili)} geçti"]
        if basarisiz:
            parcalar.append(f"{iyelik(basarisiz)} başarısız")
        if hata:
            parcalar.append(f"{iyelik(hata)} hata verdi")
        ozet = ", ".join(parcalar) + "."

    return {
        "toplam": toplam,
        "basarili": basarili,
        "basarisiz": basarisiz,
        "hata": hata,
        "atlanan": atlanan,
        "basarisiz_testler": basarisiz_testler,
        "hatali_testler": hatali_testler,
        "returncode": test_sonucu["returncode"],
        "gecti": gecti,
        "ozet": ozet,
    }


def analiz_goster(analiz: dict) -> None:
    """Analiz sonucunu renkli ve okunaklı biçimde gösterir."""
    print(renk("\n----- TEST SONUÇ ANALİZİ -----", "BILGI"))
    print(f"  Toplam test     : {analiz['toplam']}")
    print(f"  {renk('Başarılı', 'OK')}        : {analiz['basarili']}")
    print(f"  {renk('Başarısız', 'UYARI')}       : {analiz['basarisiz']}")
    print(f"  {renk('Hata veren', 'HATA')}      : {analiz['hata']}")
    if analiz["atlanan"]:
        print(f"  Atlanan         : {analiz['atlanan']}")
    print(f"  returncode      : {analiz['returncode']}")
    for ad in analiz["basarisiz_testler"]:
        print(f"    {renk('FAIL ', 'UYARI')} {ad}")
    for ad in analiz["hatali_testler"]:
        print(f"    {renk('ERROR', 'HATA')} {ad}")
    if analiz["gecti"]:
        yaz("OK", analiz["ozet"])
    else:
        yaz("UYARI", analiz["ozet"])


def hata_analizi(kaynak: str, dosya: str, test_kodu: str, test_sonucu: dict) -> str | None:
    """Başarısız test çıktısını kaynak kod ve test koduyla birlikte yapay zekâya gönderir."""
    icerik = (
        f"TEST EDİLEN KAYNAK KOD ({dosya}):\n{kaynak}\n\n"
        f"TEST DOSYASI ({TEST_DOSYASI.name}):\n{test_kodu}\n\n"
        f"TEST ÇALIŞTIRMA ÇIKTISI (returncode={test_sonucu['returncode']}):\n"
        f"{test_sonucu['cikti']}"
    )
    return ai_istegi(ANALIZ_SISTEM_MESAJI, icerik)


# ---------------------------------------------------------------------------
# Raporlama
# ---------------------------------------------------------------------------
def rapor_olustur(durum: dict) -> str | None:
    """Test sonuçlarını ve AI analizini rapor.txt'ye yeni bir bölüm olarak ekler.

    Önceki çalıştırmalar silinmez; her çalıştırma tarih/saatli ayrı bir bölümdür.
    Yazılan bölümü döndürür.
    """
    analiz = durum["analiz"]
    test_sonucu = durum["test_sonucu"]
    zaman = datetime.now().strftime("%d.%m.%Y %H:%M:%S")

    satirlar = [
        cizgi("="),
        f"TEST RAPORU - {zaman}",
        cizgi("="),
        f"Hedef dosya        : {durum['dosya']}",
        f"Test dosyası       : {TEST_DOSYASI.name}",
        f"Testlerin çalışması: {test_sonucu['zaman'].strftime('%d.%m.%Y %H:%M:%S')}",
        f"Sözdizimi kontrolü : {'Geçti' if durum['sozdizimi_ok'] else 'Yapılmadı / Hatalı'}",
        f"Model              : {MODEL}",
        "",
        "SONUÇ",
        cizgi(),
        f"Genel durum        : {'BAŞARILI' if analiz['gecti'] else 'BAŞARISIZ'}"
        f" (returncode={analiz['returncode']})",
        f"Toplam test        : {analiz['toplam']}",
        f"Başarılı           : {analiz['basarili']}",
        f"Başarısız (FAIL)   : {analiz['basarisiz']}",
        f"Hata veren (ERROR) : {analiz['hata']}",
        f"Atlanan            : {analiz['atlanan']}",
        f"Özet               : {analiz['ozet']}",
    ]
    if analiz["basarisiz_testler"] or analiz["hatali_testler"]:
        satirlar.append("Sorunlu testler    :")
        satirlar += [f"  - FAIL : {ad}" for ad in analiz["basarisiz_testler"]]
        satirlar += [f"  - ERROR: {ad}" for ad in analiz["hatali_testler"]]

    satirlar += ["", "TEST ÇIKTISI (stdout + stderr)", cizgi(), test_sonucu["cikti"], ""]

    satirlar += ["YAPAY ZEKÂ HATA ANALİZİ", cizgi()]
    if analiz["gecti"]:
        satirlar.append("Tüm testler geçtiği için hata analizine gerek duyulmadı.")
    elif durum["ai_analizi"]:
        satirlar.append(durum["ai_analizi"])
    else:
        satirlar.append("Hata analizi yapılmadı (7 numaralı seçenekle yapılabilir).")
    satirlar += ["", ""]

    bolum = "\n".join(satirlar)
    try:
        with RAPOR_DOSYASI.open("a", encoding="utf-8") as f:
            f.write(bolum)
    except OSError as e:
        yaz("HATA", f"{RAPOR_DOSYASI.name} yazılamadı: {e}")
        return None
    return bolum


# ---------------------------------------------------------------------------
# Menü işlemleri (her seçenek önce ön koşulunu kontrol eder)
# ---------------------------------------------------------------------------
def islem_kaynak_goster(durum: dict) -> bool:
    kaynak = kaynak_kodu_oku(durum["dosya"])
    if kaynak is None:
        return False
    if kaynak != durum["kaynak"]:  # dosya değiştiyse sonraki aşamalar geçersizdir
        durum.update(yeni_durum(durum["dosya"]), kaynak=kaynak)
    kod_goster(kaynak, durum["dosya"])
    return True


def islem_sozdizimi(durum: dict) -> bool:
    kaynak = kaynak_kodu_oku(durum["dosya"])
    if kaynak is None:
        return False
    if kaynak != durum["kaynak"]:
        durum.update(yeni_durum(durum["dosya"]), kaynak=kaynak)
    durum["sozdizimi_ok"] = kod_kontrol(kaynak, durum["dosya"])
    if durum["sozdizimi_ok"]:
        yaz("OK", f"{durum['dosya']} sözdizimi açısından geçerli.")
    return durum["sozdizimi_ok"]


def islem_test_uret(durum: dict) -> bool:
    if durum["kaynak"] is None:
        yaz("UYARI", "Önce kaynak kodu okuyup sözdizimi kontrolü yapın (2).")
        return False
    if not durum["sozdizimi_ok"]:
        yaz("UYARI", "Kaynak kodun sözdizimi geçerli değil ya da henüz kontrol edilmedi (2). "
                     "Sözdizimi hatalı kod yapay zekâya gönderilmez.")
        return False
    yaz("AI", "Yapay zekâ testleri üretiyor...")
    kod = test_kodu_uret(durum["kaynak"], durum["dosya"])
    if kod is None or not test_dosyasini_kaydet(kod):
        yaz("HATA", "Test dosyası üretilemedi; sonraki aşamalara geçilemez.")
        return False
    durum.update(test_kodu=kod, test_sonucu=None, analiz=None, ai_analizi=None)
    yaz("OK", f"{TEST_DOSYASI.name} kaydedildi.")
    return True


def islem_test_goster(durum: dict) -> bool:
    if durum["test_kodu"] is not None:
        kod_goster(durum["test_kodu"], TEST_DOSYASI.name)
        return True
    if TEST_DOSYASI.exists() and TEST_DOSYASI.read_text(encoding="utf-8").strip():
        yaz("UYARI", "Bu oturumda test üretilmedi; önceki çalıştırmadan kalan dosya gösteriliyor.")
        kod_goster(TEST_DOSYASI.read_text(encoding="utf-8"), TEST_DOSYASI.name)
        return True
    yaz("UYARI", "Henüz üretilmiş test yok. Önce yapay zekâ ile test üretin (3).")
    return False


def islem_test_calistir(durum: dict) -> bool:
    if durum["test_kodu"] is None:
        yaz("UYARI", "Bu oturumda test üretilmedi. Önce yapay zekâ ile test üretin (3).")
        return False
    yaz("BILGI", f"Testler çalıştırılıyor: python -m unittest -v {TEST_DOSYASI.stem}")
    sonuc = testleri_calistir()
    if sonuc is None:
        return False
    durum.update(test_sonucu=sonuc, analiz=None, ai_analizi=None)
    print(renk(cizgi(), "BILGI"))
    print(sonuc["cikti"])
    print(renk(cizgi(), "BILGI"))
    if sonuc["returncode"] == 0:
        yaz("OK", "Tüm testler başarılı (returncode=0).")
    else:
        yaz("UYARI", f"Testlerde başarısızlık var (returncode={sonuc['returncode']}).")
    return True


def islem_sonuc_analiz(durum: dict) -> bool:
    if durum["test_sonucu"] is None:
        yaz("UYARI", "Analiz edilecek test sonucu yok. Önce testleri çalıştırın (5).")
        return False
    durum["analiz"] = test_sonucu_analiz_et(durum["test_sonucu"])
    analiz_goster(durum["analiz"])
    return True


def islem_hata_analizi(durum: dict) -> bool:
    if durum["test_sonucu"] is None:
        yaz("UYARI", "Önce testleri çalıştırın (5).")
        return False
    if durum["analiz"] is None:
        durum["analiz"] = test_sonucu_analiz_et(durum["test_sonucu"])
    if durum["analiz"]["gecti"]:
        yaz("OK", "Tüm testler geçti; yapay zekâ hata analizine gerek yok.")
        return True
    yaz("AI", "Başarısız testler kaynak kodla birlikte yapay zekâya gönderiliyor...")
    sonuc = hata_analizi(durum["kaynak"], durum["dosya"], durum["test_kodu"],
                         durum["test_sonucu"])
    if sonuc is None:
        yaz("HATA", "Hata analizi alınamadı.")
        return False
    durum["ai_analizi"] = sonuc
    print(renk("\n----- YAPAY ZEKÂ HATA ANALİZİ -----", "AI"))
    print(sonuc)
    print(renk(cizgi(), "AI"))
    return True


def islem_rapor(durum: dict) -> bool:
    if durum["test_sonucu"] is None:
        yaz("UYARI", "Rapor için önce testleri çalıştırın (5).")
        if RAPOR_DOSYASI.exists():
            yaz("BILGI", f"Mevcut {RAPOR_DOSYASI.name} içeriği:")
            print(RAPOR_DOSYASI.read_text(encoding="utf-8"))
        return False
    if durum["analiz"] is None:
        durum["analiz"] = test_sonucu_analiz_et(durum["test_sonucu"])
    if not durum["analiz"]["gecti"] and durum["ai_analizi"] is None:
        yaz("UYARI", "Başarısız testler var ama AI hata analizi yapılmadı; rapora not düşülecek.")
    bolum = rapor_olustur(durum)
    if bolum is None:
        return False
    print(bolum)
    yaz("OK", f"{RAPOR_DOSYASI.name} dosyasına yeni bölüm eklendi.")
    return True


def tum_islemleri_calistir(durum: dict) -> None:
    """Okuma → sözdizimi → test üretimi → kaydetme → çalıştırma → analiz → AI → rapor."""
    print()
    print(renk(f"===== TÜM İŞLEMLER: {durum['dosya']} =====", "KALIN"))

    kaynak = kaynak_kodu_oku(durum["dosya"])
    if kaynak is None:
        asama(1, f"{durum['dosya']} okunuyor...", "HATA")
        return
    durum.update(yeni_durum(durum["dosya"]), kaynak=kaynak)
    asama(1, f"{durum['dosya']} okunuyor...", "OK")

    durum["sozdizimi_ok"] = kod_kontrol(kaynak, durum["dosya"])
    if not durum["sozdizimi_ok"]:
        asama(2, "Python sözdizimi kontrol ediliyor...", "HATA")
        yaz("HATA", "Sözdizimi hatalı kod yapay zekâya gönderilmez. İşlem durduruldu.")
        return
    asama(2, "Python sözdizimi kontrol ediliyor...", "OK")

    asama(3, "Yapay zekâ testleri üretiyor...")
    kod = test_kodu_uret(kaynak, durum["dosya"])
    if kod is None:
        asama(3, "Yapay zekâ test üretimi", "HATA")
        yaz("HATA", "Test dosyası üretilemedi; sonraki aşamalar durduruldu.")
        return
    asama(3, "Yapay zekâ test üretimi", "OK")

    if not test_dosyasini_kaydet(kod):
        asama(4, f"{TEST_DOSYASI.name} kaydediliyor...", "HATA")
        yaz("HATA", "Test dosyası kaydedilemedi; sonraki aşamalar durduruldu.")
        return
    durum["test_kodu"] = kod
    asama(4, f"{TEST_DOSYASI.name} kaydedildi.", "OK")

    asama(5, "Testler çalıştırılıyor...")
    sonuc = testleri_calistir()
    if sonuc is None:
        yaz("HATA", "Testler çalıştırılamadı; işlem durduruldu.")
        return
    durum["test_sonucu"] = sonuc
    durum["analiz"] = analiz = test_sonucu_analiz_et(sonuc)
    son_satirlar = [s for s in sonuc["cikti"].splitlines()
                    if s.startswith(("Ran ", "OK", "FAILED", "NO TESTS RAN"))]
    print()
    print("\n".join(son_satirlar))
    print()
    if analiz["gecti"]:
        yaz("OK", analiz["ozet"])
    else:
        sorunlu = analiz["basarisiz"] + analiz["hata"]
        yaz("UYARI", f"{sorunlu} test başarısız. {analiz['ozet']}")
        for ad in analiz["basarisiz_testler"]:
            print(f"    {renk('FAIL ', 'UYARI')} {ad}")
        for ad in analiz["hatali_testler"]:
            print(f"    {renk('ERROR', 'HATA')} {ad}")

    if analiz["gecti"]:
        asama(6, "Yapay zekâ hata analizi: tüm testler geçti, gerek yok.", "OK")
    else:
        asama(6, "Yapay zekâ hata analizi yapıyor...")
        durum["ai_analizi"] = hata_analizi(kaynak, durum["dosya"], kod, sonuc)
        if durum["ai_analizi"]:
            print(renk(cizgi(), "AI"))
            print(durum["ai_analizi"])
            print(renk(cizgi(), "AI"))
            asama(6, "Yapay zekâ hata analizi", "OK")
        else:
            asama(6, "Yapay zekâ hata analizi alınamadı (rapora not düşülecek).", "UYARI")

    if rapor_olustur(durum) is None:
        asama(7, f"{RAPOR_DOSYASI.name} oluşturulamadı.", "HATA")
    else:
        asama(7, f"{RAPOR_DOSYASI.name} oluşturuldu.", "OK")


# ---------------------------------------------------------------------------
# Ana akış
# ---------------------------------------------------------------------------
ISLEMLER = {
    "1": islem_kaynak_goster,
    "2": islem_sozdizimi,
    "3": islem_test_uret,
    "4": islem_test_goster,
    "5": islem_test_calistir,
    "6": islem_sonuc_analiz,
    "7": islem_hata_analizi,
    "8": islem_rapor,
    "9": tum_islemleri_calistir,
}


def menu(durum: dict) -> None:
    """Kullanıcı 0 seçene kadar menüyü gösterir; hatalı seçimlerde program kapanmaz."""
    while True:
        baslik_yaz(durum)
        secim = input("Seçiminiz: ").strip().upper()
        if secim == "0":
            yaz("BILGI", "Programdan çıkılıyor. İyi çalışmalar!")
            return
        if secim == "D":
            yeni = dosya_sec(durum["dosya"])
            if yeni != durum["dosya"]:
                durum.clear()
                durum.update(yeni_durum(yeni))
            yaz("OK", f"Test edilecek dosya: {yeni}")
        elif secim in ISLEMLER:
            try:
                ISLEMLER[secim](durum)
            except Exception as e:  # beklenmeyen bir hata menüyü kapatmasın
                yaz("HATA", f"Beklenmeyen hata: {type(e).__name__}: {e}")
        else:
            yaz("UYARI", f"Geçersiz seçim: '{secim}'. Lütfen 0-9 veya D girin.")
        input(renk("\nDevam etmek için Enter'a basın...", "BILGI"))


def main() -> None:
    try:
        dosya = VARSAYILAN_HEDEF
        if len(python_dosyalarini_listele()) > 1:
            dosya = dosya_sec(VARSAYILAN_HEDEF)
        menu(yeni_durum(dosya))
    except (KeyboardInterrupt, EOFError):
        print()
        yaz("BILGI", "Program kullanıcı tarafından sonlandırıldı.")


if __name__ == "__main__":
    main()
