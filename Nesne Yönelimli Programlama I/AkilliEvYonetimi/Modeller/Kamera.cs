namespace AkilliEvYonetimi.Modeller;

// Ayar: 0 = canlı izleme, 1 = kayıt. Kayıt yaparken tam güç, sadece izlerken yarı güç çeker.
public class Kamera : Cihaz
{
    public const int CanliIzleme = 0;
    public const int Kayit = 1;

    public Kamera(string ad, Oda oda) : base(ad, oda)
    {
    }

    public Kamera(string ad, Oda oda, double guc, bool durum) : base(ad, oda, guc, durum)
    {
    }

    public bool KayitYapiyor
    {
        get { return Ayar == Kayit; }
        set { Ayar = value ? Kayit : CanliIzleme; }
    }

    // Kontrol panelindeki düğmenin yazısı: diğer moda geçirir.
    public string ModDugmesiMetni
    {
        get { return KayitYapiyor ? "Canlı izlemeye geç" : "Kayda başla"; }
    }

    // Kayıt ↔ canlı izleme arasında geçiş yapar.
    public void ModDegistir()
    {
        KayitYapiyor = !KayitYapiyor;
    }

    // Moda göre çekilen güç (watt).
    private double ModGucu()
    {
        return KayitYapiyor ? Guc : Guc * 0.5;
    }

    public override string Tur => "Kamera";
    public override string TurAdi => "Kamera";
    public override int AyarMin => CanliIzleme;
    public override int AyarMax => Kayit;
    public override int VarsayilanAyar => Kayit;
    public override double VarsayilanGuc => 6;
    public override string AyarEtiketi => "Kayıt modu (0: canlı izleme, 1: kayıt)";

    public override string AyarMetni()
    {
        return KayitYapiyor ? "Kayıtta" : "Canlı izleme";
    }

    public override double AnlikGuc()
    {
        if (!Durum) return 0;
        return ModGucu();
    }

    public override string AyarEtiketiKisa()
    {
        return "Kayıt modu";
    }

    public override string Ac()
    {
        base.Ac();
        return KayitYapiyor ? "Kayıt modunda açıldı" : "Canlı izleme modunda açıldı";
    }

    public override string Kapat()
    {
        base.Kapat();
        return KayitYapiyor ? "Kayıt durduruldu ve kaydedildi" : "Canlı izleme kapatıldı";
    }

    // Kayıtta tam güç, canlı izlemede yarı güç × saat.
    public override Enerji EnerjiTuketimiHesapla(int saat)
    {
        SaatKontrol(saat);
        return Enerji.Hesapla(ModGucu(), TimeSpan.FromHours(saat));
    }
}
