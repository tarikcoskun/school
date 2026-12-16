using System.Text;
using Avalonia.Controls;
using Avalonia.Interactivity;
using AkilliEvYonetimi.Modeller;
using AkilliEvYonetimi.Veri;

namespace AkilliEvYonetimi.Formlar;

// Her cihaz bir kart: aç / kapat, türüne özel ayar paneli (parlaklık, hedef sıcaklık, kayıt modu)
// ve enerji tahmini. "Tüm cihazları kapat" listedeki her cihazın Kapat()'ını türünü sormadan çağırır.
public partial class Form5_KontrolPaneli : TemelForm
{
    private const string TumOdalar = "Tüm odalar";

    // Ekrandaki kartların listesi. Isik, Termostat ve Kamera nesnelerini birlikte tutar.
    private List<Cihaz> cihazlar = new List<Cihaz>();

    // Sadece XAML önizleyicisi için.
    public Form5_KontrolPaneli() : this(null!)
    {
    }

    public Form5_KontrolPaneli(AkilliEv ev) : base(ev)
    {
        InitializeComponent();
    }

    public override void FormAcildi()
    {
        OdalariDoldur();
        Listele();
    }

    private void OdalariDoldur()
    {
        int? filtre = (cmbOdaFiltre.SelectedItem as Oda)?.Id;
        List<Oda> odalar = Ev.Odalar.Listele();

        var liste = new List<object> { TumOdalar };
        liste.AddRange(odalar);
        cmbOdaFiltre.ItemsSource = liste;
        cmbOdaFiltre.SelectedItem = (object?)odalar.FirstOrDefault(o => o.Id == filtre) ?? TumOdalar;
    }

    private async void Listele()
    {
        int? odaId = (cmbOdaFiltre.SelectedItem as Oda)?.Id;
        if (!await GuvenliCalistir(() => cihazlar = Ev.Cihazlar.Listele(odaId))) return;

        // Kartlar yeniden oluşurken kaydırma çubuğu başa dönmesin.
        var konum = kaydirma.Offset;
        icKartlar.ItemsSource = cihazlar;
        kaydirma.Offset = konum;

        int acik = 0;
        double anlikGuc = 0;
        Enerji gunluk = Enerji.Sifir;
        foreach (Cihaz c in cihazlar)
        {
            if (!c.Durum) continue;
            acik++;
            anlikGuc += c.AnlikGuc();
            gunluk = gunluk + c.EnerjiTuketimiHesapla(24);   // çok şekillilik: her tür kendi hesabı
        }

        lblOzet.Text = cihazlar.Count + " cihaz, " + acik + " açık · anlık " + anlikGuc.ToString("0.#") + " W"
                       + (acik > 0 ? " · açıklar 24 saat böyle kalırsa " + gunluk : "");

        btnTumunuKapat.IsEnabled = acik > 0;
        btnTumunuKapat.Content = cmbOdaFiltre.SelectedItem is Oda oda
            ? oda.Ad + ": tümünü kapat"
            : "Tüm cihazları kapat";
    }

    // Düğme kartın içinde; DataContext'i o kartın cihazıdır.
    private static Cihaz? KartinCihazi(object? sender)
    {
        return (sender as Control)?.DataContext as Cihaz;
    }

    private async void BtnAcKapat_Click(object? sender, RoutedEventArgs e)
    {
        if (KartinCihazi(sender) is not Cihaz cihaz) return;

        if (await GuvenliCalistir(() => Ev.Cihazlar.DurumDegistir(cihaz)))
            DurumYaz("\"" + cihaz.Ad + "\" " + (cihaz.Durum ? "açıldı." : "kapatıldı."));
        Listele();
    }

    // ---- Türe özel paneller ----
    // degistir: cihazın kendi metodu (ParlaklikDegistir, SicaklikArttir...). Ayar sınırdaysa false döner,
    // o zaman veritabanına bir şey yazılmaz.
    private async void AyarDegistir(Cihaz cihaz, Func<bool> degistir)
    {
        string eski = cihaz.AyarMetni();
        if (!degistir()) return;

        if (await GuvenliCalistir(() => Ev.Cihazlar.AyarKaydet(cihaz, eski)))
            DurumYaz("\"" + cihaz.Ad + "\": " + cihaz.AyarEtiketiKisa() + " " + eski + " → " + cihaz.AyarMetni());
        Listele();
    }

    private void BtnParlaklikAzalt_Click(object? sender, RoutedEventArgs e)
    {
        if (KartinCihazi(sender) is Isik isik)
            AyarDegistir(isik, () => isik.ParlaklikDegistir(-Isik.ParlaklikAdimi));
    }

    private void BtnParlaklikArttir_Click(object? sender, RoutedEventArgs e)
    {
        if (KartinCihazi(sender) is Isik isik)
            AyarDegistir(isik, () => isik.ParlaklikDegistir(+Isik.ParlaklikAdimi));
    }

    private void BtnSicaklikAzalt_Click(object? sender, RoutedEventArgs e)
    {
        if (KartinCihazi(sender) is Termostat termostat)
            AyarDegistir(termostat, termostat.SicaklikAzalt);
    }

    private void BtnSicaklikArttir_Click(object? sender, RoutedEventArgs e)
    {
        if (KartinCihazi(sender) is Termostat termostat)
            AyarDegistir(termostat, termostat.SicaklikArttir);
    }

    private void BtnKameraMod_Click(object? sender, RoutedEventArgs e)
    {
        if (KartinCihazi(sender) is Kamera kamera)
        {
            AyarDegistir(kamera, () =>
            {
                kamera.ModDegistir();
                return true;
            });
        }
    }

    // ---- Tüm cihazları kapat ----

    private async void BtnTumunuKapat_Click(object? sender, RoutedEventArgs e)
    {
        List<Cihaz> acikCihazlar = cihazlar.Where(c => c.Durum).ToList();
        if (acikCihazlar.Count == 0) return;

        bool onay = await Mesaj.Onayla(Sahip, acikCihazlar.Count + " açık cihaz kapatılsın mı?", "Tümünü Kapat");
        if (!onay) return;

        var rapor = new StringBuilder();
        int kapatilan = 0;
        Enerji toplam = Enerji.Sifir;

        await GuvenliCalistir(() =>
        {
            // Çok şekillilik: liste Isik, Termostat ve Kamera nesnelerini birlikte tutar.
            // Kapat() virtual olduğu için her nesne kendi sınıfındaki Kapat'ı çalıştırır:
            // ışık söner, termostat ısıtmayı durdurur, kamera kaydı bitirir.
            foreach (Cihaz cihaz in acikCihazlar)
            {
                string aciklama = Ev.Cihazlar.Kapat(cihaz, out Enerji harcanan);   // içinde: cihaz.Kapat()
                kapatilan++;
                toplam = toplam + harcanan;
                rapor.AppendLine("• " + cihaz.Ad + ": " + aciklama + " (" + harcanan + ")");
            }
        });

        Listele();
        if (kapatilan == 0) return;

        DurumYaz(kapatilan + " cihaz kapatıldı, bu açılışlarda toplam " + toplam + " harcandı.");
        await Mesaj.Goster(Sahip, rapor + "\nToplam: " + toplam, "Kapatılan cihazlar");
    }

    private void CmbOdaFiltre_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (cmbOdaFiltre.SelectedItem == null) return;
        Listele();
    }

    private void DurumYaz(string metin)
    {
        (Sahip as Form1_AnaForm)?.DurumYaz(metin);
    }
}
