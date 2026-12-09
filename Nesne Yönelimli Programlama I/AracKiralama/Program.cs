using System.Globalization;
using Avalonia;

namespace AracKiralama;

class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // Ücretler (3.750,00 TL) ve tarihler Türkçe biçimde görünsün (bilgisayarın dili ne olursa olsun).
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
