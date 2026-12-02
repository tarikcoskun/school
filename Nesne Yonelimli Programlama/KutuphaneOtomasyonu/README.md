# Kütüphane Otomasyon Sistemi

C# + **Avalonia UI** (Mac ve Windows'ta aynı kod) + **SQLite** (sunucusuz, tek dosya veritabanı).

## Çalıştırma

```bash
dotnet run
```

Geliştirirken: `dotnet watch`

İlk açılışta veritabanı oluşturulur ve örnek kitap/üye/ödünç kayıtları eklenir:

- macOS: `~/Library/Application Support/KutuphaneOtomasyonu/kutuphane.db`
- Windows: `%LOCALAPPDATA%\KutuphaneOtomasyonu\kutuphane.db`

Örnek verilere dönmek için bu dosyayı silip uygulamayı yeniden açmak yeterli.

## Dağıtım (tek klasör, .NET kurulu olmayan bilgisayarda da çalışır)

```bash
dotnet publish -c Release -r osx-arm64 --self-contained   # Mac M serisi
dotnet publish -c Release -r win-x64   --self-contained   # Windows
```

## Yapı

| Klasör | İçerik |
| --- | --- |
| `Modeller/` | `Varlik` (soyut ata), `Kitap`, `Uye`, `Odunc`, rapor sınıfları — hepsi constructor ile oluşturulur, doğrulama property'lerde |
| `Veri/` | `Veritabani` (bağlantı, tablolar, örnek veri), `KitapDeposu`, `UyeDeposu`, `OduncDeposu`, hepsini bir araya getiren `Kutuphane` |
| `Formlar/` | `TemelForm` (ortak ata), `Mesaj` (mesaj kutusu) ve 5 form |

### Tablolar

- **Kitaplar**: Id, Ad, Yazar, Isbn, Yayinevi, BasimYili, Kategori, StokAdedi
- **Uyeler**: Id, Ad, Soyad, Telefon, Eposta, KayitTarihi
- **Odunc**: Id, KitapId → Kitaplar, UyeId → Uyeler, OduncTarihi, SonTeslimTarihi, IadeTarihi (boşsa kitap üyede)

### İş kuralları

- Bir kitabın rafta kopyası yoksa ödünç verilemez (stok − ödünçteki)
- Bir üye aynı anda en fazla 3 kitap alabilir; teslim tarihi geçmiş kitabı varsa yeni kitap alamaz
- Ödünçte kopyası olan kitap ve elinde kitap olan üye silinemez
- Aynı ISBN ile ikinci kayıt açılamaz
