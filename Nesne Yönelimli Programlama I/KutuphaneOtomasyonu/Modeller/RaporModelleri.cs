namespace KutuphaneOtomasyonu.Modeller;

// Rapor formundaki filtre seçimlerini tek bir nesnede toplar.
public class RaporFiltresi
{
    public DateTime? Baslangic { get; }
    public DateTime? Bitis { get; }
    public int? UyeId { get; }
    public string? Kategori { get; }
    public string? Durum { get; }   // null = tümü, "Ödünçte", "Gecikmiş", "İade edildi"
    public string Arama { get; }    // kitap adı / yazar içinde arama

    public RaporFiltresi(DateTime? baslangic, DateTime? bitis, int? uyeId, string? kategori, string? durum, string arama)
    {
        if (baslangic != null && bitis != null && baslangic > bitis)
            throw new ArgumentException("Başlangıç tarihi bitiş tarihinden sonra olamaz.");

        Baslangic = baslangic;
        Bitis = bitis;
        UyeId = uyeId;
        Kategori = kategori;
        Durum = durum;
        Arama = arama.Trim();
    }

    // Filtresiz (tüm kayıtlar) bir filtre nesnesi.
    public RaporFiltresi() : this(null, null, null, null, null, "")
    {
    }
}

// "En çok ödünç alınan kitaplar" listesindeki bir satır.
public class KitapIstatistik
{
    public int Sira { get; set; }
    public string KitapAdi { get; }
    public string Yazar { get; }
    public string Kategori { get; }
    public int OduncSayisi { get; }
    public double Oran { get; set; } // en çok okunana göre yüzde (çubuk için)

    public KitapIstatistik(string kitapAdi, string yazar, string kategori, int oduncSayisi)
    {
        KitapAdi = kitapAdi;
        Yazar = yazar;
        Kategori = kategori;
        OduncSayisi = oduncSayisi;
    }
}

// "En aktif üyeler" listesindeki bir satır.
public class UyeIstatistik
{
    public int Sira { get; set; }
    public string UyeAdSoyad { get; }
    public int OduncSayisi { get; }
    public int GecikmeSayisi { get; }
    public double Oran { get; set; }

    public UyeIstatistik(string uyeAdSoyad, int oduncSayisi, int gecikmeSayisi)
    {
        UyeAdSoyad = uyeAdSoyad;
        OduncSayisi = oduncSayisi;
        GecikmeSayisi = gecikmeSayisi;
    }
}

// "Kategori dağılımı" listesindeki bir satır.
public class KategoriIstatistik
{
    public string Kategori { get; }
    public int OduncSayisi { get; }
    public double Yuzde { get; }

    public string YuzdeMetni
    {
        get { return "%" + Yuzde.ToString("0.0"); }
    }

    public KategoriIstatistik(string kategori, int oduncSayisi, int toplam)
    {
        Kategori = kategori;
        OduncSayisi = oduncSayisi;
        Yuzde = toplam == 0 ? 0 : oduncSayisi * 100.0 / toplam;
    }
}

// Ana formdaki özet kartları.
public class KutuphaneOzeti
{
    public int KitapCesidi { get; }
    public int ToplamKopya { get; }
    public int UyeSayisi { get; }
    public int OduncteKitap { get; }
    public int GecikmisKitap { get; }

    public KutuphaneOzeti(int kitapCesidi, int toplamKopya, int uyeSayisi, int oduncteKitap, int gecikmisKitap)
    {
        KitapCesidi = kitapCesidi;
        ToplamKopya = toplamKopya;
        UyeSayisi = uyeSayisi;
        OduncteKitap = oduncteKitap;
        GecikmisKitap = gecikmisKitap;
    }
}
