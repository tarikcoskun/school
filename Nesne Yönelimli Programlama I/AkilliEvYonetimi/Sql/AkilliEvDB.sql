/* =====================================================================
   IoT Akıllı Ev Cihaz Yönetimi — SQL Server veritabanı scripti
   ---------------------------------------------------------------------
   - Veritabanını, 4 tabloyu ve örnek verileri (4 oda, 12 cihaz,
     kullanım logları, senaryolar) oluşturur.
   - Tekrar çalıştırılabilir: tablolar silinip baştan kurulur.
   - SSMS / Azure Data Studio / sqlcmd ile çalıştırılabilir.
     Uygulama da ilk açılışta veritabanı yoksa bu dosyayı çalıştırır.
   ===================================================================== */

IF DB_ID(N'AkilliEvDB') IS NULL
    CREATE DATABASE AkilliEvDB COLLATE Turkish_CI_AS;
GO

USE AkilliEvDB;
GO

-- Yabancı anahtar sırasına göre (önce bağımlı tablolar) sil
DROP TABLE IF EXISTS KullanimLoglari;
DROP TABLE IF EXISTS Senaryolar;
DROP TABLE IF EXISTS Cihazlar;
DROP TABLE IF EXISTS Odalar;
GO

/* ---------------------------------------------------------------------
   TABLOLAR
   --------------------------------------------------------------------- */

CREATE TABLE Odalar (
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    Ad        NVARCHAR(50) NOT NULL CONSTRAINT UQ_Odalar_Ad UNIQUE,
    Kat       INT          NOT NULL CONSTRAINT DF_Odalar_Kat DEFAULT 0,
    MetreKare DECIMAL(5,1) NULL
);

-- Tüm cihaz türleri tek tabloda tutulur; Tur sütunu hangi sınıf olduğunu söyler
-- (Isik / Termostat / Kamera). Ayar sütununun anlamı türe göre değişir:
--   Isik      -> parlaklık (%1 - %100)
--   Termostat -> hedef sıcaklık (16 - 30 °C)
--   Kamera    -> kayıt modu (0: canlı izleme, 1: kayıt)
CREATE TABLE Cihazlar (
    Id            INT IDENTITY(1,1) PRIMARY KEY,
    OdaId         INT           NOT NULL CONSTRAINT FK_Cihazlar_Odalar REFERENCES Odalar(Id),
    Ad            NVARCHAR(60)  NOT NULL,
    Tur           NVARCHAR(20)  NOT NULL CONSTRAINT CK_Cihazlar_Tur CHECK (Tur IN (N'Isik', N'Termostat', N'Kamera')),
    Guc           DECIMAL(7,1)  NOT NULL CONSTRAINT CK_Cihazlar_Guc CHECK (Guc >= 0),   -- watt
    Durum         BIT           NOT NULL CONSTRAINT DF_Cihazlar_Durum DEFAULT 0,          -- 1: açık
    Ayar          INT           NOT NULL CONSTRAINT DF_Cihazlar_Ayar DEFAULT 0,
    EklenmeTarihi DATETIME2(0)  NOT NULL CONSTRAINT DF_Cihazlar_Eklenme DEFAULT SYSDATETIME()
);

-- Cihazın her açılışı, kapanışı ve ayar değişikliği bir satırdır.
-- TuketimKwh "Kapatıldı" satırlarında dolar: o açık kalma süresinde harcanan enerji.
-- "Simülasyon" satırlarında da: zamanlayıcıyla hızlandırılmış sürede harcanan enerji.
CREATE TABLE KullanimLoglari (
    Id         INT IDENTITY(1,1) PRIMARY KEY,
    CihazId    INT            NOT NULL CONSTRAINT FK_Loglar_Cihazlar REFERENCES Cihazlar(Id) ON DELETE CASCADE,
    Tarih      DATETIME2(0)   NOT NULL CONSTRAINT DF_Loglar_Tarih DEFAULT SYSDATETIME(),
    Islem      NVARCHAR(20)   NOT NULL,          -- Eklendi / Açıldı / Kapatıldı / Ayar / Simülasyon
    Aciklama   NVARCHAR(200)  NOT NULL CONSTRAINT DF_Loglar_Aciklama DEFAULT N'',
    TuketimKwh DECIMAL(10,3)  NOT NULL CONSTRAINT DF_Loglar_Tuketim DEFAULT 0
);

-- Otomasyon senaryoları: belirli saatte bir odadaki (veya tüm evdeki) belirli
-- türdeki cihazları açar/kapatır. OdaId / CihazTuru NULL ise "hepsi" demektir.
CREATE TABLE Senaryolar (
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    Ad        NVARCHAR(60)  NOT NULL,
    Aciklama  NVARCHAR(200) NOT NULL CONSTRAINT DF_Senaryolar_Aciklama DEFAULT N'',
    OdaId     INT           NULL CONSTRAINT FK_Senaryolar_Odalar REFERENCES Odalar(Id) ON DELETE CASCADE,
    CihazTuru NVARCHAR(20)  NULL CONSTRAINT CK_Senaryolar_Tur CHECK (CihazTuru IN (N'Isik', N'Termostat', N'Kamera')),
    Islem     NVARCHAR(10)  NOT NULL CONSTRAINT CK_Senaryolar_Islem CHECK (Islem IN (N'Ac', N'Kapat')),
    Ayar      INT           NULL,
    Saat      TIME(0)       NULL,
    Aktif     BIT           NOT NULL CONSTRAINT DF_Senaryolar_Aktif DEFAULT 1
);
GO

/* ---------------------------------------------------------------------
   ÖRNEK VERİLER
   --------------------------------------------------------------------- */

-- 4 oda (Id: 1 Salon, 2 Mutfak, 3 Yatak Odası, 4 Giriş)
INSERT INTO Odalar (Ad, Kat, MetreKare) VALUES
    (N'Salon',       1, 32.0),
    (N'Mutfak',      1, 14.5),
    (N'Yatak Odası', 2, 18.0),
    (N'Giriş',       1,  6.5);

-- 12 cihaz: 7 ışık, 3 termostat, 2 kamera
INSERT INTO Cihazlar (OdaId, Ad, Tur, Guc, Durum, Ayar) VALUES
    (1, N'Tavan Lambası',          N'Isik',        40, 1, 80),   --  1
    (1, N'Okuma Lambası',          N'Isik',         9, 0, 60),   --  2
    (1, N'Salon Termostatı',       N'Termostat', 1500, 1, 22),   --  3
    (1, N'Salon Kamerası',         N'Kamera',       6, 1,  1),   --  4
    (2, N'Mutfak Lambası',         N'Isik',        30, 0, 100),  --  5
    (2, N'Tezgah Aydınlatması',    N'Isik',        18, 0, 70),   --  6
    (2, N'Mutfak Termostatı',      N'Termostat', 1200, 0, 20),   --  7
    (3, N'Yatak Odası Lambası',    N'Isik',        25, 0, 50),   --  8
    (3, N'Gece Lambası',           N'Isik',         5, 0, 20),   --  9
    (3, N'Yatak Odası Termostatı', N'Termostat', 1000, 1, 21),   -- 10
    (4, N'Giriş Lambası',          N'Isik',        12, 0, 100),  -- 11
    (4, N'Kapı Kamerası',          N'Kamera',       8, 1,  1);   -- 12

-- Kullanım logları: tarihler scriptin çalıştığı ana göre "kaç dakika önce" verilir,
-- böylece veriler her zaman son birkaç güne düşer.
INSERT INTO KullanimLoglari (CihazId, Tarih, Islem, Aciklama, TuketimKwh)
SELECT CihazId, DATEADD(MINUTE, -DakikaOnce, SYSDATETIME()), Islem, Aciklama, TuketimKwh
FROM (VALUES
    ( 4, 4320, N'Açıldı',    N'Kayıt modunda açıldı',             0    ),
    (12, 4320, N'Açıldı',    N'Kayıt modunda açıldı',             0    ),
    ( 5, 2900, N'Açıldı',    N'Parlaklık %100',                   0    ),
    ( 1, 2880, N'Açıldı',    N'Parlaklık %80',                    0    ),
    ( 5, 2780, N'Kapatıldı', N'2 saat açık kaldı',                0.060),
    ( 7, 2700, N'Açıldı',    N'Hedef 20 °C',                      0    ),
    ( 1, 2640, N'Kapatıldı', N'4 saat açık kaldı',                0.128),
    ( 7, 2520, N'Kapatıldı', N'3 saat açık kaldı',                0.900),
    ( 8, 1520, N'Açıldı',    N'Parlaklık %50',                    0    ),
    ( 9, 1500, N'Açıldı',    N'Parlaklık %20',                    0    ),
    ( 6, 1460, N'Açıldı',    N'Parlaklık %70',                    0    ),
    (11, 1450, N'Açıldı',    N'Parlaklık %100',                   0    ),
    (11, 1445, N'Kapatıldı', N'5 dakika açık kaldı',              0.001),
    ( 8, 1440, N'Kapatıldı', N'1 saat 20 dakika açık kaldı',      0.017),
    ( 6, 1400, N'Kapatıldı', N'1 saat açık kaldı',                0.013),
    ( 9, 1080, N'Kapatıldı', N'7 saat açık kaldı',                0.007),
    ( 3,  600, N'Açıldı',    N'Hedef 21 °C',                      0    ),
    ( 2,  400, N'Açıldı',    N'Parlaklık %60',                    0    ),
    ( 3,  360, N'Ayar',      N'Hedef sıcaklık 21 °C → 22 °C',     0    ),
    (10,  300, N'Açıldı',    N'Hedef 21 °C',                      0    ),
    ( 2,  280, N'Kapatıldı', N'2 saat açık kaldı',                0.011),
    ( 1,  180, N'Açıldı',    N'Parlaklık %80',                    0    )
) AS L (CihazId, DakikaOnce, Islem, Aciklama, TuketimKwh);

-- Örnek otomasyon senaryoları
INSERT INTO Senaryolar (Ad, Aciklama, OdaId, CihazTuru, Islem, Ayar, Saat) VALUES
    (N'Gece Modu',     N'Evdeki tüm ışıkları kapatır',                NULL, N'Isik',      N'Kapat', NULL, '00:30'),
    (N'Sabah Isıtma',  N'Salon termostatını 22 °C''ye ayarlar',       1,    N'Termostat', N'Ac',    22,   '06:45'),
    (N'Eve Geliş',     N'Giriş ışıklarını açar',                       4,    N'Isik',      N'Ac',    100,  '18:30'),
    (N'Tatil Modu',    N'Tüm kameraları kayıt modunda açar',           NULL, N'Kamera',    N'Ac',    1,    NULL);
GO

/* ---------------------------------------------------------------------
   KONTROL SORGULARI (isteğe bağlı)
   --------------------------------------------------------------------- */

-- Oda başına cihaz sayısı
SELECT o.Ad AS Oda, COUNT(c.Id) AS CihazSayisi
FROM Odalar o
LEFT JOIN Cihazlar c ON c.OdaId = o.Id
GROUP BY o.Ad
ORDER BY o.Ad;
GO
