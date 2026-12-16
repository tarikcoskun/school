using System.Text;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using AkilliEvYonetimi.Modeller;
using AkilliEvYonetimi.Veri;

namespace AkilliEvYonetimi.Formlar;

// Her cihaz bir kart: aç / kapat, türüne özel ayar paneli (parlaklık, hedef sıcaklık, kayıt modu)
// ve enerji tahmini. "Tüm cihazları kapat" listedeki her cihazın Kapat()'ını türünü sormadan çağırır.
// Simülasyon: zamanlayıcı her saniye açık cihazları hızlandırılmış zamanda çalıştırır; biriken tüketim
// cihaz nesneleri Dispose edilirken (durdurunca, filtre değişince, sekmeden çıkınca) loga yazılır.
public partial class Form5_KontrolPaneli : TemelForm
{
    private const string TumOdalar = "Tüm odalar";

    // cmbHiz'daki seçeneklerin karşılığı: gerçek 1 saniye simülasyonda kaç saniye?
    private static readonly int[] Hizlar = { 60, 600, 3600 };

    // Ekrandaki kartların listesi. Isik, Termostat ve Kamera nesnelerini birlikte tutar.
    // Bu nesnelerin sahibi bu form: yenisi yüklenmeden önce eskileri Dispose edilir.
    private List<Cihaz> cihazlar = new List<Cihaz>();

    // WinForms'taki Timer'ın Avalonia karşılığı: Tick olayı arayüz iş parçacığında çalışır.
    private readonly DispatcherTimer zamanlayici = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };

    // Simülasyon başladığından beri geçen (hızlandırılmış) zaman.
    private TimeSpan simuleZaman;

    // Sadece XAML önizleyicisi için.
    public Form5_KontrolPaneli() : this(null!)
    {
    }

    public Form5_KontrolPaneli(AkilliEv ev) : base(ev)
    {
        InitializeComponent();
        zamanlayici.Tick += Zamanlayici_Tick;
    }

    public override void FormAcildi()
    {
        OdalariDoldur();
        Listele();
    }

    // Sekmeden çıkılınca / pencere kapanırken: simülasyon durur, nesneler Dispose edilir.
    public override async void FormGizlendi()
    {
        SimulasyonuDurdur();
        await GuvenliCalistir(NesneleriBirak);
    }

    // Kartlardaki tüm Cihaz nesnelerini Dispose eder. Simülasyonda tüketim biriktirmiş olanlar
    // bunu Dispose içinde loga yazar (ICihazKaydedici → CihazDeposu).
    private void NesneleriBirak()
    {
        List<Cihaz> eskiler = cihazlar;
        cihazlar = new List<Cihaz>();
        icKartlar.ItemsSource = null;
        simuleZaman = TimeSpan.Zero;

        foreach (Cihaz c in eskiler)
        {
            c.Dispose();
        }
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
        var konum = kaydirma.Offset;   // kartlar yeniden oluşurken kaydırma çubuğu başa dönmesin

        // Önce eski nesneler bırakılır: simülasyon tüketimi loga yazılsın, yeni liste onu da görsün.
        await GuvenliCalistir(NesneleriBirak);
        if (!await GuvenliCalistir(() => cihazlar = Ev.Cihazlar.Listele(odaId))) return;

        icKartlar.ItemsSource = cihazlar;
        kaydirma.Offset = konum;
        OzetYaz();
        SimulasyonOzetiYaz();
    }

    // Üstteki özet ve "tümünü kapat" düğmesi. Kartlar kendini günceller (INotifyPropertyChanged);
    // bu satır ise her işlemden sonra elle yazılır.
    private void OzetYaz()
    {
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
        {
            DurumYaz("\"" + cihaz.Ad + "\" " + (cihaz.Durum ? "açıldı." : "kapatıldı."));
            OzetYaz();
        }
        else
        {
            Listele();   // nesne ile veritabanı ayrışmış olabilir: baştan yükle
        }
    }

    // ---- Türe özel paneller ----
    // degistir: cihazın kendi metodu (ParlaklikDegistir, SicaklikArttir...). Ayar sınırdaysa false döner,
    // o zaman veritabanına bir şey yazılmaz.
    private async void AyarDegistir(Cihaz cihaz, Func<bool> degistir)
    {
        string eski = cihaz.AyarMetni();
        if (!degistir()) return;

        if (await GuvenliCalistir(() => Ev.Cihazlar.AyarKaydet(cihaz, eski)))
        {
            DurumYaz("\"" + cihaz.Ad + "\": " + cihaz.AyarEtiketiKisa() + " " + eski + " → " + cihaz.AyarMetni());
            OzetYaz();
        }
        else
        {
            Listele();
        }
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

        OzetYaz();
        if (kapatilan < acikCihazlar.Count) Listele();   // yarıda hata çıktıysa baştan yükle
        if (kapatilan == 0) return;

        DurumYaz(kapatilan + " cihaz kapatıldı, bu açılışlarda toplam " + toplam + " harcandı.");
        await Mesaj.Goster(Sahip, rapor + "\nToplam: " + toplam, "Kapatılan cihazlar");
    }

    // ---- Zamanlayıcı ile tüketim simülasyonu ----

    private void BtnSimulasyon_Click(object? sender, RoutedEventArgs e)
    {
        if (zamanlayici.IsEnabled)
        {
            // Durdurunca nesneler Dispose edilir (tüketim loga yazılır) ve liste yeniden yüklenir.
            SimulasyonuDurdur();
            int sayi = 0;
            Enerji toplam = Enerji.Sifir;
            foreach (Cihaz c in cihazlar)
            {
                if (!c.SimulasyonVar) continue;
                sayi++;
                toplam = toplam + c.SimuleTuketim;
            }
            lblSimulasyon.Text = "Durduruldu: " + Sure.Metin(simuleZaman) + " simüle edildi; " + sayi
                                 + " cihazın " + toplam + " tüketimi Dispose ile loga yazıldı.";
            Listele();
        }
        else
        {
            zamanlayici.Start();
            btnSimulasyon.Content = "Durdur";
            SimulasyonOzetiYaz();
        }
    }

    private void SimulasyonuDurdur()
    {
        zamanlayici.Stop();
        btnSimulasyon.Content = "Başlat";
    }

    // Her saniye: seçili hız kadar simüle zaman geçer, açık her cihaz o süre boyunca çalışmış sayılır.
    private void Zamanlayici_Tick(object? sender, EventArgs e)
    {
        TimeSpan adim = TimeSpan.FromSeconds(Hizlar[Math.Max(0, cmbHiz.SelectedIndex)]);
        simuleZaman += adim;

        foreach (Cihaz c in cihazlar)
        {
            c.SimulasyonAdimi(adim);   // AnlikGuc çok şekilli: ışık, termostat, kamera kendi gücüyle
        }
        SimulasyonOzetiYaz();
    }

    // Toplam: Enerji'nin + operatörü; en çok tüketen: > operatörü.
    private void SimulasyonOzetiYaz()
    {
        if (!zamanlayici.IsEnabled && simuleZaman == TimeSpan.Zero) return;

        Enerji toplam = Enerji.Sifir;
        Cihaz? enCok = null;
        foreach (Cihaz c in cihazlar)
        {
            toplam = toplam + c.SimuleTuketim;
            if (enCok == null || c.SimuleTuketim > enCok.SimuleTuketim) enCok = c;
        }

        string metin = Sure.Metin(simuleZaman) + " geçti · toplam " + toplam;
        if (enCok != null && enCok.SimuleTuketim > Enerji.Sifir)
            metin += " · en çok: " + enCok.Ad + " (" + enCok.SimuleTuketim + ")";
        lblSimulasyon.Text = metin;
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
