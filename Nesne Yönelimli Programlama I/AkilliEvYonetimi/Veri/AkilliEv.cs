namespace AkilliEvYonetimi.Veri;

// Formların kullandığı tek giriş noktası: veritabanı ve tüm depolar.
public class AkilliEv
{
    public VeriTabani VeriTabani { get; }
    public OdaDeposu Odalar { get; }
    public CihazDeposu Cihazlar { get; }
    public LogDeposu Loglar { get; }

    public AkilliEv(VeriTabani veriTabani)
    {
        VeriTabani = veriTabani;
        Odalar = new OdaDeposu(veriTabani);
        Cihazlar = new CihazDeposu(veriTabani);
        Loglar = new LogDeposu(veriTabani);
    }
}
