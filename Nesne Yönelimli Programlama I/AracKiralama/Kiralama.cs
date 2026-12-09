namespace AracKiralama;

// Kiralamalar tablosundaki bir kayıt.
// Kiralama geçmişi listesinde aracın marka ve modeliyle birlikte (JOIN) gösterilir.
public class Kiralama
{
    // TeslimDurumu alanının alabileceği değerler
    public const string Kirada = "Kirada";
    public const string TeslimEdildi = "Teslim Edildi";

    public Kiralama(int aracId, string musteriAdSoyad, string telefon, DateTime baslangicTarihi,
                    int gunSayisi, decimal toplamUcret)
    {
        if (aracId <= 0)
            throw new ArgumentException("Kiralanacak araç seçilmelidir.");
        if (string.IsNullOrWhiteSpace(musteriAdSoyad))
            throw new ArgumentException("Müşteri adı soyadı boş bırakılamaz.");
        if (gunSayisi < 1)
            throw new ArgumentException("Gün sayısı en az 1 olmalıdır.");
        if (toplamUcret <= 0)
            throw new ArgumentException("Toplam ücret hesaplanmadan kiralama yapılamaz.");

        AracId = aracId;
        MusteriAdSoyad = musteriAdSoyad.Trim();
        Telefon = telefon.Trim();
        BaslangicTarihi = baslangicTarihi.Date;
        GunSayisi = gunSayisi;
        ToplamUcret = toplamUcret;
    }

    public int KiralamaId { get; set; }
    public int AracId { get; }
    public string MusteriAdSoyad { get; }
    public string Telefon { get; }
    public DateTime BaslangicTarihi { get; }
    public int GunSayisi { get; }
    public decimal ToplamUcret { get; }

    // Yeni kiralama Kirada olarak başlar; teslim alınınca Teslim Edildi olur.
    public string TeslimDurumu { get; set; } = Kirada;

    // Kiralama geçmişinde JOIN ile Araclar tablosundan gelir
    public string Marka { get; set; } = "";
    public string Model { get; set; } = "";

    // Geçmiş listesinde "Marka Model" tek sütunda gösterilir
    public string AracAdi
    {
        get { return Marka + " " + Model; }
    }

    // Aracın geri getirilmesi beklenen gün
    public DateTime DonusTarihi
    {
        get { return BaslangicTarihi.AddDays(GunSayisi); }
    }

    public bool KiradaMi
    {
        get { return TeslimDurumu == Kirada; }
    }
}
