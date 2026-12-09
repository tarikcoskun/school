namespace AracKiralama;

// Tüm araçlarda ortak olabilecek bilgileri tutan ana sınıf.
// Otomobil bu sınıftan kalıtım alır (Otomobil : Arac): buradaki alanları ve
// AracBilgiGetir() metodunu tekrar yazmadan kullanır.
public class Arac
{
    // Durum alanının alabileceği değerler (veritabanında da aynı metinler tutulur)
    public const string Musait = "Müsait";
    public const string Kirada = "Kirada";

    // Geçerli değer aralıkları (form ve veritabanındaki CHECK kısıtları da bunlara uyar)
    public const int EnEskiUretimYili = 1990;
    public const decimal EnYuksekGunlukUcret = 100000;

    // En yeni üretim yılı: gelecek yıl (yeni model yılı araçlar)
    public static int EnYeniUretimYili
    {
        get { return DateTime.Today.Year + 1; }
    }

    // ---------------- Ortak alanlar ----------------
    // protected: alt sınıflar (Otomobil) bunları tekrar tanımlamadan doğrudan kullanabilir.
    // Form ise aşağıdaki salt-okunur özellikler üzerinden okur; nesne oluştuktan sonra değiştirilemezler.
    protected string marka;
    protected string model;
    protected string renk;
    protected int uretimYili;
    protected decimal gunlukUcret;

    private string durum = Musait;

    // Constructor ortak alanları parametre olarak alır.
    // Boş ya da geçersiz değerle nesne oluşturulmasına izin vermez (ArgumentException fırlatır).
    public Arac(string marka, string model, string renk, int uretimYili, decimal gunlukUcret)
    {
        if (string.IsNullOrWhiteSpace(marka))
            throw new ArgumentException("Marka boş bırakılamaz.");
        if (string.IsNullOrWhiteSpace(model))
            throw new ArgumentException("Model boş bırakılamaz.");
        if (string.IsNullOrWhiteSpace(renk))
            throw new ArgumentException("Renk boş bırakılamaz.");
        if (uretimYili < EnEskiUretimYili || uretimYili > EnYeniUretimYili)
            throw new ArgumentException("Üretim yılı " + EnEskiUretimYili + " ile " + EnYeniUretimYili + " arasında olmalıdır.");
        if (gunlukUcret <= 0)
            throw new ArgumentException("Günlük ücret 0'dan büyük olmalıdır.");
        if (gunlukUcret > EnYuksekGunlukUcret)
            throw new ArgumentException("Günlük ücret en fazla " + EnYuksekGunlukUcret.ToString("N0") + " TL olabilir.");

        // this.marka sınıfın alanı, marka ise constructor'ın parametresi
        this.marka = marka.Trim();
        this.model = model.Trim();
        this.renk = renk.Trim();
        this.uretimYili = uretimYili;
        this.gunlukUcret = gunlukUcret;
    }

    // Veritabanındaki kayıt numarası: yeni araçta 0, kaydedilince / veritabanından okununca verilir.
    public int AracId { get; set; }

    // Müsait ya da Kirada. Yeni oluşturulan araç Müsait'tir.
    public string Durum
    {
        get { return durum; }
        set
        {
            if (value != Musait && value != Kirada)
                throw new ArgumentException("Araç durumu \"" + Musait + "\" ya da \"" + Kirada + "\" olmalıdır.");
            durum = value;
        }
    }

    public bool KiradaMi
    {
        get { return durum == Kirada; }
    }

    // ---------------- Form ve DataGrid sütunlarının okuduğu özellikler ----------------
    public string Marka { get { return marka; } }
    public string Model { get { return model; } }
    public string Renk { get { return renk; } }
    public int UretimYili { get { return uretimYili; } }
    public decimal GunlukUcret { get { return gunlukUcret; } }

    // Mesajlarda kullanılır, ör. "Toyota Corolla"
    public string AracAdi
    {
        get { return marka + " " + model; }
    }

    // Araç bilgilerini metin olarak döndürür, ör. "Toyota Corolla (2024, Beyaz), günlük 1.250,00 TL"
    public string AracBilgiGetir()
    {
        return marka + " " + model + " (" + uretimYili + ", " + renk + "), günlük " + gunlukUcret.ToString("N2") + " TL";
    }
}
