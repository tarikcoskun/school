using System.Globalization;
using Microsoft.Data.Sqlite;

namespace KutuphaneOtomasyonu.Veri;

// İş kuralı ihlallerinde fırlatılır (ör. stokta kitap yok). Formlar bunu yakalayıp mesaj gösterir.
public class IslemHatasi : Exception
{
    public IslemHatasi(string mesaj) : base(mesaj)
    {
    }
}

// SQLite veritabanı dosyasını yönetir: bağlantı açar, tabloları oluşturur, örnek veri ekler.
// SQLite tek bir dosyadır, sunucu kurmaya gerek yoktur; Mac ve Windows'ta aynı şekilde çalışır.
public class Veritabani
{
    public const string TarihFormati = "yyyy-MM-dd";
    private static readonly CultureInfo Turkce = new CultureInfo("tr-TR");

    private readonly string baglantiMetni;

    public string DosyaYolu { get; }

    public Veritabani(string dosyaYolu)
    {
        DosyaYolu = dosyaYolu;
        baglantiMetni = new SqliteConnectionStringBuilder
        {
            DataSource = dosyaYolu,
            ForeignKeys = true,
        }.ToString();

        TablolariOlustur();
        OrnekVerileriEkle();
    }

    public SqliteConnection BaglantiAc()
    {
        var baglanti = new SqliteConnection(baglantiMetni);
        baglanti.Open();

        // SQLite'ın LOWER/LIKE fonksiyonları Türkçe harfleri (Ş, İ, Ç...) tanımaz.
        // Aramalarda kullanmak için Türkçe kurallarla küçük harfe çeviren bir fonksiyon ekliyoruz.
        baglanti.CreateFunction("tr_kucuk", (string? metin) => metin?.ToLower(Turkce));
        return baglanti;
    }

    public static string TarihYaz(DateTime tarih)
    {
        return tarih.ToString(TarihFormati, CultureInfo.InvariantCulture);
    }

    public static DateTime TarihOku(string metin)
    {
        return DateTime.ParseExact(metin, TarihFormati, CultureInfo.InvariantCulture);
    }

    private void TablolariOlustur()
    {
        using var baglanti = BaglantiAc();
        using var komut = baglanti.CreateCommand();
        komut.CommandText = """
            CREATE TABLE IF NOT EXISTS Kitaplar (
                Id         INTEGER PRIMARY KEY AUTOINCREMENT,
                Ad         TEXT    NOT NULL,
                Yazar      TEXT    NOT NULL DEFAULT '',
                Isbn       TEXT    NOT NULL DEFAULT '',
                Yayinevi   TEXT    NOT NULL DEFAULT '',
                BasimYili  INTEGER NOT NULL,
                Kategori   TEXT    NOT NULL DEFAULT '',
                StokAdedi  INTEGER NOT NULL CHECK (StokAdedi >= 0)
            );

            CREATE TABLE IF NOT EXISTS Uyeler (
                Id          INTEGER PRIMARY KEY AUTOINCREMENT,
                Ad          TEXT NOT NULL,
                Soyad       TEXT NOT NULL,
                Telefon     TEXT NOT NULL DEFAULT '',
                Eposta      TEXT NOT NULL DEFAULT '',
                KayitTarihi TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Odunc (
                Id              INTEGER PRIMARY KEY AUTOINCREMENT,
                KitapId         INTEGER NOT NULL REFERENCES Kitaplar(Id) ON DELETE CASCADE,
                UyeId           INTEGER NOT NULL REFERENCES Uyeler(Id)   ON DELETE CASCADE,
                OduncTarihi     TEXT NOT NULL,
                SonTeslimTarihi TEXT NOT NULL,
                IadeTarihi      TEXT NULL
            );
            """;
        komut.ExecuteNonQuery();
    }

    // Veritabanı ilk kez oluşturulduğunda denemek için birkaç kayıt ekler.
    private void OrnekVerileriEkle()
    {
        using var baglanti = BaglantiAc();

        using (var sayac = baglanti.CreateCommand())
        {
            sayac.CommandText = "SELECT COUNT(*) FROM Kitaplar";
            if (Convert.ToInt32(sayac.ExecuteScalar()) > 0) return;
        }

        using var islem = baglanti.BeginTransaction();

        string[,] kitaplar =
        {
            { "Kürk Mantolu Madonna", "Sabahattin Ali", "9789753638029", "YKY", "1943", "Roman", "3" },
            { "İnce Memed", "Yaşar Kemal", "9789750807145", "YKY", "1955", "Roman", "2" },
            { "Tutunamayanlar", "Oğuz Atay", "9789754700114", "İletişim", "1972", "Roman", "2" },
            { "Saatleri Ayarlama Enstitüsü", "Ahmet Hamdi Tanpınar", "9789754700947", "Dergâh", "1961", "Roman", "2" },
            { "Benim Adım Kırmızı", "Orhan Pamuk", "9789750825484", "YKY", "1998", "Roman", "2" },
            { "Suç ve Ceza", "Fyodor Dostoyevski", "9789750719387", "İş Bankası", "1866", "Klasik", "3" },
            { "Sefiller", "Victor Hugo", "9789754587173", "İş Bankası", "1862", "Klasik", "1" },
            { "Simyacı", "Paulo Coelho", "9789750726439", "Can", "1988", "Roman", "2" },
            { "Nutuk", "Mustafa Kemal Atatürk", "9789751615602", "Türk Tarih Kurumu", "1927", "Tarih", "2" },
            { "Sapiens", "Yuval Noah Harari", "9786053609896", "Kolektif", "2011", "Bilim", "2" },
            { "Kozmos", "Carl Sagan", "9786053332947", "Altın Kitaplar", "1980", "Bilim", "1" },
            { "Clean Code", "Robert C. Martin", "9780132350884", "Prentice Hall", "2008", "Bilgisayar", "2" },
            { "C# ile Nesne Yönelimli Programlama", "Sefer Algan", "9786055201760", "Pusula", "2015", "Bilgisayar", "3" },
            { "Küçük Prens", "Antoine de Saint-Exupéry", "9789750724053", "Can", "1943", "Çocuk", "4" },
        };

        for (int i = 0; i < kitaplar.GetLength(0); i++)
        {
            using var komut = baglanti.CreateCommand();
            komut.CommandText = """
                INSERT INTO Kitaplar (Ad, Yazar, Isbn, Yayinevi, BasimYili, Kategori, StokAdedi)
                VALUES ($ad, $yazar, $isbn, $yayinevi, $yil, $kategori, $stok)
                """;
            komut.Parameters.AddWithValue("$ad", kitaplar[i, 0]);
            komut.Parameters.AddWithValue("$yazar", kitaplar[i, 1]);
            komut.Parameters.AddWithValue("$isbn", kitaplar[i, 2]);
            komut.Parameters.AddWithValue("$yayinevi", kitaplar[i, 3]);
            komut.Parameters.AddWithValue("$yil", int.Parse(kitaplar[i, 4]));
            komut.Parameters.AddWithValue("$kategori", kitaplar[i, 5]);
            komut.Parameters.AddWithValue("$stok", int.Parse(kitaplar[i, 6]));
            komut.ExecuteNonQuery();
        }

        DateTime bugun = DateTime.Today;
        string[,] uyeler =
        {
            { "Ayşe", "Yılmaz", "0532 111 22 33", "ayse.yilmaz@ornek.com", "-200" },
            { "Mehmet", "Kaya", "0533 222 33 44", "mehmet.kaya@ornek.com", "-180" },
            { "Zeynep", "Demir", "0534 333 44 55", "zeynep.demir@ornek.com", "-150" },
            { "Can", "Şahin", "0535 444 55 66", "can.sahin@ornek.com", "-120" },
            { "Elif", "Çelik", "0536 555 66 77", "elif.celik@ornek.com", "-90" },
            { "Emre", "Öztürk", "0537 666 77 88", "", "-30" },
        };

        for (int i = 0; i < uyeler.GetLength(0); i++)
        {
            using var komut = baglanti.CreateCommand();
            komut.CommandText = """
                INSERT INTO Uyeler (Ad, Soyad, Telefon, Eposta, KayitTarihi)
                VALUES ($ad, $soyad, $telefon, $eposta, $kayit)
                """;
            komut.Parameters.AddWithValue("$ad", uyeler[i, 0]);
            komut.Parameters.AddWithValue("$soyad", uyeler[i, 1]);
            komut.Parameters.AddWithValue("$telefon", uyeler[i, 2]);
            komut.Parameters.AddWithValue("$eposta", uyeler[i, 3]);
            komut.Parameters.AddWithValue("$kayit", TarihYaz(bugun.AddDays(int.Parse(uyeler[i, 4]))));
            komut.ExecuteNonQuery();
        }

        // { kitapId, uyeId, kaç gün önce alındı, süre, kaç gün sonra iade edildi (-1 = hâlâ üyede) }
        int[,] oduncler =
        {
            { 1, 1, 170, 14, 10 }, { 6, 1, 140, 14, 20 }, { 1, 2, 120, 14, 12 }, { 10, 2, 100, 14, 14 },
            { 1, 3, 95, 14, 9 },   { 8, 3, 90, 14, 5 },   { 14, 4, 85, 14, 7 },  { 6, 4, 70, 14, 18 },
            { 1, 5, 60, 14, 13 },  { 3, 1, 55, 21, 21 },  { 10, 5, 50, 14, 11 }, { 6, 2, 45, 14, 14 },
            { 12, 4, 40, 14, 6 },  { 13, 4, 38, 14, 10 }, { 8, 6, 25, 14, 8 },   { 1, 4, 20, 14, -1 },
            { 6, 3, 18, 14, -1 },  { 10, 1, 10, 14, -1 }, { 2, 2, 30, 14, -1 },  { 14, 5, 5, 14, -1 },
        };

        for (int i = 0; i < oduncler.GetLength(0); i++)
        {
            DateTime alis = bugun.AddDays(-oduncler[i, 2]);
            using var komut = baglanti.CreateCommand();
            komut.CommandText = """
                INSERT INTO Odunc (KitapId, UyeId, OduncTarihi, SonTeslimTarihi, IadeTarihi)
                VALUES ($kitap, $uye, $alis, $son, $iade)
                """;
            komut.Parameters.AddWithValue("$kitap", oduncler[i, 0]);
            komut.Parameters.AddWithValue("$uye", oduncler[i, 1]);
            komut.Parameters.AddWithValue("$alis", TarihYaz(alis));
            komut.Parameters.AddWithValue("$son", TarihYaz(alis.AddDays(oduncler[i, 3])));
            komut.Parameters.AddWithValue("$iade",
                oduncler[i, 4] < 0 ? DBNull.Value : TarihYaz(alis.AddDays(oduncler[i, 4])));
            komut.ExecuteNonQuery();
        }

        islem.Commit();
    }
}
