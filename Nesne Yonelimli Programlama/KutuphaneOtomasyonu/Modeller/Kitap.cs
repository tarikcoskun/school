namespace KutuphaneOtomasyonu.Modeller;

public class Kitap : Varlik
{
    private string ad = "";
    private int basimYili;
    private int stokAdedi;

    public string Ad
    {
        get { return ad; }
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Kitap adı boş olamaz.");
            ad = value.Trim();
        }
    }

    public string Yazar { get; set; }
    public string Isbn { get; set; }
    public string Yayinevi { get; set; }
    public string Kategori { get; set; }

    public int BasimYili
    {
        get { return basimYili; }
        set
        {
            if (value < 1450 || value > DateTime.Today.Year)
                throw new ArgumentException("Basım yılı 1450 ile " + DateTime.Today.Year + " arasında olmalı.");
            basimYili = value;
        }
    }

    public int StokAdedi
    {
        get { return stokAdedi; }
        set
        {
            if (value < 0)
                throw new ArgumentException("Stok adedi negatif olamaz.");
            stokAdedi = value;
        }
    }

    // Veritabanından hesaplanır: şu an ödünçte olan kopya sayısı.
    public int OduncteAdet { get; set; }

    // Kütüphanede rafta duran kopya sayısı.
    public int MevcutAdet
    {
        get { return StokAdedi - OduncteAdet; }
    }

    // Yeni kitap eklerken kullanılır (Id henüz yok -> 0).
    public Kitap(string ad, string yazar, string isbn, string yayinevi, int basimYili, string kategori, int stokAdedi)
        : this(0, ad, yazar, isbn, yayinevi, basimYili, kategori, stokAdedi, 0)
    {
    }

    // Veritabanından okunan kayıt için kullanılır.
    public Kitap(int id, string ad, string yazar, string isbn, string yayinevi, int basimYili, string kategori, int stokAdedi, int oduncteAdet)
        : base(id)
    {
        Ad = ad;
        Yazar = yazar.Trim();
        Isbn = isbn.Trim();
        Yayinevi = yayinevi.Trim();
        BasimYili = basimYili;
        Kategori = kategori.Trim();
        StokAdedi = stokAdedi;
        OduncteAdet = oduncteAdet;
    }

    // ComboBox'larda görünen metin.
    public override string ToString()
    {
        return Ad + " - " + Yazar + " (" + MevcutAdet + " mevcut)";
    }
}
