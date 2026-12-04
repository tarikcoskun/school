namespace KutuphaneOtomasyonu.Modeller;

// Tüm tablo kayıtlarının ortak atası: her kaydın bir numarası (Id) vardır.
// abstract: Varlik'tan doğrudan nesne üretilemez, sadece Kitap/Uye/Odunc üretilir.
public abstract class Varlik
{
    public int Id { get; set; }

    // Alt sınıflar bu constructor'ı ": base(id)" ile çağırır.
    protected Varlik(int id)
    {
        Id = id;
    }
}
