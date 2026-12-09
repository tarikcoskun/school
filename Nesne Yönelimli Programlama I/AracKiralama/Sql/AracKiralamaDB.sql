/* =====================================================================
   Araç Kiralama — SQL Server veritabanı scripti
   ---------------------------------------------------------------------
   - AracKiralamaDB veritabanını, Araclar ve Kiralamalar tablolarını
     ve birkaç örnek kaydı oluşturur.
   - Tekrar çalıştırılabilir: tablolar silinip baştan kurulur
     (örnek verilere dönmek için de kullanılabilir).
   - SSMS / Azure Data Studio / sqlcmd ile çalıştırılabilir.
     Uygulama da ilk açılışta veritabanı yoksa bu dosyayı çalıştırır.
   ===================================================================== */

IF DB_ID(N'AracKiralamaDB') IS NULL
    CREATE DATABASE AracKiralamaDB COLLATE Turkish_CI_AS;
GO

USE AracKiralamaDB;
GO

-- Önce Araclar'a bağlı olan tablo silinir (yabancı anahtar sırası)
DROP TABLE IF EXISTS Kiralamalar;
DROP TABLE IF EXISTS Araclar;
GO

/* ---------------------------------------------------------------------
   TABLOLAR
   Kısıtlar (CHECK) Arac / Otomobil sınıflarındaki kurallarla aynıdır;
   veritabanına SSMS'ten elle yazılan kayıtlar da bu kurallara uymak zorundadır.
   --------------------------------------------------------------------- */

CREATE TABLE Araclar (
    AracId      INT IDENTITY(1,1) CONSTRAINT PK_Araclar PRIMARY KEY,
    Marka       NVARCHAR(50)  NOT NULL CONSTRAINT CK_Araclar_Marka CHECK (LEN(Marka) > 0),
    Model       NVARCHAR(50)  NOT NULL CONSTRAINT CK_Araclar_Model CHECK (LEN(Model) > 0),
    Renk        NVARCHAR(30)  NOT NULL CONSTRAINT CK_Araclar_Renk CHECK (LEN(Renk) > 0),
    UretimYili  INT           NOT NULL CONSTRAINT CK_Araclar_UretimYili CHECK (UretimYili BETWEEN 1990 AND YEAR(GETDATE()) + 1),
    GunlukUcret DECIMAL(10,2) NOT NULL CONSTRAINT CK_Araclar_GunlukUcret CHECK (GunlukUcret > 0 AND GunlukUcret <= 100000),
    KapiSayisi  INT           NOT NULL CONSTRAINT CK_Araclar_KapiSayisi CHECK (KapiSayisi BETWEEN 2 AND 5),
    YakitTuru   NVARCHAR(30)  NOT NULL CONSTRAINT CK_Araclar_YakitTuru CHECK (YakitTuru IN (N'Benzin', N'Dizel', N'Hibrit', N'Elektrik')),
    VitesTuru   NVARCHAR(30)  NOT NULL CONSTRAINT CK_Araclar_VitesTuru CHECK (VitesTuru IN (N'Manuel', N'Otomatik')),
    -- Yeni eklenen araç varsayılan olarak Müsait'tir
    Durum       NVARCHAR(20)  NOT NULL CONSTRAINT DF_Araclar_Durum DEFAULT N'Müsait'
                              CONSTRAINT CK_Araclar_Durum CHECK (Durum IN (N'Müsait', N'Kirada'))
);

-- Bir araç zaman içinde birçok kez kiralanabilir:  Araclar (1) ---- (N) Kiralamalar
-- ON DELETE yok: kiralama geçmişi olan araç silinemez.
CREATE TABLE Kiralamalar (
    KiralamaId      INT IDENTITY(1,1) CONSTRAINT PK_Kiralamalar PRIMARY KEY,
    AracId          INT           NOT NULL CONSTRAINT FK_Kiralamalar_Araclar REFERENCES Araclar(AracId),
    MusteriAdSoyad  NVARCHAR(100) NOT NULL CONSTRAINT CK_Kiralamalar_Musteri CHECK (LEN(MusteriAdSoyad) > 0),
    Telefon         NVARCHAR(20)  NOT NULL CONSTRAINT DF_Kiralamalar_Telefon DEFAULT N'',   -- isteğe bağlı
    BaslangicTarihi DATE          NOT NULL,
    GunSayisi       INT           NOT NULL CONSTRAINT CK_Kiralamalar_GunSayisi CHECK (GunSayisi BETWEEN 1 AND 365),
    ToplamUcret     DECIMAL(10,2) NOT NULL CONSTRAINT CK_Kiralamalar_ToplamUcret CHECK (ToplamUcret > 0),
    TeslimDurumu    NVARCHAR(20)  NOT NULL CONSTRAINT DF_Kiralamalar_TeslimDurumu DEFAULT N'Kirada'
                                  CONSTRAINT CK_Kiralamalar_TeslimDurumu CHECK (TeslimDurumu IN (N'Kirada', N'Teslim Edildi'))
);
GO

/* ---------------------------------------------------------------------
   ÖRNEK VERİLER
   Toplam ücretler uygulamadaki hesapla aynı:
     günlük ücret × gün, elektrikli araca %5, 7 gün ve üzerine %10 indirim.
   Tarihler bugüne göre verilir; örnek kayıtlar her zaman güncel görünür.
   --------------------------------------------------------------------- */

INSERT INTO Araclar (Marka, Model, Renk, UretimYili, GunlukUcret, KapiSayisi, YakitTuru, VitesTuru, Durum) VALUES
    (N'Renault',    N'Clio',   N'Beyaz',    2023,  950.00, 5, N'Benzin',   N'Manuel',   N'Müsait'),   -- 1
    (N'Fiat',       N'Egea',   N'Gri',      2022,  900.00, 4, N'Dizel',    N'Manuel',   N'Kirada'),   -- 2
    (N'Volkswagen', N'Passat', N'Siyah',    2024, 2100.00, 4, N'Dizel',    N'Otomatik', N'Müsait'),   -- 3
    (N'Togg',       N'T10X',   N'Mavi',     2025, 2400.00, 5, N'Elektrik', N'Otomatik', N'Müsait'),   -- 4
    (N'Hyundai',    N'i20',    N'Kırmızı',  2023, 1000.00, 5, N'Benzin',   N'Otomatik', N'Müsait'),   -- 5
    (N'Honda',      N'Civic',  N'Lacivert', 2023, 1500.00, 4, N'Hibrit',   N'Otomatik', N'Müsait');   -- 6

DECLARE @bugun DATE = CAST(GETDATE() AS DATE);

INSERT INTO Kiralamalar (AracId, MusteriAdSoyad, Telefon, BaslangicTarihi, GunSayisi, ToplamUcret, TeslimDurumu) VALUES
    -- Clio, 7 gün: 950 × 7 = 6.650 → %10 indirim → 5.985
    (1, N'Can Öztürk',    N'0555 111 22 33', DATEADD(DAY, -20, @bugun), 7, 5985.00, N'Teslim Edildi'),
    -- Togg (elektrikli), 3 gün: 2.400 × 3 = 7.200 → %5 indirim → 6.840
    (4, N'Zeynep Arslan', N'0555 444 55 66', DATEADD(DAY, -12, @bugun), 3, 6840.00, N'Teslim Edildi'),
    -- Civic, 2 gün: 1.500 × 2 = 3.000
    (6, N'Ayşe Kaya',     N'0555 777 88 99', DATEADD(DAY,  -6, @bugun), 2, 3000.00, N'Teslim Edildi'),
    -- Egea, 5 gün: 900 × 5 = 4.500 — hâlâ kirada (aracın Durum'u da Kirada)
    (2, N'Mehmet Demir',  N'0555 123 45 67', DATEADD(DAY,  -2, @bugun), 5, 4500.00, N'Kirada');
GO

/* ---------------------------------------------------------------------
   KONTROL SORGULARI (isteğe bağlı)
   --------------------------------------------------------------------- */

-- Araçlar ve durumları
-- SELECT AracId, Marka, Model, GunlukUcret, Durum FROM Araclar;

-- Kiralama geçmişi (uygulamadaki JOIN sorgusu)
-- SELECT k.KiralamaId, a.Marka, a.Model, k.MusteriAdSoyad, k.BaslangicTarihi, k.GunSayisi, k.ToplamUcret, k.TeslimDurumu
-- FROM Kiralamalar k
-- INNER JOIN Araclar a ON a.AracId = k.AracId
-- ORDER BY k.KiralamaId DESC;
