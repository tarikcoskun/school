"""
IMDB Film Yorumları - Duygu Analizi (İkili Sınıflandırma) ve Parametre Deneyleri
================================================================================
Veri : Kaggle - lakshmi25npathi/imdb-dataset-of-50k-movie-reviews
Amaç : Yorumun olumlu (1) mu olumsuz (0) mu olduğunu tahmin etmek.

Model: Embedding -> GlobalAveragePooling1D -> Dense(16, relu) -> Dropout
       -> Dense(1, sigmoid)

Her deneyde temel (baseline) modelin TEK BİR parametresi değiştirilir:
  1) max_len    : yorumun ilk kaç kelimesinin kullanıldığı   (50, 200*, 500)
  2) lr         : Adam öğrenme oranı                (0.0001, 0.001*, 0.01)
  3) vocab_size : sözlükteki kelime sayısı            (1000, 10000*, 30000)
  (* baseline)

Her deney 3 farklı seed ile tekrarlanır; tabloda ortalama ve standart sapma
verilir. Böylece rastgele başlangıçtan gelen fark, parametrenin etkisi sanılmaz.

Kullanım:  uv run imdb_deneyler.py ["IMDB Dataset.csv"]
"""
import os
import sys
from pathlib import Path

os.environ.setdefault("TF_CPP_MIN_LOG_LEVEL", "2")
import numpy as np
import pandas as pd
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from sklearn.model_selection import train_test_split
from sklearn.metrics import (confusion_matrix, precision_score, recall_score,
                             f1_score, roc_auc_score, accuracy_score,
                             ConfusionMatrixDisplay)
from tensorflow import keras
from tensorflow.keras import layers

KLASOR = Path(__file__).resolve().parent
CSV_PATH = Path(sys.argv[1]) if len(sys.argv) > 1 else KLASOR / "IMDB Dataset.csv"

SEED = 29                 # okul numarasının son 2 hanesi; veri ayrımı için
SEEDS = [29, 30, 31]      # model başlangıcı için (3 tekrar)
EPOCHS = 10
BATCH_SIZE = 64
METRIKLER = ["Accuracy", "Precision", "Recall", "Specificity", "F1", "AUC"]

BASE = dict(max_len=200, lr=0.001, vocab_size=10000)
DEGERLER = {
    "max_len": [50, 200, 500],
    "lr": [0.0001, 0.001, 0.01],
    "vocab_size": [1000, 10000, 30000],
}
BASLIK = {"max_len": "Yorum uzunluğu (max_len)",
          "lr": "Öğrenme oranı (lr)",
          "vocab_size": "Sözlük boyutu (vocab_size)"}


# =========================================================
# 1. Veri Yükleme ve Temizleme
# =========================================================
def temizle(metinler):
    # Yorumlardaki <br /> gibi HTML etiketleri boşlukla değiştirilir.
    # Küçük harf + noktalama temizliğini TextVectorization yapar.
    return metinler.str.replace(r"<[^>]+>", " ", regex=True)


def load_data():
    df = pd.read_csv(CSV_PATH)
    n = len(df)
    # Aynı yorum hem eğitim hem teste düşmesin diye tekrarlar silinir
    df = df.drop_duplicates(subset="review")
    print(f"Toplam {n} yorum, {n - len(df)} tekrar silindi -> {len(df)} yorum")
    print(df["sentiment"].value_counts().to_string())

    X = temizle(df["review"]).to_numpy(dtype=object)
    y = (df["sentiment"] == "positive").to_numpy().astype("float32")

    # %64 eğitim, %16 doğrulama, %20 test
    X_tr, X_te, y_tr, y_te = train_test_split(
        X, y, test_size=0.2, random_state=SEED, stratify=y)
    X_tr, X_val, y_tr, y_val = train_test_split(
        X_tr, y_tr, test_size=0.2, random_state=SEED, stratify=y_tr)
    print(f"Eğitim={len(X_tr)}  Doğrulama={len(X_val)}  Test={len(X_te)}")
    return (X_tr, y_tr), (X_val, y_val), (X_te, y_te)


def build_vectorizer(X_tr, vocab_size, max_len):
    vec = layers.TextVectorization(max_tokens=vocab_size, output_mode="int",
                                   output_sequence_length=max_len)
    vec.adapt(X_tr.astype(str).tolist(), batch_size=256)   # sözlük sadece eğitim verisinden
    return vec


def vektorle(vec, X):
    X = X.astype(str).tolist()
    return np.concatenate([np.asarray(vec(X[i:i + 1000]))
                           for i in range(0, len(X), 1000)]).astype("int32")


# =========================================================
# 2. Model
# =========================================================
def build_model(cfg):
    model = keras.Sequential([
        layers.Input(shape=(cfg["max_len"],), dtype="int32"),
        # mask_zero: doldurma (padding) sıfırları ortalamaya katılmaz
        layers.Embedding(cfg["vocab_size"], 32, mask_zero=True),
        layers.GlobalAveragePooling1D(),
        layers.Dense(16, activation="relu"),
        layers.Dropout(0.3),
        layers.Dense(1, activation="sigmoid"),
    ])
    model.compile(optimizer=keras.optimizers.Adam(cfg["lr"]),
                  loss="binary_crossentropy", metrics=["accuracy"])
    return model


# =========================================================
# 3. Eğitim ve Metrikler
# =========================================================
def compute_metrics(y_true, y_prob, threshold=0.5):
    y_pred = (y_prob >= threshold).astype(int)
    cm = confusion_matrix(y_true, y_pred, labels=[0, 1])
    tn, fp, fn, tp = cm.ravel()
    return {
        "Accuracy": accuracy_score(y_true, y_pred),
        "Precision": precision_score(y_true, y_pred, zero_division=0),
        "Recall": recall_score(y_true, y_pred, zero_division=0),
        "Specificity": tn / (tn + fp),
        "F1": f1_score(y_true, y_pred, zero_division=0),
        "AUC": roc_auc_score(y_true, y_prob),
    }, cm


def run_experiment(cfg, train, val, test):
    vec = build_vectorizer(train[0], cfg["vocab_size"], cfg["max_len"])
    Xtr, Xval, Xte = (vektorle(vec, d[0]) for d in (train, val, test))

    sonuclar, gecmisler, cm_ilk, model_ilk = [], [], None, None
    for seed in SEEDS:
        keras.utils.set_random_seed(seed)
        model = build_model(cfg)
        # 10 epoch'un tamamı eğitilir (grafikte ezberleme görülsün diye), ama
        # test için doğrulama kaybının en düşük olduğu epoch'un ağırlıkları kullanılır
        en_iyi = keras.callbacks.EarlyStopping(
            monitor="val_loss", patience=EPOCHS, restore_best_weights=True)
        h = model.fit(Xtr, train[1], validation_data=(Xval, val[1]),
                      epochs=EPOCHS, batch_size=BATCH_SIZE,
                      callbacks=[en_iyi], verbose=0).history
        y_prob = model.predict(Xte, batch_size=512, verbose=0).ravel()
        m, cm = compute_metrics(test[1], y_prob)
        ep = int(np.argmin(h["val_loss"]))
        m["EnIyiEpoch"] = ep + 1
        m["ValAcc"] = h["val_accuracy"][ep]
        m["SonTrainAcc"] = h["accuracy"][-1]
        m["SonValAcc"] = h["val_accuracy"][-1]
        sonuclar.append(m)
        gecmisler.append(h)
        if cm_ilk is None:
            cm_ilk, model_ilk = cm, model
    df = pd.DataFrame(sonuclar)
    ort, std = df.mean(), df.std()
    gecmis = {k: np.mean([g[k] for g in gecmisler], axis=0) for k in gecmisler[0]}
    return ort, std, gecmis, cm_ilk, model_ilk, vec


# =========================================================
# 4. Grafikler
# =========================================================
def ciz(kayitlar):
    renkler = ["#2a78d6", "#eb6834", "#1baf7a"]
    epochlar = np.arange(1, EPOCHS + 1)
    fig, axes = plt.subplots(2, 3, figsize=(17, 9), sharey="row")
    for j, (param, degerler) in enumerate(DEGERLER.items()):
        ax, ax2 = axes[0, j], axes[1, j]
        for i, (d, renk) in enumerate(zip(degerler, renkler)):
            r = kayitlar[anahtar({**BASE, param: d})]
            etiket = f"{d}" + (" (baseline)" if d == BASE[param] else "")
            ax.plot(epochlar, r["gecmis"]["val_loss"], color=renk, lw=2, label=etiket)
            ax.plot(epochlar, r["gecmis"]["loss"], color=renk, lw=1.3, ls="--", alpha=.6)
            acc, s = r["ort"]["Accuracy"], r["std"]["Accuracy"]
            ax2.errorbar(i, acc, yerr=s, fmt="o", ms=9, color=renk, capsize=5)
            ax2.annotate(f"{acc:.3f}", (i, acc), xytext=(12, -4),
                         textcoords="offset points")
        ax.set(title=BASLIK[param], xlabel="Epoch", xticks=epochlar)
        ax.legend(title=param)
        ax2.set(xticks=range(3), xlabel=param, xlim=(-.5, 2.7))
        ax2.set_xticklabels(degerler)
        for a in (ax, ax2):
            a.grid(alpha=.25)
            a.spines[["top", "right"]].set_visible(False)
    axes[0, 0].set_ylabel("Kayıp (düz: doğrulama, kesikli: eğitim)")
    axes[1, 0].set_ylabel("Test accuracy (ort. ± std, 3 seed)")
    fig.suptitle("IMDB duygu analizi: parametrelerin etkisi", fontsize=14)
    fig.tight_layout()
    fig.savefig(KLASOR / "deney_karsilastirma.png", dpi=130)

    fig, axes = plt.subplots(2, 4, figsize=(18, 9))
    for ax, r in zip(axes.flat, kayitlar.values()):
        ConfusionMatrixDisplay(r["cm"], display_labels=["Olumsuz", "Olumlu"]).plot(
            ax=ax, cmap="Blues", colorbar=False, values_format="d")
        ax.set(title=r["ad"], xlabel="Tahmin", ylabel="Gerçek")
    for ax in axes.flat[len(kayitlar):]:
        ax.axis("off")
    fig.suptitle(f"Confusion matrix (test verisi, seed={SEEDS[0]})", fontsize=14)
    fig.tight_layout()
    fig.savefig(KLASOR / "confusion_matrix.png", dpi=130)


def anahtar(cfg):
    return tuple(cfg.items())


# =========================================================
# 5. Deneyler
# =========================================================
if __name__ == "__main__":
    train, val, test = load_data()

    deneyler = [("Baseline", BASE)]
    for param, degerler in DEGERLER.items():
        for d in degerler:
            if d != BASE[param]:
                deneyler.append((f"{param}={d}", {**BASE, param: d}))

    kayitlar, satirlar = {}, []
    for ad, cfg in deneyler:
        print(f"\n>> {ad} çalışıyor...", flush=True)
        ort, std, gecmis, cm, model, vec = run_experiment(cfg, train, val, test)
        print(f"   Accuracy={ort['Accuracy']:.4f} ± {std['Accuracy']:.4f}  "
              f"F1={ort['F1']:.4f}  AUC={ort['AUC']:.4f}", flush=True)
        kayitlar[anahtar(cfg)] = dict(ad=ad, ort=ort, std=std, gecmis=gecmis,
                                      cm=cm, model=model, vec=vec)
        tn, fp, fn, tp = cm.ravel()
        satirlar.append({"Deney": ad, **cfg, **ort.to_dict(),
                         "Accuracy_std": std["Accuracy"], "F1_std": std["F1"],
                         "TN": tn, "FP": fp, "FN": fn, "TP": tp})

    df_res = pd.DataFrame(satirlar)
    df_res.to_csv(KLASOR / "deney_sonuclari.csv", index=False)
    print("\n" + "=" * 110 + "\nKARŞILAŞTIRMA TABLOSU (test verisi, 3 seed ortalaması)\n" + "=" * 110)
    print(df_res[["Deney"] + METRIKLER + ["Accuracy_std", "EnIyiEpoch", "ValAcc",
                  "SonTrainAcc", "SonValAcc"]]
          .to_string(index=False, float_format=lambda v: f"{v:.4f}"))
    ciz(kayitlar)

    # En iyi model test'e göre değil, doğrulama başarısına göre seçilir
    en_iyi = max(kayitlar.values(), key=lambda r: r["ort"]["ValAcc"])
    print(f"\nDoğrulamaya göre en iyi: {en_iyi['ad']}. Örnek tahminler:")
    ornekler = [
        "An absolutely wonderful film with brilliant acting, I loved every minute.",
        "Terrible plot, awful acting. A complete waste of time.",
        "The movie was not good at all.",
        "I expected it to be boring, but it was surprisingly great.",
    ]
    p = en_iyi["model"].predict(vektorle(en_iyi["vec"], np.array(ornekler, dtype=object)),
                                verbose=0).ravel()
    for metin, olasilik in zip(ornekler, p):
        print(f"  [{'OLUMLU ' if olasilik >= .5 else 'OLUMSUZ'} p={olasilik:.2f}] {metin}")
    pd.DataFrame({"Yorum": ornekler, "p_olumlu": p, "Model": en_iyi["ad"]}).to_csv(
        KLASOR / "ornek_tahminler.csv", index=False)
    # rapor.py için epoch geçmişleri (3 seed ortalaması)
    pd.DataFrame([{"Deney": r["ad"], "Epoch": e + 1, **{k: v[e] for k, v in r["gecmis"].items()}}
                  for r in kayitlar.values() for e in range(EPOCHS)]).to_csv(
        KLASOR / "egitim_gecmisi.csv", index=False)
