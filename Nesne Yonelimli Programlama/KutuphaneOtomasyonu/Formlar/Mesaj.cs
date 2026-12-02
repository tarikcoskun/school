using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace KutuphaneOtomasyonu.Formlar;

// Avalonia'da WinForms'taki MessageBox yok; aynı işi gören küçük bir pencere.
public class Mesaj : Window
{
    private readonly Button btnTamam;

    // evetHayir true ise "Evet / Hayır", değilse sadece "Tamam" butonu gösterilir.
    public Mesaj(string metin, string baslik, bool evetHayir)
    {
        Title = baslik;
        SizeToContent = SizeToContent.WidthAndHeight;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        MinWidth = 320;
        MaxWidth = 520;

        var butonlar = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
        };

        btnTamam = new Button { Content = evetHayir ? "Evet" : "Tamam", MinWidth = 80, IsDefault = true };
        btnTamam.Click += (_, _) => Close(true);
        butonlar.Children.Add(btnTamam);

        if (evetHayir)
        {
            var btnHayir = new Button { Content = "Hayır", MinWidth = 80, IsCancel = true };
            btnHayir.Click += (_, _) => Close(false);
            butonlar.Children.Add(btnHayir);
        }

        Content = new StackPanel
        {
            Margin = new Thickness(20),
            Spacing = 18,
            Children =
            {
                new TextBlock { Text = metin, TextWrapping = TextWrapping.Wrap, FontSize = 14 },
                butonlar,
            },
        };

        Opened += (_, _) => btnTamam.Focus();
    }

    public static async Task Goster(Window sahip, string metin, string baslik = "Bilgi")
    {
        await new Mesaj(metin, baslik, false).ShowDialog<bool>(sahip);
    }

    public static async Task<bool> Onayla(Window sahip, string metin, string baslik = "Onay")
    {
        return await new Mesaj(metin, baslik, true).ShowDialog<bool>(sahip);
    }
}
