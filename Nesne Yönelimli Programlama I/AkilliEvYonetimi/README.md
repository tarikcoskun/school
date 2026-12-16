# IoT Akıllı Ev Cihaz Yönetimi

Işık, termostat ve kamera gibi akıllı ev cihazlarını oda bazında yöneten, durum ve enerji tüketimini
kaydeden simülasyon uygulaması. C# + **Avalonia UI** (Mac ve Windows'ta aynı kod) + **SQL Server**.

## Teslimler

| Faz | Teslim | Dosya |
| --- | --- | --- |
| 1 | Kullanıcı senaryoları, sınıf diyagramı, ER diyagramı | [`Belgeler/Faz1_Analiz.md`](Belgeler/Faz1_Analiz.md) |
| 1 | SQL script (4 oda, 12 cihaz, örnek loglar, senaryolar) | [`Sql/AkilliEvDB.sql`](Sql/AkilliEvDB.sql) |
| 2 | Sınıflar | `Modeller/` (`Cihaz` → `Isik`, `Termostat`, `Kamera`; `Oda`, `Enerji`, `KullanimLogu`) |
| 2 | Veri erişimi (parametreli sorgular) | `Veri/` (`VeriTabani`, `CihazDeposu`, `OdaDeposu`, `LogDeposu`) |
| 2 | CRUD ekranı (DataGrid) ve oda özeti | `Formlar/` (`Form2_Cihazlar`, `Form3_OdaOzeti`, `Form4_KullanimLoglari`) |
| 3 | Kalıtım hiyerarşisi + `virtual` / `override` (`Ac`, `Kapat`, `EnerjiTuketimiHesapla`) | `Modeller/` (`Cihaz`, `Isik`, `Termostat`, `Kamera`) |
| 3 | Türe özel kontrol paneli ve «Tüm cihazları kapat» | `Formlar/Form5_KontrolPaneli` |
| 4 | `Enerji` operatörleri (`+ - * < > <= >= == !=`) | `Modeller/Enerji.cs`; toplamlar `+` ile, oda farkı `-` ile (`Form3_OdaOzeti`) |
| 4 | `IDisposable` + yıkıcı, `Timer` ile tüketim simülasyonu | `Modeller/Cihaz.cs`, `Modeller/ICihazKaydedici.cs`, `Formlar/Form5_KontrolPaneli` |

## SQL Server'ı çalıştırma

### Mac (Apple Silicon) — Docker / Colima

SQL Server'ın Mac sürümü yok; Linux sürümü Docker konteynerinde çalışır. İmaj yalnızca Intel (amd64)
için olduğundan M serisi Mac'te Rosetta'lı bir sanal makine gerekir:

```bash
brew install colima docker
colima start --vm-type vz --vz-rosetta --cpu 4 --memory 4 --dns 1.1.1.1 --dns 8.8.8.8
```

> İlk `colima start` sanal makineyi kurar; **yarıda kesilirse** makine bozuk kalır (içinde DNS çalışmaz,
> "guest agent does not seem to be running" hatası verir). O zaman `colima delete --force` ile silip
> yukarıdaki komutu yeniden çalıştırın.

SQL Server konteynerini bir kere oluştur (saat dilimi Türkiye; loglardaki saatler doğru görünsün diye):

```bash
docker run -d --name sqlserver --platform linux/amd64 \
  -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD='SqlServer_2022' -e TZ=Europe/Istanbul \
  -p 1433:1433 mcr.microsoft.com/mssql/server:2022-latest
```

Sonraki seferlerde (bilgisayar yeniden başladıysa):

```bash
colima start
docker start sqlserver
```

> Bu şifre yalnızca bu bilgisayardaki deneme konteyneri içindir; `Veri/VeriTabani.cs`'teki
> bağlantı metniyle aynı olmalı.

### Windows — SQL Server Express

`Veri/VeriTabani.cs`'teki bağlantı metnini şununla değiştir (ya da `AKILLIEV_BAGLANTI` ortam değişkenine yaz):

```
Server=.\SQLEXPRESS;Database=AkilliEvDB;Integrated Security=True;TrustServerCertificate=True
```

## Uygulamayı çalıştırma

```bash
dotnet run
```

İlk açılışta `AkilliEvDB` veritabanı sunucuda yoksa uygulama `Sql/AkilliEvDB.sql` scriptini çalıştırıp
kurar. Örnek verilere dönmek için scripti SSMS / Azure Data Studio'da yeniden çalıştırmak ya da
veritabanını silmek (`DROP DATABASE AkilliEvDB`) yeterli.

## Ekranlar

- **Kontrol Paneli:** Her cihaz bir kart. Kartın ortası türüne göre değişir: ışıkta parlaklık (− / +),
  termostatta hedef sıcaklık (− / +), kamerada kayıt / canlı izleme geçişi. Kartta aç / kapat ve
  "bu ayarla 1 / 24 saatte" enerji tahmini var. «Tüm cihazları kapat» ekrandaki açık cihazların hepsini
  kapatır ve her cihazın kendi kapanış açıklamasını gösterir (oda seçiliyse sadece o odanınkileri).
  **Simülasyon** satırı bir zamanlayıcıyla açık cihazları hızlandırılmış zamanda çalıştırır
  (1 saniye = 1 dakika / 10 dakika / 1 saat); kartlarda biriken tüketim görünür. Durdurunca, oda filtresi
  değişince veya sekmeden çıkınca kartlardaki cihaz nesneleri `Dispose` edilir ve her biri tüketimini
  son durumuyla birlikte "Simülasyon" logu olarak yazar.
- **Cihazlar:** DataGrid'de listeleme, oda filtresi ve arama; ekle / güncelle / sil; aç / kapat.
  Tür seçilince ayar kutusu o türe göre değişir (parlaklık %, hedef °C, kayıt modu).
- **Oda Özeti:** Her odada kaç cihaz olduğu (türlere göre), açık cihaz sayısı, anlık güç ve toplam tüketim.
- **Kullanım Logları:** Aç / kapat / ayar / simülasyon geçmişi; kapanışlarda ve simülasyonda harcanan enerji (kWh).

## OOP konuları nerede?

| Konu | Yer |
| --- | --- |
| Kurucu ve aşırı yükleme | `Cihaz(ad, oda)` ve `Cihaz(ad, oda, guc, durum)`; alt sınıflarda `: base(...)` |
| Yıkıcı ve `IDisposable` | `Cihaz : IDisposable` standart Dispose deseniyle: `Dispose()` simülasyon tüketimini `ICihazKaydedici` (`CihazDeposu`) ile loga yazar ve `GC.SuppressFinalize` çağırır; unutulursa `~Cihaz()` veritabanına dokunmadan uyarı bırakır. `using` örneği: `Form2_Cihazlar.AyarKutusunuHazirla`. Oda Özeti'ndeki "Çöp toplayıcıyı çalıştır" ile Dispose edilmemiş nesnelerin sayaçtan düşüşü görülebilir |
| Zamanlayıcı | `DispatcherTimer` (WinForms `Timer`'ının karşılığı), `Form5_KontrolPaneli.Zamanlayici_Tick` → `Cihaz.SimulasyonAdimi` |
| Kalıtım | `Isik`, `Termostat`, `Kamera` : `Cihaz` |
| Çok şekillilik | `virtual Ac()`, `virtual Kapat()`, `virtual EnerjiTuketimiHesapla(int saat)` her alt sınıfta `override`; `abstract AnlikGuc()`, `AyarMetni()`; `Oda.ToplamAnlikGuc()`; Kontrol Paneli'nde `List<Cihaz>` üzerinde `Kapat()` (`BtnTumunuKapat_Click`) |
| Türe özel üyeler | `Isik`: `Parlaklik`, `LosMu`, `ParlaklikDegistir()`; `Termostat`: `HedefSicaklik`, `KorumaOrani`, `SicaklikArttir/Azalt()`; `Kamera`: `KayitYapiyor`, `ModDegistir()` |
| Operatör yeniden tanımlama | `Enerji`: `+ - * > < >= <= == !=`; toplamlarda `+` (Oda Özeti, Loglar, simülasyon), en çok / en az tüketen odada `>` `<` `-` |
