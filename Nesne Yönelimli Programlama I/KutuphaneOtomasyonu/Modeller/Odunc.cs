namespace KutuphaneOtomasyonu.Modeller;

public class Odunc : Varlik
{
    public const int VarsayilanSureGun = 14;

    public int KitapId { get; }
    public int UyeId { get; }
    public DateTime OduncTarihi { get; }
    public DateTime SonTeslimTarihi { get; }
    public DateTime? IadeTarihi { get; } // null ise kitap hâlâ üyede

    // Tabloda gösterilmek için JOIN ile doldurulan alanlar.
    public string KitapAdi { get; }
    public string Kategori { get; }
    public string UyeAdSoyad { get; }

    public bool IadeEdildi
    {
        get { return IadeTarihi != null; }
    }

    public bool Gecikmis
    {
        get
        {
            // İade edildiyse iade gününe, edilmediyse bugüne göre bakılır.
            DateTime karsilastirma = IadeTarihi ?? DateTime.Today;
            return karsilastirma.Date > SonTeslimTarihi.Date;
        }
    }

    public int GecikmeGunu
    {
        get
        {
            if (!Gecikmis) return 0;
            DateTime karsilastirma = IadeTarihi ?? DateTime.Today;
            return (karsilastirma.Date - SonTeslimTarihi.Date).Days;
        }
    }

    public string Durum
    {
        get
        {
            if (IadeEdildi) return Gecikmis ? "İade edildi (geç)" : "İade edildi";
            return Gecikmis ? "Gecikmiş" : "Ödünçte";
        }
    }

    // Yeni ödünç verme işlemi için: bugünden itibaren "sureGun" gün.
    public Odunc(int kitapId, int uyeId, int sureGun)
        : this(0, kitapId, uyeId, DateTime.Today, DateTime.Today.AddDays(sureGun), null, "", "", "")
    {
        if (sureGun < 1 || sureGun > 60)
            throw new ArgumentException("Ödünç süresi 1 ile 60 gün arasında olmalı.");
    }

    // Veritabanından okunan kayıt için.
    public Odunc(int id, int kitapId, int uyeId, DateTime oduncTarihi, DateTime sonTeslimTarihi, DateTime? iadeTarihi,
                 string kitapAdi, string kategori, string uyeAdSoyad)
        : base(id)
    {
        KitapId = kitapId;
        UyeId = uyeId;
        OduncTarihi = oduncTarihi;
        SonTeslimTarihi = sonTeslimTarihi;
        IadeTarihi = iadeTarihi;
        KitapAdi = kitapAdi;
        Kategori = kategori;
        UyeAdSoyad = uyeAdSoyad;
    }
}
