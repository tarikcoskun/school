using Avalonia.Controls;
using Avalonia.Interactivity;
using AkilliEvYonetimi.Modeller;
using AkilliEvYonetimi.Veri;

namespace AkilliEvYonetimi.Formlar;

// Cihaz listesi ve CRUD: ekle / güncelle / sil, ayrıca aç / kapat.
public partial class Form2_Cihazlar : TemelForm
{
    private const string TumOdalar = "Tüm odalar";

    // Listeden seçili cihaz; null ise "yeni cihaz" modundayız.
    private Cihaz? seciliCihaz;

    // Liste yenilenirken DataGrid'in seçim olayının formu boşaltmasını engeller.
    private bool listeYenileniyor;

    // Sadece XAML önizleyicisi için.
    public Form2_Cihazlar() : this(null!)
    {
    }

    public Form2_Cihazlar(AkilliEv ev) : base(ev)
    {
        InitializeComponent();
    }

    public override void FormAcildi()
    {
        OdalariDoldur();
        Listele();
        if (seciliCihaz == null) Temizle();
    }

    private void OdalariDoldur()
    {
        List<Oda> odalar = Ev.Odalar.Listele();

        // Oda ComboBox'ı Oda nesnelerini tutar; ekranda ToString() (oda adı) görünür.
        int? secili = (cmbOda.SelectedItem as Oda)?.Id;
        cmbOda.ItemsSource = odalar;
        cmbOda.SelectedItem = odalar.FirstOrDefault(o => o.Id == secili);

        // Filtrede en başta "Tüm odalar" seçeneği var.
        int? filtre = (cmbOdaFiltre.SelectedItem as Oda)?.Id;
        var filtreListesi = new List<object> { TumOdalar };
        filtreListesi.AddRange(odalar);
        cmbOdaFiltre.ItemsSource = filtreListesi;
        cmbOdaFiltre.SelectedItem = (object?)odalar.FirstOrDefault(o => o.Id == filtre) ?? TumOdalar;
    }

    private void Listele()
    {
        int? odaId = (cmbOdaFiltre.SelectedItem as Oda)?.Id;
        List<Cihaz> cihazlar = Ev.Cihazlar.Listele(odaId, txtArama.Text ?? "");

        bool seciliVardi = seciliCihaz != null;
        listeYenileniyor = true;
        dgCihazlar.ItemsSource = cihazlar;
        // Güncelleme / aç-kapat sonrası aynı cihaz seçili kalsın.
        if (seciliCihaz != null)
        {
            seciliCihaz = cihazlar.FirstOrDefault(c => c.Id == seciliCihaz.Id);
            dgCihazlar.SelectedItem = seciliCihaz;
        }
        listeYenileniyor = false;

        int acik = 0;
        double toplamGuc = 0;
        foreach (Cihaz c in cihazlar)
        {
            if (c.Durum) acik++;
            toplamGuc += c.AnlikGuc();   // çok şekillilik: her tür kendi hesabını yapar
        }
        lblSayi.Text = cihazlar.Count + " cihaz, " + acik + " açık, anlık " + toplamGuc.ToString("0.#") + " W";

        if (seciliCihaz != null) FormuDoldur(seciliCihaz);
        else if (seciliVardi) Temizle(false);   // seçili cihaz filtre/aramayla listeden çıktı
    }

    private string SeciliTur()
    {
        return Cihaz.Turler[Math.Max(0, cmbTur.SelectedIndex)];
    }

    // Formdaki kutulardan yeni bir Cihaz nesnesi üretir (özelliklerdeki doğrulamalar burada çalışır).
    private Cihaz FormdanCihaz()
    {
        if (cmbOda.SelectedItem is not Oda oda)
            throw new ArgumentException("Bir oda seçin.");

        Cihaz cihaz = Cihaz.Olustur(SeciliTur(), txtAd.Text ?? "", oda, SayiAl(nudGuc), chkAcik.IsChecked == true);
        cihaz.Ayar = (int)SayiAl(nudAyar);
        return cihaz;
    }

    // Tür değişince ayar kutusunun etiketi ve aralığı o türe göre ayarlanır.
    // Bunun için o türden örnek bir nesne üretilir (Cihaz(ad, oda) kurucusuyla) ve ondan okunur.
    // using: metot bitince ornek.Dispose() kendiliğinden çağrılır; nesne yıkıcıyı (GC'yi) beklemeden bırakılır.
    private void AyarKutusunuHazirla(bool varsayilanlariYaz)
    {
        using Cihaz ornek = Cihaz.Olustur(SeciliTur(), "örnek", new Oda("örnek"));
        lblAyar.Text = ornek.AyarEtiketi;
        nudAyar.Minimum = ornek.AyarMin;
        nudAyar.Maximum = ornek.AyarMax;

        if (varsayilanlariYaz)
        {
            nudAyar.Value = ornek.VarsayilanAyar;
            nudGuc.Value = (decimal)ornek.VarsayilanGuc;
        }
    }

    private void FormuDoldur(Cihaz cihaz)
    {
        txtAd.Text = cihaz.Ad;
        cmbOda.SelectedItem = (cmbOda.ItemsSource as List<Oda>)?.FirstOrDefault(o => o.Id == cihaz.Oda.Id);
        cmbTur.SelectedIndex = Array.IndexOf(Cihaz.Turler, cihaz.Tur);
        AyarKutusunuHazirla(false);
        nudGuc.Value = (decimal)cihaz.Guc;
        nudAyar.Value = cihaz.Ayar;
        chkAcik.IsChecked = cihaz.Durum;

        lblMod.Text = "Cihaz No: " + cihaz.Id;
        btnEkle.IsEnabled = false;
        btnGuncelle.IsEnabled = true;
        btnSil.IsEnabled = true;
        btnAcKapat.IsEnabled = true;
        btnAcKapat.Content = cihaz.Durum ? "Kapat" : "Aç";

        // EnerjiTuketimiHesapla virtual: termostatta ilk saatin ısınması da hesaba katılır.
        lblSaatlik.Text = (cihaz.Durum ? "Şu an " + cihaz.AnlikGucMetni + " çekiyor. " : "Kapalı. ")
                          + "Bu ayarla çalışırsa " + cihaz.TuketimTahmini + " harcar.";
    }

    // odakla: arama kutusuna yazılırken imleç ad kutusuna kaçmasın diye false verilir.
    private void Temizle(bool odakla = true)
    {
        seciliCihaz = null;
        listeYenileniyor = true;
        dgCihazlar.SelectedItem = null;
        listeYenileniyor = false;

        txtAd.Text = "";
        // Filtrede bir oda seçiliyse yeni cihaz varsayılan olarak o odaya eklensin.
        if (cmbOdaFiltre.SelectedItem is Oda filtreOdasi)
            cmbOda.SelectedItem = (cmbOda.ItemsSource as List<Oda>)?.FirstOrDefault(o => o.Id == filtreOdasi.Id);
        cmbTur.SelectedIndex = 0;
        AyarKutusunuHazirla(true);
        chkAcik.IsChecked = false;

        lblMod.Text = "Yeni Cihaz";
        btnEkle.IsEnabled = true;
        btnGuncelle.IsEnabled = false;
        btnSil.IsEnabled = false;
        btnAcKapat.IsEnabled = false;
        btnAcKapat.Content = "Aç / Kapat";
        lblSaatlik.Text = "";
        if (odakla) txtAd.Focus();
    }

    private void DgCihazlar_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (listeYenileniyor || dgCihazlar.SelectedItem is not Cihaz cihaz) return;
        seciliCihaz = cihaz;
        FormuDoldur(cihaz);
    }

    private void CmbTur_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (nudAyar == null) return;   // InitializeComponent sırasında
        // Yeni cihazda türün varsayılanları yazılır; mevcut cihazda kullanıcının değerleri korunur.
        AyarKutusunuHazirla(seciliCihaz == null || seciliCihaz.Tur != SeciliTur());
    }

    private async void BtnEkle_Click(object? sender, RoutedEventArgs e)
    {
        Cihaz? yeni = null;
        bool basarili = await GuvenliCalistir(() =>
        {
            yeni = FormdanCihaz();
            Ev.Cihazlar.Ekle(yeni);
        });

        if (basarili)
        {
            Listele();
            Temizle();
            DurumYaz("\"" + yeni!.Ad + "\" eklendi (No: " + yeni.Id + ").");
        }
    }

    private async void BtnGuncelle_Click(object? sender, RoutedEventArgs e)
    {
        if (seciliCihaz == null) return;

        int id = seciliCihaz.Id;
        bool basarili = await GuvenliCalistir(() =>
        {
            Cihaz cihaz = FormdanCihaz();
            cihaz.Id = id;
            Ev.Cihazlar.Guncelle(cihaz);
        });

        if (basarili)
        {
            Listele();
            DurumYaz("Cihaz No " + id + " güncellendi.");
        }
    }

    private async void BtnSil_Click(object? sender, RoutedEventArgs e)
    {
        if (seciliCihaz == null) return;

        bool onay = await Mesaj.Onayla(Sahip,
            "\"" + seciliCihaz.Ad + "\" silinsin mi?\nCihazın kullanım logları da silinecek.",
            "Cihaz Sil");
        if (!onay) return;

        int id = seciliCihaz.Id;
        string ad = seciliCihaz.Ad;
        if (await GuvenliCalistir(() => Ev.Cihazlar.Sil(id)))
        {
            seciliCihaz = null;
            Listele();
            Temizle();
            DurumYaz("\"" + ad + "\" silindi.");
        }
    }

    private async void BtnAcKapat_Click(object? sender, RoutedEventArgs e)
    {
        if (seciliCihaz == null) return;

        Cihaz cihaz = seciliCihaz;
        if (await GuvenliCalistir(() => Ev.Cihazlar.DurumDegistir(cihaz)))
        {
            Listele();
            DurumYaz("\"" + cihaz.Ad + "\" " + (cihaz.Durum ? "açıldı." : "kapatıldı."));
        }
    }

    private void BtnTemizle_Click(object? sender, RoutedEventArgs e)
    {
        Temizle();
    }

    private void CmbOdaFiltre_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (cmbOdaFiltre.SelectedItem == null) return;
        Listele();
    }

    private void TxtArama_TextChanged(object? sender, TextChangedEventArgs e)
    {
        Listele();
    }

    private void DurumYaz(string metin)
    {
        (Sahip as Form1_AnaForm)?.DurumYaz(metin);
    }
}
