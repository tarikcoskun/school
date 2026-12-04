using KutuphaneOtomasyonu.Modeller;
using Microsoft.Data.Sqlite;

namespace KutuphaneOtomasyonu.Veri;

// Uyeler tablosu üzerindeki kayıt, silme, güncelleme ve arama işlemleri.
public class UyeDeposu
{
    private readonly Veritabani veritabani;

    public UyeDeposu(Veritabani veritabani)
    {
        this.veritabani = veritabani;
    }

    public List<Uye> Listele(string arama = "")
    {
        using var baglanti = veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = """
            SELECT u.Id, u.Ad, u.Soyad, u.Telefon, u.Eposta, u.KayitTarihi,
                   (SELECT COUNT(*) FROM Odunc o WHERE o.UyeId = u.Id AND o.IadeTarihi IS NULL) AS Aktif
            FROM Uyeler u
            WHERE $arama = ''
               OR tr_kucuk(u.Ad || ' ' || u.Soyad) LIKE '%' || tr_kucuk($arama) || '%'
               OR tr_kucuk(u.Eposta) LIKE '%' || tr_kucuk($arama) || '%'
               OR u.Telefon LIKE '%' || $arama || '%'
               OR CAST(u.Id AS TEXT) = $arama
            ORDER BY u.Ad, u.Soyad
            """;
        komut.Parameters.AddWithValue("$arama", arama.Trim());

        var liste = new List<Uye>();
        using var okuyucu = komut.ExecuteReader();
        while (okuyucu.Read())
        {
            liste.Add(new Uye(
                okuyucu.GetInt32(0), okuyucu.GetString(1), okuyucu.GetString(2), okuyucu.GetString(3),
                okuyucu.GetString(4), Veritabani.TarihOku(okuyucu.GetString(5)), okuyucu.GetInt32(6)));
        }
        return liste;
    }

    public void Ekle(Uye uye)
    {
        using var baglanti = veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = """
            INSERT INTO Uyeler (Ad, Soyad, Telefon, Eposta, KayitTarihi)
            VALUES ($ad, $soyad, $telefon, $eposta, $kayit);
            SELECT last_insert_rowid();
            """;
        ParametreleriEkle(komut, uye);
        komut.Parameters.AddWithValue("$kayit", Veritabani.TarihYaz(uye.KayitTarihi));
        uye.Id = Convert.ToInt32(komut.ExecuteScalar());
    }

    public void Guncelle(Uye uye)
    {
        using var baglanti = veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = """
            UPDATE Uyeler SET Ad = $ad, Soyad = $soyad, Telefon = $telefon, Eposta = $eposta
            WHERE Id = $id
            """;
        ParametreleriEkle(komut, uye);
        komut.Parameters.AddWithValue("$id", uye.Id);
        komut.ExecuteNonQuery();
    }

    // Elinde iade etmediği kitap olan üye silinemez.
    public void Sil(int uyeId)
    {
        using var baglanti = veritabani.BaglantiAc();

        using (var kontrol = baglanti.CreateCommand())
        {
            kontrol.CommandText = "SELECT COUNT(*) FROM Odunc WHERE UyeId = $id AND IadeTarihi IS NULL";
            kontrol.Parameters.AddWithValue("$id", uyeId);
            if (Convert.ToInt32(kontrol.ExecuteScalar()) > 0)
                throw new IslemHatasi("Üyenin iade etmediği kitap var. Önce kitapları iade almalısınız.");
        }

        using var komut = baglanti.CreateCommand();
        komut.CommandText = "DELETE FROM Uyeler WHERE Id = $id";
        komut.Parameters.AddWithValue("$id", uyeId);
        komut.ExecuteNonQuery();
    }

    private static void ParametreleriEkle(SqliteCommand komut, Uye uye)
    {
        komut.Parameters.AddWithValue("$ad", uye.Ad);
        komut.Parameters.AddWithValue("$soyad", uye.Soyad);
        komut.Parameters.AddWithValue("$telefon", uye.Telefon);
        komut.Parameters.AddWithValue("$eposta", uye.Eposta);
    }
}
