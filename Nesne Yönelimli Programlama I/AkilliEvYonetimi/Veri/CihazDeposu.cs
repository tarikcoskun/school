using AkilliEvYonetimi.Modeller;
using Microsoft.Data.SqlClient;

namespace AkilliEvYonetimi.Veri;

// Cihazlar tablosunun CRUD işlemleri. Durum ve ayar değişiklikleri KullanimLoglari'na da yazılır.
// ICihazKaydedici: listelenen cihazlar Dispose edilirken simülasyon tüketimlerini buraya yazdırır.
public class CihazDeposu : ICihazKaydedici
{
    private readonly VeriTabani vt;

    public CihazDeposu(VeriTabani vt)
    {
        this.vt = vt;
    }

    // odaId null ise tüm odalar; arama doluysa adında geçenler.
    public List<Cihaz> Listele(int? odaId = null, string arama = "")
    {
        // Aynı odadaki cihazlar aynı Oda nesnesini paylaşsın.
        var odalar = new Dictionary<int, Oda>();

        return vt.Oku("""
            SELECT c.Id, c.Ad, c.Tur, c.Guc, c.Durum, c.Ayar, o.Id, o.Ad, o.Kat
            FROM Cihazlar c
            JOIN Odalar o ON o.Id = c.OdaId
            WHERE (@odaId IS NULL OR c.OdaId = @odaId)
              AND (@arama = N'' OR c.Ad LIKE N'%' + @arama + N'%')
            ORDER BY o.Kat, o.Ad, c.Ad
            """,
            r =>
            {
                int oId = r.GetInt32(6);
                if (!odalar.TryGetValue(oId, out Oda? oda))
                {
                    oda = new Oda(oId, r.GetString(7), r.GetInt32(8));
                    odalar[oId] = oda;
                }

                Cihaz cihaz = Cihaz.Olustur(r.GetString(2), r.GetString(1), oda,
                                            (double)r.GetDecimal(3), r.GetBoolean(4));
                cihaz.Id = r.GetInt32(0);
                cihaz.Ayar = r.GetInt32(5);
                cihaz.Kaydedici = this;
                return cihaz;
            },
            VeriTabani.P("@odaId", odaId),
            VeriTabani.P("@arama", arama.Trim()));
    }

    public Cihaz? Bul(int id)
    {
        return Listele().FirstOrDefault(c => c.Id == id);
    }

    public void Ekle(Cihaz cihaz)
    {
        AdKontrol(cihaz);

        // Cihaz kaydı ve "Eklendi" logu tek işlemde (transaction): biri olmazsa ikisi de olmaz.
        object? id = vt.Skaler("""
            SET XACT_ABORT ON;
            BEGIN TRANSACTION;
                INSERT INTO Cihazlar (OdaId, Ad, Tur, Guc, Durum, Ayar)
                VALUES (@odaId, @ad, @tur, @guc, @durum, @ayar);

                DECLARE @yeniId INT = SCOPE_IDENTITY();

                INSERT INTO KullanimLoglari (CihazId, Islem, Aciklama)
                VALUES (@yeniId, @islem, @aciklama);

                IF @durum = 1
                    INSERT INTO KullanimLoglari (CihazId, Islem, Aciklama)
                    VALUES (@yeniId, @acildi, @ayarMetni);
            COMMIT;
            SELECT @yeniId;
            """,
            VeriTabani.P("@odaId", cihaz.Oda.Id),
            VeriTabani.P("@ad", cihaz.Ad),
            VeriTabani.P("@tur", cihaz.Tur),
            VeriTabani.P("@guc", cihaz.Guc),
            VeriTabani.P("@durum", cihaz.Durum),
            VeriTabani.P("@ayar", cihaz.Ayar),
            VeriTabani.P("@islem", KullanimLogu.Eklendi),
            VeriTabani.P("@aciklama", cihaz.TurAdi + ", " + cihaz.Guc + " W"),
            VeriTabani.P("@acildi", KullanimLogu.Acildi),
            VeriTabani.P("@ayarMetni", cihaz.Durum ? cihaz.Ac() : ""));

        cihaz.Id = Convert.ToInt32(id);
    }

    // Ad, oda, tür, güç ve ayar güncellenir. Açık/kapalı durumu değiştiyse Ac / Kapat çalışır.
    public void Guncelle(Cihaz yeni)
    {
        Cihaz eski = Bul(yeni.Id) ?? throw new IslemHatasi("Cihaz bulunamadı; başka bir yerden silinmiş olabilir.");
        AdKontrol(yeni);

        // Önce durum: kapanıyorsa tüketim eski ayarlarla (o ana kadar çalıştığı hâliyle) hesaplanmalı.
        if (eski.Durum && !yeni.Durum) Kapat(eski, out _);

        vt.Calistir("""
            UPDATE Cihazlar
            SET OdaId = @odaId, Ad = @ad, Tur = @tur, Guc = @guc, Ayar = @ayar
            WHERE Id = @id
            """,
            VeriTabani.P("@odaId", yeni.Oda.Id),
            VeriTabani.P("@ad", yeni.Ad),
            VeriTabani.P("@tur", yeni.Tur),
            VeriTabani.P("@guc", yeni.Guc),
            VeriTabani.P("@ayar", yeni.Ayar),
            VeriTabani.P("@id", yeni.Id));

        if (eski.Tur == yeni.Tur && eski.Ayar != yeni.Ayar)
        {
            LogYaz(yeni.Id, KullanimLogu.AyarDegisti,
                   yeni.AyarEtiketiKisa() + " " + eski.AyarMetni() + " → " + yeni.AyarMetni(), Enerji.Sifir);
        }

        if (!eski.Durum && yeni.Durum)
        {
            yeni.Durum = false;
            Ac(yeni);
        }
    }

    // Açıksa kapatır, kapalıysa açar ve loga yazar. cihaz nesnesinin Durum'u da güncellenir.
    public void DurumDegistir(Cihaz cihaz)
    {
        if (cihaz.Durum) Kapat(cihaz, out _);
        else Ac(cihaz);
    }

    public void Ac(Cihaz cihaz)
    {
        if (cihaz.Durum) return;

        string aciklama = cihaz.Ac();   // virtual: her tür kendi açıklamasını döndürür
        vt.Calistir("UPDATE Cihazlar SET Durum = 1 WHERE Id = @id", VeriTabani.P("@id", cihaz.Id));
        LogYaz(cihaz.Id, KullanimLogu.Acildi, aciklama, Enerji.Sifir);
    }

    // Kapatır ve "Kapatıldı" logunu yazar. Cihazın Kapat() açıklamasını döndürür;
    // harcanan: bu açılışta harcanan enerji (son "Açıldı" logundan bu yana geçen süre × anlık güç).
    public string Kapat(Cihaz cihaz, out Enerji harcanan)
    {
        harcanan = Enerji.Sifir;
        if (!cihaz.Durum) return "";

        // Simülasyonda biriken tüketim varsa önce o yazılsın (log sırası: Simülasyon, sonra Kapatıldı).
        cihaz.SimulasyonuKaydet();

        // Süre sunucunun saatiyle hesaplanır (loglar da sunucu saatiyle yazılıyor).
        object? saniye = vt.Skaler("""
            SELECT DATEDIFF(SECOND, MAX(Tarih), SYSDATETIME())
            FROM KullanimLoglari
            WHERE CihazId = @id AND Islem = @acildi
            """,
            VeriTabani.P("@id", cihaz.Id),
            VeriTabani.P("@acildi", KullanimLogu.Acildi));

        TimeSpan sure = TimeSpan.FromSeconds(saniye == null ? 0 : Convert.ToInt32(saniye));
        harcanan = cihaz.AcikKalmaTuketimi(sure);           // kapatmadan önce: kapalıyken güç 0
        string aciklama = cihaz.Kapat();                    // virtual: ışık söner, kamera kaydı bitirir...

        vt.Calistir("UPDATE Cihazlar SET Durum = 0 WHERE Id = @id", VeriTabani.P("@id", cihaz.Id));
        LogYaz(cihaz.Id, KullanimLogu.Kapatildi, Sure.Metin(sure) + " açık kaldı. " + aciklama, harcanan);
        return aciklama;
    }

    // Kontrol panelinden ayar değişince (parlaklık, hedef sıcaklık, kayıt modu): kaydeder ve loga yazar.
    // eskiAyarMetni: değişiklikten önceki cihaz.AyarMetni().
    public void AyarKaydet(Cihaz cihaz, string eskiAyarMetni)
    {
        vt.Calistir("UPDATE Cihazlar SET Ayar = @ayar WHERE Id = @id",
                    VeriTabani.P("@ayar", cihaz.Ayar),
                    VeriTabani.P("@id", cihaz.Id));
        LogYaz(cihaz.Id, KullanimLogu.AyarDegisti,
               cihaz.AyarEtiketiKisa() + " " + eskiAyarMetni + " → " + cihaz.AyarMetni(), Enerji.Sifir);
    }

    // ICihazKaydedici: cihaz nesnesi Dispose edilirken (veya kapatılmadan önce) çağırır.
    // Durum kaydı: simülasyon tüketimi ve cihazın o anki durumu / ayarı bir log satırı olur.
    public void SimulasyonKaydet(Cihaz cihaz, TimeSpan sure, Enerji tuketim)
    {
        LogYaz(cihaz.Id, KullanimLogu.Simulasyon,
               Sure.Metin(sure) + " simüle edildi. Son durum: " + cihaz.DurumMetni + ", " + cihaz.AyarMetni(),
               tuketim);
    }

    // Cihaz silinince logları da silinir (tabloda ON DELETE CASCADE).
    public void Sil(int id)
    {
        vt.Calistir("DELETE FROM Cihazlar WHERE Id = @id", VeriTabani.P("@id", id));
    }

    private void LogYaz(int cihazId, string islem, string aciklama, Enerji tuketim)
    {
        vt.Calistir("""
            INSERT INTO KullanimLoglari (CihazId, Islem, Aciklama, TuketimKwh)
            VALUES (@cihazId, @islem, @aciklama, @kwh)
            """,
            VeriTabani.P("@cihazId", cihazId),
            VeriTabani.P("@islem", islem),
            VeriTabani.P("@aciklama", aciklama),
            VeriTabani.P("@kwh", Math.Round(tuketim.Kwh, 3)));
    }

    // Aynı odada aynı adlı iki cihaz olmasın (veritabanı Turkish_CI: büyük/küçük harf fark etmez).
    private void AdKontrol(Cihaz cihaz)
    {
        object? sayi = vt.Skaler(
            "SELECT COUNT(*) FROM Cihazlar WHERE OdaId = @odaId AND Ad = @ad AND Id <> @id",
            VeriTabani.P("@odaId", cihaz.Oda.Id),
            VeriTabani.P("@ad", cihaz.Ad),
            VeriTabani.P("@id", cihaz.Id));

        if (Convert.ToInt32(sayi) > 0)
            throw new IslemHatasi(cihaz.Oda.Ad + " odasında \"" + cihaz.Ad + "\" adlı bir cihaz zaten var.");
    }
}
