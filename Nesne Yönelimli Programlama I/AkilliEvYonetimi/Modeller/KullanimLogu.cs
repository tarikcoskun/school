namespace AkilliEvYonetimi.Modeller;

// KullanimLoglari tablosunun bir satırı: bir cihazın açılması, kapanması, ayarının değişmesi
// veya simülasyonda harcadığı enerji.
public class KullanimLogu
{
    public const string Eklendi = "Eklendi";
    public const string Acildi = "Açıldı";
    public const string Kapatildi = "Kapatıldı";
    public const string AyarDegisti = "Ayar";
    public const string Simulasyon = "Simülasyon";   // zamanlayıcı simülasyonunun tüketimi (Dispose'da yazılır)

    public int Id { get; }
    public int CihazId { get; }
    public string CihazAdi { get; }
    public string OdaAdi { get; }
    public DateTime Tarih { get; }
    public string Islem { get; }
    public string Aciklama { get; }
    public Enerji Tuketim { get; }

    public KullanimLogu(int id, int cihazId, string cihazAdi, string odaAdi,
                        DateTime tarih, string islem, string aciklama, Enerji tuketim)
    {
        Id = id;
        CihazId = cihazId;
        CihazAdi = cihazAdi;
        OdaAdi = odaAdi;
        Tarih = tarih;
        Islem = islem;
        Aciklama = aciklama;
        Tuketim = tuketim;
    }

    // DataGrid'de boş görünsün diye: tüketimi olmayan satırlarda "".
    public string TuketimMetni
    {
        get { return Tuketim == Enerji.Sifir ? "" : Tuketim.ToString(); }
    }
}
