using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace AracKiralama;

// SQL Server bağlantı cümlesi ve ilk açılışta veritabanının kurulması.
// Tablolardaki ekleme / listeleme / güncelleme sorguları Form1.axaml.cs içindeki metotlardadır.
public static class Veritabani
{
    public const string VeritabaniAdi = "AracKiralamaDB";

    // Bağlantı cümlesi: kendi SQL Server kurulumunuza göre düzenleyin.
    //   Mac (Docker'daki SQL Server, bkz. README.txt):
    //     Server=localhost,1433;Database=AracKiralamaDB;User Id=sa;Password=...;TrustServerCertificate=True;
    //   Windows (SQL Server Express, Windows kimlik doğrulaması):
    //     Server=.\SQLEXPRESS;Database=AracKiralamaDB;Trusted_Connection=True;TrustServerCertificate=True;
    // Kodu değiştirmeden başka bir sunucu kullanmak için ARACKIRALAMA_BAGLANTI ortam değişkeni verilebilir.
    public static readonly string BaglantiCumlesi =
        Environment.GetEnvironmentVariable("ARACKIRALAMA_BAGLANTI")
        ?? "Server=localhost,1433;Database=AracKiralamaDB;User Id=sa;Password=SqlServer_2022;"
         + "TrustServerCertificate=True;Connect Timeout=5;";

    // Durum çubuğunda göstermek için, ör. "localhost,1433 / AracKiralamaDB"
    public static string SunucuBilgisi
    {
        get
        {
            SqlConnectionStringBuilder bilgi = new SqlConnectionStringBuilder(BaglantiCumlesi);
            return bilgi.DataSource + " / " + bilgi.InitialCatalog;
        }
    }

    // Tablolar sunucuda yoksa Sql/AracKiralamaDB.sql scriptini çalıştırıp veritabanını kurar.
    // Kurulum yapıldıysa true, veritabanı zaten hazırsa false döner.
    public static bool GerekirseKur()
    {
        // Veritabanı henüz olmayabilir; bu yüzden master veritabanına bağlanılır.
        SqlConnectionStringBuilder bilgi = new SqlConnectionStringBuilder(BaglantiCumlesi) { InitialCatalog = "master" };
        using SqlConnection baglanti = new SqlConnection(bilgi.ConnectionString);
        baglanti.Open();

        using (SqlCommand kontrol = new SqlCommand("SELECT OBJECT_ID(@tablo)", baglanti))
        {
            // Script en son Kiralamalar tablosunu oluşturur; o varsa kurulum tamamlanmıştır.
            kontrol.Parameters.AddWithValue("@tablo", VeritabaniAdi + ".dbo.Kiralamalar");
            if (kontrol.ExecuteScalar() != DBNull.Value) return false;
        }

        string script = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Sql", "AracKiralamaDB.sql"));

        // "GO" bir SQL komutu değil, SSMS / sqlcmd'nin parça ayıracıdır; parçalar tek tek çalıştırılır.
        foreach (string parca in Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(parca)) continue;
            using SqlCommand komut = new SqlCommand(parca, baglanti);
            komut.ExecuteNonQuery();
        }
        return true;
    }
}
