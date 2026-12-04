using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using KutuphaneOtomasyonu.Formlar;
using KutuphaneOtomasyonu.Veri;

namespace KutuphaneOtomasyonu;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Veritabanı dosyası kullanıcının uygulama verileri klasöründe durur:
            //   macOS:   ~/Library/Application Support/KutuphaneOtomasyonu/kutuphane.db
            //   Windows: %LOCALAPPDATA%\KutuphaneOtomasyonu\kutuphane.db
            string klasor = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "KutuphaneOtomasyonu");
            Directory.CreateDirectory(klasor);

            Kutuphane kutuphane = new Kutuphane(Path.Combine(klasor, "kutuphane.db"));
            desktop.MainWindow = new Form1_AnaForm(kutuphane);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
