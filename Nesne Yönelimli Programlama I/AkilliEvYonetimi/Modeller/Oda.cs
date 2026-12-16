namespace AkilliEvYonetimi.Modeller;

public class Oda
{
    private string ad = "";

    public int Id { get; set; }

    public string Ad
    {
        get { return ad; }
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Oda adı boş olamaz.");
            ad = value.Trim();
        }
    }

    public int Kat { get; set; }

    // Odadaki cihazlar. Liste Isik, Termostat, Kamera nesnelerini birlikte tutar;
    // hepsi Cihaz olduğu için tek bir List<Cihaz>'a sığar.
    public List<Cihaz> Cihazlar { get; } = new List<Cihaz>();

    public Oda(string ad) : this(0, ad, 0)
    {
    }

    public Oda(int id, string ad, int kat)
    {
        Id = id;
        Ad = ad;
        Kat = kat;
    }

    public void CihazEkle(Cihaz cihaz)
    {
        cihaz.Oda = this;
        Cihazlar.Add(cihaz);
    }

    public int CihazSayisi()
    {
        return Cihazlar.Count;
    }

    // tur: "Isik", "Termostat" veya "Kamera"
    public int TurSayisi(string tur)
    {
        int sayi = 0;
        foreach (Cihaz c in Cihazlar)
        {
            if (c.Tur == tur) sayi++;
        }
        return sayi;
    }

    public int AcikCihazSayisi()
    {
        int sayi = 0;
        foreach (Cihaz c in Cihazlar)
        {
            if (c.Durum) sayi++;
        }
        return sayi;
    }

    // Çok şekillilik: c'nin ışık mı termostat mı olduğunu bilmeden AnlikGuc() çağrılır;
    // her nesne kendi sınıfındaki hesabı çalıştırır.
    public double ToplamAnlikGuc()
    {
        double toplam = 0;
        foreach (Cihaz c in Cihazlar)
        {
            toplam += c.AnlikGuc();
        }
        return toplam;
    }

    // ComboBox'larda görünen metin.
    public override string ToString()
    {
        return Ad;
    }
}
