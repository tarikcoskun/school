using System.Diagnostics;

namespace AkilliEvYonetimi.Modeller;

// Tüm akıllı ev cihazlarının ortak atası.
// abstract: "Cihaz" tek başına bir şey değildir; nesneler Isik, Termostat veya Kamera olarak üretilir.
// Her alt sınıf kendi güç hesabını (AnlikGuc) ve ayarını (parlaklık, sıcaklık, kayıt) tanımlar.
public abstract class Cihaz
{
    // Bellekte şu an kaç Cihaz nesnesi var? Kurucu artırır, yıkıcı azaltır.
    private static int aktifNesneSayisi;

    public static int AktifNesneSayisi
    {
        get { return aktifNesneSayisi; }
    }

    private string ad = "";
    private double guc;
    private int ayar;

    public int Id { get; set; }

    public string Ad
    {
        get { return ad; }
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Cihaz adı boş olamaz.");
            ad = value.Trim();
        }
    }

    public Oda Oda { get; set; }

    // Cihazın etiketindeki nominal güç (watt).
    public double Guc
    {
        get { return guc; }
        set
        {
            if (value < 0)
                throw new ArgumentException("Güç negatif olamaz.");
            guc = value;
        }
    }

    // true: açık, false: kapalı
    public bool Durum { get; set; }

    // Türe göre anlamı değişen tek ayar (ışıkta parlaklık, termostatta sıcaklık...).
    // Geçerli aralığı alt sınıf AyarMin / AyarMax ile söyler.
    public int Ayar
    {
        get { return ayar; }
        set
        {
            if (value < AyarMin || value > AyarMax)
                throw new ArgumentException(AyarEtiketi + " " + AyarMin + " ile " + AyarMax + " arasında olmalı.");
            ayar = value;
        }
    }

    // ---- Alt sınıfların doldurması gereken üyeler (çok şekillilik) ----

    // Veritabanındaki Tur sütununa yazılan değer: "Isik", "Termostat", "Kamera".
    public abstract string Tur { get; }

    // Ekranda görünen tür adı: "Işık", "Termostat", "Kamera".
    public abstract string TurAdi { get; }

    public abstract int AyarMin { get; }
    public abstract int AyarMax { get; }
    public abstract int VarsayilanAyar { get; }
    public abstract double VarsayilanGuc { get; }

    // Formda ayar kutusunun üstündeki etiket, ör. "Parlaklık (%)".
    public abstract string AyarEtiketi { get; }

    // Ayarın okunabilir hâli, ör. "%80", "22 °C", "Kayıtta".
    public abstract string AyarMetni();

    // Cihazın şu an çektiği güç (watt). Kapalıysa 0.
    public abstract double AnlikGuc();

    // ---- Kurucular ----

    // Sadece ad ve oda verilirse cihaz kapalı ve türünün varsayılan gücüyle oluşturulur.
    protected Cihaz(string ad, Oda oda) : this(ad, oda, 0, false)
    {
        // Zincirdeki kurucu bittikten sonra burası çalışır; artık alt sınıfın değerleri kullanılabilir.
        Guc = VarsayilanGuc;
    }

    protected Cihaz(string ad, Oda oda, double guc, bool durum)
    {
        Ad = ad;
        Oda = oda ?? throw new ArgumentException("Cihazın bir odası olmalı.");
        Guc = guc;
        Durum = durum;
        Ayar = VarsayilanAyar;

        Interlocked.Increment(ref aktifNesneSayisi);
    }

    // ---- Yıkıcı ----

    // C#'ta yıkıcıyı biz çağırmayız: nesneye hiçbir değişken bağlı kalmayınca
    // çöp toplayıcı (GC) belleği temizlerken çalıştırır. Ne zaman çalışacağı belli değildir.
    ~Cihaz()
    {
        Interlocked.Decrement(ref aktifNesneSayisi);
        Debug.WriteLine("Cihaz nesnesi bellekten silindi: " + ad);
    }

    // ---- Ortak davranışlar (alt sınıflar override eder) ----

    // Açar ve loga yazılacak açıklamayı döndürür.
    // Alt sınıflar kendi ayarına göre açıklamayı değiştirir (parlaklık, hedef sıcaklık, kayıt modu).
    public virtual string Ac()
    {
        Durum = true;
        return "Açıldı (" + AyarMetni() + ")";
    }

    // Kapatır ve loga yazılacak açıklamayı döndürür.
    // Formdaki "Tüm cihazları kapat" düğmesi bunu List<Cihaz> üzerinde, türü sormadan çağırır;
    // her nesne kendi sınıfındaki Kapat'ı çalıştırır.
    public virtual string Kapat()
    {
        Durum = false;
        return "Kapatıldı";
    }

    // Cihaz şimdiki ayarıyla "saat" saat çalışırsa ne kadar enerji harcar? (Açık/kapalı durumuna bakmaz;
    // planlama içindir.) Taban sınıf etiketteki tam gücü kullanır; alt sınıflar kendi ayarına göre hesaplar.
    public virtual Enerji EnerjiTuketimiHesapla(int saat)
    {
        SaatKontrol(saat);
        return Enerji.Hesapla(Guc, TimeSpan.FromHours(saat));
    }

    // EnerjiTuketimiHesapla'yı override eden alt sınıflar da aynı kontrolü kullanır.
    protected static void SaatKontrol(int saat)
    {
        if (saat < 0)
            throw new ArgumentException("Saat negatif olamaz.");
    }

    // Cihaz bu süre boyunca şimdiki hâliyle açık kaldıysa harcadığı enerji (kapanış logu için).
    // Kapat()'tan ÖNCE çağrılmalı: kapalı cihazın AnlikGuc'ü 0'dır.
    public Enerji AcikKalmaTuketimi(TimeSpan sure)
    {
        return Enerji.Hesapla(AnlikGuc(), sure);
    }

    // Loglarda kullanılan kısa ayar adı, ör. "Parlaklık", "Hedef sıcaklık".
    public virtual string AyarEtiketiKisa()
    {
        return "Ayar";
    }

    // ---- DataGrid'de gösterilen salt-okunur özellikler ----

    public string OdaAdi
    {
        get { return Oda.Ad; }
    }

    public string DurumMetni
    {
        get { return Durum ? "Açık" : "Kapalı"; }
    }

    public string AyarGosterim
    {
        get { return AyarMetni(); }
    }

    public string AnlikGucMetni
    {
        get { return AnlikGuc().ToString("0.#") + " W"; }
    }

    // ---- Kontrol panelindeki kartlarda gösterilenler ----

    public string AcKapatMetni
    {
        get { return Durum ? "Kapat" : "Aç"; }
    }

    // Çok şekillilik: EnerjiTuketimiHesapla her türde kendi sınıfındaki hesapla çalışır.
    public string TuketimTahmini
    {
        get { return "1 saatte " + EnerjiTuketimiHesapla(1) + ", 24 saatte " + EnerjiTuketimiHesapla(24); }
    }

    public override string ToString()
    {
        return Ad + " (" + TurAdi + ", " + Oda.Ad + ")";
    }

    // Tur değerine göre doğru alt sınıftan nesne üretir (varsayılan güç, kapalı).
    public static Cihaz Olustur(string tur, string ad, Oda oda)
    {
        switch (tur)
        {
            case "Isik": return new Isik(ad, oda);
            case "Termostat": return new Termostat(ad, oda);
            case "Kamera": return new Kamera(ad, oda);
            default: throw new ArgumentException("Bilinmeyen cihaz türü: " + tur);
        }
    }

    // Veritabanındaki Tur değerine göre doğru alt sınıftan nesne üretir.
    public static Cihaz Olustur(string tur, string ad, Oda oda, double guc, bool durum)
    {
        switch (tur)
        {
            case "Isik": return new Isik(ad, oda, guc, durum);
            case "Termostat": return new Termostat(ad, oda, guc, durum);
            case "Kamera": return new Kamera(ad, oda, guc, durum);
            default: throw new ArgumentException("Bilinmeyen cihaz türü: " + tur);
        }
    }

    public static readonly string[] Turler = { "Isik", "Termostat", "Kamera" };

    public static string TurAdiBul(string tur)
    {
        return tur == "Isik" ? "Işık" : tur;
    }
}
