using AkilliEvYonetimi.Modeller;

namespace AkilliEvYonetimi.Veri;

public class LogDeposu
{
    private readonly VeriTabani vt;

    public LogDeposu(VeriTabani vt)
    {
        this.vt = vt;
    }

    // odaId / cihazId null ise filtre uygulanmaz. En yeni kayıt en üstte.
    public List<KullanimLogu> Listele(int? odaId = null, int? cihazId = null)
    {
        return vt.Oku("""
            SELECT TOP (1000) l.Id, l.CihazId, c.Ad, o.Ad, l.Tarih, l.Islem, l.Aciklama, l.TuketimKwh
            FROM KullanimLoglari l
            JOIN Cihazlar c ON c.Id = l.CihazId
            JOIN Odalar o   ON o.Id = c.OdaId
            WHERE (@odaId IS NULL OR c.OdaId = @odaId)
              AND (@cihazId IS NULL OR l.CihazId = @cihazId)
            ORDER BY l.Tarih DESC, l.Id DESC
            """,
            r => new KullanimLogu(
                r.GetInt32(0), r.GetInt32(1), r.GetString(2), r.GetString(3),
                r.GetDateTime(4), r.GetString(5), r.GetString(6), new Enerji((double)r.GetDecimal(7))),
            VeriTabani.P("@odaId", odaId),
            VeriTabani.P("@cihazId", cihazId));
    }
}
