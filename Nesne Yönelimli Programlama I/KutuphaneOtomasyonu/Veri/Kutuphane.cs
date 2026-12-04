using KutuphaneOtomasyonu.Modeller;

namespace KutuphaneOtomasyonu.Veri;

// Uygulamanın tek giriş noktası: veritabanını ve üç tablonun depolarını bir arada tutar.
// App bu nesneyi bir kez oluşturur, her forma constructor ile verir.
public class Kutuphane
{
    public Veritabani Veritabani { get; }
    public KitapDeposu Kitaplar { get; }
    public UyeDeposu Uyeler { get; }
    public OduncDeposu Oduncler { get; }

    public Kutuphane(string veritabaniDosyasi)
    {
        Veritabani = new Veritabani(veritabaniDosyasi);
        Kitaplar = new KitapDeposu(Veritabani);
        Uyeler = new UyeDeposu(Veritabani);
        Oduncler = new OduncDeposu(Veritabani);
    }

    public KutuphaneOzeti Ozet()
    {
        List<Kitap> kitaplar = Kitaplar.Listele();
        int uyeSayisi = Uyeler.Listele().Count;
        int oduncte = Oduncler.Listele(new RaporFiltresi(null, null, null, null, OduncDeposu.DurumOduncte, "")).Count;
        int gecikmis = Oduncler.Listele(new RaporFiltresi(null, null, null, null, OduncDeposu.DurumGecikmis, "")).Count;

        return new KutuphaneOzeti(kitaplar.Count, kitaplar.Sum(k => k.StokAdedi), uyeSayisi, oduncte, gecikmis);
    }
}
