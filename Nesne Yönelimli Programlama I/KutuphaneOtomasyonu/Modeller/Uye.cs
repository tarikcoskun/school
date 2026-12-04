namespace KutuphaneOtomasyonu.Modeller;

public class Uye : Varlik
{
    // Bir üyenin aynı anda elinde tutabileceği en fazla kitap sayısı.
    public const int AzamiOduncSayisi = 3;

    private string ad = "";
    private string soyad = "";
    private string eposta = "";

    public string Ad
    {
        get { return ad; }
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Üye adı boş olamaz.");
            ad = value.Trim();
        }
    }

    public string Soyad
    {
        get { return soyad; }
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Üye soyadı boş olamaz.");
            soyad = value.Trim();
        }
    }

    public string Telefon { get; set; }

    public string Eposta
    {
        get { return eposta; }
        set
        {
            string temiz = value.Trim();
            if (temiz != "" && (!temiz.Contains('@') || !temiz.Contains('.')))
                throw new ArgumentException("E-posta adresi geçersiz.");
            eposta = temiz;
        }
    }

    public DateTime KayitTarihi { get; set; }

    // Veritabanından hesaplanır: üyenin henüz iade etmediği kitap sayısı.
    public int AktifOduncSayisi { get; set; }

    public string AdSoyad
    {
        get { return Ad + " " + Soyad; }
    }

    // Yeni üye kaydı için: kayıt tarihi bugündür.
    public Uye(string ad, string soyad, string telefon, string eposta)
        : this(0, ad, soyad, telefon, eposta, DateTime.Today, 0)
    {
    }

    // Veritabanından okunan kayıt için.
    public Uye(int id, string ad, string soyad, string telefon, string eposta, DateTime kayitTarihi, int aktifOduncSayisi)
        : base(id)
    {
        Ad = ad;
        Soyad = soyad;
        Telefon = telefon.Trim();
        Eposta = eposta;
        KayitTarihi = kayitTarihi;
        AktifOduncSayisi = aktifOduncSayisi;
    }

    public override string ToString()
    {
        return AdSoyad + " (No: " + Id + ")";
    }
}
