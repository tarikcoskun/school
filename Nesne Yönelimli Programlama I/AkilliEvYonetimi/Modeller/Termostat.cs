namespace AkilliEvYonetimi.Modeller;

// Ayar: hedef sıcaklık (16 - 30 °C).
// Simülasyon: ev ısıtılmazken ortam 18 °C kabul edilir. Hedef ortamdan ne kadar yüksekse
// kombi/klima o kadar çok çalışır: 8 °C fark (26 °C) ve üstünde tam güç, en az %10 güç.
public class Termostat : Cihaz
{
    public const double OrtamSicakligi = 18;

    // Açıldıktan sonra oda hedefe bu kadar sürede ısınır; bu sürede tam güç çekilir.
    public const int IsinmaSuresiSaat = 1;

    public Termostat(string ad, Oda oda) : base(ad, oda)
    {
    }

    public Termostat(string ad, Oda oda, double guc, bool durum) : base(ad, oda, guc, durum)
    {
    }

    public int HedefSicaklik
    {
        get { return Ayar; }
        set { Ayar = value; }
    }

    // Hedef ortamdan yüksekse ısıtma gerekir; değilse termostat sadece bekler.
    public bool IsitmaGerekli
    {
        get { return HedefSicaklik > OrtamSicakligi; }
    }

    // Hedefe ulaştıktan sonra sıcaklığı korumak için gücün ne kadarı kullanılır (0,1 - 1).
    public double KorumaOrani
    {
        get { return Math.Clamp((HedefSicaklik - OrtamSicakligi) / 8.0, 0.1, 1.0); }
    }

    // Kontrol panelinde hedefin altında görünen kısa açıklama.
    public string IsitmaDurumu
    {
        get
        {
            string ortam = "Ortam " + OrtamSicakligi + " °C · ";
            if (!Durum) return ortam + "ısıtmıyor";
            if (!IsitmaGerekli) return ortam + "hedef altta, bekliyor";
            return ortam + "ısıtıyor (güç %" + (KorumaOrani * 100).ToString("0") + ")";
        }
    }

    // Hedef sıcaklığı 1 °C artırır / azaltır; 16 - 30 °C dışına çıkmaz. Değer değiştiyse true.
    public bool SicaklikArttir()
    {
        return HedefDegistir(+1);
    }

    public bool SicaklikAzalt()
    {
        return HedefDegistir(-1);
    }

    private bool HedefDegistir(int fark)
    {
        int yeni = Math.Clamp(HedefSicaklik + fark, AyarMin, AyarMax);
        if (yeni == HedefSicaklik) return false;
        HedefSicaklik = yeni;
        return true;
    }

    public override string Tur => "Termostat";
    public override string TurAdi => "Termostat";
    public override int AyarMin => 16;
    public override int AyarMax => 30;
    public override int VarsayilanAyar => 21;
    public override double VarsayilanGuc => 1000;
    public override string AyarEtiketi => "Hedef sıcaklık (°C)";

    public override string AyarMetni()
    {
        return HedefSicaklik + " °C";
    }

    public override double AnlikGuc()
    {
        if (!Durum) return 0;
        return Guc * KorumaOrani;
    }

    public override string AyarEtiketiKisa()
    {
        return "Hedef sıcaklık";
    }

    public override string Ac()
    {
        base.Ac();
        return "Hedef " + AyarMetni() + " (ortam " + OrtamSicakligi + " °C)";
    }

    public override string Kapat()
    {
        base.Kapat();
        return "Isıtma durdu, oda " + OrtamSicakligi + " °C'ye soğuyacak (hedef " + AyarMetni() + " kayıtlı)";
    }

    // İlk saat oda hedefe ısınırken tam güç, sonra hedef sıcaklığa göre koruma gücü.
    // Hedef ortamın altındaysa ısınma yoktur, baştan koruma gücüyle çalışır.
    public override Enerji EnerjiTuketimiHesapla(int saat)
    {
        SaatKontrol(saat);

        int isinma = IsitmaGerekli ? Math.Min(saat, IsinmaSuresiSaat) : 0;
        int koruma = saat - isinma;

        Enerji isinmaEnerjisi = Enerji.Hesapla(Guc, TimeSpan.FromHours(isinma));
        Enerji korumaEnerjisi = Enerji.Hesapla(Guc * KorumaOrani, TimeSpan.FromHours(koruma));
        return isinmaEnerjisi + korumaEnerjisi;   // Enerji'nin + operatörü
    }
}
