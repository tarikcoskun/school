namespace AkilliEvYonetimi.Modeller;

// Oda özeti ekranındaki bir satır.
public class OdaOzeti
{
    public string OdaAdi { get; }
    public int CihazSayisi { get; }
    public int IsikSayisi { get; }
    public int TermostatSayisi { get; }
    public int KameraSayisi { get; }
    public int AcikCihazSayisi { get; }
    public double AnlikGuc { get; }
    public Enerji ToplamTuketim { get; }

    // En çok tüketen oda (ekranda vurgulanır).
    public bool EnCokTuketen { get; set; }

    public OdaOzeti(Oda oda, Enerji toplamTuketim)
    {
        OdaAdi = oda.Ad;
        CihazSayisi = oda.CihazSayisi();
        IsikSayisi = oda.TurSayisi("Isik");
        TermostatSayisi = oda.TurSayisi("Termostat");
        KameraSayisi = oda.TurSayisi("Kamera");
        AcikCihazSayisi = oda.AcikCihazSayisi();
        AnlikGuc = oda.ToplamAnlikGuc();
        ToplamTuketim = toplamTuketim;
    }

    public string AnlikGucMetni
    {
        get { return AnlikGuc.ToString("0.#") + " W"; }
    }

    public string TuketimMetni
    {
        get { return ToplamTuketim.ToString(); }
    }
}
