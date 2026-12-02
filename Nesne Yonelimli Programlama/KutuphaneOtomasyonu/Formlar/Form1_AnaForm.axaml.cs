using System.Globalization;
using Avalonia.Controls;
using Avalonia.Interactivity;
using KutuphaneOtomasyonu.Modeller;
using KutuphaneOtomasyonu.Veri;

namespace KutuphaneOtomasyonu.Formlar;

// Uygulamanın tek penceresi. Diğer formlar ayrı pencere olarak açılmaz;
// bu pencerenin ortasındaki "sayfaAlani"nda gösterilir, üstteki Geri butonuyla ana sayfaya dönülür.
public partial class Form1_AnaForm : Window
{
    private const string UygulamaAdi = "Kütüphane Otomasyon Sistemi";

    private readonly Kutuphane kutuphane;

    // Sadece XAML önizleyicisi için; uygulama Kutuphane alan constructor'ı kullanır.
    public Form1_AnaForm() : this(null!)
    {
    }

    public Form1_AnaForm(Kutuphane kutuphane)
    {
        this.kutuphane = kutuphane;
        InitializeComponent();
    }

    private void Form_Opened(object? sender, EventArgs e)
    {
        lblTarih.Text = DateTime.Today.ToString("d MMMM yyyy, dddd", new CultureInfo("tr-TR"));
        ToolTip.SetTip(lblOzet, "Veritabanı: " + kutuphane.Veritabani.DosyaYolu);
        OzetiGuncelle();
    }

    private void OzetiGuncelle()
    {
        KutuphaneOzeti ozet = kutuphane.Ozet();
        lblOzet.Text = ozet.KitapCesidi + " kitap (" + ozet.ToplamKopya + " kopya)     "
                       + ozet.UyeSayisi + " üye     "
                       + ozet.OduncteKitap + " kitap ödünçte     "
                       + ozet.GecikmisKitap + " gecikmiş";

        // Alt listeler: gecikmiş kitaplar (en çok geciken üstte) ve son 10 ödünç işlemi.
        List<Odunc> gecikmisler = kutuphane.Oduncler
            .Listele(new RaporFiltresi(null, null, null, null, OduncDeposu.DurumGecikmis, ""))
            .OrderByDescending(o => o.GecikmeGunu)
            .ToList();
        dgGecikmis.ItemsSource = gecikmisler;
        lblGecikmisYok.IsVisible = gecikmisler.Count == 0;

        dgSonIslemler.ItemsSource = kutuphane.Oduncler.Listele(new RaporFiltresi()).Take(10).ToList();
    }

    // Ana sayfayı gizleyip verilen formu pencerenin içinde gösterir.
    private void FormGoster(TemelForm form)
    {
        sayfaAlani.Content = form;
        lblSayfaBasligi.Text = form.Baslik;
        Title = UygulamaAdi + " - " + form.Baslik;

        anaSayfa.IsVisible = false;
        anaCubuk.IsVisible = false;
        ustCubuk.IsVisible = true;
        sayfaAlani.IsVisible = true;

        form.FormAcildi();
    }

    private void AnaSayfayaDon()
    {
        sayfaAlani.Content = null;
        Title = UygulamaAdi;

        sayfaAlani.IsVisible = false;
        ustCubuk.IsVisible = false;
        anaCubuk.IsVisible = true;
        anaSayfa.IsVisible = true;

        // Formda yapılan değişiklikler (yeni kitap, iade...) ana sayfaya yansısın.
        OzetiGuncelle();
    }

    private void BtnGeri_Click(object? sender, RoutedEventArgs e)
    {
        AnaSayfayaDon();
    }

    private void BtnKitap_Click(object? sender, RoutedEventArgs e)
    {
        FormGoster(new Form2_KitapIslemleri(kutuphane));
    }

    private void BtnUye_Click(object? sender, RoutedEventArgs e)
    {
        FormGoster(new Form3_UyeIslemleri(kutuphane));
    }

    private void BtnOdunc_Click(object? sender, RoutedEventArgs e)
    {
        FormGoster(new Form4_OduncIslemleri(kutuphane));
    }

    private void BtnRapor_Click(object? sender, RoutedEventArgs e)
    {
        FormGoster(new Form5_Raporlar(kutuphane));
    }
}
