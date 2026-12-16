# Faz 1 — Analiz ve Veritabanı Tasarımı

**Proje:** IoT Akıllı Ev Cihaz Yönetimi
**Amaç:** Işık, termostat ve kamera gibi akıllı ev cihazlarını oda bazında yöneten; cihaz durumunu ve
enerji tüketimini kaydeden bir simülasyon uygulaması. Gerçek donanım yoktur: cihazlar yazılımda
nesne olarak simüle edilir, durumları SQL Server veritabanında tutulur.

---

## 1. Kullanıcı senaryoları

Kullanıcı: evin sahibi (tek kullanıcı, giriş ekranı yok).

| # | Senaryo | Adımlar | Sonuç |
|---|---|---|---|
| S1 | **Cihazları listeleme** | Uygulamayı açar → "Cihazlar" sekmesi | Tüm cihazlar oda, tür, güç, durum ve anlık tüketimleriyle tabloda (DataGridView) görünür. |
| S2 | **Cihaz ekleme** | Ad yazar, oda ve tür seçer, gücü (W) ve ayarı girer → *Ekle* | Cihaz `Cihazlar` tablosuna eklenir, listede görünür, `KullanimLoglari`'na "Eklendi" yazılır. |
| S3 | **Cihaz güncelleme / silme** | Listeden cihaz seçer → bilgileri değiştirip *Güncelle* ya da *Sil* (onay sorulur) | Kayıt güncellenir / silinir; silinen cihazın logları da silinir. |
| S4 | **Cihaz aç / kapat** | Listeden cihaz seçer → *Aç / Kapat* | Durum değişir. Açılınca "Açıldı", kapanınca "Kapatıldı" logu yazılır; kapanışta açık kaldığı süre × anlık güç = tüketim (kWh) loga kaydedilir. |
| S5 | **Sıcaklık ayarlama** | Bir termostat seçer → hedef sıcaklığı (16–30 °C) değiştirir → *Güncelle* | Yeni hedef kaydedilir, "Ayar" logu yazılır. Hedef yükseldikçe termostatın anlık gücü artar. (Işıkta parlaklık, kamerada kayıt modu aynı şekilde ayarlanır.) |
| S6 | **Tüketimi izleme** | "Oda Özeti" sekmesi | Her oda için cihaz sayısı (türlere göre), açık cihaz sayısı, şu anki toplam güç (W) ve loglardaki toplam tüketim (kWh); en çok tüketen oda vurgulanır. |
| S7 | **Kullanım geçmişi** | "Kullanım Logları" sekmesi → oda/cihaz filtresi | Seçilen oda ya da cihazın aç/kapat/ayar geçmişi ve tüketimi tarih sırasıyla listelenir. |

**İş kuralları**
- Cihaz adı boş olamaz, güç negatif olamaz.
- Ayar aralığı türe göre: ışık %1–100, termostat 16–30 °C, kamera 0 (canlı) / 1 (kayıt).
- Kapalı bir cihazın anlık gücü 0 W'tır.
- Aynı odada aynı adda iki cihaz olamaz.

---

## 2. Sınıf diyagramı

```mermaid
classDiagram
    direction TB

    class Cihaz {
        <<abstract>>
        +int Id
        +string Ad
        +Oda Oda
        +double Guc
        +bool Durum
        +int Ayar
        +string Tur*
        +string TurAdi*
        +int AyarMin*
        +int AyarMax*
        +string AyarEtiketi*
        +int AktifNesneSayisi$
        #Cihaz(ad, oda)
        #Cihaz(ad, oda, guc, durum)
        ~Cihaz()
        +AnlikGuc()* double
        +AyarMetni()* string
        +AyarEtiketiKisa() string
        +Ac() string
        +Kapat(sure) Enerji
        +SaatlikTuketim() Enerji
        +ToString() string
    }

    class Isik {
        +int Parlaklik
        +Isik(ad, oda)
        +Isik(ad, oda, guc, durum)
        +AnlikGuc() double
        +AyarMetni() string
    }

    class Termostat {
        +int HedefSicaklik
        +double OrtamSicakligi$
        +Termostat(ad, oda)
        +Termostat(ad, oda, guc, durum)
        +AnlikGuc() double
        +AyarMetni() string
        +AyarEtiketiKisa() string
        +Ac() string
    }

    class Kamera {
        +bool KayitYapiyor
        +Kamera(ad, oda)
        +Kamera(ad, oda, guc, durum)
        +AnlikGuc() double
        +AyarMetni() string
    }

    class Oda {
        +int Id
        +string Ad
        +int Kat
        +List~Cihaz~ Cihazlar
        +Oda(ad)
        +Oda(id, ad, kat)
        +CihazEkle(Cihaz)
        +CihazSayisi() int
        +TurSayisi(tur) int
        +AcikCihazSayisi() int
        +ToplamAnlikGuc() double
    }

    class Enerji {
        +double Kwh
        +Enerji(kwh)
        +Hesapla(watt, sure)$ Enerji
        +operator +(Enerji, Enerji)$ Enerji
        +operator -(Enerji, Enerji)$ Enerji
        +operator *(Enerji, double)$ Enerji
        +operator >(Enerji, Enerji)$ bool
        +operator <(Enerji, Enerji)$ bool
        +operator ==(Enerji, Enerji)$ bool
        +operator !=(Enerji, Enerji)$ bool
        +ToString() string
    }

    class KullanimLogu {
        +int Id
        +int CihazId
        +string CihazAdi
        +string OdaAdi
        +DateTime Tarih
        +string Islem
        +string Aciklama
        +Enerji Tuketim
    }

    class VeriTabani {
        -string baglantiMetni
        +BaglantiAc() SqlConnection
        +Calistir(sql, parametreler) int
        +Skaler(sql, parametreler) object
        +Oku(sql, okuyucu, parametreler) List~T~
        +KurulumYap()
    }

    Cihaz <|-- Isik
    Cihaz <|-- Termostat
    Cihaz <|-- Kamera
    Oda "1" o-- "0..*" Cihaz : içerir
    Cihaz ..> Enerji : üretir
    KullanimLogu "0..*" --> "1" Cihaz : kaydı tutulur
    KullanimLogu --> Enerji : Tuketim
```

**OOP konularının karşılığı**

| Konu | Nerede |
|---|---|
| Sınıf / nesne | `Oda`, `Cihaz`, `Enerji`, `KullanimLogu`, `VeriTabani` |
| Kurucu (constructor) ve aşırı yükleme | `Cihaz(ad, oda)` ve `Cihaz(ad, oda, guc, durum)`; alt sınıflarda `: base(...)`, `Oda(ad)` / `Oda(id, ad, kat)` |
| Yıkıcı (destructor) | `~Cihaz()` — nesne çöp toplayıcı tarafından silinirken `AktifNesneSayisi`'nı azaltır |
| Kalıtım | `Isik`, `Termostat`, `Kamera` → `Cihaz` |
| Çok şekillilik | `abstract AnlikGuc()`, `AyarMetni()`, `virtual Ac()`; `Oda.ToplamAnlikGuc()` cihazın türünü bilmeden hepsinin `AnlikGuc()`'ünü toplar |
| Operatör yeniden tanımlama | `Enerji` sınıfında `+ - * > < >= <= == !=` |
| Kapsülleme | Özelliklerin `set` bloklarında doğrulama (boş ad, negatif güç, ayar aralığı) |

---

## 3. ER diyagramı

```mermaid
erDiagram
    Odalar ||--o{ Cihazlar : "içerir"
    Cihazlar ||--o{ KullanimLoglari : "kaydı tutulur"
    Odalar |o--o{ Senaryolar : "hedef oda (NULL = tüm ev)"

    Odalar {
        int Id PK
        nvarchar Ad UK
        int Kat
        decimal MetreKare
    }
    Cihazlar {
        int Id PK
        int OdaId FK
        nvarchar Ad
        nvarchar Tur "Isik | Termostat | Kamera"
        decimal Guc "watt"
        bit Durum "1 = açık"
        int Ayar "parlaklık / hedef °C / kayıt"
        datetime2 EklenmeTarihi
    }
    KullanimLoglari {
        int Id PK
        int CihazId FK
        datetime2 Tarih
        nvarchar Islem "Eklendi | Açıldı | Kapatıldı | Ayar"
        nvarchar Aciklama
        decimal TuketimKwh
    }
    Senaryolar {
        int Id PK
        nvarchar Ad
        nvarchar Aciklama
        int OdaId FK "NULL olabilir"
        nvarchar CihazTuru "NULL olabilir"
        nvarchar Islem "Ac | Kapat"
        int Ayar
        time Saat
        bit Aktif
    }
```

**Tasarım kararları**
- **Tek tablo kalıtımı:** Üç cihaz sınıfı da `Cihazlar` tablosunda; `Tur` sütunu satırın hangi sınıftan
  nesneye dönüşeceğini belirler. Türlere özgü tek ayar (`Ayar`) ortak sütunda tutulur.
- `KullanimLoglari.CihazId` → `ON DELETE CASCADE`: cihaz silinince geçmişi de silinir.
- `Cihazlar.OdaId` cascade **değil**: içinde cihaz olan oda yanlışlıkla silinemez.
- Türkçe sıralama ve büyük/küçük harf duyarsız arama için veritabanı `Turkish_CI_AS` harmanlamasıyla oluşturulur.

Script: [`Sql/AkilliEvDB.sql`](../Sql/AkilliEvDB.sql) — 4 oda, 12 cihaz, 22 log kaydı, 4 senaryo.
