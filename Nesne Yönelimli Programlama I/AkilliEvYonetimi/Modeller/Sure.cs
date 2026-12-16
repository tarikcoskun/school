namespace AkilliEvYonetimi.Modeller;

// Süreleri loglarda ve ekranda okunur yazmak için: "45 saniye", "12 dakika", "3 saat 20 dakika".
public static class Sure
{
    public static string Metin(TimeSpan sure)
    {
        if (sure.TotalMinutes < 1) return (int)sure.TotalSeconds + " saniye";
        if (sure.TotalHours < 1) return (int)sure.TotalMinutes + " dakika";

        string metin = (int)sure.TotalHours + " saat";
        if (sure.Minutes > 0) metin += " " + sure.Minutes + " dakika";
        return metin;
    }
}
