using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace AkilliEvYonetimi.Veri;

// İş kuralı ihlallerinde fırlatılır (ör. aynı odada aynı adlı cihaz). Formlar yakalayıp mesaj gösterir.
public class IslemHatasi : Exception
{
    public IslemHatasi(string mesaj) : base(mesaj)
    {
    }
}

// SQL Server bağlantısı ve parametreli sorgu yardımcıları.
// Diğer sınıflar SQL'i buraya verir; bağlantı açma/kapatma tek yerde yapılır.
public class VeriTabani
{
    public const string VeritabaniAdi = "AkilliEvDB";

    // Mac'te Docker'daki SQL Server (README'deki docker run komutuyla başlatılır).
    // Windows'ta SQL Server Express için örnek:
    //   "Server=.\\SQLEXPRESS;Database=AkilliEvDB;Integrated Security=True;TrustServerCertificate=True"
    // Kodu değiştirmeden başka sunucu kullanmak için AKILLIEV_BAGLANTI ortam değişkeni verilebilir.
    public static string VarsayilanBaglanti
    {
        get
        {
            return Environment.GetEnvironmentVariable("AKILLIEV_BAGLANTI")
                   ?? "Server=localhost,1433;Database=AkilliEvDB;User Id=sa;Password=SqlServer_2022;"
                    + "TrustServerCertificate=True;Connect Timeout=5";
        }
    }

    private readonly string baglantiMetni;

    public VeriTabani(string baglantiMetni)
    {
        this.baglantiMetni = baglantiMetni;
    }

    // Durum çubuğunda göstermek için: "localhost,1433 / AkilliEvDB"
    public string SunucuBilgisi
    {
        get
        {
            var b = new SqlConnectionStringBuilder(baglantiMetni);
            return b.DataSource + " / " + b.InitialCatalog;
        }
    }

    public SqlConnection BaglantiAc()
    {
        var baglanti = new SqlConnection(baglantiMetni);
        baglanti.Open();
        return baglanti;
    }

    // Parametre kısayolu:  VeriTabani.P("@ad", cihaz.Ad).  null değer veritabanına NULL olarak gider.
    public static SqlParameter P(string ad, object? deger)
    {
        return new SqlParameter(ad, deger ?? DBNull.Value);
    }

    // INSERT / UPDATE / DELETE: etkilenen satır sayısını döndürür.
    public int Calistir(string sql, params SqlParameter[] parametreler)
    {
        using SqlConnection baglanti = BaglantiAc();
        using SqlCommand komut = new SqlCommand(sql, baglanti);
        komut.Parameters.AddRange(parametreler);
        return komut.ExecuteNonQuery();
    }

    // Tek değer döndüren sorgular (COUNT, SUM, SCOPE_IDENTITY...). Sonuç yoksa / NULL ise null.
    public object? Skaler(string sql, params SqlParameter[] parametreler)
    {
        using SqlConnection baglanti = BaglantiAc();
        using SqlCommand komut = new SqlCommand(sql, baglanti);
        komut.Parameters.AddRange(parametreler);
        object? sonuc = komut.ExecuteScalar();
        return sonuc == DBNull.Value ? null : sonuc;
    }

    // SELECT: her satırı donustur fonksiyonuyla bir nesneye çevirip liste döndürür.
    public List<T> Oku<T>(string sql, Func<SqlDataReader, T> donustur, params SqlParameter[] parametreler)
    {
        using SqlConnection baglanti = BaglantiAc();
        using SqlCommand komut = new SqlCommand(sql, baglanti);
        komut.Parameters.AddRange(parametreler);

        var liste = new List<T>();
        using SqlDataReader okuyucu = komut.ExecuteReader();
        while (okuyucu.Read())
        {
            liste.Add(donustur(okuyucu));
        }
        return liste;
    }

    // Veritabanı sunucuda yoksa Sql/AkilliEvDB.sql scriptini çalıştırıp oluşturur.
    // Kurulum yapıldıysa true döner.
    public bool GerekirseKur()
    {
        var b = new SqlConnectionStringBuilder(baglantiMetni) { InitialCatalog = "master" };
        using var baglanti = new SqlConnection(b.ConnectionString);
        baglanti.Open();

        using (var kontrol = new SqlCommand("SELECT DB_ID(@ad)", baglanti))
        {
            kontrol.Parameters.Add(P("@ad", VeritabaniAdi));
            if (kontrol.ExecuteScalar() != DBNull.Value) return false;
        }

        string script = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Sql", "AkilliEvDB.sql"));

        // "GO" bir SQL komutu değil, SSMS/sqlcmd'nin parça ayıracıdır; parçaları tek tek çalıştırıyoruz.
        foreach (string parca in Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(parca)) continue;
            using var komut = new SqlCommand(parca, baglanti);
            komut.ExecuteNonQuery();
        }
        return true;
    }
}
