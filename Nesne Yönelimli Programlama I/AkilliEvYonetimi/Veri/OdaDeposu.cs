using AkilliEvYonetimi.Modeller;

namespace AkilliEvYonetimi.Veri;

public class OdaDeposu
{
    private readonly VeriTabani vt;

    public OdaDeposu(VeriTabani vt)
    {
        this.vt = vt;
    }

    public List<Oda> Listele()
    {
        return vt.Oku(
            "SELECT Id, Ad, Kat FROM Odalar ORDER BY Kat, Ad",
            r => new Oda(r.GetInt32(0), r.GetString(1), r.GetInt32(2)));
    }

    // Her oda için: cihaz sayıları ve anlık güç Oda nesnesinden (C# tarafında, çok şekillilikle),
    // toplam tüketim ise loglardan SQL ile hesaplanır.
    public List<OdaOzeti> Ozet(CihazDeposu cihazlar)
    {
        List<Oda> odalar = Listele();
        Dictionary<int, Oda> odaSozlugu = odalar.ToDictionary(o => o.Id);
        foreach (Cihaz c in cihazlar.Listele())
        {
            odaSozlugu[c.Oda.Id].CihazEkle(c);
        }

        Dictionary<int, Enerji> tuketimler = new Dictionary<int, Enerji>();
        vt.Oku("""
            SELECT o.Id, ISNULL(SUM(l.TuketimKwh), 0)
            FROM Odalar o
            LEFT JOIN Cihazlar c        ON c.OdaId = o.Id
            LEFT JOIN KullanimLoglari l ON l.CihazId = c.Id
            GROUP BY o.Id
            """,
            r => tuketimler[r.GetInt32(0)] = new Enerji((double)r.GetDecimal(1)));

        var ozetler = new List<OdaOzeti>();
        foreach (Oda oda in odalar)
        {
            ozetler.Add(new OdaOzeti(oda, tuketimler.GetValueOrDefault(oda.Id, Enerji.Sifir)));
        }

        // En çok tüketen odayı Enerji'nin > operatörüyle bul.
        OdaOzeti? enCok = null;
        foreach (OdaOzeti o in ozetler)
        {
            if (enCok == null || o.ToplamTuketim > enCok.ToplamTuketim) enCok = o;
        }
        if (enCok != null && enCok.ToplamTuketim > Enerji.Sifir) enCok.EnCokTuketen = true;

        return ozetler;
    }
}
