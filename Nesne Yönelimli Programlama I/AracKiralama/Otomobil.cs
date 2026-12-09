namespace AracKiralama;

// Otomobil, Arac sınıfından kalıtım alır.
// marka, model, renk, uretimYili, gunlukUcret ve AracBilgiGetir() burada tekrar tanımlanmaz, Arac'tan gelir.
// Bu sınıf yalnızca otomobile özgü bilgileri ve kiralama ücreti hesabını ekler.
public class Otomobil : Arac
{
    // ComboBox'lar bu listelerle doldurulur (veritabanındaki CHECK kısıtları da aynı değerleri kabul eder)
    public static readonly string[] YakitTurleri = { "Benzin", "Dizel", "Hibrit", "Elektrik" };
    public static readonly string[] VitesTurleri = { "Manuel", "Otomatik" };

    public const int EnAzKapi = 2;
    public const int EnCokKapi = 5;
    public const int EnUzunKiralamaGunu = 365;

    // İndirimler
    public const decimal ElektrikliIndirimOrani = 0.05m;     // yakıt türü Elektrik olan otomobillere %5
    public const int UzunKiralamaGunu = 7;                   // 7 gün ve üzeri kiralamalarda
    public const decimal UzunKiralamaIndirimOrani = 0.10m;   // toplam ücrete %10

    // ---------------- Otomobile özgü alanlar ----------------
    private int kapiSayisi;
    private string yakitTuru;
    private string vitesTuru;

    // Kendi alanlarıyla birlikte ortak alanları da alır.
    // Ortak alanlar base(...) ile Arac'ın constructor'ına gönderilir: önce o çalışır,
    // ortak alanları kontrol edip atar; sonra buradaki gövde otomobile özgü alanları atar.
    public Otomobil(string marka, string model, string renk, int uretimYili, decimal gunlukUcret,
                    int kapiSayisi, string yakitTuru, string vitesTuru)
        : base(marka, model, renk, uretimYili, gunlukUcret)
    {
        if (kapiSayisi < EnAzKapi || kapiSayisi > EnCokKapi)
            throw new ArgumentException("Kapı sayısı " + EnAzKapi + " ile " + EnCokKapi + " arasında olmalıdır.");
        if (!YakitTurleri.Contains(yakitTuru))
            throw new ArgumentException("Yakıt türü seçilmelidir (" + string.Join(", ", YakitTurleri) + ").");
        if (!VitesTurleri.Contains(vitesTuru))
            throw new ArgumentException("Vites türü seçilmelidir (" + string.Join(", ", VitesTurleri) + ").");

        this.kapiSayisi = kapiSayisi;
        this.yakitTuru = yakitTuru;
        this.vitesTuru = vitesTuru;
    }

    public int KapiSayisi { get { return kapiSayisi; } }
    public string YakitTuru { get { return yakitTuru; } }
    public string VitesTuru { get { return vitesTuru; } }

    // Kiralama gün sayısına göre toplam tutarı döndürür:
    //     toplam = günlük ücret × gün      (gunlukUcret, Arac'tan miras alınan alan)
    // Elektrikli otomobile %5, 7 gün ve üzeri kiralamaya %10 indirim uygulanır; ikisi birden olabilir.
    public decimal KiralamaUcretiHesapla(int gun)
    {
        if (gun < 1)
            throw new ArgumentException("Gün sayısı en az 1 olmalıdır.");
        if (gun > EnUzunKiralamaGunu)
            throw new ArgumentException("Bir kiralama en fazla " + EnUzunKiralamaGunu + " gün olabilir.");

        decimal toplam = gunlukUcret * gun;

        if (ElektrikIndirimiVarMi())
            toplam -= toplam * ElektrikliIndirimOrani;
        if (UzunKiralamaIndirimiVarMi(gun))
            toplam -= toplam * UzunKiralamaIndirimOrani;

        return Math.Round(toplam, 2, MidpointRounding.AwayFromZero);
    }

    // Hesabın nasıl yapıldığını ekranda göstermek için, ör.
    //     "1.250,00 TL × 3 gün"
    //     "2.400,00 TL × 7 gün = 16.800,00 TL; elektrikli %5 ve 7+ gün %10 indirim"
    public string UcretAciklamasi(int gun)
    {
        string aciklama = gunlukUcret.ToString("N2") + " TL × " + gun + " gün";

        List<string> indirimler = new List<string>();
        if (ElektrikIndirimiVarMi())
            indirimler.Add("elektrikli %" + (ElektrikliIndirimOrani * 100).ToString("0"));
        if (UzunKiralamaIndirimiVarMi(gun))
            indirimler.Add(UzunKiralamaGunu + "+ gün %" + (UzunKiralamaIndirimOrani * 100).ToString("0"));

        if (indirimler.Count > 0)
            aciklama += " = " + (gunlukUcret * gun).ToString("N2") + " TL; " + string.Join(" ve ", indirimler) + " indirim";

        return aciklama;
    }

    // Arac'tan gelen AracBilgiGetir() tekrar yazılmadan kullanılır, otomobile özgü bilgiler eklenir.
    public string OtomobilBilgiGetir()
    {
        return AracBilgiGetir() + "\n" + kapiSayisi + " kapı, " + yakitTuru + ", " + vitesTuru;
    }

    private bool ElektrikIndirimiVarMi()
    {
        return yakitTuru == "Elektrik";
    }

    private static bool UzunKiralamaIndirimiVarMi(int gun)
    {
        return gun >= UzunKiralamaGunu;
    }
}
