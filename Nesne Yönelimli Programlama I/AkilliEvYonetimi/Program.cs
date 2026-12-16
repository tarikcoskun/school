using System.Globalization;
using Avalonia;

namespace AkilliEvYonetimi;

class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // Sayılar (0,128 kWh) ve tarihler Türkçe biçimde görünsün (bilgisayarın dili ne olursa olsun).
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
