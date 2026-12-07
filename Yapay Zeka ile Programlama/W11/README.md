# W11 – Yapay Zekâ Destekli Kurumsal RAG Bilgi Sistemi

Kurgusal bir şirketin iç yönetmeliği (`kurum_belgesi.txt`) üzerinde çalışan soru-cevap sistemi.
Soru doğrudan modele gönderilmez: önce belgede arama yapılır, en ilgili en fazla 3 parça seçilir
ve yalnızca bu parçalar bağlam olarak Gemini'ye verilir.

## Dosyalar

| Dosya | Açıklama |
|---|---|
| `rag.py` | Kaynak kod (retrieval + generation + log) |
| `kurum_belgesi.txt` | Kurum belgesi: 6 bölüm, 21 madde |
| `rag_log.txt` | Sorgu geçmişi (tarih/saat, soru, kullanılan parçalar, cevap) |
| `test_raporu.md` | 6 belge içi + 4 belge dışı test sorusunun sonuçları |

## Çalıştırma

API anahtarı kodda yer almaz; ders klasörünün kökündeki `.env` dosyasından okunur
(`.env.example` şablonundaki `GEMINI_API_KEY` alanını doldurun).

Etkileşimli mod (çıkmak için `q`):

```bash
uv run python W11/rag.py
```

Test sorularını çalıştırıp `test_raporu.md` üretmek için:

```bash
uv run python W11/rag.py --test
```

## Nasıl çalışır?

1. **`belgeyi_parcala()`**: Belgedeki her madde bir parçadır; `# Başlık` satırları parçanın bölüm adı olur.
2. **`kelimelere_ayir()`**: Türkçe kurallarına uygun küçük harfe çevirir (`I→ı`, `İ→i`), noktalamayı
   temizler, soru kelimelerini ve bağlaçları atar, her kelimenin ilk 4 harfini kök olarak alır
   (ör. `personelin`, `personellerin` → `pers`).
3. **`benzerlik_hesapla()`**: Soru ile parça arasında **TF-IDF + kosinüs benzerliği** (0–1 arası).
4. **`ilgili_parcalari_getir()`**: Parçaları puana göre sıralar; puanı 0.10'un veya en iyi puanın
   %40'ının altında kalanları eler, en fazla 3 parça döndürür. Hiç parça kalmazsa Gemini'ye istek
   gönderilmez ve doğrudan "Bu bilgi kurum belgesinde bulunmamaktadır." cevabı verilir.
5. **`geminiye_sor()`**: Sistem kuralları + numaralı parçalar + soru Gemini'ye gönderilir
   (`temperature=0`). Sistem mesajı modelin yalnızca bağlamı kullanmasını, yetersizse sabit
   "bilgi yok" cümlesini yazmasını ve kullandığı parça numaralarını belirtmesini ister.
6. **`sorguyu_kaydet()`**: Her sorgu `rag_log.txt` dosyasına eklenir.
7. **`rag_sistemi_calistir()`**: Başlığı, toplam parça sayısını, seçilen parçaları ve puanlarını,
   cevabı ekrana yazar. API hataları (`errors.APIError`) ve beklenmeyen hatalar `try/except` ile
   yakalanıp anlaşılır mesaj olarak gösterilir.

## Kullanılan model ve kütüphaneler

- Model: `gemini-3.5-flash-lite`
- `google-genai` 2.28.0
- `python-dotenv` 1.2.4
- Python 3.13; benzerlik hesabı için ek kütüphane kullanılmadı (`math`, `re`, `collections`).

## Ek özellikler

- Basit kelime eşleşmesi yerine TF-IDF + kosinüs benzerliği
- Cevabın yanında kaynak parça numarası
- API anahtarının ortam değişkeninden okunması
- Otomatik test modu (`--test`) ve Markdown test raporu
