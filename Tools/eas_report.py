"""Laporan eksperimen DDA ON vs OFF (Capy Conquest, EAS).

Membaca log run AutoPilot dari menu "Capy Conquest/6. Run DDA Experiment (ON vs OFF)"
(Temp/eas_runs/<nama>.log) lalu membuat:
    Docs/eas_report/difficulty.png  grafik difficulty D terhadap waktu, per profil (DDA ON)
    Docs/eas_report/outcomes.png    perbandingan ON vs OFF: ruangan dicapai, damage diterima, waktu
    Docs/eas_report/report.md       tabel ringkas + daftar evaluasi DDA

Butuh matplotlib. Contoh:  python Tools/eas_report.py  [--runs Temp/eas_runs] [--out Docs/eas_report]
"""
import argparse
import glob
import os
import re

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))

RE_EAS = re.compile(r"EAS novice (\w+) dda (\w+) pcg (\w+) seed (\d+)")
RE_HUMAN = re.compile(r"humanLike (\w+)")
RE_CLEAR = re.compile(r"\[t=([\d.]+)\] CLEAR room (\d+) in ([\d.]+)s, damage taken (\d+)")
RE_RESULT = re.compile(r"\[t=([\d.]+)\] RESULT (\w+) kills=(\d+) dmgTaken=(\d+)")
RE_EVAL = re.compile(r"EVAL t=([\d.]+) r(\d+)w(\d+) H([\d.]+) K([\d.]+) D([\d.]+) A([\d.]+) S([\d.]+) P(-?[\d.]+) ([\d.]+)->([\d.]+) (.*)")
RE_FINAL = re.compile(r"final difficulty ([\d.]+) evaluations (\d+)")


def parse(path):
    run = {"name": os.path.splitext(os.path.basename(path))[0], "clears": [], "evals": [], "result": None, "final": None}
    with open(path, encoding="utf-8", errors="replace") as f:
        for line in f:
            m = RE_HUMAN.search(line)
            if m and "human" not in run:
                run["human"] = m.group(1) == "True"
            m = RE_EAS.search(line)
            if m:
                run["novice"] = m.group(1) == "True"
                run["dda"] = m.group(2) == "True"
                run["pcg"] = m.group(3) == "True"
                run["seed"] = int(m.group(4))
            m = RE_CLEAR.search(line)
            if m:
                run["clears"].append((float(m.group(1)), int(m.group(2)), float(m.group(3)), int(m.group(4))))
            m = RE_RESULT.search(line)
            if m:
                run["result"] = {"t": float(m.group(1)), "state": m.group(2), "kills": int(m.group(3)), "damage": int(m.group(4))}
            m = RE_EVAL.search(line)
            if m:
                g = m.groups()
                run["evals"].append({"t": float(g[0]), "room": int(g[1]), "wave": int(g[2]), "skill": float(g[7]),
                                     "p": float(g[8]), "before": float(g[9]), "after": float(g[10]), "rule": g[11].strip()})
            m = RE_FINAL.search(line)
            if m:
                run["final"] = float(m.group(1))
    if run.get("novice"):
        run["profile"] = "novice"
    elif run.get("human"):
        run["profile"] = "human"
    else:
        run["profile"] = "expert"
    return run


def rooms_reached(run):
    cleared = max([c[1] for c in run["clears"]], default=0)
    if run["result"] and run["result"]["state"] == "Victory":
        return 5
    return cleared


def plot_difficulty(runs, out):
    fig, ax = plt.subplots(figsize=(9, 4.2))
    colors = {"expert": "#d9534f", "human": "#f0ad4e", "novice": "#5cb85c"}
    for run in runs:
        if not run.get("dda"):
            continue
        ts = [0.0] + [e["t"] for e in run["evals"]]
        ds = [1.0] + [e["after"] for e in run["evals"]]
        end = run["result"]["t"] if run["result"] else (ts[-1] if ts else 0)
        ts.append(end)
        ds.append(ds[-1])
        ax.step(ts, ds, where="post", color=colors.get(run["profile"], "gray"), lw=2, label="%s (DDA ON)" % run["profile"])
    ax.axhline(1.0, color="gray", lw=1, ls="--", label="DDA OFF (statis 1.00)")
    ax.axhspan(0.75, 0.95, color="#5cb85c", alpha=0.07)
    ax.axhspan(1.2, 1.5, color="#d9534f", alpha=0.07)
    ax.text(1, 0.77, "Defensive", fontsize=8, color="#3c763d")
    ax.text(1, 1.46, "Aggressive", fontsize=8, color="#a94442")
    ax.set_ylim(0.72, 1.53)
    ax.set_xlabel("waktu game (detik)")
    ax.set_ylabel("difficulty D")
    ax.set_title("AI Director: difficulty menyesuaikan profil pemain")
    ax.legend(fontsize=8, loc="upper right")
    ax.grid(alpha=0.25)
    fig.tight_layout()
    fig.savefig(out, dpi=150)
    plt.close(fig)


def plot_outcomes(runs, out):
    profiles = [p for p in ("novice", "human", "expert") if any(r["profile"] == p for r in runs)]
    metrics = [("ruangan dicapai (5 = menang)", lambda r: rooms_reached(r)),
               ("damage diterima", lambda r: r["result"]["damage"] if r["result"] else 0),
               ("waktu run (detik)", lambda r: r["result"]["t"] if r["result"] else 0)]
    fig, axes = plt.subplots(1, len(metrics), figsize=(12, 3.8))
    for ax, (title, fn) in zip(axes, metrics):
        xs = range(len(profiles))
        on = [next((fn(r) for r in runs if r["profile"] == p and r.get("dda")), 0) for p in profiles]
        off = [next((fn(r) for r in runs if r["profile"] == p and not r.get("dda")), 0) for p in profiles]
        ax.bar([x - 0.2 for x in xs], on, 0.4, label="DDA ON", color="#5b8def")
        ax.bar([x + 0.2 for x in xs], off, 0.4, label="DDA OFF", color="#b0b0b0")
        ax.set_xticks(list(xs))
        ax.set_xticklabels(profiles)
        ax.set_title(title, fontsize=10)
        ax.grid(axis="y", alpha=0.25)
    axes[0].legend(fontsize=8)
    fig.tight_layout()
    fig.savefig(out, dpi=150)
    plt.close(fig)


def write_md(runs, out_dir):
    lines = ["# Eksperimen DDA ON vs OFF", "",
             "Dibuat otomatis oleh `Tools/eas_report.py` dari log AutoPilot (`Temp/eas_runs`).", "",
             "![difficulty](difficulty.png)", "", "![outcomes](outcomes.png)", "",
             "| run | profil | DDA | PCG | seed | hasil | ruangan | kills | damage | waktu (s) | D akhir | evaluasi |",
             "|---|---|---|---|---|---|---|---|---|---|---|---|"]
    for r in runs:
        res = r["result"] or {"state": "-", "kills": 0, "damage": 0, "t": 0}
        lines.append("| %s | %s | %s | %s | %s | %s | %d | %d | %d | %.0f | %s | %d |" % (
            r["name"], r["profile"], "ON" if r.get("dda") else "OFF", "ON" if r.get("pcg") else "OFF", r.get("seed", "-"),
            res["state"], rooms_reached(r), res["kills"], res["damage"], res["t"],
            "%.2f" % r["final"] if r["final"] is not None else "-", len(r["evals"])))
    for r in runs:
        if not r["evals"]:
            continue
        lines += ["", "## %s" % r["name"], "", "| t | ruangan-wave | skill | P(struggle) | D | rule |", "|---|---|---|---|---|---|"]
        for e in r["evals"]:
            lines.append("| %.0f | R%d W%d | %.2f | %s | %.2f -> %.2f | %s |" % (
                e["t"], e["room"], e["wave"], e["skill"], "%.2f" % e["p"] if e["p"] >= 0 else "-", e["before"], e["after"], e["rule"]))
    with open(os.path.join(out_dir, "report.md"), "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--runs", default=os.path.join(ROOT, "Temp", "eas_runs"))
    ap.add_argument("--out", default=os.path.join(ROOT, "Docs", "eas_report"))
    args = ap.parse_args()
    paths = sorted(glob.glob(os.path.join(args.runs, "*.log")))
    if not paths:
        raise SystemExit("Tidak ada log di %s. Jalankan menu 'Capy Conquest/6. Run DDA Experiment (ON vs OFF)' dulu." % args.runs)
    runs = [parse(p) for p in paths]
    os.makedirs(args.out, exist_ok=True)
    plot_difficulty(runs, os.path.join(args.out, "difficulty.png"))
    plot_outcomes(runs, os.path.join(args.out, "outcomes.png"))
    write_md(runs, args.out)
    for r in runs:
        res = r["result"]["state"] if r["result"] else "?"
        print("%-12s %-6s DDA %-3s -> %-8s ruangan %d, D akhir %s" % (r["name"], r["profile"], "ON" if r.get("dda") else "OFF", res, rooms_reached(r), r["final"]))
    print("laporan: %s" % os.path.join(args.out, "report.md"))


if __name__ == "__main__":
    main()
