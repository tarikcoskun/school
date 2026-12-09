ARAÇ KİRALAMA YÖNETİM SİSTEMİ
C# + SQL Server — Kalıtım ve Veritabanı Entegrasyonlu Araç Kiralama Ödevi
=========================================================================

1. KULLANILAN SQL SERVER VE BAĞLANTI BİLGİSİ
--------------------------------------------
Sunucu       : SQL Server 2022 Developer Edition (Linux), Mac'te Docker konteynerinde
Sunucu adı   : localhost,1433        (Docker konteyner adı: sqlserver)
Giriş        : SQL Server Authentication — kullanıcı: sa   şifre: SqlServer_2022
Veritabanı   : AracKiralamaDB        (harmanlama: Turkish_CI_AS)

Bağlantı cümlesi (Veritabani.cs içinde):
  Server=localhost,1433;Database=AracKiralamaDB;User Id=sa;Password=SqlServer_2022;TrustServerCertificate=True;Connect Timeout=5;

Windows'ta SQL Server Express ile çalıştırmak için Veritabani.cs'teki bağlantı cümlesi şöyle değiştirilir
(varsayılan örnekte Server=. yazılır):
  Server=.\SQLEXPRESS;Database=AracKiralamaDB;Trusted_Connection=True;TrustServerCertificate=True;

Kodu değiştirmeden başka bir sunucu kullanmak için bağlantı cümlesi ARACKIRALAMA_BAGLANTI ortam
değişkenine yazılabilir. (Şifre yalnızca bu bilgisayardaki deneme konteyneri içindir.)

Mac'te bilgisayar yeniden başladıysa SQL Server'ı başlatmak için:
  colima start
  docker start sqlserver


2. VERİTABANI
-------------
- Uygulama açılırken AracKiralamaDB veritabanı ya da tabloları yoksa Sql/AracKiralamaDB.sql scriptini
  çalıştırıp kurar.
- Script SSMS / Azure Data Studio / sqlcmd ile elle de çalıştırılabilir. Tekrar çalıştırılınca tablolar
  silinip örnek verilerle baştan kurulur.
- Araclar (AracId PK)  1 ---- N  Kiralamalar (KiralamaId PK, AracId FK -> Araclar.AracId)
- Örnek veriler: 6 araç (biri kirada) ve 4 kiralama. Toyota Corolla ödevdeki senaryoda uygulamadan
  eklensin diye scripte konmadı.


3. ÇALIŞTIRMA
-------------
.NET 10 SDK gerekir. Proje klasöründe:
  dotnet run
Visual Studio / Rider'da AracKiralama.csproj açılıp F5 ile de çalıştırılabilir.


4. WINFORMS YERİNE AVALONIA
---------------------------
Ödev macOS'ta hazırlandı; WinForms yalnızca Windows'ta çalıştığı için WinForms'a çok benzeyen ve
Mac ile Windows'ta aynı kodla çalışan Avalonia UI kullanıldı. Kontrol adları föydeki gibidir
(txtMarka, cmbYakitTuru, nudGunSayisi, txtSecilenAracId, lblToplamUcret, btnKirala ...).

  WinForms                      Bu projede
  Form1.cs + Form1.Designer.cs  Form1.axaml.cs (kod) + Form1.axaml (tasarım)
  Form1_Load                    Form1_Opened
  TabControl                    TabControl: "Araçlar" ve "Kiralama" sekmeleri
  GroupBox                      başlıklı kart: "Yeni araç", "Araç listesi", "Kiralama bilgileri" ...
  DataGridView                  DataGrid (dgvAraclar, dgvAracSecimi, dgvKiralamalar)
  DateTimePicker                CalendarDatePicker (dtpBaslangic)
  Label                         TextBlock (lbl...)
  MessageBox.Show               Mesaj.Goster / Mesaj.Onayla (Mesaj.cs)

Üretim yılı için föyün izin verdiği TextBox seçildi; böylece "sayısal değil / geçersiz" kontrolü görülebilir.


5. DOSYALAR VE KALITIM
----------------------
Arac.cs              Ana sınıf: marka, model, renk, uretimYili, gunlukUcret (protected), AracBilgiGetir().
                     Constructor ortak alanları alır, this ile atar, geçersiz değeri kabul etmez.
Otomobil.cs          Otomobil : Arac. Yalnızca kapiSayisi, yakitTuru, vitesTuru eklenir; ortak alanlar
                     base(...) ile Arac'ın constructor'ına gönderilir. KiralamaUcretiHesapla(int gun)
                     miras alınan gunlukUcret alanıyla hesaplar.
Kiralama.cs          Kiralamalar tablosundaki bir kayıt (kiralama geçmişi listesi).
Form1.axaml(.cs)     Form. Araç eklerken formdaki değerlerle Otomobil nesnesi oluşturulur; listedeki her satır
                     da bir Otomobil nesnesidir. Ücret formda hesaplanmaz, KiralamaUcretiHesapla çağrılır.
                     Metotlar: AraclariListele, KiralamalariListele, AlanlariTemizle, KiralamaAlanlariniTemizle,
                     SecilenAracBilgileriniGetir, AracDurumGuncelle ...
Veritabani.cs        Bağlantı cümlesi; veritabanı yoksa scriptle kurulum.
Sql/AracKiralamaDB.sql  Veritabanını oluşturan script.

Tüm sorgular parametrelidir. Kiralama (INSERT + Durum = Kirada) ve teslim alma (Teslim Edildi + Durum = Müsait)
tek transaction içinde yapılır. SQL hatalarında program kapanmaz, anlamlı bir mesaj gösterilir.


6. EKSTRALAR (8 maddeden 7'si)
------------------------------
[x] Yakıt türü Elektrik olan otomobillere %5 indirim
[x] 7 gün ve üzeri kiralamalarda %10 indirim (ikisi birlikte de uygulanır)
[x] Kiralama geçmişi ayrı DataGrid'de JOIN sorgusuyla (Marka, Model, Müşteri, Toplam Ücret ...)
[x] Marka / model arama kutusu ve Ara butonu
[x] Sadece müsait araçları gösteren filtre
[ ] Kamyon : Arac sınıfı
[x] Bugünkü toplam kiralama geliri (başlangıç tarihi bugün olan kiralamalar)
[x] Araç silme; kiralama geçmişi olan araç silinemez


7. ÖRNEK SENARYO
----------------
1) Toyota, Corolla, Beyaz, 2024, 1250, 4 kapı, Hibrit, Otomatik -> Araç Ekle (listede Müsait, seçili gelir)
2) Kiralama sekmesinde Corolla'yı seçin; Müşteri: Ali Yılmaz, Gün: 3 -> Ücreti Hesapla -> 3.750,00 TL
3) Kirala -> bilgi mesajı; araç Kirada, kiralama geçmişine eklenir
4) Aynı araçla tekrar Kirala -> engellenir
5) Teslim Al -> araç tekrar Müsait, kiralama "Teslim Edildi"
