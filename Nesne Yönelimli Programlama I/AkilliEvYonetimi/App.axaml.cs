using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using AkilliEvYonetimi.Formlar;
using AkilliEvYonetimi.Veri;

namespace AkilliEvYonetimi;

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
            desktop.MainWindow = new Form1_AnaForm(new AkilliEv(new VeriTabani(VeriTabani.VarsayilanBaglanti)));
        }

        base.OnFrameworkInitializationCompleted();
    }
}
