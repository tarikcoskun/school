using System.Globalization;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Microsoft.Data.SqlClient;

namespace AracKiralama;

// Uygulamanın tek formu (WinForms'taki Form1). İki sekmesi vardır (WinForms'taki TabControl):
//   Araçlar  : yeni araç formu (formdaki değerlerle Otomobil nesnesi oluşturulup Araclar tablosuna eklenir)
//              ve araç listesi (arama, "sadece müsait" filtresi, silme).
//   Kiralama : araç seçimi, seçilen aracın ücretini Otomobil.KiralamaUcretiHesapla ile hesaplama, kiralama,
//              teslim alma; altında kiralama geçmişi (JOIN) ve bugünkü gelir.
// SQL işlemleri tıklama olaylarına yığılmadan aşağıdaki ayrı metotlardadır; hepsi parametreli sorgu kullanır.
public partial class Form1 : Window
{
    // Kiralama sekmesindeki listeden seçilen aracın numarası; 0 ise seçili araç yok.
    private int secilenAracId;

    public Form1()
    {
        InitializeComponent();
    }

    // ============================================================
    //  Form açılışı (WinForms'taki Form1_Load)
    // ============================================================

    private async void Form1_Opened(object? sender, EventArgs e)
    {
        // ComboBox'lar ve sayı kutularının sınırları Otomobil sınıfındaki değerlerle doldurulur.
        cmbYakitTuru.ItemsSource = Otomobil.YakitTurleri;
        cmbVitesTuru.ItemsSource = Otomobil.VitesTurleri;
        nudKapiSayisi.Minimum = Otomobil.EnAzKapi;
        nudKapiSayisi.Maximum = Otomobil.EnCokKapi;
        nudGunSayisi.Minimum = 0;   // 0 yazılabilir; Hesapla ve Kirala uyarı verir
        nudGunSayisi.Maximum = Otomobil.EnUzunKiralamaGunu;

        AlanlariTemizle();
        KiralamaAlanlariniTemizle();
        SeciliAraciGoster(null);
        lblSunucu.Text = "SQL Server · " + Veritabani.SunucuBilgisi;
        lblDurum.Text = "SQL Server'a bağlanılıyor...";

        try
        {
            // İlk bağlantı birkaç saniye sürebilir; pencere donmasın diye arka planda yapılır.
            // Veritabanı yoksa Sql/AracKiralamaDB.sql çalıştırılıp kurulur.
            bool kuruldu = await Task.Run(() => Veritabani.GerekirseKur());

            AraclariListele();
            KiralamalariListele();
            elpBaglanti.Fill = Brushes.SeaGreen;
            lblDurum.Text = kuruldu
                ? Veritabani.VeritabaniAdi + " veritabanı oluşturuldu ve örnek kayıtlar eklendi."
                : "Veritabanına bağlanıldı.";
        }
        catch (Exception ex)
        {
            elpBaglanti.Fill = Brushes.IndianRed;
            await HataGoster(ex);
        }
    }

    // ============================================================
    //  Araç ekleme
    // ============================================================

    private async void BtnAracEkle_Click(object? sender, RoutedEventArgs e)
    {
        // 1) Giriş kontrolleri: boş alan ve sayıya çevrilemeyen değer (alanlar ekrandaki sırayla)
        if (await BosAlanUyarisi(txtMarka, "Marka")) return;
        if (await BosAlanUyarisi(txtModel, "Model")) return;
        if (await BosAlanUyarisi(txtRenk, "Renk")) return;

        if (!int.TryParse(txtUretimYili.Text, out int uretimYili))
        {
            await Uyari("Üretim yılı geçerli bir sayı olmalıdır (ör. 2024).");
            txtUretimYili.Focus();
            return;
        }
        if (!SayiyaCevir(txtGunlukUcret.Text, out decimal gunlukUcret))
        {
            await Uyari("Günlük ücret geçerli bir sayı olmalıdır (ör. 1250 ya da 1250,50).");
            txtGunlukUcret.Focus();
            return;
        }
        if (cmbYakitTuru.SelectedItem is not string yakitTuru)
        {
            await Uyari("Yakıt türünü seçin.");
            cmbYakitTuru.Focus();
            return;
        }
        if (cmbVitesTuru.SelectedItem is not string vitesTuru)
        {
            await Uyari("Vites türünü seçin.");
            cmbVitesTuru.Focus();
            return;
        }

        try
        {
            // 2) Formdaki değerlerle Otomobil nesnesi oluşturulur. Üretim yılı geçersizse, günlük ücret
            //    0 ya da negatifse constructor ArgumentException fırlatır ve kayıt yapılmaz.
            Otomobil otomobil = new Otomobil(
                txtMarka.Text ?? "",
                txtModel.Text ?? "",
                txtRenk.Text ?? "",
                uretimYili,
                gunlukUcret,
                (int)(nudKapiSayisi.Value ?? 0),
                yakitTuru,
                vitesTuru);

            // 3) Nesnenin özellikleri parametreli INSERT ile kaydedilir (Durum: Müsait)
            AracEkle(otomobil);

            // 4) Giriş alanları temizlenir, listeler yenilenir; yeni araç listede seçili gelir.
            AlanlariTemizle();
            AraclariListele(otomobil.AracId);
            lblDurum.Text = otomobil.AracAdi + " eklendi (Araç ID: " + otomobil.AracId + ", durum: " + otomobil.Durum + ").";
        }
        catch (ArgumentException ex)
        {
            await Uyari(ex.Message);
        }
        catch (Exception ex)
        {
            await HataGoster(ex);
        }
    }

    private void BtnTemizle_Click(object? sender, RoutedEventArgs e)
    {
        AlanlariTemizle();
    }

    // ============================================================
    //  Araç seçme
    // ============================================================

    // Kiralama sekmesinde satıra tıklanınca aracın AracId'si alınır; bilgileri veritabanından okunup
    // kiralama formunda gösterilir.
    private async void DgvAracSecimi_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (dgvAracSecimi.SelectedItem is not Otomobil satir) return;

        bool aracDegisti = satir.AracId != secilenAracId;
        try
        {
            secilenAracId = satir.AracId;
            Otomobil? arac = SecilenAracBilgileriniGetir();
            SeciliAraciGoster(arac);
            if (aracDegisti) ToplamUcretiSifirla();   // önceki aracın hesabı ekranda kalmasın
        }
        catch (Exception ex)
        {
            await HataGoster(ex);
        }
    }

    // ============================================================
    //  Ücret hesaplama
    // ============================================================

    // Hesap formda yapılmaz: seçilen aracın Otomobil nesnesi üzerinden KiralamaUcretiHesapla çağrılır.
    private async void BtnHesapla_Click(object? sender, RoutedEventArgs e)
    {
        if (secilenAracId == 0)
        {
            await Uyari("Ücret hesaplamak için önce listeden bir araç seçin.");
            return;
        }

        try
        {
            Otomobil? arac = SecilenAracBilgileriniGetir();
            if (arac == null)
            {
                await AracBulunamadi();
                return;
            }

            int gun = GunSayisiAl();
            decimal toplam = arac.KiralamaUcretiHesapla(gun);   // gün 0 ise ArgumentException
            ToplamUcretiGoster(arac, gun, toplam);
        }
        catch (ArgumentException ex)
        {
            ToplamUcretiSifirla();
            await Uyari(ex.Message);
        }
        catch (Exception ex)
        {
            await HataGoster(ex);
        }
    }

    // Gün sayısı değişince eski hesap ekranda kalmasın; tekrar Hesapla'ya basılmalı.
    private void NudGunSayisi_ValueChanged(object? sender, NumericUpDownValueChangedEventArgs e)
    {
        ToplamUcretiSifirla();
    }

    // ============================================================
    //  Kiralama
    // ============================================================

    private async void BtnKirala_Click(object? sender, RoutedEventArgs e)
    {
        if (secilenAracId == 0)
        {
            await Uyari("Kiralama için önce listeden bir araç seçin.");
            return;
        }

        try
        {
            // Durum veritabanından tekrar okunur: ekrandaki liste eskimiş olabilir.
            Otomobil? arac = SecilenAracBilgileriniGetir();
            if (arac == null)
            {
                await AracBulunamadi();
                return;
            }
            if (arac.KiradaMi)
            {
                await Uyari(arac.AracAdi + " şu anda kirada. Teslim alınmadan tekrar kiralanamaz.");
                return;
            }

            if (await BosAlanUyarisi(txtMusteri, "Müşteri adı soyadı")) return;

            string telefon = (txtTelefon.Text ?? "").Trim();
            if (telefon != "" && !TelefonGecerliMi(telefon))
            {
                await Uyari("Telefon numarası geçersiz (ör. 0532 123 45 67). Boş da bırakılabilir.");
                txtTelefon.Focus();
                return;
            }
            if (dtpBaslangic.SelectedDate is not DateTime baslangic)
            {
                await Uyari("Başlangıç tarihini seçin.");
                dtpBaslangic.Focus();
                return;
            }

            // Toplam ücret sınıftaki metotla hesaplanır (gün 0 ise ArgumentException, kiralama yapılmaz)
            int gun = GunSayisiAl();
            decimal toplam = arac.KiralamaUcretiHesapla(gun);
            ToplamUcretiGoster(arac, gun, toplam);

            Kiralama kiralama = new Kiralama(arac.AracId, txtMusteri.Text ?? "", telefon, baslangic, gun, toplam);
            KiralamaEkle(kiralama);   // Kiralamalar'a INSERT + aracın Durum'u Kirada (aynı transaction)

            AraclariListele();
            KiralamalariListele();
            KiralamaAlanlariniTemizle();
            lblDurum.Text = arac.AracAdi + " kiralandı: " + kiralama.MusteriAdSoyad + ", " + gun + " gün, "
                            + toplam.ToString("N2") + " TL.";

            await Bilgi(arac.AracAdi + ", " + kiralama.MusteriAdSoyad + " adına " + gun + " günlüğüne kiralandı.\n\n"
                        + "Toplam ücret: " + toplam.ToString("N2") + " TL\n"
                        + "Dönüş tarihi: " + kiralama.DonusTarihi.ToString("dd.MM.yyyy") + "\n"
                        + "Aracın durumu: " + Arac.Kirada);
        }
        catch (ArgumentException ex)
        {
            await Uyari(ex.Message);
        }
        catch (Exception ex)
        {
            await HataGoster(ex);
        }
    }

    // ============================================================
    //  Teslim alma
    // ============================================================

    private async void BtnTeslimAl_Click(object? sender, RoutedEventArgs e)
    {
        if (secilenAracId == 0)
        {
            await Uyari("Teslim almak için listeden kirada olan bir aracı seçin.");
            return;
        }

        try
        {
            Otomobil? arac = SecilenAracBilgileriniGetir();
            if (arac == null)
            {
                await AracBulunamadi();
                return;
            }
            if (!arac.KiradaMi)
            {
                await Uyari(arac.AracAdi + " zaten müsait; teslim alınacak bir kiralama yok.");
                return;
            }

            KiralamaTeslimAl(arac.AracId);   // kiralama Teslim Edildi + araç Müsait (aynı transaction)

            AraclariListele();
            KiralamalariListele();
            lblDurum.Text = arac.AracAdi + " teslim alındı; durumu tekrar " + Arac.Musait + ".";
            await Bilgi(arac.AracAdi + " teslim alındı.\nKiralama kaydı \"" + Kiralama.TeslimEdildi
                        + "\", aracın durumu \"" + Arac.Musait + "\" oldu.");
        }
        catch (Exception ex)
        {
            await HataGoster(ex);
        }
    }

    // ============================================================
    //  Arama, filtre ve silme
    // ============================================================

    private void BtnAra_Click(object? sender, RoutedEventArgs e)
    {
        AracListesiniYenile();
    }

    private void TxtArama_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) AracListesiniYenile();
    }

    // Arama kutusu boşaltılınca (× butonu ya da silerek) tüm araçlar tekrar listelenir.
    private void TxtArama_TextChanged(object? sender, TextChangedEventArgs e)
    {
        if (string.IsNullOrEmpty(txtArama.Text)) AracListesiniYenile();
    }

    private void ChkSadeceMusait_IsCheckedChanged(object? sender, RoutedEventArgs e)
    {
        AracListesiniYenile();
    }

    // Kiralama geçmişi olan araç silinemez. Geçmişi olmayan araç onay alınarak silinir.
    private async void BtnSil_Click(object? sender, RoutedEventArgs e)
    {
        if (dgvAraclar.SelectedItem is not Otomobil satir)
        {
            await Uyari("Silmek için listeden bir araç seçin.");
            return;
        }

        try
        {
            Otomobil? arac = AracBilgileriniGetir(satir.AracId);
            if (arac == null)
            {
                await AracBulunamadi();
                return;
            }

            int kiralamaSayisi = AracinKiralamaSayisi(arac.AracId);
            if (kiralamaSayisi > 0)
            {
                await Uyari(arac.AracAdi + " silinemez: " + kiralamaSayisi + " kiralama kaydı var.\n"
                            + "Kiralama geçmişi olan araçlar silinmez.");
                return;
            }

            bool onay = await Mesaj.Onayla(this, arac.AracAdi + " (Araç ID: " + arac.AracId + ") silinsin mi?", "Araç Sil");
            if (!onay) return;

            AracSil(arac.AracId);
            if (arac.AracId == secilenAracId) SeciliAraciGoster(null);
            AraclariListele();
            lblDurum.Text = arac.AracAdi + " silindi.";
        }
        catch (Exception ex)
        {
            await HataGoster(ex);
        }
    }

    // ============================================================
    //  Veritabanı metotları (hepsi parametreli sorgu)
    // ============================================================

    // Araçları iki DataGrid'de gösterir:
    //   Araçlar sekmesi : arama kutusu doluysa markası ya da modelinde geçenler, "Sadece müsait" işaretliyse
    //                     yalnızca müsait araçlar. yeniAracId verilirse o araç seçili gelir (yeni eklenen araç).
    //   Kiralama sekmesi: bütün araçlar (kiradakiler de teslim alınabilsin diye); seçili araç seçili kalır.
    private void AraclariListele(int yeniAracId = 0)
    {
        int oncekiSecim = dgvAraclar.SelectedItem is Otomobil onceki ? onceki.AracId : 0;

        List<Otomobil> listelenen = AraclariOku((txtArama.Text ?? "").Trim(), chkSadeceMusait.IsChecked == true);
        dgvAraclar.ItemsSource = listelenen;
        Otomobil? secili = listelenen.Find(a => a.AracId == (yeniAracId != 0 ? yeniAracId : oncekiSecim));
        dgvAraclar.SelectedItem = secili;
        if (secili != null) dgvAraclar.ScrollIntoView(secili, null);

        List<Otomobil> tumu = AraclariOku("", false);
        dgvAracSecimi.ItemsSource = tumu;
        int kiradaOlan = tumu.Count(a => a.KiradaMi);
        lblAracSayisi.Text = tumu.Count + " araç · " + (tumu.Count - kiradaOlan) + " müsait, " + kiradaOlan + " kirada"
                             + (listelenen.Count != tumu.Count ? " · " + listelenen.Count + " tanesi gösteriliyor" : "");

        // Kiralama için seçilen araç yeni listede de seçili kalır; silindiyse seçim kalkar.
        Otomobil? kiralanacak = tumu.Find(a => a.AracId == secilenAracId);
        if (kiralanacak != null)
        {
            dgvAracSecimi.SelectedItem = kiralanacak;
            dgvAracSecimi.ScrollIntoView(kiralanacak, null);
        }
        else
        {
            SeciliAraciGoster(null);
        }
    }

    // Araclar tablosundan arama ve "sadece müsait" koşuluna uyan araçları okur.
    private static List<Otomobil> AraclariOku(string arama, bool sadeceMusait)
    {
        List<Otomobil> araclar = new List<Otomobil>();

        using SqlConnection baglanti = new SqlConnection(Veritabani.BaglantiCumlesi);
        using SqlCommand komut = new SqlCommand("""
            SELECT AracId, Marka, Model, Renk, UretimYili, GunlukUcret, KapiSayisi, YakitTuru, VitesTuru, Durum
            FROM Araclar
            WHERE (@arama = N'' OR Marka + N' ' + Model LIKE N'%' + @arama + N'%')
              AND (@sadeceMusait = 0 OR Durum = @musait)
            ORDER BY AracId
            """, baglanti);
        komut.Parameters.AddWithValue("@arama", arama);
        komut.Parameters.AddWithValue("@sadeceMusait", sadeceMusait);
        komut.Parameters.AddWithValue("@musait", Arac.Musait);

        baglanti.Open();
        using SqlDataReader okuyucu = komut.ExecuteReader();
        while (okuyucu.Read())
        {
            araclar.Add(OkuyucudanOtomobil(okuyucu));
        }
        return araclar;
    }

    // Kiralama geçmişini JOIN ile (aracın marka ve modeliyle) ikinci DataGrid'de gösterir; en yenisi en üstte.
    private void KiralamalariListele()
    {
        List<Kiralama> kiralamalar = new List<Kiralama>();

        using (SqlConnection baglanti = new SqlConnection(Veritabani.BaglantiCumlesi))
        using (SqlCommand komut = new SqlCommand("""
            SELECT k.KiralamaId, k.AracId, a.Marka, a.Model, k.MusteriAdSoyad, k.Telefon,
                   k.BaslangicTarihi, k.GunSayisi, k.ToplamUcret, k.TeslimDurumu
            FROM Kiralamalar k
            INNER JOIN Araclar a ON a.AracId = k.AracId
            ORDER BY k.KiralamaId DESC
            """, baglanti))
        {
            baglanti.Open();
            using SqlDataReader okuyucu = komut.ExecuteReader();
            while (okuyucu.Read())
            {
                Kiralama kiralama = new Kiralama(
                    (int)okuyucu["AracId"],
                    (string)okuyucu["MusteriAdSoyad"],
                    (string)okuyucu["Telefon"],
                    (DateTime)okuyucu["BaslangicTarihi"],
                    (int)okuyucu["GunSayisi"],
                    (decimal)okuyucu["ToplamUcret"]);
                kiralama.KiralamaId = (int)okuyucu["KiralamaId"];
                kiralama.TeslimDurumu = (string)okuyucu["TeslimDurumu"];
                kiralama.Marka = (string)okuyucu["Marka"];
                kiralama.Model = (string)okuyucu["Model"];
                kiralamalar.Add(kiralama);
            }
        }

        dgvKiralamalar.ItemsSource = kiralamalar;

        int devamEden = kiralamalar.Count(k => k.KiradaMi);
        lblKiralamaSayisi.Text = kiralamalar.Count + " kiralama · " + devamEden + " tanesi devam ediyor";

        GunlukGeliriGoster();
    }

    // Bugün başlayan kiralamaların toplam gelirini gösterir.
    private void GunlukGeliriGoster()
    {
        using SqlConnection baglanti = new SqlConnection(Veritabani.BaglantiCumlesi);
        using SqlCommand komut = new SqlCommand(
            "SELECT COUNT(*), ISNULL(SUM(ToplamUcret), 0) FROM Kiralamalar WHERE BaslangicTarihi = @bugun",
            baglanti);
        komut.Parameters.AddWithValue("@bugun", DateTime.Today);

        baglanti.Open();
        using SqlDataReader okuyucu = komut.ExecuteReader();
        okuyucu.Read();
        int adet = okuyucu.GetInt32(0);
        decimal toplam = okuyucu.GetDecimal(1);

        lblGunlukGelir.Text = toplam.ToString("N2") + " TL (" + adet + " kiralama)";
    }

    // Kiralama için seçilen AracId'ye ait kaydı veritabanından okuyup Otomobil nesnesi olarak döndürür.
    // Her işlemde yeniden okunur ki durum ve ücret güncel olsun. Kayıt yoksa (silinmişse) null döner.
    private Otomobil? SecilenAracBilgileriniGetir()
    {
        return AracBilgileriniGetir(secilenAracId);
    }

    private static Otomobil? AracBilgileriniGetir(int aracId)
    {
        using SqlConnection baglanti = new SqlConnection(Veritabani.BaglantiCumlesi);
        using SqlCommand komut = new SqlCommand("""
            SELECT AracId, Marka, Model, Renk, UretimYili, GunlukUcret, KapiSayisi, YakitTuru, VitesTuru, Durum
            FROM Araclar
            WHERE AracId = @id
            """, baglanti);
        komut.Parameters.AddWithValue("@id", aracId);

        baglanti.Open();
        using SqlDataReader okuyucu = komut.ExecuteReader();
        if (!okuyucu.Read()) return null;
        return OkuyucudanOtomobil(okuyucu);
    }

    // Veritabanındaki bir satırdan Otomobil nesnesi oluşturur
    // (constructor ortak alanları base(...) ile Arac'a gönderir).
    private static Otomobil OkuyucudanOtomobil(SqlDataReader okuyucu)
    {
        Otomobil otomobil = new Otomobil(
            (string)okuyucu["Marka"],
            (string)okuyucu["Model"],
            (string)okuyucu["Renk"],
            (int)okuyucu["UretimYili"],
            (decimal)okuyucu["GunlukUcret"],
            (int)okuyucu["KapiSayisi"],
            (string)okuyucu["YakitTuru"],
            (string)okuyucu["VitesTuru"]);
        otomobil.AracId = (int)okuyucu["AracId"];
        otomobil.Durum = (string)okuyucu["Durum"];
        return otomobil;
    }

    // Otomobil nesnesinin özelliklerini Araclar tablosuna kaydeder ve verilen AracId'yi nesneye yazar.
    private static void AracEkle(Otomobil otomobil)
    {
        using SqlConnection baglanti = new SqlConnection(Veritabani.BaglantiCumlesi);
        using SqlCommand komut = new SqlCommand("""
            INSERT INTO Araclar (Marka, Model, Renk, UretimYili, GunlukUcret, KapiSayisi, YakitTuru, VitesTuru, Durum)
            VALUES (@marka, @model, @renk, @uretimYili, @gunlukUcret, @kapiSayisi, @yakitTuru, @vitesTuru, @durum);
            SELECT CAST(SCOPE_IDENTITY() AS INT);
            """, baglanti);
        komut.Parameters.AddWithValue("@marka", otomobil.Marka);
        komut.Parameters.AddWithValue("@model", otomobil.Model);
        komut.Parameters.AddWithValue("@renk", otomobil.Renk);
        komut.Parameters.AddWithValue("@uretimYili", otomobil.UretimYili);
        komut.Parameters.AddWithValue("@gunlukUcret", otomobil.GunlukUcret);
        komut.Parameters.AddWithValue("@kapiSayisi", otomobil.KapiSayisi);
        komut.Parameters.AddWithValue("@yakitTuru", otomobil.YakitTuru);
        komut.Parameters.AddWithValue("@vitesTuru", otomobil.VitesTuru);
        komut.Parameters.AddWithValue("@durum", otomobil.Durum);   // yeni araç: Müsait

        baglanti.Open();
        otomobil.AracId = (int)komut.ExecuteScalar()!;
    }

    // Kiralamayı Kiralamalar tablosuna ekler ve aracın durumunu Kirada yapar.
    // İkisi aynı transaction içindedir: biri başarısız olursa diğeri de geri alınır.
    private static void KiralamaEkle(Kiralama kiralama)
    {
        using SqlConnection baglanti = new SqlConnection(Veritabani.BaglantiCumlesi);
        baglanti.Open();
        using SqlTransaction islem = baglanti.BeginTransaction();

        using (SqlCommand komut = new SqlCommand("""
            INSERT INTO Kiralamalar (AracId, MusteriAdSoyad, Telefon, BaslangicTarihi, GunSayisi, ToplamUcret, TeslimDurumu)
            VALUES (@aracId, @musteri, @telefon, @baslangic, @gunSayisi, @toplamUcret, @teslimDurumu);
            SELECT CAST(SCOPE_IDENTITY() AS INT);
            """, baglanti, islem))
        {
            komut.Parameters.AddWithValue("@aracId", kiralama.AracId);
            komut.Parameters.AddWithValue("@musteri", kiralama.MusteriAdSoyad);
            komut.Parameters.AddWithValue("@telefon", kiralama.Telefon);
            komut.Parameters.AddWithValue("@baslangic", kiralama.BaslangicTarihi);
            komut.Parameters.AddWithValue("@gunSayisi", kiralama.GunSayisi);
            komut.Parameters.AddWithValue("@toplamUcret", kiralama.ToplamUcret);
            komut.Parameters.AddWithValue("@teslimDurumu", kiralama.TeslimDurumu);   // Kirada
            kiralama.KiralamaId = (int)komut.ExecuteScalar()!;
        }

        AracDurumGuncelle(kiralama.AracId, Arac.Kirada, baglanti, islem);
        islem.Commit();   // buraya kadar hata olmadıysa iki değişiklik birlikte kaydedilir
    }

    // Aracın devam eden kiralamasını "Teslim Edildi" yapar ve aracı tekrar Müsait yapar (aynı transaction).
    private static void KiralamaTeslimAl(int aracId)
    {
        using SqlConnection baglanti = new SqlConnection(Veritabani.BaglantiCumlesi);
        baglanti.Open();
        using SqlTransaction islem = baglanti.BeginTransaction();

        using (SqlCommand komut = new SqlCommand(
            "UPDATE Kiralamalar SET TeslimDurumu = @teslimEdildi WHERE AracId = @aracId AND TeslimDurumu = @kirada",
            baglanti, islem))
        {
            komut.Parameters.AddWithValue("@teslimEdildi", Kiralama.TeslimEdildi);
            komut.Parameters.AddWithValue("@aracId", aracId);
            komut.Parameters.AddWithValue("@kirada", Kiralama.Kirada);
            komut.ExecuteNonQuery();
        }

        AracDurumGuncelle(aracId, Arac.Musait, baglanti, islem);
        islem.Commit();
    }

    // Araclar tablosundaki Durum alanını günceller (Müsait / Kirada).
    // Kiralama ve teslim işlemlerinde diğer değişiklikle aynı bağlantı ve transaction içinde çağrılır.
    private static void AracDurumGuncelle(int id, string durum, SqlConnection baglanti, SqlTransaction islem)
    {
        using SqlCommand komut = new SqlCommand("UPDATE Araclar SET Durum = @durum WHERE AracId = @id", baglanti, islem);
        komut.Parameters.AddWithValue("@durum", durum);
        komut.Parameters.AddWithValue("@id", id);
        komut.ExecuteNonQuery();
    }

    private static int AracinKiralamaSayisi(int aracId)
    {
        using SqlConnection baglanti = new SqlConnection(Veritabani.BaglantiCumlesi);
        using SqlCommand komut = new SqlCommand("SELECT COUNT(*) FROM Kiralamalar WHERE AracId = @aracId", baglanti);
        komut.Parameters.AddWithValue("@aracId", aracId);

        baglanti.Open();
        return (int)komut.ExecuteScalar()!;
    }

    private static void AracSil(int aracId)
    {
        using SqlConnection baglanti = new SqlConnection(Veritabani.BaglantiCumlesi);
        using SqlCommand komut = new SqlCommand("DELETE FROM Araclar WHERE AracId = @aracId", baglanti);
        komut.Parameters.AddWithValue("@aracId", aracId);

        baglanti.Open();
        komut.ExecuteNonQuery();
    }

    // ============================================================
    //  Ekran yardımcıları
    // ============================================================

    // Araç ekleme alanlarını varsayılan duruma getirir.
    private void AlanlariTemizle()
    {
        txtMarka.Text = "";
        txtModel.Text = "";
        txtRenk.Text = "";
        txtUretimYili.Text = "";
        txtGunlukUcret.Text = "";
        nudKapiSayisi.Value = 4;
        cmbYakitTuru.SelectedIndex = -1;
        cmbVitesTuru.SelectedIndex = -1;
        txtMarka.Focus();
    }

    // Kiralama bölümündeki müşteri, tarih, gün ve toplam alanlarını temizler (seçili araç değişmez).
    private void KiralamaAlanlariniTemizle()
    {
        txtMusteri.Text = "";
        txtTelefon.Text = "";
        dtpBaslangic.SelectedDate = DateTime.Today;
        nudGunSayisi.Value = 1;
        ToplamUcretiSifirla();
    }

    // Seçilen aracın bilgilerini kiralama bölümünde gösterir; null ise seçimi kaldırır.
    private void SeciliAraciGoster(Otomobil? arac)
    {
        if (arac == null)
        {
            secilenAracId = 0;
            dgvAracSecimi.SelectedItem = null;
            txtSecilenAracId.Text = "";
            lblSecilenArac.Text = "Soldaki listeden bir araç seçin.";
            brdSecilenDurum.IsVisible = false;
            ToplamUcretiSifirla();
            return;
        }

        secilenAracId = arac.AracId;
        txtSecilenAracId.Text = arac.AracId.ToString();
        lblSecilenArac.Text = arac.OtomobilBilgiGetir();
        lblSecilenDurum.Text = arac.Durum;
        brdSecilenDurum.Classes.Set("kirada", arac.KiradaMi);
        brdSecilenDurum.IsVisible = true;
    }

    private void ToplamUcretiGoster(Otomobil arac, int gun, decimal toplam)
    {
        lblToplamUcret.Text = toplam.ToString("N2") + " TL";
        lblUcretDetay.Text = arac.UcretAciklamasi(gun);
    }

    private void ToplamUcretiSifirla()
    {
        lblToplamUcret.Text = "— TL";
        lblUcretDetay.Text = "Gün sayısını girip Ücreti Hesapla'ya basın.";
    }

    // NumericUpDown boşsa 0 kabul edilir (0 gün için Hesapla / Kirala uyarı verir).
    private int GunSayisiAl()
    {
        return (int)(nudGunSayisi.Value ?? 0);
    }

    // Arama / filtre değişince listeyi yeniler; veritabanı hatasında mesaj gösterir.
    private async void AracListesiniYenile()
    {
        try
        {
            AraclariListele();
        }
        catch (Exception ex)
        {
            await HataGoster(ex);
        }
    }

    // Seçilen araç bu arada silinmişse seçimi kaldırıp listeyi yeniler.
    private async Task AracBulunamadi()
    {
        SeciliAraciGoster(null);
        AraclariListele();
        await Uyari("Seçilen araç bulunamadı; silinmiş olabilir. Liste yenilendi.");
    }

    // ============================================================
    //  Giriş kontrolleri ve mesajlar
    // ============================================================

    // Kutu boşsa uyarı verir, imleci o kutuya götürür ve true döner.
    private async Task<bool> BosAlanUyarisi(TextBox kutu, string alanAdi)
    {
        if (!string.IsNullOrWhiteSpace(kutu.Text)) return false;

        await Uyari(alanAdi + " boş bırakılamaz.");
        kutu.Focus();
        return true;
    }

    // "1250" ya da "1250,50" gibi metni sayıya çevirir. Binlik ayırıcı kabul edilmez:
    // böylece "1250.50" yanlışlıkla 125.050 olarak okunmaz, hata verilir.
    private static bool SayiyaCevir(string? metin, out decimal sayi)
    {
        NumberStyles bicim = NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite
                             | NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
        return decimal.TryParse(metin, bicim, CultureInfo.CurrentCulture, out sayi);
    }

    // Telefon boş bırakılabilir. Yazıldıysa yalnızca rakam, boşluk ve + ( ) - içermeli ve 10-13 rakam olmalı
    // (0532 123 45 67, 532 123 45 67, +90 532 123 45 67).
    private static bool TelefonGecerliMi(string telefon)
    {
        int rakamSayisi = 0;
        foreach (char karakter in telefon)
        {
            if (char.IsAsciiDigit(karakter))
                rakamSayisi++;
            else if (!" +()-".Contains(karakter))
                return false;
        }
        return rakamSayisi >= 10 && rakamSayisi <= 13;
    }

    private Task Uyari(string metin)
    {
        return Mesaj.Goster(this, metin, "Uyarı", Mesaj.Tur.Uyari);
    }

    private Task Bilgi(string metin)
    {
        return Mesaj.Goster(this, metin, "Bilgi", Mesaj.Tur.Bilgi);
    }

    // SQL hatası ya da beklenmeyen bir hata: program kapanmaz, anlamlı bir mesaj gösterilir.
    private async Task HataGoster(Exception ex)
    {
        string metin;
        if (ex is SqlException sqlHatasi)
            metin = SqlHataMesaji(sqlHatasi);
        else
            metin = "Beklenmeyen bir hata oluştu:\n" + ex.Message;

        lblDurum.Text = "İşlem yapılamadı.";
        await Mesaj.Goster(this, metin, "Hata", Mesaj.Tur.Hata);
    }

    private static string SqlHataMesaji(SqlException ex)
    {
        switch (ex.Number)
        {
            case 547:     // yabancı anahtar ya da CHECK kısıtı
                return "Kayıt veritabanı kurallarına uymadığı için işlem yapılamadı.\n\nAyrıntı: " + ex.Message;
            case 4060:    // veritabanı açılamadı
                return Veritabani.VeritabaniAdi + " veritabanı açılamadı. Sql/AracKiralamaDB.sql scriptini çalıştırın "
                       + "ya da uygulamayı yeniden başlatın.\n\nAyrıntı: " + ex.Message;
            case 18456:   // kullanıcı adı / şifre hatalı
                return "SQL Server'a giriş yapılamadı (kullanıcı adı ya da şifre hatalı). "
                       + "Veritabani.cs'teki bağlantı cümlesini kontrol edin.";
            default:
                return "Veritabanı işlemi yapılamadı. SQL Server'ın çalıştığından ve bağlantı bilgisinin doğru "
                       + "olduğundan emin olun (README.txt).\n\nAyrıntı: " + ex.Message;
        }
    }
}
