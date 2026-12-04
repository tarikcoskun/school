using Avalonia.Controls;
using Avalonia.Interactivity;
using KutuphaneOtomasyonu.Modeller;
using KutuphaneOtomasyonu.Veri;

namespace KutuphaneOtomasyonu.Formlar;

public partial class Form5_Raporlar : TemelForm
{
    private const string Tumu = "Tümü";

    // Filtre kutuları kod ile doldurulurken her değişiklikte rapor yeniden alınmasın diye.
    private bool hazir;

    // Sadece XAML önizleyicisi için; uygulama Kutuphane alan constructor'ı kullanır.
    public Form5_Raporlar() : this(null!)
    {
    }

    public Form5_Raporlar(Kutuphane kutuphane) : base(kutuphane, "Raporlar")
    {
        InitializeComponent();
    }

    public override async void FormAcildi()
    {
        // Üye listesinin başına "Tümü" seçeneği eklenir.
        var uyeler = new List<object> { Tumu };
        uyeler.AddRange(Kutuphane.Uyeler.Listele());
        cmbUye.ItemsSource = uyeler;

        var kategoriler = new List<string> { Tumu };
        kategoriler.AddRange(Kutuphane.Kitaplar.Kategoriler());
        cmbKategori.ItemsSource = kategoriler;

        cmbDurum.ItemsSource = new List<string>
        {
            Tumu,
            OduncDeposu.DurumOduncte,
            OduncDeposu.DurumGecikmis,
            OduncDeposu.DurumIadeEdildi,
            OduncDeposu.DurumGecIade,
        };

        FiltreleriSifirla();
        hazir = true;
        await RaporuYenile();
    }

    private void FiltreleriSifirla()
    {
        dpBaslangic.SelectedDate = null;
        dpBitis.SelectedDate = null;
        cmbUye.SelectedIndex = 0;
        cmbKategori.SelectedIndex = 0;
        cmbDurum.SelectedIndex = 0;
        txtArama.Text = "";
    }

    // Formdaki seçimlerden bir RaporFiltresi nesnesi oluşturur.
    private RaporFiltresi FiltreOlustur()
    {
        int? uyeId = cmbUye.SelectedItem is Uye uye ? uye.Id : null;
        string? kategori = cmbKategori.SelectedItem as string;
        string? durum = cmbDurum.SelectedItem as string;

        return new RaporFiltresi(
            dpBaslangic.SelectedDate,
            dpBitis.SelectedDate,
            uyeId,
            kategori == Tumu ? null : kategori,
            durum == Tumu ? null : durum,
            txtArama.Text ?? "");
    }

    private async Task RaporuYenile()
    {
        if (!hazir) return;

        await GuvenliCalistir(() =>
        {
            RaporFiltresi filtre = FiltreOlustur();
            int adet = SayiAl(nudAdet);

            List<Odunc> hareketler = Kutuphane.Oduncler.Listele(filtre);
            List<KitapIstatistik> enCokKitap = Kutuphane.Oduncler.EnCokOduncAlinanKitaplar(filtre, adet);

            dgHareketler.ItemsSource = hareketler;
            dgEnCokKitap.ItemsSource = enCokKitap;
            dgEnAktifUye.ItemsSource = Kutuphane.Oduncler.EnAktifUyeler(filtre, adet);
            dgKategori.ItemsSource = Kutuphane.Oduncler.KategoriDagilimi(filtre);

            lblOzet.Text = hareketler.Count + " ödünç işlemi: "
                           + hareketler.Count(o => !o.IadeEdildi) + " hâlâ ödünçte ("
                           + hareketler.Count(o => !o.IadeEdildi && o.Gecikmis) + " gecikmiş), "
                           + hareketler.Count(o => o.IadeEdildi) + " iade edildi.";

            if (enCokKitap.Count > 0)
            {
                KitapIstatistik birinci = enCokKitap[0];
                lblEnCokKitap.Text = "En çok ödünç alınan kitap: " + birinci.KitapAdi
                                     + " (" + birinci.Yazar + "), " + birinci.OduncSayisi + " kez.";
            }
            else
            {
                lblEnCokKitap.Text = "Seçili filtrede kayıt yok.";
            }
        });
    }

    // Hızlı tarih butonları için: tarihleri ayarlayıp raporu bir kez yeniler.
    private async void TarihAraligiAyarla(DateTime? baslangic, DateTime? bitis)
    {
        hazir = false;
        dpBaslangic.SelectedDate = baslangic;
        dpBitis.SelectedDate = bitis;
        hazir = true;
        await RaporuYenile();
    }

    private void BtnSon30_Click(object? sender, RoutedEventArgs e)
    {
        TarihAraligiAyarla(DateTime.Today.AddDays(-30), DateTime.Today);
    }

    private void BtnSon3Ay_Click(object? sender, RoutedEventArgs e)
    {
        TarihAraligiAyarla(DateTime.Today.AddMonths(-3), DateTime.Today);
    }

    private void BtnBuYil_Click(object? sender, RoutedEventArgs e)
    {
        TarihAraligiAyarla(new DateTime(DateTime.Today.Year, 1, 1), DateTime.Today);
    }

    private void BtnTumZamanlar_Click(object? sender, RoutedEventArgs e)
    {
        TarihAraligiAyarla(null, null);
    }

    private async void BtnTemizle_Click(object? sender, RoutedEventArgs e)
    {
        hazir = false;
        FiltreleriSifirla();
        hazir = true;
        await RaporuYenile();
    }

    private async void Tarih_Changed(object? sender, SelectionChangedEventArgs e)
    {
        await RaporuYenile();
    }

    private async void Secim_Changed(object? sender, SelectionChangedEventArgs e)
    {
        await RaporuYenile();
    }

    private async void TxtArama_TextChanged(object? sender, TextChangedEventArgs e)
    {
        await RaporuYenile();
    }

    private async void NudAdet_ValueChanged(object? sender, NumericUpDownValueChangedEventArgs e)
    {
        await RaporuYenile();
    }
}
