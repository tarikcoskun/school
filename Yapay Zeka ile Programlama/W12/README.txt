YAPAY ZEKÂ DESTEKLİ OTOMATİK BİRİM TEST VE HATA ANALİZ SİSTEMİ (W12)
=====================================================================

Verilen Python dosyasını okuyup sözdizimini kontrol eden, Gemini ile unittest testleri
üreten, testleri subprocess ile çalıştıran, başarısız testleri yapay zekâya analiz
ettiren ve sonuçları rapor.txt dosyasına yazan menülü bir test otomasyon aracıdır.

DOSYALAR
--------
main.py           Uygulama (menü + tüm aşamalar)
hedef.py          Test edilecek doğru kod: siparis_tutari_hesapla(fiyat, adet, indirim)
hedef_hatali.py   Başarısız senaryo için aynı kuralları belgeleyen, kodunda 2 hata olan sürüm
                  (1000 TL kargo eşiğinde >= yerine > kullanılmış; indirim > 100 kontrolü yok).
                  Hatalar kasıtlı olarak kodda işaretlenmedi; AI'ın bulması bekleniyor.
test_uretilen.py  Program tarafından üretilir (yapay zekânın yazdığı testler)
rapor.txt         Program tarafından üretilir; her çalıştırma tarih/saatli ayrı bölüm olarak eklenir
ekran_goruntusu/  01_basarili.png (hedef.py) ve 02_basarisiz.png (hedef_hatali.py), seçenek 9 ile

KURULUM VE ÇALIŞTIRMA
---------------------
API anahtarı koda yazılmaz; ders klasörünün kökündeki .env dosyasındaki GEMINI_API_KEY
ortam değişkeninden okunur (.env.example şablonuna bakınız). Ders klasörünün kökünden:

    uv run python W12/main.py

Program açılışta klasördeki .py dosyalarını listeler; numara veya dosya adı girilerek test
edilecek dosya seçilir (Enter = hedef.py). Menüdeki "D" ile dosya sonradan değiştirilebilir.
NOT: Bu projede OpenAI yerine dersin diğer haftalarında olduğu gibi Gemini API kullanıldı.

MENÜ
----
1 Kaynak kodu göster           6 Test sonuçlarını analiz et
2 Sözdizimi kontrolü (ast)     7 Yapay zekâ ile hata analizi (hata kodda mı, testte mi?)
3 Yapay zekâ ile test üret     8 Rapor oluştur / göster
4 Üretilen testleri göster     9 Tüm işlemleri sırayla otomatik çalıştır
5 Testleri çalıştır            D Test edilecek dosyayı değiştir      0 Çıkış

Sıra dışı seçimlerde (ör. test üretmeden 5) açıklayıcı [UYARI] verilir; geçersiz seçimde
program kapanmaz.

ÖNE ÇIKAN ÖZELLİKLER
--------------------
- Durum etiketleri: [OK] [UYARI] [HATA] [AI] [BILGI], renkli terminal çıktısı
  (NO_COLOR=1 ile kapatılır, FORCE_COLOR=1 ile terminal dışında da açılır).
- Sözdizimi hatalı kaynak kod yapay zekâya gönderilmez; satır, sütun ve mesaj gösterilir.
- Sistem mesajı: yalnızca unittest, en az 8 test, normal durum / sınır değer / hatalı girdi /
  geçersiz oran / ondalıklı değer / istisna / kargo kuralı / büyük değer testleri ve
  Markdown'sız çalıştırılabilir kod ister. Beklenen değerler koddan değil docstring'deki
  kurallardan türetilir; böylece hatalı kod testlerle yakalanabilir.
- AI'ın ürettiği kod kaydedilmeden önce ast.parse() ile denetlenir; bozuksa bir kez otomatik
  düzeltme istenir. Kaydedilen dosyanın boş olmadığı kontrol edilir.
- Testler "python -m unittest -v test_uretilen" olarak subprocess ile çalıştırılır; stdout,
  stderr ve returncode yakalanır. Başarı kararı returncode'a göre verilir.
- Başarılı / başarısız (FAIL) / hata veren (ERROR) sayıları ayrı ayrı çıkarılır ve
  "15 testin 13'ü geçti, 2'si başarısız." biçiminde özetlenir.
- API anahtarı yokluğu, bağlantı ve API hataları try/except ile yakalanır; 429/5xx gibi
  geçici hatalarda 2 kez yeniden denenir. Program kontrolsüz kapanmaz.
- Test üretimi başarısız olursa sonraki aşamalar otomatik durdurulur.

DENENEN SENARYOLAR (rapor.txt içinde)
-------------------------------------
1. hedef.py        -> 15 testin tamamı geçti (returncode=0), AI analizine gerek kalmadı.
2. hedef_hatali.py -> 3 test başarısız (seçenek 9); AI her biri için "HATA KAYNAK KODDA"
                      kararı verdi ve iki hatayı (>= ve indirim > 100) doğru buldu.
3. hedef_hatali.py -> 1-8 seçenekleri tek tek; 2 test başarısız, aynı iki hata bulundu.
Ayrıca sözdizimi hatalı dosya, API anahtarı olmadan çalışma, 503 API hatası ve sıra dışı
menü seçimleri de denendi.
