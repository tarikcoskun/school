using Avalonia.Controls;
using KutuphaneOtomasyonu.Veri;

namespace KutuphaneOtomasyonu.Formlar;

// Kitap, üye, ödünç ve rapor formlarının ortak atası.
// Bu formlar ayrı pencere açmaz: ana pencerenin içinde sayfa olarak gösterilir (UserControl).
// Her form Kutuphane nesnesini ve başlığını constructor ile alır;
// hata yakalama / mesaj gösterme kodunu buradan miras alır.
public abstract class TemelForm : UserControl
{
    protected Kutuphane Kutuphane { get; }

    // Ana penceredeki üst çubukta ve pencere başlığında gösterilir.
    public string Baslik { get; }

    protected override Type StyleKeyOverride => typeof(UserControl);

    protected TemelForm(Kutuphane kutuphane, string baslik)
    {
        Kutuphane = kutuphane;
        Baslik = baslik;
    }

    // Ana pencere bu formu gösterdiği anda çağırır (WinForms'taki Form_Load gibi).
    public abstract void FormAcildi();

    // Mesaj kutularının bağlanacağı pencere: bu formu gösteren ana pencere.
    protected Window Sahip
    {
        get { return (Window)TopLevel.GetTopLevel(this)!; }
    }

    // Bir işlemi çalıştırır; iş kuralı ya da giriş hatası olursa kullanıcıya mesaj gösterir.
    // İşlem başarılıysa true döner.
    protected async Task<bool> GuvenliCalistir(Action islem)
    {
        try
        {
            islem();
            return true;
        }
        catch (IslemHatasi ex)
        {
            await Mesaj.Goster(Sahip, ex.Message, "İşlem yapılamadı");
        }
        catch (ArgumentException ex)
        {
            await Mesaj.Goster(Sahip, ex.Message, "Hatalı giriş");
        }
        catch (Exception ex)
        {
            await Mesaj.Goster(Sahip, "Beklenmeyen bir hata oluştu:\n" + ex.Message, "Hata");
        }
        return false;
    }

    // NumericUpDown boşsa 0 kabul edilir.
    protected static int SayiAl(NumericUpDown kutu)
    {
        return (int)(kutu.Value ?? 0);
    }
}
