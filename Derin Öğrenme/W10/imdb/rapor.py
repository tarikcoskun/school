"""deney_sonuclari.csv, egitim_gecmisi.csv, ornek_tahminler.csv ve grafiklerden Word raporunu (Rapor.docx) üretir.

Sıra: `uv run imdb_deneyler.py`, sonra `uv run rapor.py`.
Yorumlar (YORUMLAR) seed 29 ve varsayılan ayarlarla elde edilen sonuçlara göre yazılmıştır;
deneyler farklı ayarlarla tekrar çalıştırılırsa yorumlar da güncellenmelidir.
"""

import math
from pathlib import Path

import pandas as pd
from docx import Document
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Pt, RGBColor

KLASOR = Path(__file__).resolve().parent
OUTPUT = KLASOR / "Rapor.docx"
TITLE = "IMDB Film Yorumlarında Duygu Analizi: Parametrelerin Model Başarısına Etkisi"
AUTHOR = "Tarık Coşkun"
FONT = "Calibri"
GIRIS = [
    "Bu çalışmada IMDB film yorumlarının olumlu mu olumsuz mu olduğu bir sinir ağıyla tahmin edilmiştir (ikili "
    "sınıflandırma). Veri olarak Kaggle'daki 50.000 yorumluk \"IMDB Dataset of 50K Movie Reviews\" (IMDB Dataset.csv) "
    "kullanılmıştır. Her satırda yorum metni (review) ve etiketi (sentiment: positive / negative) vardır.",
    "Ön işleme: Aynı yorum hem eğitim hem test verisine düşmesin diye 418 tekrar eden yorum silinmiş, geriye 49.582 yorum "
    "kalmıştır (24.884 olumlu, 24.698 olumsuz; veri dengelidir). Yorumlardaki <br /> gibi HTML etiketleri temizlenmiş, "
    "etiketler olumlu = 1, olumsuz = 0 olarak kodlanmıştır. Veri sınıf oranı korunarak %64 eğitim (31.732), %16 doğrulama "
    "(7.933) ve %20 test (9.917) olarak ayrılmıştır. Metinler Keras TextVectorization katmanıyla küçük harfe çevrilip "
    "noktalamadan arındırılmış ve kelime indekslerinden oluşan sabit uzunlukta dizilere dönüştürülmüştür. Sözlük yalnızca "
    "eğitim verisinden çıkarılmıştır; doğrulama ve test verisi modele hiç gösterilmemiştir.",
    "Model, derste kullanılan multi-hot (kelime var/yok) yaklaşımı yerine her kelimeyi 32 boyutlu bir vektörle temsil eden "
    "bir Embedding katmanıyla başlar. Yorumdaki kelime vektörlerinin ortalaması alınır (GlobalAveragePooling1D), sonra 16 "
    "nöronlu ReLU katmanı, Dropout ve sigmoid çıkış nöronu gelir. Çıkış, yorumun olumlu olma olasılığıdır; 0,5 ve üzeri "
    "olumlu kabul edilir. Doldurma (padding) sıfırları ortalamaya katılmaz (mask_zero=True).",
    "Model 10 epoch eğitilmiş, ancak test için doğrulama kaybının en düşük olduğu epoch'un ağırlıkları kullanılmıştır. "
    "Rastgele başlangıç ağırlıklarından gelen farkın parametrenin etkisi sanılmaması için her deney 3 farklı seed "
    "(29, 30, 31) ile tekrarlanmış ve ortalaması alınmıştır. Veri ayrımı bütün deneylerde aynıdır (seed 29). Başarı "
    "accuracy, precision, recall, specificity, F1 ve AUC ölçütleriyle test verisinde ölçülmüştür.",
]

AYARLAR = [
    ["Mimari", "Embedding(vocab_size, 32) → GlobalAveragePooling1D → Dense(16, ReLU) → Dropout(0,3) → Dense(1, sigmoid)"],
    ["Kayıp fonksiyonu", "binary_crossentropy (ikili çapraz entropi)"],
    ["Optimizer", "Adam"],
    ["Epoch / batch size", "10 / 64"],
    ["Temel (baseline) ayarlar", "max_len = 200, lr = 0,001, vocab_size = 10.000"],
    ["Seed", "Veri ayrımı 29; model başlangıcı 29, 30, 31 (3 tekrar)"],
    ["Ağırlık seçimi", "En düşük doğrulama kaybındaki epoch (EarlyStopping, restore_best_weights)"],
]

YORUMLAR = {
    "baseline": [
        "Temel model test verisindeki yorumların %87,68'ini doğru sınıflandırmıştır. Üç seed arasındaki fark çok küçüktür "
        "(± 0,08 puan); yani sonuç rastgele başlangıca bağlı değildir. AUC = 0,9497 olması, modelin olumlu ve olumsuz "
        "yorumları olasılık sırasına göre de iyi ayırdığını gösterir.",
        "Recall (%89,46), specificity'den (%85,90) yüksektir: model olumlu yorumları olumsuzlardan daha iyi yakalıyor. "
        "Şekil 1'deki karışıklık matrisinde de 707 olumsuz yorum olumlu sanılmış (FP), buna karşılık 522 olumlu yorum "
        "olumsuz sanılmıştır (FN). Model, kararsız kaldığı yorumlarda olumlu tarafa kaymaktadır.",
        "Eğitim eğrilerinde doğrulama kaybı 3. epochta en düşük değerine (0,295) iniyor, sonra her epochta yükselerek "
        "10. epochta 0,435'e çıkıyor. Aynı sürede eğitim accuracy'si %90,3'ten %96,2'ye çıkarken doğrulama accuracy'si "
        "%87,6'dan %85,8'e düşüyor. Model 3. epochtan sonra eğitim verisini ezberlemeye başlamıştır. Test sonuçlarının "
        "en düşük doğrulama kaybındaki ağırlıklarla alınması bu yüzden önemlidir.",
    ],
    "max_len": [
        "En büyük etkiyi yorum uzunluğu yapmıştır. max_len = 50 ile accuracy %78,70'e düşmüş (baseline'dan 9 puan "
        "düşük), 500 ile %89,67'ye çıkmıştır (2 puan yüksek). Bütün deneyler içinde en iyi sonuç max_len = 500'dür; "
        "precision, recall, specificity, F1 ve AUC'nin hepsi de birlikte yükselmiştir.",
        "Bunun nedeni veride görülebilir: yorumların ortalama uzunluğu 229, ortancası 172 kelimedir. 50 kelimelik sınırda "
        "yorumların %97'si kırpılmakta ve model çoğu yorumun yalnızca girişini görmektedir. Film yorumlarında asıl "
        "yargı genellikle sonda yazıldığı için (\"...but overall it was a waste of time\") bu bilgi kaybolur. 200 "
        "kelimede yorumların %40'ı, 500 kelimede ise yalnızca %8'i kırpılmaktadır.",
        "max_len = 50 modeli ezberlemeye de en erken başlayanıdır: en düşük doğrulama kaybına 2. epochta ulaşmış ve 10. "
        "epochta eğitim (%90,7) ile doğrulama (%77,2) accuracy'si arasındaki fark 13,5 puana açılmıştır. Uzunluğu "
        "artırmanın bedeli ise hesaplama süresidir: girdi 2,5 kat uzun olduğu için eğitim de daha uzun sürmüştür.",
    ],
    "lr": [
        "Öğrenme oranında en iyi sonucu baseline değeri (0,001) vermiştir. İki uç değer de farklı nedenlerle daha "
        "kötüdür ve bu fark kayıp eğrilerinde açıkça görülür (Şekil 2, orta sütun).",
        "lr = 0,0001 ile model çok yavaş öğrenmiştir: doğrulama kaybı 10 epoch boyunca düzenli olarak azalmış ve en iyi "
        "epoch son epoch (10.) olmuştur. Eğitim ve doğrulama accuracy'leri neredeyse aynıdır (%86,6 ve %86,3), yani ezberleme "
        "yoktur; model henüz öğrenmesini bitirmemiştir. Test accuracy'si %85,98 ile baseline'ın 1,7 puan altındadır. Bu "
        "değer daha fazla epochla muhtemelen baseline'a yaklaşırdı, ancak aynı sonuç için 10 kat daha küçük adımlarla "
        "çok daha uzun eğitim gerekir.",
        "lr = 0,01 ile tersi olmuştur: model en iyi hâline ilk epochta ulaşmış, doğrulama kaybı 2. epochtan itibaren "
        "yükselmiş ve 10. epochta 0,648'e çıkmıştır (bütün deneylerin en yükseği). Doğrulama accuracy'si de düzgün "
        "değil, inip çıkarak değişmektedir (4. epochta %84,2, 7. epochta %86,0). Büyük adımlar ağırlıkları en iyi "
        "noktanın çevresinde savurmakta ve model hızla ezberlemektedir. Yine de en iyi epochun ağırlıkları "
        "kullanıldığı için test accuracy'si (%87,11) baseline'a yakın kalmıştır; erken durdurma olmasaydı fark çok "
        "daha büyük olurdu.",
    ],
    "vocab_size": [
        "Sözlük 1.000 kelimeye indirildiğinde accuracy %83,96'ya düşmüştür (baseline'dan 3,7 puan düşük). Bu modelde "
        "eğitim ve doğrulama accuracy'leri birbirine çok yakındır (%85,7 ve %84,3) ve kayıp 4. epochtan sonra hemen "
        "hemen sabit kalmıştır. Yani sorun ezberleme değil, yetersiz öğrenmedir: 'mediocre' (1.565.), "
        "'pointless' (1.148.) ve 'unwatchable' (3.901. sıradaki kelime) gibi duygu taşıyan ama çok sık geçmeyen kelimeler sözlüğe girmediği için model bunları "
        "tek bir 'bilinmeyen' belirteci olarak görmektedir.",
        "Sözlük 30.000 kelimeye çıkarıldığında accuracy yalnızca 0,44 puan artmıştır (%88,12). Sözlük 3 katına çıkınca "
        "Embedding katmanının parametre sayısı da 320.000'den 960.000'e çıkmıştır. Fazladan eklenen kelimeler çoğunlukla "
        "nadir kelimeler ve özel isimlerdir; model bunları eğitim yorumlarını ezberlemek için kullanmıştır. Bütün "
        "deneyler içinde en güçlü ezberleme buradadır: 10. epochta eğitim accuracy'si %99,2'ye, eğitim kaybı 0,037'ye "
        "inmiş, doğrulama kaybı ise 0,561'e çıkmıştır. Seedler arasındaki fark da diğer deneylerin yaklaşık 4 katıdır "
        "(± 0,34 puan).",
        "Sonuç olarak sözlük boyutunun belli bir noktadan sonra katkısı azalmaktadır: 1.000'den 10.000'e çıkmak 3,7 puan, "
        "10.000'den 30.000'e çıkmak ise 0,44 puan kazandırmıştır.",
    ],
    "genel": [
        "Accuracy'yi en çok yorum uzunluğu (max_len) etkilemiştir: 50 ile 500 arasındaki fark 11 puandır. Modelin yorumun "
        "tamamını görmesi, duygu analizinde en önemli etkendir. En iyi sonuç max_len = 500 ile alınmıştır (accuracy "
        "%89,67, F1 0,899, AUC 0,961).",
        "Öğrenme oranı, ulaşılan sonuçtan çok eğitimin nasıl ilerlediğini değiştirmiştir: küçük değer yavaş ve ezberlemeden "
        "öğrenmiş, büyük değer hemen en iyi noktasına ulaşıp sonra hızla ezberlemiştir. 10 epochluk bu düzende 0,001 en "
        "dengeli değerdir.",
        "Sözlük boyutunun çok küçük olması öğrenmeyi sınırlamış, çok büyük olması ise ezberlemeyi artırmıştır. 10.000 "
        "kelime ile 30.000 kelime arasındaki fark küçüktür.",
        "Bütün deneylerde model birkaç epoch sonra ezberlemeye başlamıştır (lr = 0,0001 ve vocab_size = 1.000 hariç). Bu "
        "yüzden testte doğrulama kaybının en düşük olduğu epochun ağırlıklarının kullanılması (erken durdurma) sonuçları "
        "korumuştur. Ezberlemeyi azaltmak için Dropout oranı artırılabilir veya L2 düzenlileştirme eklenebilir.",
        "Her deney 3 seed ile tekrarlandığından sonuçların güvenilirliği de görülebilmektedir: standart sapmalar 0,06–0,34 "
        "puan arasındadır. Farkların çoğu (1,7 ile 11 puan) bu değerlerden çok büyük olduğu için parametrelerin "
        "kendisinden kaynaklanmaktadır. vocab_size = 30.000'in baseline'a göre kazancı (0,44 puan) ise kendi seed sapmasına "
        "(± 0,34) yakındır; bu küçük iyileşmenin kesin olduğu söylenemez.",
    ],
    "ornek": [
        "Açıkça olumlu ve olumsuz cümleler neredeyse kesin olasılıklarla (1,00 ve 0,00) doğru sınıflandırılmıştır. "
        "\"but\" ile yön değiştiren dördüncü cümle de doğru tahmin edilmiştir (0,96), çünkü 'surprisingly' ve "
        "'great' kelimelerinin olumlu etkisi 'boring' kelimesinden daha güçlüdür.",
        "\"The movie was not good at all\" cümlesi doğru sınıflandırılmış, ama olasılık 0,39 ile karar sınırına "
        "yakındır. Model kelime vektörlerinin ortalamasını aldığı için kelimelerin sırasını görmez; 'not' kelimesinin "
        "'good' kelimesini olumsuzladığını anlayamaz, yalnızca iki kelimenin ayrı ayrı etkisini toplar. Kelime sırasını "
        "kullanan LSTM veya 1B evrişim (Conv1D) katmanları bu tür cümlelerde daha başarılı olacaktır.",
    ],
}


# --------------------------------------------------------------------------- biçim yardımcıları


def fmt_sig(v, digits=4):
    if v is None or not math.isfinite(v):
        return "NaN"
    if v == 0:
        return "0"
    exp = math.floor(math.log10(abs(v)))
    decimals = max(digits - 1 - exp, 0)
    return f"{v:.{decimals}f}"


def fmt_r2(v):
    return "NaN" if v is None or not math.isfinite(v) else f"{v:.6f}"


def set_cell_shading(cell, fill):
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:val"), "clear")
    shd.set(qn("w:color"), "auto")
    shd.set(qn("w:fill"), fill)
    tc_pr.append(shd)


def set_repeat_header(row):
    tr_pr = row._tr.get_or_add_trPr()
    el = OxmlElement("w:tblHeader")
    el.set(qn("w:val"), "true")
    tr_pr.append(el)


def keep_row_together(row):
    tr_pr = row._tr.get_or_add_trPr()
    el = OxmlElement("w:cantSplit")
    el.set(qn("w:val"), "true")
    tr_pr.append(el)


def write_cell(cell, text, bold=False, align=WD_ALIGN_PARAGRAPH.CENTER, size=10):
    cell.text = ""
    p = cell.paragraphs[0]
    p.alignment = align
    p.paragraph_format.space_before = Pt(2)
    p.paragraph_format.space_after = Pt(2)
    p.paragraph_format.keep_with_next = True
    run = p.add_run(text)
    run.bold = bold
    run.font.size = Pt(size)


def set_table_borders(table, color="808080", size=4):
    tbl_pr = table._tbl.tblPr
    borders = OxmlElement("w:tblBorders")
    for edge in ("top", "left", "bottom", "right", "insideH", "insideV"):
        el = OxmlElement(f"w:{edge}")
        el.set(qn("w:val"), "single")
        el.set(qn("w:sz"), str(size))
        el.set(qn("w:space"), "0")
        el.set(qn("w:color"), color)
        borders.append(el)
    # şema sırası: tblBorders, shd / tblLayout / tblCellMar / tblLook öğelerinden önce gelmeli
    successors = {qn(f"w:{t}") for t in ("shd", "tblLayout", "tblCellMar", "tblLook", "tblCaption", "tblDescription")}
    nxt = next((child for child in tbl_pr if child.tag in successors), None)
    if nxt is not None:
        nxt.addprevious(borders)
    else:
        tbl_pr.append(borders)


def add_table(doc, header, rows, widths, bold_rows=()):
    table = doc.add_table(rows=1 + len(rows), cols=len(header))
    table.style = "Table Grid"
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    table.autofit = False
    set_table_borders(table)
    for col, w in zip(table.columns, widths):
        col.width = Cm(w)
    for i, text in enumerate(header):
        cell = table.rows[0].cells[i]
        write_cell(cell, text, bold=True, align=WD_ALIGN_PARAGRAPH.LEFT)
        set_cell_shading(cell, "D9E2F3")
    set_repeat_header(table.rows[0])
    for r, values in enumerate(rows, start=1):
        keep_row_together(table.rows[r])
        for i, text in enumerate(values):
            align = WD_ALIGN_PARAGRAPH.LEFT
            write_cell(table.rows[r].cells[i], text, bold=(r - 1) in bold_rows, align=align)
    for row in table.rows:
        for cell, w in zip(row.cells, widths):
            cell.width = Cm(w)
    # son satırın paragrafı bir sonraki elemana bağlanmasın
    for cell in table.rows[-1].cells:
        cell.paragraphs[0].paragraph_format.keep_with_next = False
    return table


def add_paragraph(doc, text="", bold_prefix=None, italic=False, align=None, size=None, space_after=6, keep_next=False):
    p = doc.add_paragraph()
    if bold_prefix:
        p.add_run(bold_prefix).bold = True
    run = p.add_run(text)
    run.italic = italic
    if size:
        run.font.size = Pt(size)
    if align is not None:
        p.alignment = align
    p.paragraph_format.space_after = Pt(space_after)
    p.paragraph_format.keep_with_next = keep_next
    return p


def add_bullet(doc, text, bold_prefix=None):
    p = doc.add_paragraph(style="List Bullet")
    if bold_prefix:
        p.add_run(bold_prefix).bold = True
    p.add_run(text)
    p.paragraph_format.space_after = Pt(2)
    return p


def add_figure(doc, path, caption, width_cm=16):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.keep_with_next = True
    p.paragraph_format.space_after = Pt(2)
    p.add_run().add_picture(path, width=Cm(width_cm))
    add_paragraph(doc, caption, italic=True, align=WD_ALIGN_PARAGRAPH.CENTER, size=9, space_after=10)


def setup_document():
    doc = Document()
    section = doc.sections[0]
    section.page_width, section.page_height = Cm(21.0), Cm(29.7)
    section.top_margin = Cm(1.5)
    section.bottom_margin = section.left_margin = section.right_margin = Cm(2.5)

    normal = doc.styles["Normal"]
    normal.font.name = FONT
    normal.font.size = Pt(11)
    normal.element.rPr.rFonts.set(qn("w:eastAsia"), FONT)
    normal.paragraph_format.space_after = Pt(6)
    normal.paragraph_format.line_spacing = 1.1

    for name, size, before, after in (("Title", 16, 0, 6), ("Heading 1", 14, 12, 6), ("Heading 2", 12, 10, 4)):
        st = doc.styles[name]
        st.font.name = FONT
        st.font.size = Pt(size)
        st.font.bold = True
        st.font.color.rgb = RGBColor(0x1F, 0x3A, 0x5F)
        rfonts = st.element.rPr.rFonts
        for attr in ("w:asciiTheme", "w:hAnsiTheme"):
            rfonts.attrib.pop(qn(attr), None)
        rfonts.set(qn("w:ascii"), FONT)
        rfonts.set(qn("w:hAnsi"), FONT)
        st.paragraph_format.space_before = Pt(before)
        st.paragraph_format.space_after = Pt(after)
        st.paragraph_format.keep_with_next = True
    doc.styles["Title"].paragraph_format.alignment = WD_ALIGN_PARAGRAPH.CENTER
    # Title stilinin alt çizgisini kaldır
    title_ppr = doc.styles["Title"].element.get_or_add_pPr()
    for border in title_ppr.findall(qn("w:pBdr")):
        title_ppr.remove(border)

    # varsayılan şablondaki eksik zoom yüzdesini tamamla (şema doğrulaması için)
    zoom = doc.settings.element.find(qn("w:zoom"))
    if zoom is not None and zoom.get(qn("w:percent")) is None:
        zoom.set(qn("w:percent"), "100")

    doc.core_properties.title = TITLE
    doc.core_properties.author = AUTHOR
    return doc



# --------------------------------------------------------------------------- rapor

PARAMLAR = {
    "max_len": ("Yorum uzunluğu (max_len)", "Yorumun ilk kaç kelimesinin modele verildiği; daha uzun yorumlar kırpılır, kısalar 0 ile doldurulur."),
    "lr": ("Öğrenme oranı (lr)", "Adam optimizer'ının her güncellemede ağırlıkları ne kadar değiştireceği."),
    "vocab_size": ("Sözlük boyutu (vocab_size)", "Eğitim verisindeki en sık kaç kelimenin tutulacağı; geri kalanlar tek bir 'bilinmeyen' belirtecine dönüşür."),
}
BASE = {"max_len": 200, "lr": 0.001, "vocab_size": 10000}


def yuzde(v):
    return f"%{100 * v:.2f}".replace(".", ",")


def sayi(v, d=4):
    return f"{v:.{d}f}".replace(".", ",")


def deger_metni(param, v):
    if param == "lr":
        return f"{v:g}".replace(".", ",")
    return f"{int(v):,}".replace(",", ".")


def main():
    df = pd.read_csv(KLASOR / "deney_sonuclari.csv")
    ornek = pd.read_csv(KLASOR / "ornek_tahminler.csv")
    base = df[df["Deney"] == "Baseline"].iloc[0]

    doc = setup_document()
    doc.add_paragraph(TITLE, style="Title")
    add_paragraph(doc, "Derin Öğrenme – İkili Sınıflandırma Uygulaması", align=WD_ALIGN_PARAGRAPH.CENTER, space_after=2)
    add_paragraph(doc, f"Hazırlayan: {AUTHOR}", align=WD_ALIGN_PARAGRAPH.CENTER, space_after=14)

    # 1. Problem, veri ve yöntem
    doc.add_heading("1. Problem, Veri ve Yöntem", level=1)
    for t in GIRIS:
        add_paragraph(doc, t)

    doc.add_heading("1.1 Model ve eğitim ayarları", level=2)
    add_table(doc, ["Ayar", "Değer"], AYARLAR, widths=[5.5, 10.5])
    add_paragraph(doc, "", space_after=4)

    doc.add_heading("1.2 Değiştirilen parametreler", level=2)
    add_paragraph(doc, "Her deneyde temel modelin (baseline) yalnızca bir parametresi değiştirilmiş, diğerleri sabit tutulmuştur. "
                       "Böylece sonuçtaki fark doğrudan o parametreye bağlanabilir.")
    rows = []
    for param, (ad, aciklama) in PARAMLAR.items():
        degerler = sorted(df[param].unique())
        rows.append([ad, aciklama, ", ".join(deger_metni(param, v) + ("*" if v == BASE[param] else "") for v in degerler)])
    add_table(doc, ["Parametre", "Ne işe yarar", "Denenen değerler"], rows, widths=[3.8, 8.2, 4.0])
    add_paragraph(doc, "* Temel model (baseline) değeri.", italic=True, size=9)

    # 2. Temel model
    doc.add_heading("2. Temel Modelin Sonuçları", level=1).paragraph_format.page_break_before = True
    tn, fp, fn, tp = (int(base[k]) for k in ("TN", "FP", "FN", "TP"))
    add_table(doc, ["Ölçüt", "Değer", "Anlamı"], [
        ["Accuracy", f"{yuzde(base['Accuracy'])} ± {sayi(100 * base['Accuracy_std'], 2)}", "Doğru sınıflanan yorumların oranı"],
        ["Precision", yuzde(base["Precision"]), "Olumlu denen yorumların gerçekten olumlu olma oranı"],
        ["Recall", yuzde(base["Recall"]), "Gerçek olumlu yorumların yakalanma oranı"],
        ["Specificity", yuzde(base["Specificity"]), "Gerçek olumsuz yorumların yakalanma oranı"],
        ["F1", sayi(base["F1"]), "Precision ve recall'un harmonik ortalaması"],
        ["AUC", sayi(base["AUC"]), "Eşikten bağımsız ayırma başarısı (1 = kusursuz)"],
    ], widths=[3.0, 3.6, 9.4])
    add_paragraph(doc, "Değerler test verisinde, 3 seed ortalamasıdır; accuracy için ± ile standart sapma (yüzde puan) verilmiştir.",
                  italic=True, size=9)
    for t in YORUMLAR["baseline"]:
        add_paragraph(doc, t)
    add_figure(doc, str(KLASOR / "confusion_matrix.png"),
               "Şekil 1. Bütün deneylerin test verisindeki karışıklık matrisleri (seed 29 ile eğitilen model)", width_cm=16.5)

    # 3. Parametre deneyleri
    doc.add_heading("3. Parametre Deneyleri", level=1).paragraph_format.page_break_before = True
    add_paragraph(doc, "Şekil 2'nin üst satırında her parametre değeri için epoch başına eğitim (kesikli) ve doğrulama (düz) kaybı, "
                       "alt satırında test accuracy'nin 3 seed ortalaması ve standart sapması görülmektedir.")
    add_figure(doc, str(KLASOR / "deney_karsilastirma.png"),
               "Şekil 2. Parametrelerin kayıp eğrilerine ve test accuracy'ye etkisi", width_cm=16.5)

    for no, (param, (ad, _)) in enumerate(PARAMLAR.items(), start=1):
        doc.add_heading(f"3.{no} {ad}", level=2)
        alt = df[[all(r[p] == BASE[p] for p in BASE if p != param) for _, r in df.iterrows()]].sort_values(param)
        rows, en_iyi = [], int(alt["Accuracy"].values.argmax())
        for _, r in alt.iterrows():
            rows.append([deger_metni(param, r[param]) + (" (baseline)" if r[param] == BASE[param] else ""),
                         f"{yuzde(r['Accuracy'])} ± {sayi(100 * r['Accuracy_std'], 2)}",
                         yuzde(r["Precision"]), yuzde(r["Recall"]), sayi(r["F1"]), sayi(r["AUC"]),
                         sayi(r["EnIyiEpoch"], 1), yuzde(r["SonTrainAcc"]), yuzde(r["SonValAcc"])])
        add_table(doc, [param, "Accuracy", "Precision", "Recall", "F1", "AUC", "En iyi epoch",
                        "Eğitim acc. (10. ep.)", "Doğr. acc. (10. ep.)"],
                  rows, widths=[2.4, 2.4, 1.7, 1.7, 1.4, 1.4, 1.4, 1.8, 1.8], bold_rows=(en_iyi,))
        add_paragraph(doc, "Test ölçütleri doğrulama kaybının en düşük olduğu epoch'un ağırlıklarıyla hesaplanmıştır; "
                           "son iki sütun ezberlemeyi göstermek için 10. epoch sonundaki değerlerdir. Kalın satır en yüksek test accuracy'dir.",
                      italic=True, size=9)
        for t in YORUMLAR[param]:
            add_paragraph(doc, t)

    # 4. Genel değerlendirme
    doc.add_heading("4. Genel Değerlendirme", level=1).paragraph_format.page_break_before = True
    for t in YORUMLAR["genel"]:
        add_bullet(doc, t)

    doc.add_heading("4.1 Kendi cümlelerimizle deneme", level=2)
    add_paragraph(doc, f"Doğrulama başarısına göre seçilen en iyi model ({ornek['Model'].iloc[0]}) aşağıdaki cümlelerle denenmiştir:")
    add_table(doc, ["Yorum", "P(olumlu)", "Tahmin"],
              [[r["Yorum"], sayi(r["p_olumlu"], 2), "Olumlu" if r["p_olumlu"] >= 0.5 else "Olumsuz"] for _, r in ornek.iterrows()],
              widths=[11.0, 2.2, 2.8])
    add_paragraph(doc, "", space_after=4)
    for t in YORUMLAR["ornek"]:
        add_paragraph(doc, t)

    doc.save(OUTPUT)
    print(f"{OUTPUT.name} yazıldı")


if __name__ == "__main__":
    main()
