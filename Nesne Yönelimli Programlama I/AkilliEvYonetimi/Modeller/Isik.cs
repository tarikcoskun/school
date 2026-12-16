namespace AkilliEvYonetimi.Modeller;

// Ayar: parlaklık (%1 - %100). Parlaklık düştükçe çekilen güç de orantılı düşer.
public class Isik : Cihaz
{
    // Kontrol panelindeki − / + düğmeleri parlaklığı bu kadar değiştirir.
    public const int ParlaklikAdimi = 10;

    public Isik(string ad, Oda oda) : base(ad, oda)
    {
    }

    public Isik(string ad, Oda oda, double guc, bool durum) : base(ad, oda, guc, durum)
    {
    }

    // Ayar özelliğine anlamlı bir isimle erişim.
    public int Parlaklik
    {
        get { return Ayar; }
        set { Ayar = value; }
    }

    // %30 ve altı: gece lambası gibi loş ışık.
    public bool LosMu
    {
        get { return Parlaklik <= 30; }
    }

    // Parlaklığı fark kadar artırır / azaltır; %1 - %100 dışına çıkmaz. Değer değiştiyse true.
    public bool ParlaklikDegistir(int fark)
    {
        int yeni = Math.Clamp(Parlaklik + fark, AyarMin, AyarMax);
        if (yeni == Parlaklik) return false;
        Parlaklik = yeni;
        return true;
    }

    // Parlaklık oranında çekilen güç (watt).
    private double ParlaklikliGuc()
    {
        return Guc * Parlaklik / 100.0;
    }

    public override string Tur => "Isik";
    public override string TurAdi => "Işık";
    public override int AyarMin => 1;
    public override int AyarMax => 100;
    public override int VarsayilanAyar => 100;
    public override double VarsayilanGuc => 10;
    public override string AyarEtiketi => "Parlaklık (%)";

    public override string AyarMetni()
    {
        return "%" + Parlaklik;
    }

    public override double AnlikGuc()
    {
        if (!Durum) return 0;
        return ParlaklikliGuc();
    }

    public override string AyarEtiketiKisa()
    {
        return "Parlaklık";
    }

    public override string Ac()
    {
        base.Ac();
        return "Parlaklık " + AyarMetni() + (LosMu ? " (loş)" : "");
    }

    // Parlaklık ayarı silinmez; ışık yeniden açılınca aynı parlaklıkla yanar.
    public override string Kapat()
    {
        base.Kapat();
        return "Işık söndü, parlaklık " + AyarMetni() + " olarak kaldı";
    }

    // Tam güç değil, parlaklık oranında güç × saat.
    public override Enerji EnerjiTuketimiHesapla(int saat)
    {
        SaatKontrol(saat);
        return Enerji.Hesapla(ParlaklikliGuc(), TimeSpan.FromHours(saat));
    }
}
