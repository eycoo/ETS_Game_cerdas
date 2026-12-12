"""Latih SkillModel (2-Layer MLP 7->16->1, numpy murni) untuk AI Director Capy Conquest.

Pipeline ML (EAS bagian Pengembangan):
    gameplay data (dda_dataset.csv) -> feature extraction -> MLP (7->16->1) -> Prediksi Skill / P(struggle) -> DDA

Input  : dda_dataset.csv yang ditulis game (DDADataset.cs), satu baris per evaluation window.
Target :
    - mode 'skill' (default, sesuai pipeline EAS Prediksi Skill Player -> DDA):
      1 jika pemain berada pada kondisi kesulitan / butuh bantuan DDA (HP < 50%, damage berat
      DamageScore < 0.40, atau skor performa < 0.65), 0 jika pemain menguasai permainan.
    - mode 'next': 1 jika window berikutnya HP < 30%, DamageScore < 0.15, atau mati.
Output : Assets/Resources/SkillModel.json (dibaca SkillModel.cs saat game berjalan).

Hanya butuh numpy. Contoh:
    python Tools/ml/train_skill_model.py
    python Tools/ml/train_skill_model.py --target next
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


def build_samples(rows, target_mode="skill"):
    """Ekstrak fitur 7 dimensi per evaluation window dan label sesuai target_mode."""
    runs = defaultdict(list)
    for r in rows:
        runs[r["run"]].append(r)
    X, y, groups = [], [], []
    for run, items in runs.items():
        items.sort(key=lambda r: float(r["t"] or 0))
        for i, r in enumerate(items):
            if r["event"] != "EVAL":
                continue
            hp = float(r["health"])
            kl = float(r["kill"])
            dm = float(r["damage"])
            ac = float(r["accuracy"])
            hl = float(r["hp_lost"])
            du = float(r["duration"]) / MAX_WINDOW
            df = float(r["difficulty"])
            if target_mode == "next":
                nxt = items[i + 1] if i + 1 < len(items) else None
                if nxt is None:
                    continue
                if nxt["event"] == "DEATH":
                    label = 1
                elif nxt["event"] == "VICTORY":
                    label = 0
                else:
                    label = 1 if float(nxt["health"]) < 0.3 or float(nxt["damage"]) < 0.15 else 0
            else:
                sk = float(r["skill"])
                label = 1 if (hp < 0.50 or dm < 0.40 or sk < 0.65) else 0
            X.append([hp, kl, dm, ac, hl, du, df])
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


def train_mlp(X, y, hidden=16, l2=0.0005, lr=0.01, epochs=2500, seed=7, balanced=False):
    """2-layer MLP (7 -> 16 ReLU -> 1 Sigmoid) dengan optimizer Adam murni numpy."""
    rng = np.random.default_rng(seed)
    n, d = X.shape
    W1 = rng.normal(0.0, np.sqrt(2.0 / d), size=(d, hidden))
    b1 = np.zeros(hidden)
    W2 = rng.normal(0.0, np.sqrt(1.0 / hidden), size=(hidden,))
    b2 = np.array(0.0)
    params = [W1, b1, W2, b2]
    m_st = [np.zeros_like(p) for p in params]
    v_st = [np.zeros_like(p) for p in params]
    if balanced:
        pos = max(1.0, y.sum())
        neg = max(1.0, n - y.sum())
        sw = np.where(y == 1, n / (2 * pos), n / (2 * neg))
    else:
        sw = np.ones(n, dtype=float)
    beta1, beta2, eps = 0.9, 0.999, 1e-8
    for t in range(1, epochs + 1):
        z1 = X @ W1 + b1
        a1 = np.maximum(0.0, z1)
        p = sigmoid(a1 @ W2 + b2)
        dz2 = (p - y) * sw / n
        dW2 = a1.T @ dz2 + l2 * W2
        db2 = np.array(dz2.sum())
        da1 = np.outer(dz2, W2)
        dz1 = da1 * (z1 > 0.0)
        dW1 = X.T @ dz1 + l2 * W1
        db1 = dz1.sum(axis=0)
        grads = [dW1, db1, dW2, db2]
        for i in range(4):
            m_st[i] = beta1 * m_st[i] + (1.0 - beta1) * grads[i]
            v_st[i] = beta2 * v_st[i] + (1.0 - beta2) * (grads[i] ** 2)
            mh = m_st[i] / (1.0 - beta1 ** t)
            vh = v_st[i] / (1.0 - beta2 ** t)
            params[i] -= lr * mh / (np.sqrt(vh) + eps)
    return W1, b1, W2, float(b2)


def predict_mlp(X, W1, b1, W2, b2):
    a1 = np.maximum(0.0, X @ W1 + b1)
    return sigmoid(a1 @ W2 + b2)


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
    ap.add_argument("--target", choices=["skill", "next"], default="skill")
    ap.add_argument("--test-share", type=float, default=0.25)
    ap.add_argument("--seed", type=int, default=7)
    args = ap.parse_args()

    if not os.path.exists(args.data):
        sys.exit("Dataset tidak ditemukan: %s\nMainkan game / jalankan menu 'Capy Conquest/6. Run DDA Experiment' dulu." % args.data)

    X, y, groups = build_samples(load_rows(args.data), target_mode=args.target)
    n_runs = len(set(groups))
    print("dataset : %s (target=%s)" % (args.data, args.target))
    print("sampel  : %d dari %d run, struggle = %d (%.0f%%)" % (len(y), n_runs, int(y.sum()), 100 * y.mean() if len(y) else 0))
    if len(y) < MIN_SAMPLES or y.sum() == 0 or y.sum() == len(y):
        sys.exit("Data belum cukup (butuh >= %d sampel dan kedua kelas ada). Model TIDAK ditulis." % MIN_SAMPLES)

    # 5-fold Group Cross-Validation (per run, sehingga tidak ada kebocoran antar-window run yang sama)
    rng = np.random.default_rng(args.seed)
    unique_runs = sorted(set(groups))
    rng.shuffle(unique_runs)
    n_folds = min(5, len(unique_runs))
    use_balanced = args.target == "next"
    eval_thresh = 0.65 if use_balanced else 0.50
    oof_p = np.zeros(len(y), dtype=float)
    for k in range(n_folds):
        test_runs = set(unique_runs[k::n_folds])
        test = np.array([g in test_runs for g in groups])
        train = ~test
        if y[train].sum() == 0 or y[train].sum() == len(y[train]):
            oof_p[test] = y[train].mean()
            continue
        m_f = X[train].mean(axis=0)
        s_f = X[train].std(axis=0)
        s_f[s_f < 1e-6] = 1.0
        W1_f, b1_f, W2_f, b2_f = train_mlp((X[train] - m_f) / s_f, y[train], seed=args.seed + k, balanced=use_balanced)
        oof_p[test] = predict_mlp((X[test] - m_f) / s_f, W1_f, b1_f, W2_f, b2_f)

    acc = float(((oof_p >= eval_thresh) == (y == 1)).mean())
    base = float(max(y.mean(), 1.0 - y.mean()))
    roc = auc(y, oof_p)
    tp = int(((oof_p >= eval_thresh) & (y == 1)).sum())
    fn = int(((oof_p < eval_thresh) & (y == 1)).sum())
    recall = tp / max(1, tp + fn)
    print("cv      : %d-fold group CV (%d run, MLP 7->16->1, threshold %.2f)" % (n_folds, n_runs, eval_thresh))
    print("metrics : accuracy %.4f (baseline %.4f), recall(struggle) %.4f, ROC-AUC %.4f" % (acc, base, recall, roc))

    # Model final dilatih ulang dengan semua data; metrik yang dilaporkan tetap dari out-of-fold CV.
    mean = X.mean(axis=0)
    std = X.std(axis=0)
    std[std < 1e-6] = 1.0
    W1, b1, W2, b2 = train_mlp((X - mean) / std, y, seed=args.seed, balanced=use_balanced)
    # Bobot efektif aproksimasi per fitur (untuk logging/interpretasi & fallback linear)
    eff_w = W1 @ W2
    print("bobot efektif per fitur (+ = menaikkan risiko struggle):")
    for name, wi in sorted(zip(FEATURES, eff_w), key=lambda t: -abs(t[1])):
        print("  %-10s %+.3f" % (name, wi))

    model = {
        "features": FEATURES,
        "mean": [round(float(v), 5) for v in mean],
        "std": [round(float(v), 5) for v in std],
        "weights": [round(float(v), 5) for v in eff_w],
        "bias": round(float(b2), 5),
        "hidden_size": int(W1.shape[1]),
        "w1": [round(float(v), 5) for v in W1.flatten()],
        "b1": [round(float(v), 5) for v in b1],
        "w2": [round(float(v), 5) for v in W2],
        "b2": round(float(b2), 5),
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
