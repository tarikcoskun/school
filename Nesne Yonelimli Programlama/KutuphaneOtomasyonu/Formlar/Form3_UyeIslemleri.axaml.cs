using Avalonia.Controls;
using Avalonia.Interactivity;
using KutuphaneOtomasyonu.Modeller;
using KutuphaneOtomasyonu.Veri;

namespace KutuphaneOtomasyonu.Formlar;

public partial class Form3_UyeIslemleri : TemelForm
{
    private Uye? seciliUye;

    // Sadece XAML önizleyicisi için; uygulama Kutuphane alan constructor'ı kullanır.
    public Form3_UyeIslemleri() : this(null!)
    {
    }

    public Form3_UyeIslemleri(Kutuphane kutuphane) : base(kutuphane, "Üye İşlemleri")
    {
        InitializeComponent();
    }

    public override void FormAcildi()
    {
        Listele();
        Temizle();
    }

    private void Listele()
    {
        List<Uye> uyeler = Kutuphane.Uyeler.Listele(txtArama.Text ?? "");
        dgUyeler.ItemsSource = uyeler;
        lblSayi.Text = uyeler.Count + " üye";
    }

    private Uye FormdanUye()
    {
        return new Uye(txtAd.Text ?? "", txtSoyad.Text ?? "", txtTelefon.Text ?? "", txtEposta.Text ?? "");
    }

    private void Temizle()
    {
        seciliUye = null;
        dgUyeler.SelectedItem = null;
        txtAd.Text = "";
        txtSoyad.Text = "";
        txtTelefon.Text = "";
        txtEposta.Text = "";
        lblKayitTarihi.Text = "Kayıt tarihi: " + DateTime.Today.ToString("dd.MM.yyyy");

        lblMod.Text = "Yeni Üye Kaydı";
        btnEkle.IsEnabled = true;
        btnGuncelle.IsEnabled = false;
        btnSil.IsEnabled = false;
        txtAd.Focus();
    }

    private void DgUyeler_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (dgUyeler.SelectedItem is not Uye uye) return;

        seciliUye = uye;
        txtAd.Text = uye.Ad;
        txtSoyad.Text = uye.Soyad;
        txtTelefon.Text = uye.Telefon;
        txtEposta.Text = uye.Eposta;
        lblKayitTarihi.Text = "Kayıt tarihi: " + uye.KayitTarihi.ToString("dd.MM.yyyy")
                              + ", elindeki kitap: " + uye.AktifOduncSayisi;

        lblMod.Text = "Üye No: " + uye.Id;
        btnEkle.IsEnabled = false;
        btnGuncelle.IsEnabled = true;
        btnSil.IsEnabled = true;
    }

    private async void BtnEkle_Click(object? sender, RoutedEventArgs e)
    {
        Uye? yeni = null;
        bool basarili = await GuvenliCalistir(() =>
        {
            yeni = FormdanUye();
            Kutuphane.Uyeler.Ekle(yeni);
        });

        if (basarili)
        {
            Listele();
            Temizle();
            await Mesaj.Goster(Sahip, yeni!.AdSoyad + " kaydedildi. Üye numarası: " + yeni.Id);
        }
    }

    private async void BtnGuncelle_Click(object? sender, RoutedEventArgs e)
    {
        if (seciliUye == null) return;

        int id = seciliUye.Id;
        bool basarili = await GuvenliCalistir(() =>
        {
            Uye uye = FormdanUye();
            uye.Id = id;
            Kutuphane.Uyeler.Guncelle(uye);
        });

        if (basarili)
        {
            Listele();
            Temizle();
            await Mesaj.Goster(Sahip, "Üye bilgileri güncellendi.");
        }
    }

    private async void BtnSil_Click(object? sender, RoutedEventArgs e)
    {
        if (seciliUye == null) return;

        bool onay = await Mesaj.Onayla(Sahip,
            seciliUye.AdSoyad + " silinsin mi?\nÜyenin geçmiş ödünç kayıtları da silinecek.",
            "Üye Sil");
        if (!onay) return;

        int id = seciliUye.Id;
        if (await GuvenliCalistir(() => Kutuphane.Uyeler.Sil(id)))
        {
            Listele();
            Temizle();
        }
    }

    private void BtnTemizle_Click(object? sender, RoutedEventArgs e)
    {
        Temizle();
    }

    private void TxtArama_TextChanged(object? sender, TextChangedEventArgs e)
    {
        Listele();
    }
}
