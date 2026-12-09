using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AracKiralama;

// WinForms'taki MessageBox'ın karşılığı. Avalonia'da hazır mesaj kutusu olmadığı için
// aynı işi gören küçük bir pencere: solda simge, ortada metin, altta Tamam ya da Evet / Hayır.
public class Mesaj : Window
{
    public enum Tur { Bilgi, Uyari, Hata, Soru }

    private readonly Button btnTamam;

    private Mesaj(string metin, string baslik, Tur tur)
    {
        Title = baslik;
        SizeToContent = SizeToContent.WidthAndHeight;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        MinWidth = 360;
        MaxWidth = 540;

        // Simge: renkli daire içinde i / ! / × / ?
        string isaret = "i";
        string renk = "#1565C0";
        switch (tur)
        {
            case Tur.Uyari:
                isaret = "!";
                renk = "#E08A00";
                break;
            case Tur.Hata:
                isaret = "×";
                renk = "#C62828";
                break;
            case Tur.Soru:
                isaret = "?";
                break;
        }

        Border simge = new Border
        {
            Width = 34,
            Height = 34,
            CornerRadius = new CornerRadius(17),
            Background = Brush.Parse(renk),
            VerticalAlignment = VerticalAlignment.Top,
            Child = new TextBlock
            {
                Text = isaret,
                Foreground = Brushes.White,
                FontSize = 19,
                FontWeight = FontWeight.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            },
        };

        TextBlock yazi = new TextBlock
        {
            Text = metin,
            TextWrapping = TextWrapping.Wrap,
            FontSize = 14,
            Margin = new Thickness(14, 6, 0, 0),
        };

        StackPanel butonlar = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
        };

        bool evetHayir = tur == Tur.Soru;
        btnTamam = new Button { Content = evetHayir ? "Evet" : "Tamam", MinWidth = 84, IsDefault = true };
        btnTamam.Classes.Add("birincil");
        btnTamam.Click += (_, _) => Close(true);
        butonlar.Children.Add(btnTamam);

        if (evetHayir)
        {
            Button btnHayir = new Button { Content = "Hayır", MinWidth = 84, IsCancel = true };
            btnHayir.Classes.Add("ikincil");
            btnHayir.Click += (_, _) => Close(false);
            butonlar.Children.Add(btnHayir);
        }

        DockPanel ust = new DockPanel();
        DockPanel.SetDock(simge, Dock.Left);
        ust.Children.Add(simge);
        ust.Children.Add(yazi);

        Content = new StackPanel
        {
            Margin = new Thickness(20),
            Spacing = 20,
            Children = { ust, butonlar },
        };

        Opened += (_, _) => btnTamam.Focus();
    }

    // MessageBox.Show(...) gibi: kullanıcı Tamam'a basana kadar bekler.
    public static async Task Goster(Window sahip, string metin, string baslik, Tur tur = Tur.Bilgi)
    {
        await new Mesaj(metin, baslik, tur).ShowDialog<bool>(sahip);
    }

    // Evet / Hayır sorusu: Evet'e basılırsa true döner.
    public static async Task<bool> Onayla(Window sahip, string metin, string baslik)
    {
        return await new Mesaj(metin, baslik, Tur.Soru).ShowDialog<bool>(sahip);
    }
}
