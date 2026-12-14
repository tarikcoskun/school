import unittest
from hedef_hatali import siparis_tutari_hesapla

class TestSiparisTutariHesapla(unittest.TestCase):

    def test_normal_durum_kargo_ucretli(self):
        sonuc = siparis_tutari_hesapla(100, 2)
        self.assertAlmostEqual(sonuc, 249.90, places=2)

    def test_normal_durum_indirimli(self):
        sonuc = siparis_tutari_hesapla(500, 2, 10)
        self.assertAlmostEqual(sonuc, 949.90, places=2)

    def test_kargo_esiginde_tam_1000(self):
        sonuc = siparis_tutari_hesapla(1000, 1)
        self.assertAlmostEqual(sonuc, 1000.00, places=2)

    def test_kargo_esiginin_hemen_alti(self):
        sonuc = siparis_tutari_hesapla(999, 1)
        self.assertAlmostEqual(sonuc, 1048.90, places=2)

    def test_kargo_esiginin_hemen_ustu(self):
        sonuc = siparis_tutari_hesapla(1001, 1)
        self.assertAlmostEqual(sonuc, 1001.00, places=2)

    def test_sifir_indirim(self):
        sonuc = siparis_tutari_hesapla(200, 3, 0)
        self.assertAlmostEqual(sonuc, 649.90, places=2)

    def test_tam_yuz_indirim(self):
        sonuc = siparis_tutari_hesapla(100, 1, 100)
        self.assertAlmostEqual(sonuc, 49.90, places=2)

    def test_ondalikli_fiyat(self):
        sonuc = siparis_tutari_hesapla(99.90, 2)
        self.assertAlmostEqual(sonuc, 249.70, places=2)

    def test_buyuk_degerler(self):
        sonuc = siparis_tutari_hesapla(5000, 10, 5)
        self.assertAlmostEqual(sonuc, 47500.00, places=2)

    def test_hatali_fiyat_negatif(self):
        with self.assertRaises(ValueError):
            siparis_tutari_hesapla(-10, 1)

    def test_hatali_fiyat_sifir(self):
        with self.assertRaises(ValueError):
            siparis_tutari_hesapla(0, 1)

    def test_hatali_adet_sifir(self):
        with self.assertRaises(ValueError):
            siparis_tutari_hesapla(100, 0)

    def test_hatali_adet_negatif(self):
        with self.assertRaises(ValueError):
            siparis_tutari_hesapla(100, -2)

    def test_gecersiz_indirim_negatif(self):
        with self.assertRaises(ValueError):
            siparis_tutari_hesapla(100, 1, -5)

    def test_gecersiz_indirim_fazla(self):
        with self.assertRaises(ValueError):
            siparis_tutari_hesapla(100, 1, 101)


if __name__ == "__main__":
    unittest.main()
