using KutuphaneOtomasyonu.Modeller;
using Microsoft.Data.Sqlite;

namespace KutuphaneOtomasyonu.Veri;

// Kitaplar tablosu üzerindeki ekleme, silme, güncelleme ve arama işlemleri.
public class KitapDeposu
{
    private readonly Veritabani veritabani;

    public KitapDeposu(Veritabani veritabani)
    {
        this.veritabani = veritabani;
    }

    // arama boşsa tüm kitaplar; doluysa ad, yazar, ISBN, yayınevi veya kategoride geçenler.
    public List<Kitap> Listele(string arama = "")
    {
        using var baglanti = veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = """
            SELECT k.Id, k.Ad, k.Yazar, k.Isbn, k.Yayinevi, k.BasimYili, k.Kategori, k.StokAdedi,
                   (SELECT COUNT(*) FROM Odunc o WHERE o.KitapId = k.Id AND o.IadeTarihi IS NULL) AS Oduncte
            FROM Kitaplar k
            WHERE $arama = ''
               OR tr_kucuk(k.Ad)       LIKE '%' || tr_kucuk($arama) || '%'
               OR tr_kucuk(k.Yazar)    LIKE '%' || tr_kucuk($arama) || '%'
               OR tr_kucuk(k.Yayinevi) LIKE '%' || tr_kucuk($arama) || '%'
               OR tr_kucuk(k.Kategori) LIKE '%' || tr_kucuk($arama) || '%'
               OR k.Isbn LIKE '%' || $arama || '%'
            ORDER BY k.Ad COLLATE NOCASE
            """;
        komut.Parameters.AddWithValue("$arama", arama.Trim());

        var liste = new List<Kitap>();
        using var okuyucu = komut.ExecuteReader();
        while (okuyucu.Read())
        {
            liste.Add(Oku(okuyucu));
        }
        return liste;
    }

    // Ödünç verilebilecek (rafta en az bir kopyası olan) kitaplar.
    public List<Kitap> MevcutOlanlar()
    {
        return Listele().Where(k => k.MevcutAdet > 0).ToList();
    }

    public List<string> Kategoriler()
    {
        using var baglanti = veritabani.BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = "SELECT DISTINCT Kategori FROM Kitaplar WHERE Kategori <> '' ORDER BY Kategori";

        var liste = new List<string>();
        using var okuyucu = komut.ExecuteReader();
        while (okuyucu.Read())
        {
            liste.Add(okuyucu.GetString(0));
        }
        return liste;
    }

    public void Ekle(Kitap kitap)
    {
        using var baglanti = veritabani.BaglantiAc();
        IsbnKontrol(baglanti, kitap);

        using var komut = baglanti.CreateCommand();
        komut.CommandText = """
            INSERT INTO Kitaplar (Ad, Yazar, Isbn, Yayinevi, BasimYili, Kategori, StokAdedi)
            VALUES ($ad, $yazar, $isbn, $yayinevi, $yil, $kategori, $stok);
            SELECT last_insert_rowid();
            """;
        ParametreleriEkle(komut, kitap);
        kitap.Id = Convert.ToInt32(komut.ExecuteScalar());
    }

    public void Guncelle(Kitap kitap)
    {
        using var baglanti = veritabani.BaglantiAc();
        IsbnKontrol(baglanti, kitap);

        int oduncte = OduncteAdet(baglanti, kitap.Id);
        if (kitap.StokAdedi < oduncte)
            throw new IslemHatasi("Bu kitabın " + oduncte + " kopyası şu an ödünçte. Stok adedi bundan az olamaz.");

        using var komut = baglanti.CreateCommand();
        komut.CommandText = """
            UPDATE Kitaplar
            SET Ad = $ad, Yazar = $yazar, Isbn = $isbn, Yayinevi = $yayinevi,
                BasimYili = $yil, Kategori = $kategori, StokAdedi = $stok
            WHERE Id = $id
            """;
        ParametreleriEkle(komut, kitap);
        komut.Parameters.AddWithValue("$id", kitap.Id);
        komut.ExecuteNonQuery();
    }

    // Ödünçte kopyası olan kitap silinemez. Silinen kitabın geçmiş ödünç kayıtları da silinir.
    public void Sil(int kitapId)
    {
        using var baglanti = veritabani.BaglantiAc();
        if (OduncteAdet(baglanti, kitapId) > 0)
            throw new IslemHatasi("Bu kitabın ödünçte olan kopyası var. Önce iade alınmalı.");

        using var komut = baglanti.CreateCommand();
        komut.CommandText = "DELETE FROM Kitaplar WHERE Id = $id";
        komut.Parameters.AddWithValue("$id", kitapId);
        komut.ExecuteNonQuery();
    }

    private static int OduncteAdet(SqliteConnection baglanti, int kitapId)
    {
        using var komut = baglanti.CreateCommand();
        komut.CommandText = "SELECT COUNT(*) FROM Odunc WHERE KitapId = $id AND IadeTarihi IS NULL";
        komut.Parameters.AddWithValue("$id", kitapId);
        return Convert.ToInt32(komut.ExecuteScalar());
    }

    // Aynı ISBN ile ikinci bir kitap kaydı açılmasın (boş ISBN serbest).
    private static void IsbnKontrol(SqliteConnection baglanti, Kitap kitap)
    {
        if (kitap.Isbn == "") return;

        using var komut = baglanti.CreateCommand();
        komut.CommandText = "SELECT COUNT(*) FROM Kitaplar WHERE Isbn = $isbn AND Id <> $id";
        komut.Parameters.AddWithValue("$isbn", kitap.Isbn);
        komut.Parameters.AddWithValue("$id", kitap.Id);
        if (Convert.ToInt32(komut.ExecuteScalar()) > 0)
            throw new IslemHatasi("Bu ISBN ile kayıtlı başka bir kitap var. Kopya eklemek için stok adedini artırın.");
    }

    private static void ParametreleriEkle(SqliteCommand komut, Kitap kitap)
    {
        komut.Parameters.AddWithValue("$ad", kitap.Ad);
        komut.Parameters.AddWithValue("$yazar", kitap.Yazar);
        komut.Parameters.AddWithValue("$isbn", kitap.Isbn);
        komut.Parameters.AddWithValue("$yayinevi", kitap.Yayinevi);
        komut.Parameters.AddWithValue("$yil", kitap.BasimYili);
        komut.Parameters.AddWithValue("$kategori", kitap.Kategori);
        komut.Parameters.AddWithValue("$stok", kitap.StokAdedi);
    }

    private static Kitap Oku(SqliteDataReader r)
    {
        return new Kitap(
            r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3),
            r.GetString(4), r.GetInt32(5), r.GetString(6), r.GetInt32(7), r.GetInt32(8));
    }
}
