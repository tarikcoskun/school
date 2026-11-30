"""
Diyabet Tahmini için Derin Öğrenme (DNN) - Değişiklik Deneyleri
================================================================
Her değişiklik, temel (baseline) koda TEK BAŞINA uygulanır ve sonuçlar aynı
metriklerle karşılaştırılır: Confusion Matrix, Accuracy, Precision, Recall,
Specificity, F1, AUC.

Deneyler:
  0  Baseline           : orijinal kod
  1  drop_first=False   : One-Hot Encoding'de tüm kategoriler tutulur
  2  5-Fold CV          : tek train/test ayrımı yerine StratifiedKFold(5)
  3  Scaler yok         : StandardScaler kaldırıldı
  4a Softmax (1 nöron)  : talimatın harfi harfine uygulanışı
  4b Softmax (2 nöron)  : softmax'ın doğru kullanımı (2 sınıf çıkışı)
  5  Loss = MSE         : binary_crossentropy yerine mean_squared_error

Kullanım:  python deep1_deneyler.py [diabetes_prediction_dataset.csv]
"""
import os
import sys
import random

import numpy as np
import pandas as pd
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from sklearn.model_selection import train_test_split, StratifiedKFold
from sklearn.preprocessing import StandardScaler
from sklearn.metrics import (confusion_matrix, precision_score, recall_score,
                             f1_score, roc_auc_score, accuracy_score,
                             ConfusionMatrixDisplay)

os.environ.setdefault("TF_CPP_MIN_LOG_LEVEL", "2")
import tensorflow as tf
from tensorflow import keras
from tensorflow.keras import layers

SEED = 42
EPOCHS = 10
BATCH_SIZE = 64
CSV_PATH = sys.argv[1] if len(sys.argv) > 1 else "diabetes_prediction_dataset.csv"


def set_seed(seed=SEED):
    random.seed(seed)
    np.random.seed(seed)
    tf.random.set_seed(seed)


# =========================================================
# 1. Veri Yükleme
# =========================================================
def load_data(drop_first=True):
    df = pd.read_csv(CSV_PATH)
    df_encoded = pd.get_dummies(df, columns=["gender", "smoking_history"],
                                drop_first=drop_first)
    X = df_encoded.drop(columns=["diabetes"]).values.astype(np.float32)
    y = df_encoded["diabetes"].values.astype(np.float32)
    return X, y


# =========================================================
# 2. Model
# =========================================================
def build_model(input_size, output="sigmoid", loss="binary_crossentropy"):
    """
    output:
      'sigmoid'    -> Dense(1, sigmoid)            (orijinal)
      'softmax1'   -> Dense(1, softmax)            (talimatın harfi harfine hali)
      'softmax2'   -> Dense(2, softmax)            (softmax'ın doğru kullanımı)
    """
    units = 2 if output == "softmax2" else 1
    act = "sigmoid" if output == "sigmoid" else "softmax"
    model = keras.Sequential([
        layers.Input(shape=(input_size,)),
        layers.Dense(128, activation="relu"),
        layers.Dropout(0.2),
        layers.Dense(64, activation="relu"),
        layers.Dropout(0.2),
        layers.Dense(32, activation="relu"),
        layers.Dense(units, activation=act),
    ])
    model.compile(optimizer="adam", loss=loss, metrics=["accuracy"])
    return model


def predict_proba(model, X, output):
    p = model.predict(X, verbose=0)
    # 2 nöronlu softmax'ta "diyabet var" olasılığı 2. sütundur
    return p[:, 1] if output == "softmax2" else p.flatten()


# =========================================================
# 3. Metrikler
# =========================================================
def compute_metrics(y_true, y_prob, threshold=0.5):
    y_pred = (y_prob >= threshold).astype(int)
    cm = confusion_matrix(y_true, y_pred, labels=[0, 1])
    tn, fp, fn, tp = cm.ravel()
    # Tüm tahminler aynıysa AUC 0.5'tir (sıralama bilgisi yok)
    auc = roc_auc_score(y_true, y_prob) if np.unique(y_prob).size > 1 else 0.5
    return {
        "Accuracy": accuracy_score(y_true, y_pred),
        "Precision": precision_score(y_true, y_pred, zero_division=0),
        "Recall": recall_score(y_true, y_pred, zero_division=0),
        "Specificity": tn / (tn + fp) if (tn + fp) else 0.0,
        "F1": f1_score(y_true, y_pred, zero_division=0),
        "AUC": auc,
        "TN": int(tn), "FP": int(fp), "FN": int(fn), "TP": int(tp),
    }, cm


def train_eval(X_tr, y_tr, X_te, y_te, cfg):
    if cfg["scale"]:
        scaler = StandardScaler()
        X_tr = scaler.fit_transform(X_tr)   # scaler sadece eğitim verisine fit edilir
        X_te = scaler.transform(X_te)
    set_seed()
    model = build_model(X_tr.shape[1], cfg["output"], cfg["loss"])
    model.fit(X_tr, y_tr, epochs=EPOCHS, batch_size=BATCH_SIZE,
              validation_split=0.2, verbose=0)
    y_prob = predict_proba(model, X_te, cfg["output"])
    return compute_metrics(y_te, y_prob)


def run_experiment(cfg):
    X, y = load_data(drop_first=cfg["drop_first"])
    n_feat = X.shape[1]

    if not cfg["kfold"]:
        X_tr, X_te, y_tr, y_te = train_test_split(
            X, y, test_size=0.2, random_state=SEED, stratify=y)
        m, cm = train_eval(X_tr, y_tr, X_te, y_te, cfg)
        m["std"] = {}
        return m, cm, n_feat

    # 5-Fold Stratified Cross Validation
    skf = StratifiedKFold(n_splits=5, shuffle=True, random_state=SEED)
    fold_metrics, cm_total = [], np.zeros((2, 2), dtype=int)
    for k, (tr, te) in enumerate(skf.split(X, y), 1):
        m, cm = train_eval(X[tr], y[tr], X[te], y[te], cfg)
        fold_metrics.append(m)
        cm_total += cm
        print(f"   Fold {k}: F1={m['F1']:.4f}  AUC={m['AUC']:.4f}  Recall={m['Recall']:.4f}")
    keys = ["Accuracy", "Precision", "Recall", "Specificity", "F1", "AUC"]
    mean = {k: float(np.mean([f[k] for f in fold_metrics])) for k in keys}
    mean["std"] = {k: float(np.std([f[k] for f in fold_metrics])) for k in keys}
    tn, fp, fn, tp = cm_total.ravel()
    mean.update({"TN": int(tn), "FP": int(fp), "FN": int(fn), "TP": int(tp)})
    return mean, cm_total, n_feat


# =========================================================
# 4. Deney Tanımları
# =========================================================
BASE = dict(drop_first=True, kfold=False, scale=True,
            output="sigmoid", loss="binary_crossentropy")

EXPERIMENTS = [
    ("0 Baseline",          {}),
    ("1 drop_first=False",  {"drop_first": False}),
    ("2 5-Fold CV",         {"kfold": True}),
    ("3 Scaler yok",        {"scale": False}),
    ("4a Softmax (1 nöron)", {"output": "softmax1"}),
    ("4b Softmax (2 nöron)", {"output": "softmax2",
                              "loss": "sparse_categorical_crossentropy"}),
    ("5 Loss = MSE",        {"loss": "mse"}),
]

if __name__ == "__main__":
    results, cms = [], []
    for name, change in EXPERIMENTS:
        cfg = {**BASE, **change}
        print(f"\n>> {name} çalışıyor...")
        m, cm, n_feat = run_experiment(cfg)
        print(f"   Öznitelik={n_feat}  F1={m['F1']:.4f}  AUC={m['AUC']:.4f}  "
              f"Recall={m['Recall']:.4f}  Spec={m['Specificity']:.4f}")
        row = {"Deney": name, "Öznitelik": n_feat}
        row.update({k: v for k, v in m.items() if k != "std"})
        for k, v in m["std"].items():
            row[f"{k}_std"] = v
        results.append(row)
        cms.append((name, cm))

    df_res = pd.DataFrame(results)
    df_res.to_csv("deney_sonuclari.csv", index=False)

    cols = ["Deney", "Öznitelik", "Accuracy", "Precision", "Recall",
            "Specificity", "F1", "AUC", "TN", "FP", "FN", "TP"]
    print("\n" + "=" * 110)
    print("KARŞILAŞTIRMA TABLOSU (eşik = 0.5)")
    print("=" * 110)
    print(df_res[cols].to_string(index=False, float_format=lambda v: f"{v:.4f}"))
    print("\nNot: 5-Fold satırındaki metrikler 5 katın ortalaması, "
          "confusion matrix ise 5 test katının toplamıdır (100.000 örnek).")

    # =========================================================
    # 5. Görselleştirme
    # =========================================================
    fig, axes = plt.subplots(2, 4, figsize=(20, 9))
    for ax, (name, cm) in zip(axes.flat, cms):
        ConfusionMatrixDisplay(cm, display_labels=["Yok (0)", "Var (1)"]).plot(
            ax=ax, cmap="Blues", colorbar=False, values_format="d")
        ax.set_title(name, fontsize=11)
    ax = axes.flat[-1]
    metrics = ["Precision", "Recall", "Specificity", "F1", "AUC"]
    w = 0.8 / len(df_res)
    xs = np.arange(len(metrics))
    for i, r in df_res.iterrows():
        ax.bar(xs + i * w, [r[m] for m in metrics], w, label=r["Deney"])
    ax.set_xticks(xs + w * (len(df_res) - 1) / 2)
    ax.set_xticklabels(metrics, rotation=30)
    ax.set_ylim(0, 1.05)
    ax.set_title("Metrik Karşılaştırması", fontsize=11)
    ax.legend(fontsize=7, loc="lower left")
    plt.tight_layout()
    plt.savefig("deney_karsilastirma.png", dpi=130)
    print("\nGrafik 'deney_karsilastirma.png', tablo 'deney_sonuclari.csv' olarak kaydedildi.")
