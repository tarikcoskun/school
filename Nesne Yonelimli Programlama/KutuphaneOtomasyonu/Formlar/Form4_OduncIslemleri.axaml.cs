using Avalonia.Controls;
using Avalonia.Interactivity;
using KutuphaneOtomasyonu.Modeller;
using KutuphaneOtomasyonu.Veri;

namespace KutuphaneOtomasyonu.Formlar;

public partial class Form4_OduncIslemleri : TemelForm
{
    // XAML yüklenirken tetiklenen olaylarda liste yenilenmesin diye.
    private bool hazir;

    // Seçili radyo butonuna göre liste filtresi (null = tüm kayıtlar).
    private string? seciliDurum = OduncDeposu.DurumOduncte;

    // Sadece XAML önizleyicisi için; uygulama Kutuphane alan constructor'ı kullanır.
    public Form4_OduncIslemleri() : this(null!)
    {
    }

    public Form4_OduncIslemleri(Kutuphane kutuphane) : base(kutuphane, "Ödünç İşlemleri")
    {
        InitializeComponent();
    }

    public override void FormAcildi()
    {
        SecimleriDoldur();
        Listele();
        SonTeslimGoster();
        hazir = true;
    }

    // Üye ve kitap ComboBox'larını doldurur. Kitaplarda sadece rafta kopyası olanlar listelenir.
    private void SecimleriDoldur()
    {
        cmbUye.ItemsSource = Kutuphane.Uyeler.Listele();
        cmbKitap.ItemsSource = Kutuphane.Kitaplar.MevcutOlanlar();
        cmbKitap.SelectedItem = null;
    }

    private void Listele()
    {
        var filtre = new RaporFiltresi(null, null, null, null, seciliDurum, txtArama.Text ?? "");
        List<Odunc> liste = Kutuphane.Oduncler.Listele(filtre);

        dgOduncler.ItemsSource = liste;
        lblSayi.Text = liste.Count + " kayıt";
        btnIade.IsEnabled = false;
    }

    private void SonTeslimGoster()
    {
        DateTime sonTeslim = DateTime.Today.AddDays(SayiAl(nudSure));
        lblSonTeslim.Text = "Son teslim tarihi: " + sonTeslim.ToString("dd.MM.yyyy dddd");
    }

    private async void BtnOduncVer_Click(object? sender, RoutedEventArgs e)
    {
        if (cmbUye.SelectedItem is not Uye uye)
        {
            await Mesaj.Goster(Sahip, "Lütfen bir üye seçin.");
            return;
        }
        if (cmbKitap.SelectedItem is not Kitap kitap)
        {
            await Mesaj.Goster(Sahip, "Lütfen bir kitap seçin.");
            return;
        }

        Odunc? odunc = null;
        bool basarili = await GuvenliCalistir(() =>
        {
            odunc = new Odunc(kitap.Id, uye.Id, SayiAl(nudSure));
            Kutuphane.Oduncler.OduncVer(odunc);
        });

        if (basarili)
        {
            SecimleriDoldur();
            rbOduncte.IsChecked = true;
            Listele();
            await Mesaj.Goster(Sahip,
                "\"" + kitap.Ad + "\" " + uye.AdSoyad + " adlı üyeye verildi.\n"
                + "Son teslim tarihi: " + odunc!.SonTeslimTarihi.ToString("dd.MM.yyyy"));
        }
    }

    private async void BtnIade_Click(object? sender, RoutedEventArgs e)
    {
        if (dgOduncler.SelectedItem is not Odunc odunc) return;

        string mesaj = "\"" + odunc.KitapAdi + "\" (" + odunc.UyeAdSoyad + ") iade alınsın mı?";
        if (odunc.Gecikmis)
            mesaj += "\n\nDikkat: Kitap " + odunc.GecikmeGunu + " gün gecikmeli.";

        if (!await Mesaj.Onayla(Sahip, mesaj, "İade Al")) return;

        if (await GuvenliCalistir(() => Kutuphane.Oduncler.IadeAl(odunc.Id)))
        {
            SecimleriDoldur();
            Listele();
        }
    }

    private void DgOduncler_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        // Sadece henüz iade edilmemiş kayıt seçiliyse iade butonu açılır.
        btnIade.IsEnabled = dgOduncler.SelectedItem is Odunc odunc && !odunc.IadeEdildi;
    }

    private void Filtre_Changed(object? sender, RoutedEventArgs e)
    {
        // Radyo butonlarından biri seçilince (diğeri bırakılırken de olay gelir, onu atlıyoruz).
        // Seçimi olayı gönderen butondan alıyoruz: grup eski seçimi bu olaydan sonra
        // kaldırdığı için o anda iki buton birden işaretli görünebilir.
        if (sender is not RadioButton rb || rb.IsChecked != true) return;

        if (rb == rbOduncte) seciliDurum = OduncDeposu.DurumOduncte;
        else if (rb == rbGecikmis) seciliDurum = OduncDeposu.DurumGecikmis;
        else seciliDurum = null;

        if (hazir) Listele();
    }

    private void TxtArama_TextChanged(object? sender, TextChangedEventArgs e)
    {
        if (hazir) Listele();
    }

    private void NudSure_ValueChanged(object? sender, NumericUpDownValueChangedEventArgs e)
    {
        if (hazir) SonTeslimGoster();
    }
}
