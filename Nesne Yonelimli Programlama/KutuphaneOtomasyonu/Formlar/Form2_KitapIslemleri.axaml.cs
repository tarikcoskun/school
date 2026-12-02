using Avalonia.Controls;
using Avalonia.Interactivity;
using KutuphaneOtomasyonu.Modeller;
using KutuphaneOtomasyonu.Veri;

namespace KutuphaneOtomasyonu.Formlar;

public partial class Form2_KitapIslemleri : TemelForm
{
    // Listeden seçili kitap; null ise "yeni kitap" modundayız.
    private Kitap? seciliKitap;

    // Sadece XAML önizleyicisi için; uygulama Kutuphane alan constructor'ı kullanır.
    public Form2_KitapIslemleri() : this(null!)
    {
    }

    public Form2_KitapIslemleri(Kutuphane kutuphane) : base(kutuphane, "Kitap İşlemleri")
    {
        InitializeComponent();
        nudYil.Maximum = DateTime.Today.Year;
    }

    public override void FormAcildi()
    {
        Listele();
        txtAd.Focus();
    }

    private void Listele()
    {
        List<Kitap> kitaplar = Kutuphane.Kitaplar.Listele(txtArama.Text ?? "");
        dgKitaplar.ItemsSource = kitaplar;
        lblSayi.Text = kitaplar.Count + " kitap";
        acKategori.ItemsSource = Kutuphane.Kitaplar.Kategoriler();
    }

    // Formdaki kutulardan yeni bir Kitap nesnesi üretir (constructor doğrulamaları burada çalışır).
    private Kitap FormdanKitap()
    {
        return new Kitap(
            txtAd.Text ?? "", txtYazar.Text ?? "", txtIsbn.Text ?? "", txtYayinevi.Text ?? "",
            SayiAl(nudYil), acKategori.Text ?? "", SayiAl(nudStok));
    }

    private void Temizle()
    {
        seciliKitap = null;
        dgKitaplar.SelectedItem = null;
        txtAd.Text = "";
        txtYazar.Text = "";
        txtIsbn.Text = "";
        txtYayinevi.Text = "";
        acKategori.Text = "";
        nudYil.Value = DateTime.Today.Year;
        nudStok.Value = 1;

        lblMod.Text = "Yeni Kitap";
        btnEkle.IsEnabled = true;
        btnGuncelle.IsEnabled = false;
        btnSil.IsEnabled = false;
        txtAd.Focus();
    }

    private void DgKitaplar_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (dgKitaplar.SelectedItem is not Kitap kitap) return;

        seciliKitap = kitap;
        txtAd.Text = kitap.Ad;
        txtYazar.Text = kitap.Yazar;
        txtIsbn.Text = kitap.Isbn;
        txtYayinevi.Text = kitap.Yayinevi;
        acKategori.Text = kitap.Kategori;
        nudYil.Value = kitap.BasimYili;
        nudStok.Value = kitap.StokAdedi;

        lblMod.Text = "Kitap No: " + kitap.Id;
        btnEkle.IsEnabled = false;
        btnGuncelle.IsEnabled = true;
        btnSil.IsEnabled = true;
    }

    private async void BtnEkle_Click(object? sender, RoutedEventArgs e)
    {
        Kitap? yeni = null;
        bool basarili = await GuvenliCalistir(() =>
        {
            yeni = FormdanKitap();
            Kutuphane.Kitaplar.Ekle(yeni);
        });

        if (basarili)
        {
            Listele();
            Temizle();
            await Mesaj.Goster(Sahip, "\"" + yeni!.Ad + "\" eklendi (No: " + yeni.Id + ").");
        }
    }

    private async void BtnGuncelle_Click(object? sender, RoutedEventArgs e)
    {
        if (seciliKitap == null) return;

        int id = seciliKitap.Id;
        bool basarili = await GuvenliCalistir(() =>
        {
            Kitap kitap = FormdanKitap();
            kitap.Id = id;
            Kutuphane.Kitaplar.Guncelle(kitap);
        });

        if (basarili)
        {
            Listele();
            Temizle();
            await Mesaj.Goster(Sahip, "Kitap bilgileri güncellendi.");
        }
    }

    private async void BtnSil_Click(object? sender, RoutedEventArgs e)
    {
        if (seciliKitap == null) return;

        bool onay = await Mesaj.Onayla(Sahip,
            "\"" + seciliKitap.Ad + "\" silinsin mi?\nBu kitaba ait geçmiş ödünç kayıtları da silinecek.",
            "Kitap Sil");
        if (!onay) return;

        int id = seciliKitap.Id;
        if (await GuvenliCalistir(() => Kutuphane.Kitaplar.Sil(id)))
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
