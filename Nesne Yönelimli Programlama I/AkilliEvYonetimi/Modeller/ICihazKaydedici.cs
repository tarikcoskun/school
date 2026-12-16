namespace AkilliEvYonetimi.Modeller;

// Cihaz nesnesi Dispose edilirken kaydedilmemiş simülasyon tüketimini bu arayüzle kaydettirir.
// Modeller veritabanını bilmez; arayüzü Veri katmanındaki CihazDeposu uygular ve
// listelediği her cihaza kendini verir (cihaz.Kaydedici = this).
public interface ICihazKaydedici
{
    // sure: simülasyonda cihazın açık kaldığı süre; tuketim: bu sürede harcadığı enerji.
    void SimulasyonKaydet(Cihaz cihaz, TimeSpan sure, Enerji tuketim);
}
