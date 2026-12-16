using Avalonia.Controls;
using AkilliEvYonetimi.Modeller;
using AkilliEvYonetimi.Veri;

namespace AkilliEvYonetimi.Formlar;

// Cihazların aç / kapat / ayar geçmişi; oda ve cihaza göre süzülebilir.
public partial class Form4_KullanimLoglari : TemelForm
{
    private const string TumOdalar = "Tüm odalar";
    private const string TumCihazlar = "Tüm cihazlar";

    // Filtre ComboBox'ları doldurulurken olaylar tekrar tekrar listelemesin.
    private bool dolduruluyor;

    // Sadece XAML önizleyicisi için.
    public Form4_KullanimLoglari() : this(null!)
    {
    }

    public Form4_KullanimLoglari(AkilliEv ev) : base(ev)
    {
        InitializeComponent();
    }

    public override void FormAcildi()
    {
        dolduruluyor = true;
        int? odaId = (cmbOda.SelectedItem as Oda)?.Id;
        var odalar = new List<object> { TumOdalar };
        List<Oda> odaListesi = Ev.Odalar.Listele();
        odalar.AddRange(odaListesi);
        cmbOda.ItemsSource = odalar;
        cmbOda.SelectedItem = (object?)odaListesi.FirstOrDefault(o => o.Id == odaId) ?? TumOdalar;
        CihazlariDoldur();
        dolduruluyor = false;

        Listele();
    }

    // Cihaz filtresinde sadece seçili odanın cihazları görünür.
    private void CihazlariDoldur()
    {
        int? cihazId = (cmbCihaz.SelectedItem as Cihaz)?.Id;
        List<Cihaz> cihazListesi = Ev.Cihazlar.Listele((cmbOda.SelectedItem as Oda)?.Id);
        var cihazlar = new List<object> { TumCihazlar };
        cihazlar.AddRange(cihazListesi);
        cmbCihaz.ItemsSource = cihazlar;
        cmbCihaz.SelectedItem = (object?)cihazListesi.FirstOrDefault(c => c.Id == cihazId) ?? TumCihazlar;
    }

    private void Listele()
    {
        List<KullanimLogu> loglar = Ev.Loglar.Listele((cmbOda.SelectedItem as Oda)?.Id,
                                                      (cmbCihaz.SelectedItem as Cihaz)?.Id);
        dgLoglar.ItemsSource = loglar;

        Enerji toplam = Enerji.Sifir;
        foreach (KullanimLogu l in loglar)
        {
            toplam += l.Tuketim;   // += de yeniden tanımlanan + operatörünü kullanır
        }
        lblOzet.Text = loglar.Count + " kayıt, toplam tüketim " + toplam;
    }

    private void CmbOda_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (dolduruluyor || cmbOda.SelectedItem == null) return;
        dolduruluyor = true;
        CihazlariDoldur();
        dolduruluyor = false;
        Listele();
    }

    private void CmbCihaz_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (dolduruluyor || cmbCihaz.SelectedItem == null) return;
        Listele();
    }
}
