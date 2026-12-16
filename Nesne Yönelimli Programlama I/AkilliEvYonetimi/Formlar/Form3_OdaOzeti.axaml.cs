using Avalonia.Interactivity;
using AkilliEvYonetimi.Modeller;
using AkilliEvYonetimi.Veri;

namespace AkilliEvYonetimi.Formlar;

// Oda başına cihaz sayısı (türlere göre), anlık güç ve toplam tüketim özeti.
public partial class Form3_OdaOzeti : TemelForm
{
    // Sadece XAML önizleyicisi için.
    public Form3_OdaOzeti() : this(null!)
    {
    }

    public Form3_OdaOzeti(AkilliEv ev) : base(ev)
    {
        InitializeComponent();
    }

    public override async void FormAcildi()
    {
        List<OdaOzeti>? ozetler = null;
        if (!await GuvenliCalistir(() => ozetler = Ev.Odalar.Ozet(Ev.Cihazlar))) return;

        dgOzet.ItemsSource = ozetler;

        int cihaz = 0, acik = 0;
        double anlikGuc = 0;
        Enerji toplam = Enerji.Sifir;
        foreach (OdaOzeti o in ozetler!)
        {
            cihaz += o.CihazSayisi;
            acik += o.AcikCihazSayisi;
            anlikGuc += o.AnlikGuc;
            toplam = toplam + o.ToplamTuketim;   // Enerji sınıfının + operatörü
        }

        lblToplam.Text = "Evde " + ozetler.Count + " oda, " + cihaz + " cihaz (" + acik + " açık). "
                         + "Anlık toplam güç " + anlikGuc.ToString("0.#") + " W, toplam tüketim " + toplam + ".";
        NesneSayisiniYaz();
    }

    // Her listelemede yeni Cihaz nesneleri üretilir; eskiler çöp toplayıcı çalışınca
    // yıkıcı (~Cihaz) ile sayaçtan düşer.
    private void NesneSayisiniYaz()
    {
        lblNesne.Text = "Bellekteki Cihaz nesnesi: " + Cihaz.AktifNesneSayisi;
    }

    private void BtnGc_Click(object? sender, RoutedEventArgs e)
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();   // yıkıcıların bitmesini bekle
        NesneSayisiniYaz();
    }
}
