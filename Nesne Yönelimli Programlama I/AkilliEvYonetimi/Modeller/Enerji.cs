using System.Globalization;

namespace AkilliEvYonetimi.Modeller;

// Bir enerji miktarı (kilovatsaat). Operatörler yeniden tanımlandığı için
// enerjiler sayı gibi toplanıp karşılaştırılabilir:  toplam = toplam + logEnerjisi;  if (a > b) ...
public class Enerji
{
    public double Kwh { get; }

    public Enerji(double kwh)
    {
        if (kwh < 0)
            throw new ArgumentException("Enerji negatif olamaz.");
        Kwh = kwh;
    }

    public static readonly Enerji Sifir = new Enerji(0);

    // watt × saat / 1000 = kWh
    public static Enerji Hesapla(double watt, TimeSpan sure)
    {
        return new Enerji(watt * sure.TotalHours / 1000.0);
    }

    // ---- Aritmetik operatörler ----

    public static Enerji operator +(Enerji a, Enerji b)
    {
        return new Enerji(a.Kwh + b.Kwh);
    }

    // Fark negatif çıkarsa sıfır kabul edilir.
    public static Enerji operator -(Enerji a, Enerji b)
    {
        return new Enerji(Math.Max(0, a.Kwh - b.Kwh));
    }

    // Ör. saatlik tüketim × 24 = günlük tüketim
    public static Enerji operator *(Enerji a, double carpan)
    {
        return new Enerji(a.Kwh * carpan);
    }

    // ---- Karşılaştırma operatörleri (çiftler hâlinde tanımlanmak zorunda) ----

    public static bool operator >(Enerji a, Enerji b)
    {
        return a.Kwh > b.Kwh;
    }

    public static bool operator <(Enerji a, Enerji b)
    {
        return a.Kwh < b.Kwh;
    }

    public static bool operator >=(Enerji a, Enerji b)
    {
        return a.Kwh >= b.Kwh;
    }

    public static bool operator <=(Enerji a, Enerji b)
    {
        return a.Kwh <= b.Kwh;
    }

    // == ve != yeniden tanımlanınca Equals ve GetHashCode da aynı mantıkla yazılmalı.
    public static bool operator ==(Enerji? a, Enerji? b)
    {
        if (a is null || b is null) return a is null && b is null;
        return Math.Abs(a.Kwh - b.Kwh) < 0.0005;   // 3 basamak hassasiyet (veritabanı DECIMAL(10,3))
    }

    public static bool operator !=(Enerji? a, Enerji? b)
    {
        return !(a == b);
    }

    public override bool Equals(object? obj)
    {
        return obj is Enerji diger && this == diger;
    }

    public override int GetHashCode()
    {
        return Math.Round(Kwh, 3).GetHashCode();
    }

    public override string ToString()
    {
        return Kwh.ToString("0.000", CultureInfo.CurrentCulture) + " kWh";
    }
}
