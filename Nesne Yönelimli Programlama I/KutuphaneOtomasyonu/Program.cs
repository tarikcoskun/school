using System.Globalization;
using Avalonia;

namespace KutuphaneOtomasyonu;

class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // Tarihler, gün/ay adları ve takvim Türkçe görünsün (bilgisayarın dili ne olursa olsun).
        CultureInfo turkce = new CultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = turkce;
        CultureInfo.DefaultThreadCurrentUICulture = turkce;

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
