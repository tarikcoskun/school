using Avalonia.Controls;
using Avalonia.Interactivity;
using AkilliEvYonetimi.Veri;

namespace AkilliEvYonetimi.Formlar;

// Uygulamanın tek penceresi. Açılışta SQL Server'a bağlanır (veritabanı yoksa scriptle kurar),
// sonra Kontrol Paneli / Cihazlar / Oda Özeti / Kullanım Logları formlarını sekmelerde gösterir.
public partial class Form1_AnaForm : Window
{
    private readonly AkilliEv ev;

    // Sadece XAML önizleyicisi için; uygulama AkilliEv alan constructor'ı kullanır.
    public Form1_AnaForm() : this(null!)
    {
    }

    public Form1_AnaForm(AkilliEv ev)
    {
        this.ev = ev;
        InitializeComponent();
    }

    private async void Form_Opened(object? sender, EventArgs e)
    {
        lblSunucu.Text = "SQL Server: " + ev.VeriTabani.SunucuBilgisi;
        await Baglan();
    }

    private async Task Baglan()
    {
        lblBaglantiBaslik.Text = "SQL Server'a bağlanılıyor...";
        lblBaglantiHata.Text = "";
        btnTekrarDene.IsVisible = false;

        try
        {
            // Bağlantı birkaç saniye sürebilir; pencere donmasın diye arka planda yapılır.
            bool kuruldu = await Task.Run(() => ev.VeriTabani.GerekirseKur());
            lblDurum.Text = kuruldu
                ? "Veritabanı oluşturuldu ve örnek veriler eklendi."
                : "Veritabanına bağlanıldı.";

            pnlBaglanti.IsVisible = false;
            sekmeler.IsVisible = true;

            tabKontrol.Content = new Form5_KontrolPaneli(ev);
            tabCihazlar.Content = new Form2_Cihazlar(ev);
            tabOzet.Content = new Form3_OdaOzeti(ev);
            tabLoglar.Content = new Form4_KullanimLoglari(ev);
            SeciliFormuYenile();
        }
        catch (Exception ex)
        {
            lblBaglantiBaslik.Text = "SQL Server'a bağlanılamadı";
            lblBaglantiHata.Text = ex.Message
                + "\n\nMac'te Docker'daki SQL Server konteynerinin çalıştığından emin olun "
                + "(README.md'deki \"docker start sqlserver\" komutu).";
            btnTekrarDene.IsVisible = true;
        }
    }

    private void SeciliFormuYenile()
    {
        if (sekmeler.SelectedItem is TabItem { Content: TemelForm form })
        {
            form.FormAcildi();
        }
    }

    private void Sekmeler_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        // Alt kontrollerin (ComboBox, DataGrid) SelectionChanged olayları da buraya kadar yükselir.
        if (e.Source != sekmeler) return;

        // Ayrılınan sekmedeki form kaynaklarını bıraksın (ör. Kontrol Paneli simülasyonu durdurur).
        foreach (object eski in e.RemovedItems)
        {
            if (eski is TabItem { Content: TemelForm form }) form.FormGizlendi();
        }
        SeciliFormuYenile();
    }

    // Pencere kapanırken açık sekmedeki form da kaynaklarını bıraksın (simülasyon tüketimi loga yazılsın).
    private void Form_Closing(object? sender, WindowClosingEventArgs e)
    {
        if (sekmeler.SelectedItem is TabItem { Content: TemelForm form }) form.FormGizlendi();
    }

    private async void BtnTekrarDene_Click(object? sender, RoutedEventArgs e)
    {
        await Baglan();
    }

    // Formlar durum çubuğuna kısa bilgi yazabilsin.
    public void DurumYaz(string metin)
    {
        lblDurum.Text = metin;
    }
}
