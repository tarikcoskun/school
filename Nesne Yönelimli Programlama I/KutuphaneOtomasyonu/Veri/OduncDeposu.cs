using KutuphaneOtomasyonu.Modeller;
using Microsoft.Data.Sqlite;

namespace KutuphaneOtomasyonu.Veri;

// Odunc tablosu: ödünç verme, iade alma, listeleme ve rapor sorguları.
public class OduncDeposu
{
    // Durum filtresinde kullanılan değerler.
    public const string DurumOduncte = "Ödünçte";
    public const string DurumGecikmis = "Gecikmiş";
    public const string DurumIadeEdildi = "İade edildi";
    public const string DurumGecIade = "Geç iade edildi";

    private readonly Veritabani veritabani;

    public OduncDeposu(Veritabani veritabani)
    {
        this.veritabani = veritabani;
    }

    public void OduncVer(Odunc odunc)
    {
        using var baglanti = veritabani.BaglantiAc();
        using var islem = baglanti.BeginTransaction();

        // 1) Kitabın rafta kopyası var mı?
        int stok = Sayi(baglanti, "SELECT StokAdedi FROM Kitaplar WHERE Id = $id", odunc.KitapId);
        int oduncte = Sayi(baglanti, "SELECT COUNT(*) FROM Odunc WHERE KitapId = $id AND IadeTarihi IS NULL", odunc.KitapId);
        if (oduncte >= stok)
            throw new IslemHatasi("Bu kitabın rafta kopyası kalmadı.");

        // 2) Üyenin sınırı doldu mu?
        int uyedeki = Sayi(baglanti, "SELECT COUNT(*) FROM Odunc WHERE UyeId = $id AND IadeTarihi IS NULL", odunc.UyeId);
        if (uyedeki >= Uye.AzamiOduncSayisi)
            throw new IslemHatasi("Üye aynı anda en fazla " + Uye.AzamiOduncSayisi + " kitap alabilir. Şu an elinde " + uyedeki + " kitap var.");

        // 3) Üyenin teslim tarihi geçmiş kitabı var mı?
        using (var gecikme = baglanti.CreateCommand())
        {
            gecikme.CommandText = "SELECT COUNT(*) FROM Odunc WHERE UyeId = $id AND IadeTarihi IS NULL AND SonTeslimTarihi < $bugun";
            gecikme.Parameters.AddWithValue("$id", odunc.UyeId);
            gecikme.Parameters.AddWithValue("$bugun", Veritabani.TarihYaz(DateTime.Today));
            if (Convert.ToInt32(gecikme.ExecuteScalar()) > 0)
                throw new IslemHatasi("Üyenin teslim tarihi geçmiş kitabı var. Önce o kitabı iade etmeli.");
        }

        // 4) Aynı kitap zaten bu üyede mi?
        using (var ayni = baglanti.CreateCommand())
        {
            ayni.CommandText = "SELECT COUNT(*) FROM Odunc WHERE UyeId = $uye AND KitapId = $kitap AND IadeTarihi IS NULL";
            ayni.Parameters.AddWithValue("$uye", odunc.UyeId);
            ayni.Parameters.AddWithValue("$kitap", odunc.KitapId);
            if (Convert.ToInt32(ayni.ExecuteScalar()) > 0)
                throw new IslemHatasi("Bu kitabın bir kopyası zaten bu üyede.");
        }

        using var komut = baglanti.CreateCommand();
        komut.CommandText = """
            INSERT INTO Odunc (KitapId, UyeId, OduncTarihi, SonTeslimTarihi, IadeTarihi)
            VALUES ($kitap, $uye, $alis, $son, NULL);
            SELECT last_insert_rowid();
            """;
        komut.Parameters.AddWithValue("$kitap", odunc.KitapId);
        komut.Parameters.AddWithValue("$uye", odunc.UyeId);
        komut.Parameters.AddWithValue("$alis", Veritabani.TarihYaz(odunc.OduncTarihi));
        komut.Parameters.AddWithValue("$son", Veritabani.TarihYaz(odunc.SonTeslimTarihi));
        odunc.Id = Convert.ToInt32(komut.ExecuteScalar());

        islem.Commit();
    }

    public void IadeAl(int oduncId)
    {
        using var baglanti = veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = "UPDATE Odunc SET IadeTarihi = $bugun WHERE Id = $id AND IadeTarihi IS NULL";
        komut.Parameters.AddWithValue("$bugun", Veritabani.TarihYaz(DateTime.Today));
        komut.Parameters.AddWithValue("$id", oduncId);
        if (komut.ExecuteNonQuery() == 0)
            throw new IslemHatasi("Bu kayıt zaten iade edilmiş.");
    }

    // Hem ödünç formundaki liste hem de rapor formundaki hareket listesi bunu kullanır.
    public List<Odunc> Listele(RaporFiltresi filtre)
    {
        using var baglanti = veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = $"""
            SELECT o.Id, o.KitapId, o.UyeId, o.OduncTarihi, o.SonTeslimTarihi, o.IadeTarihi,
                   k.Ad, k.Kategori, u.Ad || ' ' || u.Soyad
            FROM Odunc o
            JOIN Kitaplar k ON k.Id = o.KitapId
            JOIN Uyeler   u ON u.Id = o.UyeId
            WHERE {FiltreKosulu(komut, filtre)}
            ORDER BY o.OduncTarihi DESC, o.Id DESC
            """;

        var liste = new List<Odunc>();
        using var r = komut.ExecuteReader();
        while (r.Read())
        {
            liste.Add(new Odunc(
                r.GetInt32(0), r.GetInt32(1), r.GetInt32(2),
                Veritabani.TarihOku(r.GetString(3)), Veritabani.TarihOku(r.GetString(4)),
                r.IsDBNull(5) ? null : Veritabani.TarihOku(r.GetString(5)),
                r.GetString(6), r.GetString(7), r.GetString(8)));
        }
        return liste;
    }

    public List<KitapIstatistik> EnCokOduncAlinanKitaplar(RaporFiltresi filtre, int adet)
    {
        using var baglanti = veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = $"""
            SELECT k.Ad, k.Yazar, k.Kategori, COUNT(*) AS Sayi
            FROM Odunc o
            JOIN Kitaplar k ON k.Id = o.KitapId
            JOIN Uyeler   u ON u.Id = o.UyeId
            WHERE {FiltreKosulu(komut, filtre)}
            GROUP BY k.Id
            ORDER BY Sayi DESC, k.Ad
            LIMIT $adet
            """;
        komut.Parameters.AddWithValue("$adet", adet);

        var liste = new List<KitapIstatistik>();
        using var r = komut.ExecuteReader();
        while (r.Read())
        {
            liste.Add(new KitapIstatistik(r.GetString(0), r.GetString(1), r.GetString(2), r.GetInt32(3)));
        }

        SiraVeOranHesapla(liste, k => k.OduncSayisi, (k, sira, oran) => { k.Sira = sira; k.Oran = oran; });
        return liste;
    }

    public List<UyeIstatistik> EnAktifUyeler(RaporFiltresi filtre, int adet)
    {
        string bugun = Veritabani.TarihYaz(DateTime.Today);

        using var baglanti = veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = $"""
            SELECT u.Ad || ' ' || u.Soyad, COUNT(*) AS Sayi,
                   SUM(CASE WHEN COALESCE(o.IadeTarihi, $bugunR) > o.SonTeslimTarihi THEN 1 ELSE 0 END)
            FROM Odunc o
            JOIN Kitaplar k ON k.Id = o.KitapId
            JOIN Uyeler   u ON u.Id = o.UyeId
            WHERE {FiltreKosulu(komut, filtre)}
            GROUP BY u.Id
            ORDER BY Sayi DESC, u.Ad
            LIMIT $adet
            """;
        komut.Parameters.AddWithValue("$adet", adet);
        komut.Parameters.AddWithValue("$bugunR", bugun);

        var liste = new List<UyeIstatistik>();
        using var r = komut.ExecuteReader();
        while (r.Read())
        {
            liste.Add(new UyeIstatistik(r.GetString(0), r.GetInt32(1), r.GetInt32(2)));
        }

        SiraVeOranHesapla(liste, u => u.OduncSayisi, (u, sira, oran) => { u.Sira = sira; u.Oran = oran; });
        return liste;
    }

    public List<KategoriIstatistik> KategoriDagilimi(RaporFiltresi filtre)
    {
        using var baglanti = veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = $"""
            SELECT CASE WHEN k.Kategori = '' THEN '(Kategorisiz)' ELSE k.Kategori END AS Kat, COUNT(*) AS Sayi
            FROM Odunc o
            JOIN Kitaplar k ON k.Id = o.KitapId
            JOIN Uyeler   u ON u.Id = o.UyeId
            WHERE {FiltreKosulu(komut, filtre)}
            GROUP BY Kat
            ORDER BY Sayi DESC
            """;

        var satirlar = new List<(string Kategori, int Sayi)>();
        using var r = komut.ExecuteReader();
        while (r.Read())
        {
            satirlar.Add((r.GetString(0), r.GetInt32(1)));
        }

        int toplam = satirlar.Sum(s => s.Sayi);
        return satirlar.Select(s => new KategoriIstatistik(s.Kategori, s.Sayi, toplam)).ToList();
    }

    // RaporFiltresi'ndeki seçimleri SQL WHERE koşuluna çevirir, parametreleri komuta ekler.
    private static string FiltreKosulu(SqliteCommand komut, RaporFiltresi f)
    {
        var kosullar = new List<string> { "1 = 1" };
        komut.Parameters.AddWithValue("$bugun", Veritabani.TarihYaz(DateTime.Today));

        if (f.Baslangic != null)
        {
            kosullar.Add("o.OduncTarihi >= $baslangic");
            komut.Parameters.AddWithValue("$baslangic", Veritabani.TarihYaz(f.Baslangic.Value));
        }
        if (f.Bitis != null)
        {
            kosullar.Add("o.OduncTarihi <= $bitis");
            komut.Parameters.AddWithValue("$bitis", Veritabani.TarihYaz(f.Bitis.Value));
        }
        if (f.UyeId != null)
        {
            kosullar.Add("o.UyeId = $uyeId");
            komut.Parameters.AddWithValue("$uyeId", f.UyeId.Value);
        }
        if (!string.IsNullOrEmpty(f.Kategori))
        {
            kosullar.Add("k.Kategori = $kategori");
            komut.Parameters.AddWithValue("$kategori", f.Kategori);
        }
        if (f.Arama != "")
        {
            kosullar.Add("""
                (tr_kucuk(k.Ad) LIKE '%' || tr_kucuk($arama) || '%'
                 OR tr_kucuk(k.Yazar) LIKE '%' || tr_kucuk($arama) || '%'
                 OR tr_kucuk(u.Ad || ' ' || u.Soyad) LIKE '%' || tr_kucuk($arama) || '%')
                """);
            komut.Parameters.AddWithValue("$arama", f.Arama);
        }

        switch (f.Durum)
        {
            case DurumOduncte:
                kosullar.Add("o.IadeTarihi IS NULL");
                break;
            case DurumGecikmis:
                kosullar.Add("o.IadeTarihi IS NULL AND o.SonTeslimTarihi < $bugun");
                break;
            case DurumIadeEdildi:
                kosullar.Add("o.IadeTarihi IS NOT NULL");
                break;
            case DurumGecIade:
                kosullar.Add("o.IadeTarihi IS NOT NULL AND o.IadeTarihi > o.SonTeslimTarihi");
                break;
        }

        return string.Join(" AND ", kosullar);
    }

    // Listeye 1, 2, 3... sırası verir; çubuk grafik için en büyüğe göre yüzde hesaplar.
    private static void SiraVeOranHesapla<T>(List<T> liste, Func<T, int> sayi, Action<T, int, double> ata)
    {
        int enBuyuk = liste.Count == 0 ? 1 : liste.Max(sayi);
        for (int i = 0; i < liste.Count; i++)
        {
            ata(liste[i], i + 1, sayi(liste[i]) * 100.0 / enBuyuk);
        }
    }

    private static int Sayi(SqliteConnection baglanti, string sql, int id)
    {
        using var komut = baglanti.CreateCommand();
        komut.CommandText = sql;
        komut.Parameters.AddWithValue("$id", id);
        return Convert.ToInt32(komut.ExecuteScalar() ?? 0);
    }
}
