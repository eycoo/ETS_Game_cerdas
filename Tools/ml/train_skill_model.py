"""Latih SkillModel (logistic regression) untuk AI Director Capy Conquest.

Pipeline ML (EAS bagian Pengembangan):
    gameplay data (dda_dataset.csv) -> feature extraction -> logistic regression -> P(struggle) -> DDA

Input  : dda_dataset.csv yang ditulis game (DDADataset.cs), satu baris per evaluation window.
Target : 1 jika window BERIKUTNYA berat untuk pemain (HP < 30%, DamageScore < 0.15, atau pemain
         mati sebelum window berikutnya selesai), selain itu 0. Jadi model memprediksi masa depan.
Output : Assets/Resources/SkillModel.json (dibaca SkillModel.cs saat game berjalan).

Hanya butuh numpy. Contoh:
    python Tools/ml/train_skill_model.py
    python Tools/ml/train_skill_model.py --data path/ke/dda_dataset.csv
"""
import argparse
import csv
import datetime
import json
import os
import sys
from collections import defaultdict

import numpy as np

# Urutan harus sama dengan SkillModel.FeatureNames di C#.
FEATURES = ["health", "kill", "damage", "accuracy", "hp_lost", "duration", "difficulty"]
MAX_WINDOW = 25.0
MIN_SAMPLES = 30

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
DEFAULT_DATA = os.path.join(os.path.expanduser("~"), "AppData", "LocalLow", "Kelompok Capy ITS", "Capy Conquest", "dda_dataset.csv")
DEFAULT_OUT = os.path.join(ROOT, "Assets", "Resources", "SkillModel.json")


def load_rows(path):
    with open(path, newline="", encoding="utf-8") as f:
        return list(csv.DictReader(f))


def build_samples(rows):
    """Satu sampel per EVAL yang punya kejadian berikutnya (EVAL lain, DEATH, atau VICTORY)."""
    runs = defaultdict(list)
    for r in rows:
        runs[r["run"]].append(r)
    X, y, groups = [], [], []
    for run, items in runs.items():
        items.sort(key=lambda r: float(r["t"] or 0))
        for i, r in enumerate(items):
            if r["event"] != "EVAL":
                continue
            nxt = items[i + 1] if i + 1 < len(items) else None
            if nxt is None:
                continue  # run terpotong, label tidak diketahui
            if nxt["event"] == "DEATH":
                label = 1
            elif nxt["event"] == "VICTORY":
                label = 0
            else:
                label = 1 if float(nxt["health"]) < 0.3 or float(nxt["damage"]) < 0.15 else 0
            x = [
                float(r["health"]),
                float(r["kill"]),
                float(r["damage"]),
                float(r["accuracy"]),
                float(r["hp_lost"]),
                float(r["duration"]) / MAX_WINDOW,
                float(r["difficulty"]),
            ]
            X.append(x)
            y.append(label)
            groups.append(run)
    return np.array(X, dtype=float), np.array(y, dtype=float), groups


def split(groups, y, test_share, seed):
    """Split per run (data satu run tidak bocor ke test). Jika run terlalu sedikit, split per sampel."""
    rng = np.random.default_rng(seed)
    runs = sorted(set(groups))
    if len(runs) >= 4:
        rng.shuffle(runs)
        n_test = max(1, int(round(len(runs) * test_share)))
        test_runs = set(runs[:n_test])
        test = np.array([g in test_runs for g in groups])
        return ~test, test, "per run (%d run test)" % n_test
    idx = rng.permutation(len(y))
    n_test = max(1, int(round(len(y) * test_share)))
    test = np.zeros(len(y), dtype=bool)
    test[idx[:n_test]] = True
    return ~test, test, "per sampel (run < 4)"


def sigmoid(z):
    return 1.0 / (1.0 + np.exp(-z))


def train_logreg(X, y, l2=0.05, lr=0.2, epochs=4000):
    w = np.zeros(X.shape[1])
    b = 0.0
    # Bobot kelas seimbang supaya kelas minoritas (struggle) tidak diabaikan.
    pos = max(1.0, y.sum())
    neg = max(1.0, len(y) - y.sum())
    sw = np.where(y == 1, len(y) / (2 * pos), len(y) / (2 * neg))
    for _ in range(epochs):
        p = sigmoid(X @ w + b)
        g = (p - y) * sw
        w -= lr * (X.T @ g / len(y) + l2 * w)
        b -= lr * g.mean()
    return w, b


def auc(y, p):
    pos = p[y == 1]
    neg = p[y == 0]
    if len(pos) == 0 or len(neg) == 0:
        return float("nan")
    greater = (pos[:, None] > neg[None, :]).sum() + 0.5 * (pos[:, None] == neg[None, :]).sum()
    return float(greater / (len(pos) * len(neg)))


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--data", default=DEFAULT_DATA)
    ap.add_argument("--out", default=DEFAULT_OUT)
    ap.add_argument("--test-share", type=float, default=0.25)
    ap.add_argument("--seed", type=int, default=7)
    args = ap.parse_args()

    if not os.path.exists(args.data):
        sys.exit("Dataset tidak ditemukan: %s\nMainkan game / jalankan menu 'Capy Conquest/6. Run DDA Experiment' dulu." % args.data)

    X, y, groups = build_samples(load_rows(args.data))
    n_runs = len(set(groups))
    print("dataset : %s" % args.data)
    print("sampel  : %d dari %d run, struggle = %d (%.0f%%)" % (len(y), n_runs, int(y.sum()), 100 * y.mean() if len(y) else 0))
    if len(y) < MIN_SAMPLES or y.sum() == 0 or y.sum() == len(y):
        sys.exit("Data belum cukup (butuh >= %d sampel dan kedua kelas ada). Model TIDAK ditulis." % MIN_SAMPLES)

    train, test, how = split(groups, y, args.test_share, args.seed)
    mean = X[train].mean(axis=0)
    std = X[train].std(axis=0)
    std[std < 1e-6] = 1.0
    Z = (X - mean) / std

    w, b = train_logreg(Z[train], y[train])
    p_test = sigmoid(Z[test] @ w + b)
    acc = float(((p_test > 0.5) == (y[test] == 1)).mean())
    base = float(max(y[test].mean(), 1 - y[test].mean()))
    roc = auc(y[test], p_test)
    print("split   : %s, train %d / test %d" % (how, int(train.sum()), int(test.sum())))
    print("test    : accuracy %.3f (baseline kelas mayoritas %.3f), AUC %.3f" % (acc, base, roc))
    print("bobot (fitur distandardisasi, + = menaikkan risiko struggle):")
    for name, wi in sorted(zip(FEATURES, w), key=lambda t: -abs(t[1])):
        print("  %-10s %+.3f" % (name, wi))

    # Model final dilatih ulang dengan semua data; metrik yang dilaporkan tetap dari test split.
    mean = X.mean(axis=0)
    std = X.std(axis=0)
    std[std < 1e-6] = 1.0
    w, b = train_logreg((X - mean) / std, y)

    model = {
        "features": FEATURES,
        "mean": [round(float(v), 5) for v in mean],
        "std": [round(float(v), 5) for v in std],
        "weights": [round(float(v), 5) for v in w],
        "bias": round(float(b), 5),
        "high": 0.65,
        "low": 0.25,
        "samples": int(len(y)),
        "runs": int(n_runs),
        "test_accuracy": round(acc, 4),
        "test_auc": round(roc, 4) if roc == roc else 0.0,
        "baseline_accuracy": round(base, 4),
        "trained": datetime.datetime.now().isoformat(timespec="seconds"),
    }
    os.makedirs(os.path.dirname(args.out), exist_ok=True)
    with open(args.out, "w", encoding="utf-8") as f:
        json.dump(model, f, indent=2)
    print("model   : %s" % args.out)


if __name__ == "__main__":
    main()
