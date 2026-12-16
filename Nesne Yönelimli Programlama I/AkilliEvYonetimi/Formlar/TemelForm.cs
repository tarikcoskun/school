using Avalonia.Controls;
using AkilliEvYonetimi.Veri;
using Microsoft.Data.SqlClient;

namespace AkilliEvYonetimi.Formlar;

// Cihazlar, oda özeti ve kullanım logları formlarının ortak atası.
// Bu formlar ayrı pencere açmaz: ana penceredeki sekmelerin içinde gösterilir (UserControl).
// Hata yakalama / mesaj gösterme kodunu buradan miras alırlar.
public abstract class TemelForm : UserControl
{
    protected AkilliEv Ev { get; }

    protected override Type StyleKeyOverride => typeof(UserControl);

    protected TemelForm(AkilliEv ev)
    {
        Ev = ev;
    }

    // Sekme her seçildiğinde ana pencere çağırır (WinForms'taki Form_Load gibi):
    // başka sekmede yapılan değişiklikler burada da görünsün diye liste yeniden doldurulur.
    public abstract void FormAcildi();

    // Başka sekmeye geçilince veya pencere kapanırken ana pencere çağırır.
    // Elinde bırakılması gereken kaynak (zamanlayıcı, Dispose edilecek nesne) tutan form override eder.
    public virtual void FormGizlendi()
    {
    }

    // Mesaj kutularının bağlanacağı pencere: bu formu gösteren ana pencere.
    protected Window Sahip
    {
        get { return (Window)TopLevel.GetTopLevel(this)!; }
    }

    // Bir işlemi çalıştırır; iş kuralı, giriş ya da veritabanı hatası olursa mesaj gösterir.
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
        catch (SqlException ex)
        {
            await Mesaj.Goster(Sahip, "Veritabanı hatası:\n" + ex.Message, "SQL Server");
        }
        catch (Exception ex)
        {
            await Mesaj.Goster(Sahip, "Beklenmeyen bir hata oluştu:\n" + ex.Message, "Hata");
        }
        return false;
    }

    // NumericUpDown boşsa 0 kabul edilir.
    protected static double SayiAl(NumericUpDown kutu)
    {
        return (double)(kutu.Value ?? 0);
    }
}
